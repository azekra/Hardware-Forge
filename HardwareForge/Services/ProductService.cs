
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

   
    public List<Product> GetAllProducts()
    {
        return _context.Products
            .AsNoTracking()
            .ToList();
    }

   
    public List<Product> SearchProducts(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return GetAllProducts();
        }

        searchTerm = searchTerm.Trim();

        return _context.Products
            .AsNoTracking()
            .Where(p =>
                (p.Name != null && p.Name.Contains(searchTerm)) ||
                (p.Brand != null && p.Brand.Contains(searchTerm)))
            .ToList();
    }

 
    public List<Product> GetProductsOrderedByPrice(
        bool descending = false)
    {
        var query = _context.Products
            .AsNoTracking();

        if (descending)
        {
            return query
                .OrderByDescending(p => p.Price)
                .ToList();
        }

        return query
            .OrderBy(p => p.Price)
            .ToList();
    }

    public List<Product> GetProductsByCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return new List<Product>();
        }

        switch (category.Trim().ToLowerInvariant())
        {
            case "cpu":
                return _context.CPUs
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            case "gpu":
                return _context.GPUs
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            case "motherboard":
                return _context.Motherboards
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            case "ram":
                return _context.RAMs
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            case "ssd":
                return _context.SSDs
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            case "monitor":
                return _context.Monitors
                    .AsNoTracking()
                    .ToList()
                    .Cast<Product>()
                    .ToList();

            default:
                return new List<Product>();
        }
    }


    public void AddCpu(Cpu cpu)
    {
        _context.CPUs.Add(cpu);
        _context.SaveChanges();
    }

    public void AddGpu(Gpu gpu)
    {
        _context.GPUs.Add(gpu);
        _context.SaveChanges();
    }
}
