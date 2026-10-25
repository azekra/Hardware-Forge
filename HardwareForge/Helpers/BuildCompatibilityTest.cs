
using HardwareForge.Data;
using HardwareForge.Services;

namespace HardwareForge.Helpers;

public static class BuildCompatibilityTest
{
    public static string Run(AppDbContext context)
    {
        var report = new System.Text.StringBuilder();
        var buildService = new BuildService(context);
        var compatibilityService = new CompatibilityService(context);

        try
        {
            var build = buildService.CreateBuild(
                $"COMPAT_TEST_{Guid.NewGuid():N}");

            try
            {
                var cpu = context.CPUs.FirstOrDefault();
                var motherboard = context.Motherboards.FirstOrDefault();

                if (cpu == null || motherboard == null)
                {
                    report.AppendLine("Test unavailable: missing CPU or motherboard.");
                    return report.ToString();
                }

                buildService.AddComponent(build.Id, cpu.ProductId);
                buildService.AddComponent(build.Id, motherboard.ProductId);

                report.AppendLine($"Build ID: {build.Id}");
                report.AppendLine($"CPU: {cpu.Name} ({cpu.Socket})");
                report.AppendLine(
                    $"Motherboard: {motherboard.Name} ({motherboard.Socket})");
                report.AppendLine();
                report.AppendLine(
                    compatibilityService.CheckBuildCompatibility(build.Id));
            }
            finally
            {
                buildService.DeleteBuild(build.Id);
            }
        }
        catch (Exception ex)
        {
            report.AppendLine("TEST FAILED");
            report.AppendLine($"{ex.GetType().Name}: {ex.Message}");
        }

        return report.ToString();
    }
}
