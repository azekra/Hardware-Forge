
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HardwareForge.Data;
using HardwareForge.Services;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            using (var context = new AppDbContext())
            {
                context.Database.Migrate();
                DataSeeder.Seed(context);

                if (args.Contains(
                    "--test-backend",
                    StringComparer.OrdinalIgnoreCase))
                {
                    var runner = new BackendTestRunner();
                    string report = runner.RunAll(context);

                    string reportPath = Path.Combine(
                        AppContext.BaseDirectory,
                        "backend-test-results.txt");

                    File.WriteAllText(reportPath, report);
                    Environment.ExitCode = report
                        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                        .Any(line => line.StartsWith("FAIL", StringComparison.OrdinalIgnoreCase))
                        ? 1
                        : 0;

                    return;
                }
            }

            Application.Run(new ModernMainForm());
        }
    }
}
