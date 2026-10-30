
using HardwareForge.Data;
using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class ComparisonService
{
    private readonly AppDbContext _context;

    public ComparisonService(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // ==========================================
    // CPU RANKING
    // ==========================================

    // Strongest CPU first.
    public List<Cpu> GetCpusRankedByPerformance()
    {
        return _context.CPUs
            .AsNoTracking()
            .OrderByDescending(cpu => cpu.CpuBenchmark)
            .ThenBy(cpu => cpu.Price)
            .ToList();
    }

    // Best CPU performance per price.
    public List<CpuComparisonResult> GetCpusRankedByValue()
    {
        return CompareCpus(
            _context.CPUs
                .AsNoTracking()
                .Select(cpu => cpu.ProductId)
                .ToList())
            .OrderByDescending(cpu => cpu.PerformancePerDollar ?? -1)
            .ThenByDescending(cpu => cpu.BenchmarkScore)
            .ToList();
    }

    // ==========================================
    // GPU RANKING
    // ==========================================

    // Strongest GPU first.
    public List<Gpu> GetGpusRankedByPerformance()
    {
        return _context.GPUs
            .AsNoTracking()
            .OrderByDescending(gpu => gpu.GpuBenchmark)
            .ThenBy(gpu => gpu.Price)
            .ToList();
    }

    // Best GPU performance per price.
    public List<GpuComparisonResult> GetGpusRankedByValue()
    {
        return CompareGpus(
            _context.GPUs
                .AsNoTracking()
                .Select(gpu => gpu.ProductId)
                .ToList())
            .OrderByDescending(gpu => gpu.PerformancePerDollar ?? -1)
            .ThenByDescending(gpu => gpu.BenchmarkScore)
            .ToList();
    }

    // ==========================================
    // CPU COMPARISON
    // ==========================================

    public List<CpuComparisonResult> CompareCpus(
        IEnumerable<string> productIds)
    {
        var ids = NormalizeProductIds(productIds);

        if (ids.Count == 0)
            return new List<CpuComparisonResult>();

        return _context.CPUs
            .AsNoTracking()
            .Where(cpu => ids.Contains(cpu.ProductId))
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
            .OrderByDescending(cpu => cpu.BenchmarkScore)
            .ThenBy(cpu => cpu.Price)
            .ToList();
    }

    // ==========================================
    // GPU COMPARISON
    // ==========================================

    public List<GpuComparisonResult> CompareGpus(
        IEnumerable<string> productIds)
    {
        var ids = NormalizeProductIds(productIds);

        if (ids.Count == 0)
            return new List<GpuComparisonResult>();

        return _context.GPUs
            .AsNoTracking()
            .Where(gpu => ids.Contains(gpu.ProductId))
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
            .OrderByDescending(gpu => gpu.BenchmarkScore)
            .ThenBy(gpu => gpu.Price)
            .ToList();
    }

    // ==========================================
    // BUILD COMPARISON
    // ==========================================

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
        if (buildId <= 0)
            throw new ArgumentException("Invalid build ID.", nameof(buildId));

        var build = _context.Builds
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == buildId);

        if (build == null)
            throw new InvalidOperationException("Build not found.");

        var components = _context.BuildComponents
            .AsNoTracking()
            .Where(c => c.BuildId == buildId)
            .ToList();

        var result = new BuildComparisonResult
        {
            BuildId = build.Id,
            BuildName = build.Name
        };

        if (components.Count == 0)
            return result;

        if (components.Any(c => c.Quantity <= 0))
        {
            throw new InvalidOperationException(
                "Build contains an invalid component quantity.");
        }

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

        foreach (var component in components)
        {
            if (!products.TryGetValue(component.ProductId, out var product))
            {
                throw new InvalidOperationException(
                    $"Product not found: {component.ProductId}");
            }

            decimal componentTotal =
                product.Price * component.Quantity;

            result.TotalPrice += componentTotal;

            if (cpus.TryGetValue(product.ProductId, out var cpu))
            {
                result.CpuName = cpu.Name ?? "Unknown CPU";
                result.CpuBenchmark = cpu.CpuBenchmark;
                result.CpuPrice += componentTotal;
            }

            if (gpus.TryGetValue(product.ProductId, out var gpu))
            {
                result.GpuName = gpu.Name ?? "Unknown GPU";
                result.GpuBenchmark = gpu.GpuBenchmark;
                result.GpuPrice += componentTotal;
            }
        }

        result.OtherComponentsPrice =
            result.TotalPrice -
            result.CpuPrice -
            result.GpuPrice;

        return result;
    }

    // Compare a proposed CPU + GPU combination.
    public BuildComparisonResult CompareBuild(
        string buildName,
        Cpu cpu,
        Gpu gpu)
    {
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(gpu);

        if (cpu.Price < 0 || gpu.Price < 0)
        {
            throw new InvalidOperationException(
                "Product prices cannot be negative.");
        }

        return new BuildComparisonResult
        {
            BuildName = string.IsNullOrWhiteSpace(buildName)
                ? "New Build"
                : buildName,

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

    // ==========================================
    // HELPER METHODS
    // ==========================================

    // Remove empty and duplicate product IDs.
    private static List<string> NormalizeProductIds(
        IEnumerable<string> productIds)
    {
        ArgumentNullException.ThrowIfNull(productIds);

        return productIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
    }
}

// ==========================================
// COMPARISON RESULT CLASSES
// ==========================================

public class CpuComparisonResult
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";

    public int BenchmarkScore { get; set; }
    public decimal Price { get; set; }

    // Benchmark points per one unit of price.
    // The original property name is preserved for compatibility.
    public decimal? PerformancePerDollar { get; set; }
}

public class GpuComparisonResult
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";

    public int BenchmarkScore { get; set; }
    public decimal Price { get; set; }

    // Benchmark points per one unit of price.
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
