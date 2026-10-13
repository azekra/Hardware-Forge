using HardwareForge.Data;
using HardwareForge.Models;

namespace HardwareForge.Services;

public class ProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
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