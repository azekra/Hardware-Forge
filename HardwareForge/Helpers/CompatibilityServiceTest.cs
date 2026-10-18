
using HardwareForge.Data;
using HardwareForge.Services;
using System.Text;

namespace HardwareForge.Helpers;

public static class CompatibilityServiceTest
{
    public static string Run(AppDbContext context)
    {
        var report = new StringBuilder();
        var service = new CompatibilityService(context);

        try
        {
            var cpu = context.CPUs.FirstOrDefault();
            var motherboard = context.Motherboards.FirstOrDefault();

            if (cpu == null || motherboard == null)
            {
                return "Test unavailable: CPU or motherboard data is missing.";
            }

            bool compatible = service.AreCpuAndMotherboardCompatible(
                cpu.ProductId,
                motherboard.ProductId);

            string message = service.GetCpuMotherboardCompatibilityMessage(
                cpu.ProductId,
                motherboard.ProductId);

            report.AppendLine("CPU / MOTHERBOARD COMPATIBILITY");
            report.AppendLine("--------------------------------");
            report.AppendLine($"CPU: {cpu.Name}");
            report.AppendLine($"CPU Socket: {cpu.Socket}");
            report.AppendLine($"Motherboard: {motherboard.Name}");
            report.AppendLine($"Motherboard Socket: {motherboard.Socket}");
            report.AppendLine($"Compatible: {compatible}");
            report.AppendLine(message);
        }
        catch (Exception ex)
        {
            report.AppendLine("TEST FAILED");
            report.AppendLine($"{ex.GetType().Name}: {ex.Message}");
        }

        return report.ToString();
    }
}
