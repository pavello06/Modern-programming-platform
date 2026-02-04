using Project;
using System.Reflection;
using TestLibrary;

namespace Lab1
{
    class Program
    {
        static void Main(string[] args)
        {
            var assembly = typeof(TestedProject.TestedCourseService).Assembly;
            RunTests(assembly);
        }

        static void RunTests(Assembly assembly)
        {
            var testClasses = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null);

            int total = 0, passed = 0, failed = 0, skipped = 0;

            foreach (var testClass in testClasses)
            {
                Console.WriteLine($"\n--- Тестируемый класс: {testClass.Name} ---");

                object? context = null;
                var sharedAttr = testClass.GetCustomAttribute<SharedContextAttribute>();

                if (sharedAttr != null)
                {
                    context = Activator.CreateInstance(sharedAttr.ContextType);
                    (context as ISharedContext)?.Init();
                }

                object? testInstance = context != null
                    ? Activator.CreateInstance(testClass, context)
                    : Activator.CreateInstance(testClass);

                var beforeEachMethod = testClass.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<BeforeEachAttribute>() != null);
                var afterEachMethod = testClass.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<AfterEachAttribute>() != null);

                var methods = testClass.GetMethods()
                    .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                    .Select(m => new { Method = m, Attr = m.GetCustomAttribute<TestAttribute>()! })
                    .OrderBy(m => m.Attr.Priority);

                foreach (var item in methods)
                {
                    var testAttr = item.Method.GetCustomAttribute<TestAttribute>()!;

                    if (!testAttr.Enabled)
                    {
                        total++;
                        Console.Write($"Метод: {item.Method.Name}() - ");
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"ПРОПУЩЕН");
                        Console.ResetColor();
                        skipped++;
                        continue;
                    }

                    var testCases = item.Method.GetCustomAttributes<TestCaseAttribute>().ToList();
                    var scenarios = testCases.Any() ? testCases.Select(tc => tc.Parameters) : new List<object?[]> { null };

                    foreach (var parameters in scenarios)
                    {
                        beforeEachMethod?.Invoke(testInstance, null);

                        total++;
                        string paramInfo = parameters != null ? $"({string.Join(", ", parameters)})" : "()";
                        Console.Write($"Метод: {item.Method.Name}{paramInfo} [Приоритет: {item.Attr.Priority}] - ");

                        try
                        {
                            item.Method.Invoke(testInstance, parameters);
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine("ПРОЙДЕН");
                            passed++;
                        }
                        catch (TargetInvocationException ex)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("ПРОВАЛЕН");
                            Console.WriteLine($"  -> Ошибка: {ex.InnerException?.Message}");
                            failed++;
                        }
                        finally 
                        { 
                            Console.ResetColor();
                            afterEachMethod?.Invoke(testInstance, null);
                        }
                    }
                }

                (context as ISharedContext)?.Dispose();
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine($"ИТОГО:");
            Console.WriteLine($"Всего тестов: {total}");
            Console.WriteLine($"Пройдено:     {passed}");
            Console.WriteLine($"Провалено:    {failed}");
            Console.WriteLine($"Пропущено:    {skipped}");
            Console.WriteLine("========================================");
        }
    }       
}
