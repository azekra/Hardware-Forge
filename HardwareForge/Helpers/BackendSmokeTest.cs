
using HardwareForge.Data;
using HardwareForge.Services;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace HardwareForge.Helpers;

public static class BackendSmokeTest
{
    public static string Run(AppDbContext context)
    {
        var report = new StringBuilder();

        try
        {
            // 1. Verify that the database contains products.
            var productCount = context.Products
                .AsNoTracking()
                .Count();

            var cpuCount = context.CPUs
                .AsNoTracking()
                .Count();

            var gpuCount = context.GPUs
                .AsNoTracking()
                .Count();

            report.AppendLine("DATABASE TEST");
            report.AppendLine("--------------------");
            report.AppendLine($"Products: {productCount}");
            report.AppendLine($"CPUs: {cpuCount}");
            report.AppendLine($"GPUs: {gpuCount}");

            // 2. Test product search.
            var productService = new ProductService(context);
            var searchResults = productService.SearchProducts("Intel");

            report.AppendLine();
            report.AppendLine("SEARCH TEST");
            report.AppendLine($"Products matching 'Intel': {searchResults.Count}");

            // 3. Test CPU ranking.
            var comparisonService = new ComparisonService(context);
            var rankedCpus = comparisonService.GetCpusRankedByPerformance();

            report.AppendLine();
            report.AppendLine("CPU RANKING TEST");

            if (rankedCpus.Count > 0)
            {
                var bestCpu = rankedCpus[0];

                report.AppendLine($"Top CPU: {bestCpu.Name}");
                report.AppendLine($"Benchmark: {bestCpu.CpuBenchmark}");

                bool sortedCorrectly = rankedCpus
                    .Zip(rankedCpus.Skip(1),
                        (first, second) =>
                            first.CpuBenchmark >= second.CpuBenchmark)
                    .All(isCorrect => isCorrect);

                report.AppendLine(
                    $"Descending order: {(sortedCorrectly ? "PASS" : "FAIL")}");
            }
            else
            {
                report.AppendLine("No CPUs found.");
            }

            // 4. Test GPU ranking.
            var rankedGpus = comparisonService.GetGpusRankedByPerformance();

            report.AppendLine();
            report.AppendLine("GPU RANKING TEST");

            if (rankedGpus.Count > 0)
            {
                var bestGpu = rankedGpus[0];

                report.AppendLine($"Top GPU: {bestGpu.Name}");
                report.AppendLine($"Benchmark: {bestGpu.GpuBenchmark}");

                bool sortedCorrectly = rankedGpus
                    .Zip(rankedGpus.Skip(1),
                        (first, second) =>
                            first.GpuBenchmark >= second.GpuBenchmark)
                    .All(isCorrect => isCorrect);

                report.AppendLine(
                    $"Descending order: {(sortedCorrectly ? "PASS" : "FAIL")}");
            }
            else
            {
                report.AppendLine("No GPUs found.");
            }

            report.AppendLine();
            report.AppendLine(
                productCount > 0 && cpuCount > 0 && gpuCount > 0
                    ? "Basic database checks: PASS"
                    : "Basic database checks: CHECK REQUIRED");
        }
        catch (Exception ex)
        {
            report.AppendLine();
            report.AppendLine("TEST FAILED");
            report.AppendLine(ex.GetType().Name);
            report.AppendLine(ex.Message);
        }

        return report.ToString();
    }
}
