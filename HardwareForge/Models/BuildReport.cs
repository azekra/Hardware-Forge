namespace HardwareForge.Models;

public class BuildReport
{
    public decimal Subtotal { get; set; }

    public decimal Kdv { get; set; }

    public decimal Total { get; set; }

    public double BuildScore { get; set; }

    public bool IsCompatible { get; set; }

    public string SuitableWorkloads { get; set; }
}