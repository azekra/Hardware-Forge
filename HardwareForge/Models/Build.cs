namespace HardwareForge.Models;

public class Build
{
    public int Id { get; set; }

    public string Name { get; set; }

    public List<Product> Components { get; set; } = new();
}   