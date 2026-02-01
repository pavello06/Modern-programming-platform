using System.Reflection;
using TestLibrary;

namespace Lab1
{
    public class Program
    {
        public static async Task Main()
        {
            var assembly = typeof(TestedProject.TestedProject).Assembly;

            int passed = 0;
            int failed = 0;

            var testClasses = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null);

            foreach (var type in testClasses)
            {
                Console.WriteLine($"\n=== {type.Name} ===");

                var instance = Activator.CreateInstance(type);

                var sharedAttr = type.GetCustomAttribute<SharedContextAttribute>(); 
                object? sharedContext = null; 
                if (sharedAttr != null) 
                { 
                    sharedContext = Activator.CreateInstance(sharedAttr.ContextType); 
                }

                if (sharedContext != null)
                {
                    var ctxField = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                        .FirstOrDefault(f => f.FieldType == sharedAttr.ContextType);

                    if (ctxField != null)
                        ctxField.SetValue(instance, sharedContext);

                    var ctxProp = type.GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                        .FirstOrDefault(p => p.PropertyType == sharedAttr.ContextType);

                    if (ctxProp != null)
                        ctxProp.SetValue(instance, sharedContext);
                }


                var before = type.GetMethods()
                    .FirstOrDefault(m => m.GetCustomAttribute<BeforeAllAttribute>() != null);

                var after = type.GetMethods()
                    .FirstOrDefault(m => m.GetCustomAttribute<AfterAllAttribute>() != null);

                before?.Invoke(instance, null);

                var tests = type.GetMethods()
                    .Select(m => new
                    {
                        Method = m,
                        Attr = m.GetCustomAttribute<TestAttribute>()
                    })
                    .Where(x => x.Attr != null && x.Attr.Enabled)
                    .OrderByDescending(x => x.Attr!.Priority)
                    .ToList();

                foreach (var test in tests)
                {
                    var method = test.Method;

                    var cases = method.GetCustomAttributes<TestCaseAttribute>().ToArray();

                    if (cases.Length == 0)
                    {
                        await RunTest(instance, method, null);
                    }
                    else
                    {
                        foreach (var c in cases)
                            await RunTest(instance, method, c.Parameters);
                    }
                }

                after?.Invoke(instance, null);

                if (sharedContext is IDisposable disposable)
                    disposable.Dispose();
            }

            Console.WriteLine($"\nRESULT: Passed = {passed}, Failed = {failed}");

            async Task RunTest(object? instance, MethodInfo method, object?[]? parameters)
            {
                string name = method.Name;

                if (parameters != null)
                {
                    var paramStrings = parameters.Select(p =>
                    {
                        if (p == null)
                            return "null";

                        if (p is string str)
                            return $"\"{str}\"";

                        if (p is System.Collections.IEnumerable enumerable)
                        {
                                var items = enumerable.Cast<object>()
                                                      .Select(x => x?.ToString() ?? "null");
                                return $"[{string.Join(", ", items)}]";
                        }

                        return p.ToString();
                    });
                    name += $"({string.Join(", ", paramStrings)})";
                }

                try
                {
                    var result = method.Invoke(instance, parameters);

                    if (result is Task task)
                        await task;

                    Console.WriteLine($"+ {name}");
                    passed++;
                }
                catch (TargetInvocationException ex)
                {
                    Console.WriteLine($"- {name}");
                    Console.WriteLine($"   {ex.InnerException?.Message}");
                    failed++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"- {name}");
                    Console.WriteLine($"   {ex.Message}");
                    failed++;
                }
            }
        }
    }
}
