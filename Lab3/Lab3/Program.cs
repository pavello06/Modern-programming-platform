using MThreadPool;
using System.Diagnostics;
using Test;

namespace Lab3
{
    internal class Program
    {
        private static volatile bool _monitorStop;

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            using var pool = new CustomThreadPool(
                minThreads: 2,
                maxThreads: 50,
                idleTimeoutMs: 500,
                scaleUpQueueDepth: 2,
                maxQueueWaitMs: 120);

            pool.ErrorLogged += msg =>
            {
                lock (Console.Out)
                    Console.WriteLine($"[пул] {msg}");
            };

            var swTotal = Stopwatch.StartNew();

            var monitor = new Thread(() => MonitorPool(pool))
            {
                IsBackground = true,
                Name = "PoolMonitor"
            };

            monitor.Start();

            const int repeatsPerClass = 50;
            Runner.Run(typeof(CourseTesting).Assembly, pool, repeatsPerClass, simulateUnevenLoad: true);

            Thread.Sleep(pool.IdleTimeoutMs + 400);

            _monitorStop = true;
            monitor.Join(2000);

            swTotal.Stop();

            lock (Console.Out)
            {
                Console.WriteLine();
                Console.WriteLine("--- Демонстрация масштабирования ---");
                Console.WriteLine($"Всего задач пула выполнено: {pool.CompletedTasks}");
                Console.WriteLine($"Общее время сценария: {swTotal.ElapsedMilliseconds} мс");
                Console.WriteLine(
                    "Пока в очереди есть задачи или хотя бы один воркер выполняет уже взятый делегат, " +
                    "число воркеров не уменьшается: пустая очередь не значит, что потоки свободны. " +
                    "Сжатие — только когда воркер ждёт работу дольше IdleTimeoutMs и при этом потоков больше минимума.");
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
