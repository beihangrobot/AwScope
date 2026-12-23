using System.Reflection;
using AwScope.Core.Tests;
using Xunit;

// Lightweight runner for the [Fact] methods in this assembly.
// VSTest's testhost cannot start reliably in this sandboxed desktop session
// (OpenProcess is denied when it hooks the parent process), so the project is a
// console app: `dotnet run --project tests/AwScope.Core.Tests -c Debug`.

var assembly = typeof(TestSignals).Assembly;
int passed = 0, failed = 0;

foreach (var type in assembly.GetTypes()
             .Where(t => t.IsClass && !t.IsAbstract && t.Namespace == "AwScope.Core.Tests")
             .OrderBy(t => t.Name, StringComparer.Ordinal))
{
    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
        .Where(m => m.GetCustomAttribute<FactAttribute>() is not null)
        .OrderBy(m => m.Name, StringComparer.Ordinal);

    foreach (var method in methods)
    {
        try
        {
            var instance = method.IsStatic ? null : Activator.CreateInstance(type);
            var result = method.Invoke(instance, null);
            if (result is Task task) await task;
            passed++;
            Console.WriteLine($"PASS  {type.Name}.{method.Name}");
        }
        catch (TargetInvocationException tie)
        {
            failed++;
            var ex = tie.InnerException ?? tie;
            Console.WriteLine($"FAIL  {type.Name}.{method.Name}");
            Console.WriteLine($"      {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine("      " + (ex.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim());
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine($"FAIL  {type.Name}.{method.Name}");
            Console.WriteLine($"      {ex.GetType().Name}: {ex.Message}");
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Total: {passed + failed}  Passed: {passed}  Failed: {failed}");
return failed == 0 ? 0 : 1;
