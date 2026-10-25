using HardwareForge.Data;
using Microsoft.EntityFrameworkCore;
using HardwareForge.Helpers;

namespace HardwareForge
{
    internal static class Program
    {
       
        [STAThread]
        static void Main()
        {
           
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();


            using (var context = new AppDbContext())
            {
                context.Database.Migrate();
                DataSeeder.Seed(context);

               

            }

            Application.Run(new MainForm());

        }
    }
}