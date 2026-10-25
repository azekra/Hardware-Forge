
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

    // CPUs ranked from strongest to weakest.
    public List<Cpu> GetCpusRankedByPerformance()
    {
        return _context.CPUs
            .AsNoTracking()
            .OrderByDescending(cpu => cpu.CpuBenchmark)
            .ToList();
    }

    // GPUs ranked from strongest to weakest.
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
                PerformancePerDollar = cpu.Price > 0
                    ? Math.Round((decimal)cpu.CpuBenchmark / cpu.Price, 2)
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
                PerformancePerDollar = gpu.Price > 0
                    ? Math.Round((decimal)gpu.GpuBenchmark / gpu.Price, 2)
                    : null
            })
            .ToList();
    }

    // Compare two complete builds.
    public List<BuildComparisonResult> CompareBuilds(
        int firstBuildId,
        int secondBuildId)
    {
        var firstBuild = CreateBuildComparison(firstBuildId);
        var secondBuild = CreateBuildComparison(secondBuildId);

        return new List<BuildComparisonResult>
        {
            firstBuild,
            secondBuild
        };
    }

    // Prepare one build for comparison.
    public BuildComparisonResult CreateBuildComparison(int buildId)
    {
        var build = _context.Builds
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == buildId);

        if (build == null)
            throw new InvalidOperationException("Build not found.");

        var components = _context.BuildComponents
            .AsNoTracking()
            .Where(c => c.BuildId == buildId)
            .ToList();

        var productIds = components
            .Select(c => c.ProductId)
            .Distinct()
            .ToList();

        var products = _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionary(p => p.ProductId);

        var cpus = _context.CPUs
            .AsNoTracking()
            .Where(cpu => productIds.Contains(cpu.ProductId))
            .ToDictionary(cpu => cpu.ProductId);

        var gpus = _context.GPUs
            .AsNoTracking()
            .Where(gpu => productIds.Contains(gpu.ProductId))
            .ToDictionary(gpu => gpu.ProductId);

        var result = new BuildComparisonResult
        {
            BuildId = build.Id,
            BuildName = build.Name
        };

        foreach (var component in components)
        {
            if (!products.TryGetValue(component.ProductId, out var product))
            {
                throw new InvalidOperationException(
                    $"Product not found: {component.ProductId}");
            }

            result.TotalPrice += product.Price * component.Quantity;

            if (cpus.TryGetValue(product.ProductId, out var cpu))
            {
                result.CpuName = cpu.Name ?? "Unknown CPU";
                result.CpuBenchmark = cpu.CpuBenchmark;
                result.CpuPrice = cpu.Price * component.Quantity;
            }

            if (gpus.TryGetValue(product.ProductId, out var gpu))
            {
                result.GpuName = gpu.Name ?? "Unknown GPU";
                result.GpuBenchmark = gpu.GpuBenchmark;
                result.GpuPrice = gpu.Price * component.Quantity;
            }
        }

        result.OtherComponentsPrice =
            result.TotalPrice - result.CpuPrice - result.GpuPrice;

        return result;
    }

    // Compare a CPU and GPU selection as a proposed combination.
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
            OtherComponentsPrice = 0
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
    public int BuildId { get; set; }
    public string BuildName { get; set; } = "";

    public string? CpuName { get; set; }
    public string? GpuName { get; set; }

    public int? CpuBenchmark { get; set; }
    public int? GpuBenchmark { get; set; }

    public decimal CpuPrice { get; set; }
    public decimal GpuPrice { get; set; }
    public decimal OtherComponentsPrice { get; set; }
    public decimal TotalPrice { get; set; }
}
