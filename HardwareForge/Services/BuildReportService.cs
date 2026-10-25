
using HardwareForge.Data;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class BuildReportService
{
    private readonly AppDbContext _context;

    private const decimal KdvRate = 0.20m;

    public BuildReportService(AppDbContext context)
    {
        _context = context;
    }

    public BuildReportResult GetReport(int buildId)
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
            .ToList();

        var cpus = _context.CPUs
            .AsNoTracking()
            .Where(cpu => productIds.Contains(cpu.ProductId))
            .ToDictionary(cpu => cpu.ProductId);

        var gpus = _context.GPUs
            .AsNoTracking()
            .Where(gpu => productIds.Contains(gpu.ProductId))
            .ToDictionary(gpu => gpu.ProductId);

        var report = new BuildReportResult
        {
            BuildId = build.Id,
            BuildName = build.Name
        };

        foreach (var component in components)
        {
            var product = products.FirstOrDefault(
                p => p.ProductId == component.ProductId);

            if (product == null)
            {
                throw new InvalidOperationException(
                    $"Product not found: {component.ProductId}");
            }

            var item = new BuildReportItem
            {
                ProductId = product.ProductId,
                Name = product.Name ?? "Unknown product",
                Brand = product.Brand ?? "Unknown",
                Quantity = component.Quantity,
                UnitPrice = product.Price,
                LineTotal = product.Price * component.Quantity
            };

            if (cpus.TryGetValue(product.ProductId, out var cpu))
            {
                item.Category = "CPU";
                item.BenchmarkScore = cpu.CpuBenchmark;
            }
            else if (gpus.TryGetValue(product.ProductId, out var gpu))
            {
                item.Category = "GPU";
                item.BenchmarkScore = gpu.GpuBenchmark;
            }

            report.Items.Add(item);
        }

        report.Subtotal = report.Items.Sum(item => item.LineTotal);

        report.KdvRate = KdvRate;
        report.KdvAmount = Math.Round(
            report.Subtotal * KdvRate, 2, MidpointRounding.AwayFromZero);

        report.Total = report.Subtotal + report.KdvAmount;

        return report;
    }
}

public class BuildReportResult
{
    public int BuildId { get; set; }
    public string BuildName { get; set; } = "";

    public List<BuildReportItem> Items { get; set; } = new();

    public decimal Subtotal { get; set; }
    public decimal KdvRate { get; set; }
    public decimal KdvAmount { get; set; }
    public decimal Total { get; set; }
}

public class BuildReportItem
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Category { get; set; } = "Component";

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public int? BenchmarkScore { get; set; }
}
