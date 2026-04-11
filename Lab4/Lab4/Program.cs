using MThreadPool;
using MUnit;
using System.Diagnostics;
using System.Reflection;
using Test;

namespace Lab4
{
    internal class Program
    {
        private static volatile bool _monitorStop;

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8; 

            using var pool = new CustomThreadPool(
                minThreads: 2,
                maxThreads: 10,
                idleTimeoutMs: 500,
                scaleUpQueueDepth: 2,
                maxQueueWaitMs: 120);

            pool.WorkerStarted += id => { lock (Console.Out) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine($"[Событие] Воркер {id} ЗАПУЩЕН"); Console.ResetColor(); } };
            pool.WorkerStopped += id => { lock (Console.Out) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine($"[Событие] Воркер {id} ОСТАНОВЛЕН"); Console.ResetColor(); } };
            int tasksCompletedEvents = 0;
            pool.TaskCompleted += () => Interlocked.Increment(ref tasksCompletedEvents);

            pool.ErrorLogged += msg =>
            {
                lock (Console.Out) Console.WriteLine($"[пул] {msg}");
            };

            var swTotal = Stopwatch.StartNew();

            var monitor = new Thread(() => MonitorPool(pool)) { IsBackground = true, Name = "PoolMonitor" };
            monitor.Start();

            Console.WriteLine("\n--- ЗАПУСК РАСШИРЕННОГО ТЕСТИРОВАНИЯ ---");

            Predicate<MethodInfo> advancedFilter = method =>
            {
                var categoryAttr = method.GetCustomAttribute<TestCategoryAttribute>();
                return categoryAttr == null || categoryAttr.Category == "Integration" || categoryAttr.Category == "Advanced";
            };

            Runner.Run(typeof(AdvancedFeaturesTesting).Assembly, pool, 1, simulateUnevenLoad: false, testFilter: advancedFilter);

            Thread.Sleep(pool.IdleTimeoutMs + 400);

            _monitorStop = true;
            monitor.Join(2000);

            swTotal.Stop();
            lock (Console.Out)
            {
                Console.WriteLine();
                Console.WriteLine("--- Статистика Пула Потоков ---");
                Console.WriteLine($"Всего задач пула выполнено: {pool.CompletedTasks}");
                Console.WriteLine($"Событий TaskCompleted зафиксировано: {tasksCompletedEvents}");
                Console.WriteLine($"Общее время сценария: {swTotal.ElapsedMilliseconds} мс");
            }
        }

        private static void DemoFaultTolerance(CustomThreadPool pool)
        {
            lock (Console.Out)
            {
                Console.WriteLine();
                Console.WriteLine("--- Демонстрация отказоустойчивости ---");
                Console.WriteLine("Подаем аварийную задачу и проверяем, что пул восстановит воркер.");
            }

            using var stage = new CountdownEvent(4);

            for (int i = 1; i <= 2; i++)
            {
                int id = i;
                pool.QueueUserWorkItem(() =>
                {
                    Thread.Sleep(80);
                    lock (Console.Out)
                        Console.WriteLine($"[demo] Задача до сбоя #{id} выполнена (thread {Thread.CurrentThread.ManagedThreadId})");
                    stage.Signal();
                });
            }

            pool.QueueFatalDemoWorkItem("Искусственный критический сбой воркера (демо)");

            for (int i = 1; i <= 2; i++)
            {
                int id = i;
                pool.QueueUserWorkItem(() =>
                {
                    Thread.Sleep(80);
                    lock (Console.Out)
                        Console.WriteLine($"[demo] Задача после сбоя #{id} выполнена (thread {Thread.CurrentThread.ManagedThreadId})");
                    stage.Signal();
                });
            }

            if (!stage.Wait(4000))
            {
                lock (Console.Out)
                    Console.WriteLine("[demo] Не все задачи демо завершились вовремя.");
            }

            pool.WaitForIdle();
            Thread.Sleep(150);

            lock (Console.Out)
            {
                Console.WriteLine($"[demo] Воркеров после восстановления: {pool.ActiveThreads}");
                Console.WriteLine("--- Конец демонстрации отказоустойчивости ---");
                Console.WriteLine();
            }
        }

        private static void MonitorPool(CustomThreadPool pool)
        {
            while (!_monitorStop)
            {
                int threads = pool.ActiveThreads;
                int running = pool.RunningTasks;
                int q = pool.QueueLength;

                lock (Console.Out)
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.WriteLine(
                        $"[монитор] воркеров в пуле: {threads,2} | сейчас выполняется задач: {running,2} | в очереди: {q,3} | {DateTime.Now:HH:mm:ss.fff}");
                    Console.ResetColor();
                }

                Thread.Sleep(250);
            }
        }
    }
}
