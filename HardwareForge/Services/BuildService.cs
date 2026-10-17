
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

    public List<BuildComponent> GetComponents(int buildId)
    {
        return _context.BuildComponents
            .AsNoTracking()
            .Where(c => c.BuildId == buildId)
            .OrderBy(c => c.Id)
            .ToList();
    }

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

    public decimal CalculateTotal(int buildId)
    {
        if (!_context.Builds.Any(b => b.Id == buildId))
            throw new InvalidOperationException("Build not found.");

        var components = GetComponents(buildId);
        var total = 0m;

        foreach (var component in components)
        {
            var product = _context.Products
                .AsNoTracking()
                .FirstOrDefault(p =>
                    p.ProductId == component.ProductId);

            if (product == null)
                throw new InvalidOperationException(
                    $"Product not found: {component.ProductId}");

            total += product.Price * component.Quantity;
        }

        return total;
    }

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
}
