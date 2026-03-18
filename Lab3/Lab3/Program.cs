using System.Reflection;
using System.Text;

namespace Lab3
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=========================================================");
            Console.WriteLine("ДЕМОНСТРАЦИЯ ДИНАМИЧЕСКОГО МАСШТАБИРОВАНИЯ CUSTOM THREAD POOL");
            Console.WriteLine("=========================================================");
            Console.WriteLine("Выполняется 52 запуска тестов с использованием");
            Console.WriteLine("собственной реализации ThreadPool");
            Console.WriteLine("=========================================================\n");

            int maxParallelism = Environment.ProcessorCount * 2;
            Console.WriteLine($"Конфигурация пула:");
            Console.WriteLine($"  • Минимум потоков: 2");
            Console.WriteLine($"  • Максимум потоков: {maxParallelism}");
            Console.WriteLine($"  • Таймаут простоя: 5 сек");
            Console.WriteLine($"  • Ядер процессора: {Environment.ProcessorCount}\n");

            Console.WriteLine("Нажмите любую клавишу для начала демонстрации...");
            Console.ReadKey(true);
            Console.Clear();

            var assembly = Assembly.GetExecutingAssembly();
            Runner.Run(assembly, maxParallelism);

            Console.WriteLine("\n\n=========================================================");
            Console.WriteLine("ДЕМОНСТРАЦИЯ ЗАВЕРШЕНА");
            Console.WriteLine("=========================================================");

            Console.WriteLine("\n📈 АНАЛИЗ ЭФФЕКТИВНОСТИ МАСШТАБИРОВАНИЯ:");
            Console.WriteLine($"  • Пиковое использование потоков: {Runner.ScalingStats.PeakThreadsUsed}");
            Console.WriteLine($"  • Коэффициент масштабирования: {(double)Runner.ScalingStats.PeakThreadsUsed / Environment.ProcessorCount:F2}x");
            Console.WriteLine($"  • Максимальный размер очереди: {Runner.ScalingStats.MaxQueueSize}");
            Console.WriteLine($"  • Среднее время выполнения: {Runner.ScalingStats.TotalExecutionTimeMs / 52} мс");

            if (Runner.ScalingStats.PeakThreadsUsed > Environment.ProcessorCount)
            {
                Console.WriteLine("\n✅ Пул успешно масштабировался превысив количество ядер процессора!");
                Console.WriteLine($"   Создано {Runner.ScalingStats.PeakThreadsUsed - Environment.ProcessorCount} дополнительных потоков для обработки нагрузки.");
            }

            Console.ReadKey();
        }
    }
}