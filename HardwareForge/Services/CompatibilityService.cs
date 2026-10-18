using HardwareForge.Data;
using HardwareForge.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareForge.Services;

public class CompatibilityService
{
    private readonly AppDbContext _context;

    public CompatibilityService(AppDbContext context)
    {
        _context = context;
    }

    public bool AreCpuAndMotherboardCompatible(
        string cpuId,
        string motherboardId)
    {
        var cpu = _context.CPUs
            .AsNoTracking()
            .FirstOrDefault(c => c.ProductId == cpuId);

        var motherboard = _context.Motherboards
            .AsNoTracking()
            .FirstOrDefault(m => m.ProductId == motherboardId);

        if (cpu == null || motherboard == null)
            return false;

        if (string.IsNullOrWhiteSpace(cpu.Socket) ||
            string.IsNullOrWhiteSpace(motherboard.Socket))
            return false;

        return string.Equals(
            cpu.Socket.Trim(),
            motherboard.Socket.Trim(),
            StringComparison.OrdinalIgnoreCase);
    }

    public string GetCpuMotherboardCompatibilityMessage(
        string cpuId,
        string motherboardId)
    {
        var cpu = _context.CPUs
            .AsNoTracking()
            .FirstOrDefault(c => c.ProductId == cpuId);

        var motherboard = _context.Motherboards
            .AsNoTracking()
            .FirstOrDefault(m => m.ProductId == motherboardId);

        if (cpu == null)
            return "CPU not found.";

        if (motherboard == null)
            return "Motherboard not found.";

        if (string.IsNullOrWhiteSpace(cpu.Socket) ||
            string.IsNullOrWhiteSpace(motherboard.Socket))
            return "Cannot verify compatibility: socket information is missing.";

        if (string.Equals(
            cpu.Socket.Trim(),
            motherboard.Socket.Trim(),
            StringComparison.OrdinalIgnoreCase))
        {
            return $"Compatible: both use socket {cpu.Socket.Trim()}.";
        }

        return $"Incompatible: CPU socket is {cpu.Socket}, " +
               $"but motherboard socket is {motherboard.Socket}.";
    }

    public string CheckBuildCompatibility(int buildId)
    {
        var components = _context.BuildComponents
            .Where(c => c.BuildId == buildId)
            .ToList();

        if (!_context.Builds.Any(b => b.Id == buildId))
            return "Build not found.";

        var cpuComponents = components
            .Where(c => _context.CPUs.Any(cpu =>
                cpu.ProductId == c.ProductId))
            .ToList();

        var motherboardComponents = components
            .Where(c => _context.Motherboards.Any(board =>
                board.ProductId == c.ProductId))
            .ToList();

        if (cpuComponents.Count == 0)
            return "Cannot verify compatibility: no CPU in this build.";

        if (motherboardComponents.Count == 0)
            return "Cannot verify compatibility: no motherboard in this build.";

        var results = new List<string>();

        foreach (var cpuComponent in cpuComponents)
        {
            foreach (var boardComponent in motherboardComponents)
            {
                var message = GetCpuMotherboardCompatibilityMessage(
                    cpuComponent.ProductId,
                    boardComponent.ProductId);

                results.Add(message);
            }
        }

        return string.Join(Environment.NewLine, results);
    }

}
