using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;
using System.Runtime.Intrinsics.X86;

namespace HardwareForge.Data;

public class AppDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }
    public DbSet<Cpu> CPUs { get; set; }
    public DbSet<Gpu> GPUs { get; set; }
    public DbSet<Motherboard> Motherboards { get; set; }
    public DbSet<Ram> RAMs { get; set; }
    public DbSet<Ssd> SSDs { get; set; }
    public DbSet<HardwareForge.Models.Monitor> Monitors { get; set; }
    public DbSet<Build> Builds { get; set; }
    public DbSet<BuildComponent> BuildComponents { get; set; }

    public DbSet<Compatibility> CompatibilityRu { get; set; }
        
    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=hardwareforge.db");
    }
}