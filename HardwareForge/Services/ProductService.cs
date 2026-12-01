
using HardwareForge.Data;
using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class ProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
    }

    internal AppDbContext DatabaseContext => _context;

    // Get all products.
    public List<Product> GetAllProducts()
    {
        return _context.Products
            .AsNoTracking()
            .ToList();
    }

    // Search by product name or brand.
    public List<Product> SearchProducts(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetAllProducts();

        searchTerm = searchTerm.Trim();

        return _context.Products
            .AsNoTracking()
            .Where(p =>
                (p.Name != null && p.Name.Contains(searchTerm)) ||
                (p.Brand != null && p.Brand.Contains(searchTerm)))
            .ToList();
    }

    // Sort products by price.
    public List<Product> GetProductsOrderedByPrice(
        bool descending = false)
    {
        var query = _context.Products.AsNoTracking();

        return descending
            ? query.OrderByDescending(p => p.Price).ToList()
            : query.OrderBy(p => p.Price).ToList();
    }

    // Get products by category.
    public List<Product> GetProductsByCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return new List<Product>();

        switch (category.Trim().ToLowerInvariant())
        {
            case "cpu":
                return _context.CPUs.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            case "gpu":
                return _context.GPUs.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            case "motherboard":
                return _context.Motherboards.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            case "ram":
                return _context.RAMs.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            case "ssd":
                return _context.SSDs.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            case "monitor":
                return _context.Monitors.AsNoTracking()
                    .ToList().Cast<Product>().ToList();

            default:
                return new List<Product>();
        }
    }

    // Get a product by ID.
    public Product? GetProductById(string productId)
    {
        if (string.IsNullOrWhiteSpace(productId))
            return null;

        return _context.Products
            .AsNoTracking()
            .FirstOrDefault(p => p.ProductId == productId);
    }

    // Add a CPU.
    public void AddCpu(Cpu cpu)
    {
        if (cpu == null)
            throw new ArgumentNullException(nameof(cpu));

        ValidateProduct(cpu);
        _context.CPUs.Add(cpu);
        _context.SaveChanges();
    }

    // Add a GPU.
    public void AddGpu(Gpu gpu)
    {
        if (gpu == null)
            throw new ArgumentNullException(nameof(gpu));

        ValidateProduct(gpu);
        _context.GPUs.Add(gpu);
        _context.SaveChanges();
    }

    // Add a motherboard.
    public void AddMotherboard(Motherboard motherboard)
    {
        if (motherboard == null)
            throw new ArgumentNullException(nameof(motherboard));

        ValidateProduct(motherboard);
        _context.Motherboards.Add(motherboard);
        _context.SaveChanges();
    }

    // Add RAM.
    public void AddRam(Ram ram)
    {
        if (ram == null)
            throw new ArgumentNullException(nameof(ram));

        ValidateProduct(ram);
        _context.RAMs.Add(ram);
        _context.SaveChanges();
    }

    // Add an SSD.
    public void AddSsd(Ssd ssd)
    {
        if (ssd == null)
            throw new ArgumentNullException(nameof(ssd));

        ValidateProduct(ssd);
        _context.SSDs.Add(ssd);
        _context.SaveChanges();
    }

    // Add a monitor.
    public void AddMonitor(HardwareForge.Models.Monitor monitor)
    {
        if (monitor == null)
            throw new ArgumentNullException(nameof(monitor));

        ValidateProduct(monitor);
        _context.Monitors.Add(monitor);
        _context.SaveChanges();
    }

    // Update common product information.
    public bool UpdateProduct(
        string productId,
        string name,
        string brand,
        decimal price)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.");

        if (string.IsNullOrWhiteSpace(brand))
            throw new ArgumentException("Product brand is required.");

        if (price < 0)
            throw new ArgumentOutOfRangeException(
                nameof(price), "Price cannot be negative.");

        var product = _context.Products
            .FirstOrDefault(p => p.ProductId == productId);

        if (product == null)
            return false;

        product.Name = name.Trim();
        product.Brand = brand.Trim();
        product.Price = price;

        _context.SaveChanges();
        return true;
    }

    // Delete a product only if it is not used in a build.
    public bool DeleteProduct(string productId)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.");

        var product = _context.Products
            .FirstOrDefault(p => p.ProductId == productId);

        if (product == null)
            return false;

        bool isUsedInBuild = _context.BuildComponents
            .Any(c => c.ProductId == productId);

        if (isUsedInBuild)
        {
            throw new InvalidOperationException(
                "Cannot delete this product because it is used in a build.");
        }

        _context.Products.Remove(product);
        _context.SaveChanges();

        return true;
    }

    // Validate common product fields.
    private static void ValidateProduct(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.ProductId))
            throw new ArgumentException("Product ID is required.");

        if (string.IsNullOrWhiteSpace(product.Name))
            throw new ArgumentException("Product name is required.");

        if (string.IsNullOrWhiteSpace(product.Brand))
            throw new ArgumentException("Product brand is required.");

        if (product.Price < 0)
            throw new ArgumentOutOfRangeException(
                nameof(product.Price), "Price cannot be negative.");
    }
}
