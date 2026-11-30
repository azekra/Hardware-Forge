using HardwareForge.Data;
using HardwareForge.Services;

namespace HardwareForge.Helpers;

/// <summary>
/// Simple runner to execute backend tests and display results.
/// This can be called from Program.cs or a separate test console app.
/// </summary>
public static class RunBackendTests
{
    public static void ExecuteAndDisplay()
    {
        using (var context = new AppDbContext())
        {
            var runner = new BackendTestRunner();
            var results = runner.RunAll(context);

            Console.WriteLine("=".PadRight(80, '='));
            Console.WriteLine("BACKEND TEST RESULTS");
            Console.WriteLine("=".PadRight(80, '='));
            Console.WriteLine();
            Console.Write(results);
            Console.WriteLine();
            Console.WriteLine("=".PadRight(80, '='));
        }
    }
}
