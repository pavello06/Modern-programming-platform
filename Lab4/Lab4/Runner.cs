using MThreadPool;
using MUnit;
using System.Reflection;
using System.Diagnostics;

namespace Lab4
{
    public static class Runner
    {
        private static readonly ConsoleColor[] ConsoleColors =
        {
            ConsoleColor.Blue,
            ConsoleColor.Cyan,
            ConsoleColor.Magenta,
            ConsoleColor.DarkBlue,
            ConsoleColor.DarkCyan,
            ConsoleColor.DarkMagenta,
        };

        private static int total;
        private static int passed;
        private static int failed;
        private static int skipped;

        private static readonly object ConsoleLock = new();
        private static int colorIndex;

        public static void Run(
            Assembly assembly,
            CustomThreadPool pool,
            int repeatsPerClass = 50,
            bool simulateUnevenLoad = true,
            Predicate<MethodInfo>? testFilter = null)
        {
            ResetCounters();

            var stopwatch = Stopwatch.StartNew();

            var testClasses = assembly.GetTypes()
                .Where(IsTestClass)
                .ToList();

            var expanded = testClasses
                .SelectMany(t => Enumerable.Repeat(t, repeatsPerClass))
                .ToList();

            if (simulateUnevenLoad)
                RunWithLoadPhases(expanded, pool, testFilter); 
            else
                RunAllAtOnce(expanded, pool, testFilter);

            stopwatch.Stop();

            PrintSummary(stopwatch.ElapsedMilliseconds);
        }

        private static void RunAllAtOnce(List<Type> expanded, CustomThreadPool pool, Predicate<MethodInfo>? filter)
        {
            using var pending = new CountdownEvent(expanded.Count);
            foreach (var testClass in expanded)
            {
                var tc = testClass;
                pool.QueueUserWorkItem(() =>
                {
                    try { RunTestClass(tc, GetNextColor(), filter); }
                    finally { pending.Signal(); }
                });
            }
            pending.Wait();
        }

        private static void RunWithLoadPhases(List<Type> expanded, CustomThreadPool pool, Predicate<MethodInfo>? filter)
        {
            int n = expanded.Count;
            using var pending = new CountdownEvent(n);
            int idx = 0;

            void Submit(Type t)
            {
                var tc = t; 
                pool.QueueUserWorkItem(() =>
                {
                    try { RunTestClass(tc, GetNextColor(), filter); } 
                    finally { pending.Signal(); }
                });
            }

            lock (ConsoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("\n[нагрузка] Фаза 0: пауза (без подачи задач)…");
                Console.ResetColor();
            }

            Thread.Sleep(500);

            int burst = Math.Min(18, n - idx);
            lock (ConsoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"[нагрузка] Фаза 1: пик — {burst} классов в очередь сразу");
                Console.ResetColor();
            }

            for (int k = 0; k < burst; k++)
                Submit(expanded[idx++]);

            Thread.Sleep(80);

            lock (ConsoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("[нагрузка] Фаза 2: короткая пауза…");
                Console.ResetColor();
            }

            Thread.Sleep(350);

            int singles = Math.Min(12, n - idx);
            lock (ConsoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"[нагрузка] Фаза 3: единичные подачи — {singles} раз с интервалом");
                Console.ResetColor();
            }

            for (int k = 0; k < singles; k++)
            {
                Submit(expanded[idx++]);
                Thread.Sleep(140);
            }

