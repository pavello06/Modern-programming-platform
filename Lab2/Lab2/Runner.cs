using MUnit;
using System.Reflection;
using System.Diagnostics;
using System.Threading;

namespace Lab2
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

        public static void Run(Assembly assembly, int maxDegreeOfParallelism)
        {
            ResetCounters();

            var stopwatch = Stopwatch.StartNew();

            var testClasses = assembly.GetTypes()
                .Where(IsTestClass)
                .ToList();

            maxDegreeOfParallelism = Math.Max(1, maxDegreeOfParallelism);

            RunClassesParallel(testClasses, maxDegreeOfParallelism);

            stopwatch.Stop();

            PrintSummary(stopwatch.ElapsedMilliseconds);
        }

        private static bool IsTestClass(Type type) =>
            type.GetCustomAttribute<TestClassAttribute>() != null;

        private static void RunClassesParallel(List<Type> testClasses, int maxParallelism)
        {
            using var semaphore = new SemaphoreSlim(maxParallelism);

            var tasks = testClasses.Select(testClass =>
                Task.Run(async () =>
                {
                    await semaphore.WaitAsync();

                    try
                    {
                        RunTestClass(testClass, GetNextColor());
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                })
            ).ToArray();

            Task.WaitAll(tasks);
        }

        private static ConsoleColor GetNextColor()
        {
            var index = Interlocked.Increment(ref colorIndex);
            return ConsoleColors[index % ConsoleColors.Length];
        }

        private static void RunTestClass(Type testClass, ConsoleColor color)
        {
            WriteClassHeader(testClass, color);

            var instance = Activator.CreateInstance(testClass);

            var beforeAll = GetMethod<BeforeAllAttribute>(testClass);
            var afterAll = GetMethod<AfterAllAttribute>(testClass);
            var beforeEach = GetMethod<BeforeEachAttribute>(testClass);
            var afterEach = GetMethod<AfterEachAttribute>(testClass);

            var testMethods = GetTestMethods(testClass);

            Invoke(beforeAll, instance);

            foreach (var method in testMethods)
            {
                RunTestMethod(method, instance, beforeEach, afterEach, color);
            }

            Invoke(afterAll, instance);
        }

        private static List<MethodInfo> GetTestMethods(Type type) =>
            type.GetMethods()
                .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                .OrderBy(m => m.GetCustomAttribute<TestAttribute>()!.Priority)
                .ToList();

        private static MethodInfo? GetMethod<T>(Type type) where T : Attribute =>
            type.GetMethods()
                .FirstOrDefault(m => m.GetCustomAttribute<T>() != null);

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

            var scenarios = GetScenarios(method);

            foreach (var parameters in scenarios)
            {
                Invoke(beforeEach, instance);

                ExecuteScenario(method, instance, parameters, attr, color);

                Invoke(afterEach, instance);
            }
        }

        private static List<object?[]> GetScenarios(MethodInfo method)
        {
            var cases = method.GetCustomAttributes<TestCaseAttribute>().ToList();

            return cases.Any()
                ? cases.Select(x => x.Parameters).ToList()
                : new List<object?[]> { null! };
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

            var task = Task.Run(() =>
            {
                var result = method.Invoke(instance, parameters);

                if (result is Task asyncTask)
                    asyncTask.Wait(cts.Token);

            }, cts.Token);

            try
            {
                if (!task.Wait(attr.Duration))
                {
                    HandleTimeout(method, paramInfo, attr, color, cts);
                    return;
                }

                Increment(ref total);
                Increment(ref passed);

                WriteResult(method, paramInfo, attr.Priority, color, "ПРОЙДЕН", ConsoleColor.Green);
            }
            catch (AggregateException ae)
            {
                HandleException(method, paramInfo, attr, color, ae.InnerException);
            }
            catch (Exception ex)
            {
                HandleException(method, paramInfo, attr, color, ex);
            }
        }

        private static void HandleTimeout(
            MethodInfo method,
            string paramInfo,
            TestAttribute attr,
            ConsoleColor color,
            CancellationTokenSource cts)
        {
            cts.Cancel();

            Increment(ref total);
            Increment(ref failed);

            WriteResult(method, paramInfo, attr.Priority, color,
                $"ПРОВАЛЕН (TIMEOUT {attr.Duration} мс)", ConsoleColor.Red);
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
