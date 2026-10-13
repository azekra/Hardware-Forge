namespace HardwareForge.Models;

public class Compatibility
{
    public int Id { get; set; }

    public string ProductId1 { get; set; }

    public string ProductId2 { get; set; }

    public bool IsCompatible { get; set; }

    public string Message { get; set; }
}