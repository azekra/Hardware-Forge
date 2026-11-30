
using HardwareForge.Data;
using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class BuildService
{
    private readonly AppDbContext _context;

    public BuildService(AppDbContext context)
    {
        _context = context;
    }

  
    public List<Build> GetAllBuilds()
    {
        return _context.Builds
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .ToList();
    }

   
    public Build? GetBuildById(int id)
    {
        return _context.Builds
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == id);
    }

    // Create a new build.
    public Build CreateBuild(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Build name is required.");

        var build = new Build
        {
            Name = name.Trim()
        };

        _context.Builds.Add(build);
        _context.SaveChanges();

        return build;
    }

   
    public bool RenameBuild(int buildId, string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("Build name is required.");

        var build = _context.Builds.Find(buildId);

        if (build == null)
            return false;

        build.Name = newName.Trim();
        _context.SaveChanges();

        return true;
    }

    // Add a product to a build.
    // Enforces compatibility rules and prevents duplicate component types.
    public BuildComponent AddComponent(
        int buildId,
        string productId,
        int quantity = 1)
    {
        if (quantity <= 0)
            throw new ArgumentException(
                "Quantity must be greater than zero.");

        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.");

        if (!_context.Builds.Any(b => b.Id == buildId))
            throw new InvalidOperationException("Build not found.");

        if (!_context.Products.Any(p => p.ProductId == productId))
            throw new InvalidOperationException("Product not found.");

        // If adding the same product, increment quantity.
        var existingComponent = _context.BuildComponents
            .FirstOrDefault(c =>
                c.BuildId == buildId &&
                c.ProductId == productId);

        if (existingComponent != null)
        {
            existingComponent.Quantity += quantity;
            _context.SaveChanges();
            return existingComponent;
        }

        // Check if the product being added is a CPU
        var isCpu = _context.CPUs.Any(c => c.ProductId == productId);
        if (isCpu)
        {
            // Check if build already has a different CPU
            var existingCpuInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.CPUs.Any(cpu => cpu.ProductId == c.ProductId));

            if (existingCpuInBuild != null && existingCpuInBuild.ProductId != productId)
            {
                throw new InvalidOperationException(
                    $"Build already contains a CPU ({existingCpuInBuild.ProductId}). " +
                    $"Only one CPU per build is allowed.");
            }

            // Check if build has a motherboard and verify compatibility
            var existingMotherboardInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.Motherboards.Any(m => m.ProductId == c.ProductId));

            if (existingMotherboardInBuild != null)
            {
                // Get CPU and motherboard details to verify socket compatibility
                var cpu = _context.CPUs
                    .FirstOrDefault(c => c.ProductId == productId);
                var motherboard = _context.Motherboards
                    .FirstOrDefault(m => m.ProductId == existingMotherboardInBuild.ProductId);

                if (cpu != null && motherboard != null)
                {
                    if (!string.Equals(
                            cpu.Socket?.Trim(),
                            motherboard.Socket?.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible: CPU socket is {cpu.Socket}, " +
                            $"but motherboard socket is {motherboard.Socket}.");
                    }
                }
            }
        }

        // Check if the product being added is a Motherboard
        var isMotherboard = _context.Motherboards.Any(m => m.ProductId == productId);
        if (isMotherboard)
        {
            // Check if build already has a different motherboard
            var existingMotherboardInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.Motherboards.Any(m => m.ProductId == c.ProductId));

            if (existingMotherboardInBuild != null && existingMotherboardInBuild.ProductId != productId)
            {
                throw new InvalidOperationException(
                    $"Build already contains a motherboard ({existingMotherboardInBuild.ProductId}). " +
                    $"Only one motherboard per build is allowed.");
            }

            // Check if build has a CPU and verify compatibility
            var existingCpuInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.CPUs.Any(cpu => cpu.ProductId == c.ProductId));

            if (existingCpuInBuild != null)
            {
                // Get CPU and motherboard details to verify socket compatibility
                var cpu = _context.CPUs
                    .FirstOrDefault(c => c.ProductId == existingCpuInBuild.ProductId);
                var motherboard = _context.Motherboards
                    .FirstOrDefault(m => m.ProductId == productId);

                if (cpu != null && motherboard != null)
                {
                    if (!string.Equals(
                            cpu.Socket?.Trim(),
                            motherboard.Socket?.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible: CPU socket is {cpu.Socket}, " +
                            $"but motherboard socket is {motherboard.Socket}.");
                    }
                }
            }
        }

        var component = new BuildComponent
        {
            BuildId = buildId,
            ProductId = productId,
            Quantity = quantity
        };

        _context.BuildComponents.Add(component);
        _context.SaveChanges();

        return component;
    }

    // Get components belonging to a build.
    public List<BuildComponent> GetComponents(int buildId)
    {
        return _context.BuildComponents
            .AsNoTracking()
            .Where(c => c.BuildId == buildId)
            .OrderBy(c => c.Id)
            .ToList();
    }

    // Remove a component from a build.
    public bool RemoveComponent(int buildId, int componentId)
    {
        var component = _context.BuildComponents
            .FirstOrDefault(c =>
                c.Id == componentId &&
                c.BuildId == buildId);

        if (component == null)
            return false;

        _context.BuildComponents.Remove(component);
        _context.SaveChanges();

        return true;
    }

    // Calculate the total price before tax.
    public decimal CalculateTotal(int buildId)
    {
        if (!_context.Builds.Any(b => b.Id == buildId))
            throw new InvalidOperationException("Build not found.");

        var components = GetComponents(buildId);
        var productIds = components
            .Select(c => c.ProductId)
            .Distinct()
            .ToList();

        var products = _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionary(p => p.ProductId);

        decimal total = 0m;

        foreach (var component in components)
        {
            if (!products.TryGetValue(component.ProductId, out var product))
            {
                throw new InvalidOperationException(
                    $"Product not found: {component.ProductId}");
            }

            total += product.Price * component.Quantity;
        }

        return total;
    }

    // Delete a build and its components.
    public bool DeleteBuild(int buildId)
    {
        var build = _context.Builds.Find(buildId);

        if (build == null)
            return false;

        var components = _context.BuildComponents
            .Where(c => c.BuildId == buildId)
            .ToList();

        _context.BuildComponents.RemoveRange(components);
        _context.Builds.Remove(build);

        _context.SaveChanges();

        return true;
    }

    // Get a build with product names, prices and quantities.
    public BuildDetailsResult GetBuildDetails(int buildId)
    {
        var build = _context.Builds
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == buildId);

        if (build == null)
            throw new InvalidOperationException("Build not found.");

        var components = _context.BuildComponents
            .AsNoTracking()
            .Where(c => c.BuildId == buildId)
            .OrderBy(c => c.Id)
            .ToList();

        var productIds = components
            .Select(c => c.ProductId)
            .Distinct()
            .ToList();

        var products = _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionary(p => p.ProductId);

        var result = new BuildDetailsResult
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

            result.Items.Add(new BuildDetailsItem
            {
                ProductId = product.ProductId,
                Name = product.Name ?? "Unknown product",
                Brand = product.Brand ?? "Unknown",
                Quantity = component.Quantity,
                UnitPrice = product.Price,
                LineTotal = product.Price * component.Quantity
            });
        }

        result.Total = result.Items.Sum(item => item.LineTotal);

        return result;
    }

    // Set the quantity of an existing component.
    public bool UpdateComponentQuantity(
        int buildId,
        int componentId,
        int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException(
                "Quantity must be greater than zero.");

        var component = _context.BuildComponents.FirstOrDefault(c =>
            c.Id == componentId &&
            c.BuildId == buildId);

        if (component == null)
            return false;

        component.Quantity = quantity;
        _context.SaveChanges();

        return true;
    }

    // Replace a component with another product.
    // Enforces compatibility rules and prevents duplicate component types.
    public bool ReplaceComponent(
        int buildId,
        int componentId,
        string newProductId)
    {
        if (string.IsNullOrWhiteSpace(newProductId))
            throw new ArgumentException("Product ID is required.");

        var component = _context.BuildComponents.FirstOrDefault(c =>
            c.Id == componentId &&
            c.BuildId == buildId);

        if (component == null)
            return false;

        var productExists = _context.Products.Any(p =>
            p.ProductId == newProductId);

        if (!productExists)
            throw new InvalidOperationException("Product not found.");

        // If replacing with the same product, just return
        if (component.ProductId == newProductId)
            return true;

        var duplicate = _context.BuildComponents.Any(c =>
            c.BuildId == buildId &&
            c.ProductId == newProductId &&
            c.Id != componentId);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "This product is already in the build.");
        }

        // Get the old product type
        var isOldCpu = _context.CPUs.Any(c => c.ProductId == component.ProductId);
        var isOldMotherboard = _context.Motherboards.Any(m => m.ProductId == component.ProductId);

        // Check if the new product being set is a CPU
        var isNewCpu = _context.CPUs.Any(c => c.ProductId == newProductId);
        if (isNewCpu && !isOldCpu)
        {
            // Check if build already has a different CPU
            var existingCpuInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    c.Id != componentId &&
                    _context.CPUs.Any(cpu => cpu.ProductId == c.ProductId));

            if (existingCpuInBuild != null)
            {
                throw new InvalidOperationException(
                    $"Build already contains a CPU ({existingCpuInBuild.ProductId}). " +
                    $"Only one CPU per build is allowed.");
            }

            // Check if build has a motherboard and verify compatibility
            var existingMotherboardInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.Motherboards.Any(m => m.ProductId == c.ProductId));

            if (existingMotherboardInBuild != null)
            {
                var cpu = _context.CPUs.FirstOrDefault(c => c.ProductId == newProductId);
                var motherboard = _context.Motherboards
                    .FirstOrDefault(m => m.ProductId == existingMotherboardInBuild.ProductId);

                if (cpu != null && motherboard != null)
                {
                    if (!string.Equals(
                            cpu.Socket?.Trim(),
                            motherboard.Socket?.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible: CPU socket is {cpu.Socket}, " +
                            $"but motherboard socket is {motherboard.Socket}.");
                    }
                }
            }
        }

        // Check if the new product being set is a Motherboard
        var isNewMotherboard = _context.Motherboards.Any(m => m.ProductId == newProductId);
        if (isNewMotherboard && !isOldMotherboard)
        {
            // Check if build already has a different motherboard
            var existingMotherboardInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    c.Id != componentId &&
                    _context.Motherboards.Any(m => m.ProductId == c.ProductId));

            if (existingMotherboardInBuild != null)
            {
                throw new InvalidOperationException(
                    $"Build already contains a motherboard ({existingMotherboardInBuild.ProductId}). " +
                    $"Only one motherboard per build is allowed.");
            }

            // Check if build has a CPU and verify compatibility
            var existingCpuInBuild = _context.BuildComponents
                .FirstOrDefault(c =>
                    c.BuildId == buildId &&
                    _context.CPUs.Any(cpu => cpu.ProductId == c.ProductId));

            if (existingCpuInBuild != null)
            {
                var cpu = _context.CPUs.FirstOrDefault(c => c.ProductId == existingCpuInBuild.ProductId);
                var motherboard = _context.Motherboards
                    .FirstOrDefault(m => m.ProductId == newProductId);

                if (cpu != null && motherboard != null)
                {
                    if (!string.Equals(
                            cpu.Socket?.Trim(),
                            motherboard.Socket?.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible: CPU socket is {cpu.Socket}, " +
                            $"but motherboard socket is {motherboard.Socket}.");
                    }
                }
            }
        }

        component.ProductId = newProductId;
        _context.SaveChanges();

        return true;
    }
}

// Detailed build result.
public class BuildDetailsResult
{
    public int BuildId { get; set; }

    public string BuildName { get; set; } = "";

    public List<BuildDetailsItem> Items { get; set; } = new();

    public decimal Total { get; set; }
}

// Details for each product in a build.
public class BuildDetailsItem
{
    public string ProductId { get; set; } = "";

    public string Name { get; set; } = "";

    public string Brand { get; set; } = "";

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
