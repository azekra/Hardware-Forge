using HardwareForge.Models;
using HardwareMonitor = HardwareForge.Models.Monitor;

namespace HardwareForge.Data;

public static class DataSeeder
{
    public static void Seed(AppDbContext context)
    {
        // ProductId is the database key, so existing products are never inserted again.
        var existingProductIds = context.Products
            .Select(product => product.ProductId)
            .ToHashSet(StringComparer.Ordinal);

        var products = new List<Product>
        {
            new Cpu { ProductId = "cpu-101", Name = "Core i3-13100", Brand = "intel", Socket = "lga1700", CpuBenchmark = 15000, Price = 110m },
            new Cpu { ProductId = "cpu-102", Name = "Core i5-13400", Brand = "intel", Socket = "lga1700", CpuBenchmark = 22000, Price = 200m },
            new Cpu { ProductId = "cpu-103", Name = "Core i5-13600K", Brand = "intel", Socket = "lga1700", CpuBenchmark = 25000, Price = 290m },
            new Cpu { ProductId = "cpu-104", Name = "Core i7-13700K", Brand = "intel", Socket = "lga1700", CpuBenchmark = 30000, Price = 380m },
            new Cpu { ProductId = "cpu-105", Name = "Core i9-13900K", Brand = "intel", Socket = "lga1700", CpuBenchmark = 40000, Price = 550m },
            new Cpu { ProductId = "cpu-106", Name = "Ryzen 3 7300X", Brand = "amd", Socket = "am5", CpuBenchmark = 16000, Price = 125m },
            new Cpu { ProductId = "cpu-107", Name = "Ryzen 5 7600", Brand = "amd", Socket = "am5", CpuBenchmark = 20000, Price = 175m },
            new Cpu { ProductId = "cpu-108", Name = "Ryzen 5 7600X", Brand = "amd", Socket = "am5", CpuBenchmark = 27000, Price = 225m },
            new Cpu { ProductId = "cpu-109", Name = "Ryzen 7 7700X", Brand = "amd", Socket = "am5", CpuBenchmark = 32000, Price = 320m },
            new Cpu { ProductId = "cpu-110", Name = "Ryzen 9 7900X", Brand = "amd", Socket = "am5", CpuBenchmark = 37000, Price = 430m },

            new Gpu { ProductId = "gpu-111", Name = "GeForce GTX 1650", Brand = "nvidia", GpuBenchmark = 7800, Price = 155m },
            new Gpu { ProductId = "gpu-112", Name = "GeForce RTX 4060", Brand = "nvidia", GpuBenchmark = 19000, Price = 300m },
            new Gpu { ProductId = "gpu-113", Name = "GeForce RTX 4070", Brand = "nvidia", GpuBenchmark = 27000, Price = 550m },
            new Gpu { ProductId = "gpu-114", Name = "GeForce RTX 4080", Brand = "nvidia", GpuBenchmark = 35000, Price = 1000m },
            new Gpu { ProductId = "gpu-115", Name = "GeForce RTX 4090", Brand = "nvidia", GpuBenchmark = 40000, Price = 1700m },
            new Gpu { ProductId = "gpu-116", Name = "Radeon RX 6600", Brand = "amd", GpuBenchmark = 15000, Price = 200m },
            new Gpu { ProductId = "gpu-117", Name = "Radeon RX 7600 XT", Brand = "amd", GpuBenchmark = 21000, Price = 320m },
            new Gpu { ProductId = "gpu-118", Name = "Radeon RX 7700 XT", Brand = "amd", GpuBenchmark = 26000, Price = 420m },
            new Gpu { ProductId = "gpu-119", Name = "Radeon RX 7800 XT", Brand = "amd", GpuBenchmark = 32000, Price = 500m },
            new Gpu { ProductId = "gpu-120", Name = "Radeon RX 7900 XTX", Brand = "amd", GpuBenchmark = 38000, Price = 950m },

            new Motherboard { ProductId = "md-121", Name = "intel h610", Brand = null, Socket = "lga1700", Price = 80m },
            new Motherboard { ProductId = "md-122", Name = "intel b760", Brand = null, Socket = "lga1700", Price = 120m },
            new Motherboard { ProductId = "md-123", Name = "intel b770", Brand = null, Socket = "lga1700", Price = 130m },
            new Motherboard { ProductId = "md-124", Name = "intel z780", Brand = null, Socket = "lga1700", Price = 190m },
            new Motherboard { ProductId = "md-125", Name = "intel z790", Brand = null, Socket = "lga1700", Price = 240m },
            new Motherboard { ProductId = "md-126", Name = "amd a620", Brand = null, Socket = "am5", Price = 75m },
            new Motherboard { ProductId = "md-127", Name = "amd b650", Brand = null, Socket = "am5", Price = 110m },
            new Motherboard { ProductId = "md-128", Name = "amd b660", Brand = null, Socket = "am5", Price = 125m },
            new Motherboard { ProductId = "md-129", Name = "amd x760", Brand = null, Socket = "am5", Price = 210m },
            new Motherboard { ProductId = "md-130", Name = "amd x770", Brand = null, Socket = "am5", Price = 230m },

            new HardwareMonitor { ProductId = "sc-136", Name = null, Brand = null, Resolution = "1080p", RefreshRate = "60hz", Price = 100m },
            new HardwareMonitor { ProductId = "sc-137", Name = null, Brand = null, Resolution = "1080p", RefreshRate = "120hz", Price = 130m },
            new HardwareMonitor { ProductId = "sc-138", Name = null, Brand = null, Resolution = "1440p", RefreshRate = "60hz", Price = 150m },
            new HardwareMonitor { ProductId = "sc-139", Name = null, Brand = null, Resolution = "1440p", RefreshRate = "120hz", Price = 200m },
            new HardwareMonitor { ProductId = "sc-140", Name = null, Brand = null, Resolution = "2160p", RefreshRate = "60hz", Price = 300m },
            new HardwareMonitor { ProductId = "sc-141", Name = null, Brand = null, Resolution = "2160p", RefreshRate = "120hz", Price = 400m },

            new Ram { ProductId = "ram-131", Name = null, Brand = null, capacity = "8gb", Price = 50m },
            new Ram { ProductId = "ram-132", Name = null, Brand = null, capacity = "16gb", Price = 80m },
            new Ram { ProductId = "ram-133", Name = null, Brand = null, capacity = "32gb", Price = 140m },
            new Ram { ProductId = "ram-134", Name = null, Brand = null, capacity = "64gb", Price = 170m },
            new Ram { ProductId = "ram-135", Name = null, Brand = null, capacity = "128gb", Price = 230m },

            new Ssd { ProductId = "ssd-142", Name = null, Brand = null, capacity = "256gb", Price = 50m },
            new Ssd { ProductId = "ssd-143", Name = null, Brand = null, capacity = "512gb", Price = 75m },
            new Ssd { ProductId = "ssd-144", Name = null, Brand = null, capacity = "1024gb", Price = 100m },
            new Ssd { ProductId = "ssd-145", Name = null, Brand = null, capacity = "2048gb", Price = 180m },
            new Ssd { ProductId = "ssd-146", Name = null, Brand = null, capacity = "4096gb", Price = 250m }
        };

        // Adding to the set as each row is examined also guards against repeated IDs in this list.
        var productsToAdd = products
            .Where(product => existingProductIds.Add(product.ProductId))
            .ToList();

        if (productsToAdd.Count == 0)
        {
            return;
        }

        context.Products.AddRange(productsToAdd);
        context.SaveChanges();
    }
}
