
using HardwareForge.Data;
using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class ComparisonService
{
    private readonly AppDbContext _context;

    public ComparisonService(AppDbContext context)
    {
        _context = context;
    }

    // Get CPUs ordered from strongest to weakest.
    public List<Cpu> GetCpusRankedByPerformance()
    {
        return _context.CPUs
            .AsNoTracking()
            .OrderByDescending(cpu => cpu.CpuBenchmark)
            .ToList();
    }

    // Get GPUs ordered from strongest to weakest.
    public List<Gpu> GetGpusRankedByPerformance()
    {
        return _context.GPUs
            .AsNoTracking()
            .OrderByDescending(gpu => gpu.GpuBenchmark)
            .ToList();
    }

    // Compare selected CPUs.
    public List<CpuComparisonResult> CompareCpus(
        IEnumerable<string> productIds)
    {
        var ids = productIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        return _context.CPUs
            .AsNoTracking()
            .Where(cpu => ids.Contains(cpu.ProductId))
            .OrderByDescending(cpu => cpu.CpuBenchmark)
            .Select(cpu => new CpuComparisonResult
            {
                ProductId = cpu.ProductId,
                Name = cpu.Name ?? "Unknown CPU",
                Brand = cpu.Brand ?? "Unknown",
                BenchmarkScore = cpu.CpuBenchmark,
                Price = cpu.Price,
                PerformancePerDollar =
                    cpu.Price > 0
                        ? Math.Round(
                            (decimal)cpu.CpuBenchmark / cpu.Price, 2)
                        : null
            })
            .ToList();
    }

    // Compare selected GPUs.
    public List<GpuComparisonResult> CompareGpus(
        IEnumerable<string> productIds)
    {
        var ids = productIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        return _context.GPUs
            .AsNoTracking()
            .Where(gpu => ids.Contains(gpu.ProductId))
            .OrderByDescending(gpu => gpu.GpuBenchmark)
            .Select(gpu => new GpuComparisonResult
            {
                ProductId = gpu.ProductId,
                Name = gpu.Name ?? "Unknown GPU",
                Brand = gpu.Brand ?? "Unknown",
                BenchmarkScore = gpu.GpuBenchmark,
                Price = gpu.Price,
                PerformancePerDollar =
                    gpu.Price > 0
                        ? Math.Round(
                            (decimal)gpu.GpuBenchmark / gpu.Price, 2)
                        : null
            })
            .ToList();
    }

    // Create a comparison entry for a CPU + GPU build.
    public BuildComparisonResult CompareBuild(
        string buildName,
        Cpu cpu,
        Gpu gpu)
    {
        return new BuildComparisonResult
        {
            BuildName = buildName,
            CpuName = cpu.Name ?? "Unknown CPU",
            GpuName = gpu.Name ?? "Unknown GPU",
            CpuBenchmark = cpu.CpuBenchmark,
            GpuBenchmark = gpu.GpuBenchmark,
            CpuPrice = cpu.Price,
            GpuPrice = gpu.Price,
            TotalPrice = cpu.Price + gpu.Price,
            CpuPerformancePerDollar =
                cpu.Price > 0
                    ? Math.Round((decimal)cpu.CpuBenchmark / cpu.Price, 2)
                    : null,
            GpuPerformancePerDollar =
                gpu.Price > 0
                    ? Math.Round((decimal)gpu.GpuBenchmark / gpu.Price, 2)
                    : null
        };
    }
}

public class CpuComparisonResult
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public int BenchmarkScore { get; set; }
    public decimal Price { get; set; }
    public decimal? PerformancePerDollar { get; set; }
}

public class GpuComparisonResult
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public int BenchmarkScore { get; set; }
    public decimal Price { get; set; }
    public decimal? PerformancePerDollar { get; set; }
}

public class BuildComparisonResult
{
    public string BuildName { get; set; } = "";
    public string CpuName { get; set; } = "";
    public string GpuName { get; set; } = "";

    public int CpuBenchmark { get; set; }
    public int GpuBenchmark { get; set; }

    public decimal CpuPrice { get; set; }
    public decimal GpuPrice { get; set; }
    public decimal TotalPrice { get; set; }

    public decimal? CpuPerformancePerDollar { get; set; }
    public decimal? GpuPerformancePerDollar { get; set; }
}
