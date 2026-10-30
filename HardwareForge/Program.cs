
using System;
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

                    MessageBox.Show(
                        report,
                        "Hardware Forge - Backend Test Results",
                        MessageBoxButtons.OK,
                        report.Contains("FAIL")
                            ? MessageBoxIcon.Warning
                            : MessageBoxIcon.Information);

                    return;
                }
            }

            Application.Run(new MainForm());
        }
    }
}
