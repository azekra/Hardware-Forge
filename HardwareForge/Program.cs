using HardwareForge.Data;
using Microsoft.EntityFrameworkCore;
using HardwareForge.Helpers;

namespace HardwareForge
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();


            using (var context = new AppDbContext())
            {
                context.Database.Migrate();
                DataSeeder.Seed(context);

                MessageBox.Show(
                BuildServiceTest.Run(context),
                "BuildService Test",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

                MessageBox.Show(
                    BackendSmokeTest.Run(context),
                    "Hardware Forge - Backend Test",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            Application.Run(new MainForm());

        }
    }
}