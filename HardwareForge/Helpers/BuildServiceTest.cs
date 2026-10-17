
using HardwareForge.Data;
using HardwareForge.Services;
using System.Text;

namespace HardwareForge.Helpers;

public static class BuildServiceTest
{
    public static string Run(AppDbContext context)
    {
        var report = new StringBuilder();
        var service = new BuildService(context);
        var buildName = $"TEST_BUILD_{Guid.NewGuid():N}";

        try
        {
            // Create a temporary build.
            var build = service.CreateBuild(buildName);
            report.AppendLine($"Create build: PASS (ID {build.Id})");

            // Verify that products exist.
            var product = context.Products
                .OrderBy(p => p.ProductId)
                .FirstOrDefault();

            if (product == null)
                throw new InvalidOperationException(
                    "No products exist in the database.");

            // Add a product and test quantity handling.
            service.AddComponent(build.Id, product.ProductId, 2);
            service.AddComponent(build.Id, product.ProductId, 1);

            var components = service.GetComponents(build.Id);
            var component = components.FirstOrDefault(
                c => c.ProductId == product.ProductId);

            if (component == null || component.Quantity != 3)
                throw new Exception("Component quantity test failed.");

            report.AppendLine("Add component and quantity: PASS");

            // Verify total price.
            var expectedTotal = product.Price * 3;
            var actualTotal = service.CalculateTotal(build.Id);

            if (actualTotal != expectedTotal)
                throw new Exception("Build total calculation failed.");

            report.AppendLine($"Total calculation: PASS ({actualTotal})");

            // Test renaming.
            if (!service.RenameBuild(build.Id, "TEST_RENAMED_BUILD"))
                throw new Exception("Build rename failed.");

            report.AppendLine("Rename build: PASS");

            // Test removing a component.
            if (!service.RemoveComponent(build.Id, component.Id))
                throw new Exception("Component removal failed.");

            report.AppendLine("Remove component: PASS");

            // Test deleting the build.
            if (!service.DeleteBuild(build.Id))
                throw new Exception("Build deletion failed.");

            if (service.GetBuildById(build.Id) != null)
                throw new Exception("Build still exists after deletion.");

            report.AppendLine("Delete build: PASS");
            report.AppendLine();
            report.AppendLine("ALL BUILD SERVICE TESTS PASSED");
        }
        catch (Exception ex)
        {
            report.AppendLine();
            report.AppendLine("TEST FAILED");
            report.AppendLine($"{ex.GetType().Name}: {ex.Message}");

            // Clean up the temporary build if it still exists.
            try
            {
                var testBuild = context.Builds
                    .FirstOrDefault(b => b.Name == buildName);

                if (testBuild != null)
                    service.DeleteBuild(testBuild.Id);
            }
            catch
            {
                report.AppendLine("Automatic cleanup failed.");
            }
        }

        return report.ToString();
    }
}
