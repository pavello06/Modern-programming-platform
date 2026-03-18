using MUnit;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;

namespace Lab3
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
        private static CustomThreadPool _threadPool;

        private static readonly object ConsoleLock = new();
        private static int colorIndex;

        public static class ScalingStats
        {
            public static int TotalTestRuns = 0;
            public static int PeakThreadsUsed = 0;
            public static long TotalExecutionTimeMs = 0;
            public static int MaxQueueSize = 0;
            public static readonly object StatsLock = new();

            public static void Reset()
            {
                lock (StatsLock)
                {
                    TotalTestRuns = 0;
                    PeakThreadsUsed = 0;
                    TotalExecutionTimeMs = 0;
                    MaxQueueSize = 0;
                }
            }

            public static void Update(int threads, long timeMs, int queueSize)
            {
                lock (StatsLock)
                {
                    TotalTestRuns++;
                    if (threads > PeakThreadsUsed)
                        PeakThreadsUsed = threads;
                    if (queueSize > MaxQueueSize)
                        MaxQueueSize = queueSize;
                    TotalExecutionTimeMs += timeMs;
                }
            }

            public static void PrintSummary()
            {
                lock (StatsLock)
                {
                    Console.WriteLine("\n========== СТАТИСТИКА МАСШТАБИРОВАНИЯ ==========");
                    Console.WriteLine($"Всего запусков тестов: {TotalTestRuns}");
                    Console.WriteLine($"Пиковое использование потоков: {PeakThreadsUsed}");
                    Console.WriteLine($"Максимальный размер очереди: {MaxQueueSize}");
                    Console.WriteLine($"Среднее время выполнения: {(TotalTestRuns > 0 ? TotalExecutionTimeMs / TotalTestRuns : 0)} мс");
                    Console.WriteLine("=================================================");
                }
            }
        }

        public static void Run(Assembly assembly, int maxDegreeOfParallelism)
        {
            ResetCounters();
            ScalingStats.Reset();

            var stopwatch = Stopwatch.StartNew();

            var testClasses = assembly.GetTypes()
                .Where(IsTestClass)
                .ToList();

            _threadPool = new CustomThreadPool(
                minThreads: 2,
                maxThreads: maxDegreeOfParallelism,
                threadIdleTimeout: TimeSpan.FromSeconds(5),
                taskWaitTimeout: TimeSpan.FromSeconds(1)
            );

            const int numberOfRuns = 52;
            var runCompletedEvent = new ManualResetEvent(false);
            int completedRuns = 0;
            var runsLock = new object();

            for (int run = 1; run <= numberOfRuns; run++)
            {
                int currentRun = run;

                _threadPool.EnqueueTask(() =>
                {
                    try
                    {
                        Console.WriteLine($"\n========== ЗАПУСК #{currentRun} ==========");
                        RunClassesParallel(testClasses, maxDegreeOfParallelism, currentRun);

                        lock (runsLock)
                        {
                            completedRuns++;
                            if (completedRuns == numberOfRuns)
                            {
                                runCompletedEvent.Set();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка в запуске #{currentRun}: {ex.Message}");
                    }
                });

                if (run % 10 == 0)
                {
                    Thread.Sleep(100);
                }
            }

            runCompletedEvent.WaitOne(TimeSpan.FromMinutes(5));

            stopwatch.Stop();

            ScalingStats.Update(
                _threadPool.PeakThreadsUsed,
                stopwatch.ElapsedMilliseconds,
                _threadPool.PeakQueueSize
            );

            ScalingStats.PrintSummary();
            PrintSummary(stopwatch.ElapsedMilliseconds);

            _threadPool.Dispose();
        }

        private static bool IsTestClass(Type type) =>
            type.GetCustomAttribute<TestClassAttribute>() != null;

        private static void RunClassesParallel(List<Type> testClasses, int maxParallelism, int runNumber)
        {
            using var semaphore = new SemaphoreSlim(maxParallelism);
            var completionEvent = new ManualResetEvent(false);
            int completedCount = 0;
            int totalClasses = testClasses.Count;
            var exceptions = new ConcurrentQueue<Exception>();

            foreach (var testClass in testClasses)
            {
                _threadPool.EnqueueTask(() =>
                {
                    semaphore.Wait();

                    try
                    {
                        RunTestClass(testClass, GetNextColor(), runNumber);
                    }
                    catch (Exception ex)
                    {
                        exceptions.Enqueue(ex);
                    }
                    finally
                    {
                        semaphore.Release();

                        lock (testClasses)
                        {
                            completedCount++;
                            if (completedCount == totalClasses)
                            {
                                completionEvent.Set();
                            }
                        }
                    }
                });
            }

            completionEvent.WaitOne(TimeSpan.FromMinutes(2));

            lock (ConsoleLock)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n[Запуск #{runNumber}] Состояние пула: " +
                                $"потоков={_threadPool.CurrentThreads}, " +
                                $"активных={_threadPool.ActiveThreads}, " +
                                $"очередь={_threadPool.PendingTasks}");
                Console.ResetColor();
            }
        }

        private static ConsoleColor GetNextColor()
        {
            var index = Interlocked.Increment(ref colorIndex);
            return ConsoleColors[index % ConsoleColors.Length];
        }

        private static void RunTestClass(Type testClass, ConsoleColor color, int runNumber)
        {
            lock (ConsoleLock)
            {
                Console.ForegroundColor = color;
                Console.WriteLine($"\n--- {testClass.Name} [Запуск #{runNumber}, Поток: {Thread.CurrentThread.ManagedThreadId}] ---");
                Console.ResetColor();
            }

            var instance = Activator.CreateInstance(testClass);

            var beforeAll = GetMethod<BeforeAllAttribute>(testClass);
            var afterAll = GetMethod<AfterAllAttribute>(testClass);
            var beforeEach = GetMethod<BeforeEachAttribute>(testClass);
            var afterEach = GetMethod<AfterEachAttribute>(testClass);

            var testMethods = GetTestMethods(testClass);

            InvokeMethod(beforeAll, instance);

            foreach (var method in testMethods)
            {
                RunTestMethod(method, instance, beforeEach, afterEach, color, runNumber);
            }

            InvokeMethod(afterAll, instance);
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
            ConsoleColor color,
            int runNumber)
        {
            var attr = method.GetCustomAttribute<TestAttribute>()!;

            if (!attr.Enabled)
            {
                Increment(ref total);
                Increment(ref skipped);
                WriteResult(method, null, attr.Priority, color, runNumber, "ПРОПУЩЕН", ConsoleColor.Yellow);
                return;
            }

            var scenarios = GetScenarios(method);

            foreach (var parameters in scenarios)
            {
                InvokeMethod(beforeEach, instance);

                ExecuteScenario(method, instance, parameters, attr, color, runNumber);

                InvokeMethod(afterEach, instance);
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
            ConsoleColor color,
            int runNumber)
        {
            string paramInfo = parameters != null
                ? $"({string.Join(", ", parameters)})"
                : "()";

            var completedEvent = new ManualResetEvent(false);
            Exception? methodException = null;
            bool timeoutOccurred = false;

            _threadPool.EnqueueTask(() =>
            {
                try
                {
                    var result = method.Invoke(instance, parameters);

                    if (result is Task asyncTask)
                    {
                        var taskCompletedEvent = new ManualResetEvent(false);

                        asyncTask.ContinueWith(_ =>
                        {
                            taskCompletedEvent.Set();
                        });

                        if (!taskCompletedEvent.WaitOne(attr.Duration))
                        {
                            timeoutOccurred = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    methodException = ex;
                }
                finally
                {
                    completedEvent.Set();
                }
            });

            if (!completedEvent.WaitOne(attr.Duration + 1000))
            {
                timeoutOccurred = true;
            }

            if (timeoutOccurred)
            {
                HandleTimeout(method, paramInfo, attr, color, runNumber);
                return;
            }

            if (methodException != null)
            {
                HandleException(method, paramInfo, attr, color, runNumber, methodException);
                return;
            }

            Increment(ref total);
            Increment(ref passed);

            WriteResult(method, paramInfo, attr.Priority, color, runNumber, "ПРОЙДЕН", ConsoleColor.Green);
        }

        private static void HandleTimeout(
            MethodInfo method,
            string paramInfo,
            TestAttribute attr,
            ConsoleColor color,
            int runNumber)
        {
            Increment(ref total);
            Increment(ref failed);

            WriteResult(method, paramInfo, attr.Priority, color, runNumber,
                $"ПРОВАЛЕН (TIMEOUT {attr.Duration} мс)", ConsoleColor.Red);
        }

        private static void HandleException(
            MethodInfo method,
            string paramInfo,
            TestAttribute attr,
            ConsoleColor color,
            int runNumber,
            Exception? ex)
        {
            if (ex is TargetInvocationException tie)
                ex = tie.InnerException;

            Increment(ref total);
            Increment(ref failed);

            WriteResult(method, paramInfo, attr.Priority, color, runNumber,
                $"ПРОВАЛЕН -> {ex?.Message}", ConsoleColor.Red);
        }

        private static void InvokeMethod(MethodInfo? method, object? instance)
        {
            if (method == null) return;

            var completedEvent = new ManualResetEvent(false);
            Exception? invokeException = null;

            _threadPool.EnqueueTask(() =>
            {
                try
                {
                    method.Invoke(instance, null);
                }
                catch (Exception ex)
                {
                    invokeException = ex;
                }
                finally
                {
                    completedEvent.Set();
                }
            });

            completedEvent.WaitOne();

            if (invokeException != null)
            {
                throw invokeException;
            }
        }

        private static void WriteResult(
            MethodInfo method,
            string? parameters,
            int priority,
            ConsoleColor classColor,
            int runNumber,
            string result,
            ConsoleColor resultColor)
        {
            lock (ConsoleLock)
            {
                Console.ForegroundColor = classColor;
                Console.Write($"Запуск #{runNumber}: {method.Name}{parameters ?? ""} [Priority: {priority}] - ");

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
                Console.WriteLine($"Всего тестов:     {total}");
                Console.WriteLine($"Пройдено:         {passed}");
                Console.WriteLine($"Провалено:        {failed}");
                Console.WriteLine($"Пропущено:        {skipped}");
                Console.WriteLine($"Общее время:      {elapsedMs} мс");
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