            if (idx < n)
            {
                int rest = n - idx;
                lock (ConsoleLock)
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"[нагрузка] Фаза 4: оставшиеся {rest} задач(и) подряд");
                    Console.ResetColor();
                }

                while (idx < n)
                    Submit(expanded[idx++]);
            }

            pending.Wait();
        }

        private static bool IsTestClass(Type type) =>
            type.GetCustomAttribute<TestClassAttribute>() != null;

        private static ConsoleColor GetNextColor()
        {
            var index = Interlocked.Increment(ref colorIndex);
            return ConsoleColors[index % ConsoleColors.Length];
        }

        private static void RunTestClass(Type testClass, ConsoleColor color, Predicate<MethodInfo>? filter)
        {
            WriteClassHeader(testClass, color); 
            var instance = Activator.CreateInstance(testClass);

            var beforeAll = GetMethod<BeforeAllAttribute>(testClass);
            var afterAll = GetMethod<AfterAllAttribute>(testClass);
            var beforeEach = GetMethod<BeforeEachAttribute>(testClass);
            var afterEach = GetMethod<AfterEachAttribute>(testClass);

            var testMethods = GetTestMethods(testClass, filter);

            Invoke(beforeAll, instance);

            foreach (var method in testMethods)
            {
                RunTestMethod(method, instance, beforeEach, afterEach, color);
            }

            Invoke(afterAll, instance);
        }

        private static MethodInfo? GetMethod<T>(Type type) where T : Attribute =>
            type.GetMethods()
            .FirstOrDefault(m => m.GetCustomAttribute<T>() != null);

        private static List<MethodInfo> GetTestMethods(Type type, Predicate<MethodInfo>? filter)
        {
            var methods = type.GetMethods()
                .Where(m => m.GetCustomAttribute<TestAttribute>() != null);

            if (filter != null)
                methods = methods.Where(m => filter(m));

            return methods.OrderBy(m => m.GetCustomAttribute<TestAttribute>()!.Priority).ToList();
        }

        private static void RunTestMethod(
            MethodInfo method,
            object? instance,
            MethodInfo? beforeEach,
            MethodInfo? afterEach,
            ConsoleColor color)
        {
            var attr = method.GetCustomAttribute<TestAttribute>()!;
            if (!attr.Enabled)
            {
                Increment(ref total);
                Increment(ref skipped);
                WriteResult(method, null, attr.Priority, color, "ПРОПУЩЕН", ConsoleColor.Yellow);
                return;
            }

            var scenarios = GetScenarios(method, instance);
            foreach (var parameters in scenarios)
            {
                Invoke(beforeEach, instance);
                ExecuteScenario(method, instance, parameters, attr, color); 
                Invoke(afterEach, instance);
            }
        }

        private static List<object?[]> GetScenarios(MethodInfo method, object? instance)
        {
            var cases = method.GetCustomAttributes<TestCaseAttribute>().Select(x => x.Parameters).ToList();

            var sourceAttr = method.GetCustomAttribute<TestCaseSourceAttribute>();
            if (sourceAttr != null)
            {
                var sourceMethod = method.DeclaringType!.GetMethod(
                    sourceAttr.SourceMethodName,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);

                if (sourceMethod != null)
                {
                    var iterator = (IEnumerable<object?[]>)sourceMethod.Invoke(sourceMethod.IsStatic ? null : instance, null)!;
                    cases.AddRange(iterator);
                }
            }

            return cases.Any() ? cases : [null!];
        }

        private static void ExecuteScenario(
            MethodInfo method,
            object? instance,
            object?[] parameters,
            TestAttribute attr,
            ConsoleColor color)
        {
            string paramInfo = parameters != null
                ? $"({string.Join(", ", parameters)})"
                : "()";

            using var cts = new CancellationTokenSource(attr.Duration);

            Exception? workerException = null;
            var worker = new Thread(() =>
            {
                try
                {
                    var result = method.Invoke(instance, parameters);

                    if (result is Task asyncTask)
                        asyncTask.Wait(cts.Token);
                }
                catch (Exception ex)
                {
                    workerException = ex;
                }
            });

            worker.Start();

            if (!worker.Join(attr.Duration))
            {
                cts.Cancel();
                Increment(ref total);
                Increment(ref failed);
                WriteResult(method, paramInfo, attr.Priority, color,
                    $"ПРОВАЛЕН (TIMEOUT {attr.Duration} мс)", ConsoleColor.Red);
                return;
            }

            if (workerException != null)
            {
                HandleException(method, paramInfo, attr, color, workerException);
                return;
            }

            Increment(ref total);
            Increment(ref passed);

            WriteResult(method, paramInfo, attr.Priority, color, "ПРОЙДЕН", ConsoleColor.Green);
        }

        private static void HandleException(
            MethodInfo method,
            string paramInfo,
            TestAttribute attr,
            ConsoleColor color,
            Exception? ex)
        {
            if (ex is TargetInvocationException tie)
                ex = tie.InnerException;

            Increment(ref total);
            Increment(ref failed);

            WriteResult(method, paramInfo, attr.Priority, color,
                $"ПРОВАЛЕН -> {ex?.Message}", ConsoleColor.Red);
        }

        private static void Invoke(MethodInfo? method, object? instance)
        {
            method?.Invoke(instance, null);
        }

        private static void WriteClassHeader(Type type, ConsoleColor color)
        {
            lock (ConsoleLock)
            {
                Console.ForegroundColor = color;
                Console.WriteLine($"\n--- {type.Name} [Thread: {Thread.CurrentThread.ManagedThreadId}] ---");
                Console.ResetColor();
            }
        }

        private static void WriteResult(
            MethodInfo method,
            string? parameters,
            int priority,
            ConsoleColor classColor,
            string result,
            ConsoleColor resultColor)
        {
            lock (ConsoleLock)
            {
                Console.ForegroundColor = classColor;
                Console.Write($"Метод: {method.Name}{parameters ?? ""} [Priority: {priority}] - ");

                Console.ForegroundColor = resultColor;
                Console.WriteLine(result);

                Console.ResetColor();
            }
        }

        private static void PrintSummary(long elapsedMs)
        {
            lock (ConsoleLock)
            {
                Console.WriteLine("\n========================================");
                Console.WriteLine($"Всего:     {total}");
                Console.WriteLine($"Пройдено:  {passed}");
                Console.WriteLine($"Провалено: {failed}");
                Console.WriteLine($"Пропущено: {skipped}");
                Console.WriteLine($"Время:     {elapsedMs} мс");
                Console.WriteLine("========================================");
            }
        }

        private static void Increment(ref int value) =>
            Interlocked.Increment(ref value);

        private static void ResetCounters()
        {
            total = 0;
            passed = 0;
            failed = 0;
            skipped = 0;
            colorIndex = 0;
        }
    }
}
