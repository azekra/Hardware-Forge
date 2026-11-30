
using HardwareForge.Data;
using HardwareForge.Models;

namespace HardwareForge.Services;

public class BackendTestRunner
{
    public string RunAll(AppDbContext context)
    {
        var results = new List<string>();
        int passed = 0;
        int failed = 0;
        int skipped = 0;

        void Test(string name, Action action)
        {
            try
            {
                action();
                passed++;
                results.Add($"PASS  {name}");
            }
            catch (NotSupportedException ex)
            {
                skipped++;
                results.Add($"SKIP  {name}: {ex.Message}");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add($"FAIL  {name}: {ex.Message}");
            }
        }

        var productService = new ProductService(context);
        var buildService = new BuildService(context);
        var compatibilityService = new CompatibilityService(context);
        var comparisonService = new ComparisonService(context);
        var reportService = new BuildReportService(context);

        List<Product> products = new();
        List<Cpu> cpus = new();
        List<Gpu> gpus = new();
        List<Motherboard> motherboards = new();

        // A uniquely identified temporary CPU is used to test ProductService CRUD.
        string crudTestProductId = $"CRUD_TEST_{Guid.NewGuid():N}";
        Cpu? crudTestCpu = null;

        int? build1Id = null;
        int? build2Id = null;

        Test("Add product (CRUD create)", () =>
        {
            crudTestCpu = new Cpu
            {
                ProductId = crudTestProductId,
                Name = "Backend CRUD Test CPU",
                Brand = "Hardware Forge Test",
                Price = 123.45m,
                Socket = "TEST_SOCKET",
                CpuBenchmark = 1
            };

            productService.AddCpu(crudTestCpu);

            var saved = productService.GetProductById(crudTestProductId);
            if (saved == null)
                throw new InvalidOperationException("New test product was not saved.");
            if (saved.Name != "Backend CRUD Test CPU" || saved.Price != 123.45m)
                throw new InvalidOperationException("Saved test product fields are incorrect.");
        });

        Test("Get product by ID (CRUD read)", () =>
        {
            var found = productService.GetProductById(crudTestProductId);
            if (found == null || found.ProductId != crudTestProductId)
                throw new InvalidOperationException("ProductService did not return the test product by ID.");
        });

        Test("Update product (CRUD update)", () =>
        {
            if (!productService.UpdateProduct(
                crudTestProductId,
                "Backend CRUD Test CPU Updated",
                "Hardware Forge Test Updated",
                234.56m))
            {
                throw new InvalidOperationException("UpdateProduct returned false.");
            }

            var updated = productService.GetProductById(crudTestProductId);
            if (updated == null ||
                updated.Name != "Backend CRUD Test CPU Updated" ||
                updated.Brand != "Hardware Forge Test Updated" ||
                updated.Price != 234.56m)
            {
                throw new InvalidOperationException("Updated product values were not saved correctly.");
            }
        });

        Test("Delete product (CRUD delete)", () =>
        {
            if (!productService.DeleteProduct(crudTestProductId))
                throw new InvalidOperationException("DeleteProduct returned false.");

            if (productService.GetProductById(crudTestProductId) != null)
                throw new InvalidOperationException("Product still exists after deletion.");

            crudTestCpu = null;
        });

        Test("Database contains products", () =>
        {
            products = productService.GetAllProducts();

            if (products.Count == 0)
                throw new InvalidOperationException(
                    "No products found. Check DataSeeder and the database.");
        });

        Test("Product categories", () =>
        {
            cpus = productService.GetProductsByCategory("cpu")
                .OfType<Cpu>().ToList();

            gpus = productService.GetProductsByCategory("gpu")
                .OfType<Gpu>().ToList();

            motherboards = productService
                .GetProductsByCategory("motherboard")
                .OfType<Motherboard>().ToList();

            if (cpus.Count == 0 || gpus.Count == 0 ||
                motherboards.Count == 0)
            {
                throw new InvalidOperationException(
                    "CPU, GPU, or motherboard category is empty.");
            }
        });

        Test("Search products", () =>
        {
            var searchableProduct = products.FirstOrDefault(
                p => !string.IsNullOrWhiteSpace(p.Name));

            if (searchableProduct == null)
                throw new InvalidOperationException(
                    "No named product is available to test search.");

            var searchTerm = searchableProduct.Name!.Split(' ')[0];
            var found = productService.SearchProducts(searchTerm);

            if (found.Count == 0)
                throw new InvalidOperationException(
                    $"Search returned no results for '{searchTerm}'.");
        });

        Test("Sort products by price", () =>
        {
            var ordered = productService
                .GetProductsOrderedByPrice()
                .Select(p => p.Price)
                .ToList();

            if (ordered.Count == 0 ||
                !ordered.SequenceEqual(ordered.OrderBy(p => p)))
            {
                throw new InvalidOperationException(
                    "Products are not ordered from low to high price.");
            }

            var descending = productService
                .GetProductsOrderedByPrice(true)
                .Select(p => p.Price)
                .ToList();

            if (!descending.SequenceEqual(
                descending.OrderByDescending(p => p)))
            {
                throw new InvalidOperationException(
                    "Products are not ordered from high to low price.");
            }
        });

        Cpu? compatibleCpu = null;
        Motherboard? compatibleBoard = null;
        Cpu? secondCpu = null;
        Gpu? firstGpu = null;
        Gpu? secondGpu = null;

        Test("Find compatible CPU and motherboard", () =>
        {
            foreach (var cpu in cpus)
            {
                var board = motherboards.FirstOrDefault(m =>
                    !string.IsNullOrWhiteSpace(cpu.Socket) &&
                    !string.IsNullOrWhiteSpace(m.Socket) &&
                    string.Equals(
                        cpu.Socket.Trim(),
                        m.Socket.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (board != null)
                {
                    compatibleCpu = cpu;
                    compatibleBoard = board;
                    break;
                }
            }

            if (compatibleCpu == null || compatibleBoard == null)
            {
                throw new InvalidOperationException(
                    "No CPU and motherboard with matching sockets were found.");
            }

            secondCpu = cpus.FirstOrDefault(c =>
                c.ProductId != compatibleCpu.ProductId &&
                string.Equals(
                    c.Socket?.Trim(),
                    compatibleCpu.Socket?.Trim(),
                    StringComparison.OrdinalIgnoreCase));

            firstGpu = gpus.FirstOrDefault();

            secondGpu = gpus.FirstOrDefault(g =>
                g.ProductId != firstGpu?.ProductId);

            if (firstGpu == null)
                throw new InvalidOperationException("No GPU found.");

            if (secondGpu == null)
                throw new NotSupportedException(
                    "A second GPU is needed to test replacement.");
        });

        if (compatibleCpu != null &&
            compatibleBoard != null &&
            firstGpu != null &&
            secondGpu != null)
        {
            Test("CPU and motherboard compatibility", () =>
            {
                if (!compatibilityService.AreCpuAndMotherboardCompatible(
                    compatibleCpu.ProductId,
                    compatibleBoard.ProductId))
                {
                    throw new InvalidOperationException(
                        "Matching sockets were reported as incompatible.");
                }
            });

            Test("Compatibility message", () =>
            {
                var message = compatibilityService
                    .GetCpuMotherboardCompatibilityMessage(
                        compatibleCpu.ProductId,
                        compatibleBoard.ProductId);

                if (!message.StartsWith(
                    "Compatible:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(message);
                }
            });

            Test("Create temporary builds", () =>
            {
                var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");

                var build1 = buildService.CreateBuild(
                    $"BACKEND_TEST_A_{stamp}");

                build1Id = build1.Id;

                var build2 = buildService.CreateBuild(
                    $"BACKEND_TEST_B_{stamp}");

                build2Id = build2.Id;
            });

            if (build1Id.HasValue && build2Id.HasValue)
            {
                Test("Add components and quantities", () =>
                {
                    buildService.AddComponent(
                        build1Id.Value, compatibleCpu.ProductId, 1);

                    buildService.AddComponent(
                        build1Id.Value, compatibleBoard.ProductId, 1);

                    buildService.AddComponent(
                        build1Id.Value, firstGpu.ProductId, 1);

                    buildService.AddComponent(
                        build2Id.Value, compatibleCpu.ProductId, 1);

                    buildService.AddComponent(
                        build2Id.Value, firstGpu.ProductId, 1);

                    var components = buildService.GetComponents(
                        build1Id.Value);

                    if (components.Count != 3)
                        throw new InvalidOperationException(
                            $"Expected 3 components, found {components.Count}.");
                });

                Test("Update component quantity", () =>
                {
                    var component = buildService
                        .GetComponents(build1Id.Value)
                        .First(c => c.ProductId == compatibleCpu.ProductId);

                    if (!buildService.UpdateComponentQuantity(
                        build1Id.Value, component.Id, 2))
                    {
                        throw new InvalidOperationException(
                            "Quantity update returned false.");
                    }

                    var updated = buildService.GetComponents(build1Id.Value)
                        .First(c => c.Id == component.Id);

                    if (updated.Quantity != 2)
                        throw new InvalidOperationException(
                            "Updated quantity is incorrect.");

                    buildService.UpdateComponentQuantity(
                        build1Id.Value, component.Id, 1);
                });

                Test("Replace a component", () =>
                {
                    var component = buildService
                        .GetComponents(build2Id.Value)
                        .First(c => c.ProductId == firstGpu.ProductId);

                    if (!buildService.ReplaceComponent(
                        build2Id.Value, component.Id, secondGpu.ProductId))
                    {
                        throw new InvalidOperationException(
                            "Component replacement returned false.");
                    }

                    var replaced = buildService
                        .GetComponents(build2Id.Value)
                        .Any(c => c.ProductId == secondGpu.ProductId);

                    if (!replaced)
                        throw new InvalidOperationException(
                            "Replacement product was not saved.");
                });

                Test("Calculate build total", () =>
                {
                    var total = buildService.CalculateTotal(build1Id.Value);

                    var expected =
                        compatibleCpu.Price +
                        compatibleBoard.Price +
                        firstGpu.Price;

                    if (total != expected)
                        throw new InvalidOperationException(
                            $"Expected {expected}, got {total}.");
                });

                Test("Get build details", () =>
                {
                    var details = buildService.GetBuildDetails(build1Id.Value);

                    if (details.Items.Count != 3)
                        throw new InvalidOperationException(
                            "Build details contain an unexpected item count.");

                    if (details.Total != buildService.CalculateTotal(build1Id.Value))
                        throw new InvalidOperationException(
                            "Build details total does not match calculated total.");
                });

                Test("Rename build", () =>
                {
                    const string newName = "BACKEND_TEST_RENAMED";

                    if (!buildService.RenameBuild(build2Id.Value, newName))
                        throw new InvalidOperationException(
                            "Rename returned false.");

                    var renamed = buildService.GetBuildById(build2Id.Value);

                    if (renamed?.Name != newName)
                        throw new InvalidOperationException(
                            "New build name was not saved.");
                });

                Test("Check complete build compatibility", () =>
                {
                    var message = compatibilityService
                        .CheckBuildCompatibility(build1Id.Value);

                    if (!message.Contains(
                        "Compatible:",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(message);
                    }

                    if (message.Contains(
                        "Incompatible:",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(message);
                    }
                });

                Test("Compare CPUs and GPUs", () =>
                {
                    var cpuIds = secondCpu == null
                        ? new[] { compatibleCpu.ProductId }
                        : new[] {
                            compatibleCpu.ProductId,
                            secondCpu.ProductId
                        };

                    var cpuResults = comparisonService.CompareCpus(cpuIds);

                    var gpuResults = comparisonService.CompareGpus(
                        new[] { firstGpu.ProductId, secondGpu.ProductId });

                    if (cpuResults.Count == 0 || gpuResults.Count != 2)
                        throw new InvalidOperationException(
                            "CPU or GPU comparison returned unexpected results.");

                    if (!cpuResults.SequenceEqual(
                        cpuResults.OrderByDescending(c => c.BenchmarkScore)))
                    {
                        throw new InvalidOperationException(
                            "CPU comparison is not ranked by benchmark.");
                    }

                    if (!gpuResults.SequenceEqual(
                        gpuResults.OrderByDescending(g => g.BenchmarkScore)))
                    {
                        throw new InvalidOperationException(
                            "GPU comparison is not ranked by benchmark.");
                    }
                });

                Test("Compare complete builds", () =>
                {
                    var compared = comparisonService.CompareBuilds(
                        build1Id.Value, build2Id.Value);

                    if (compared.Count != 2)
                        throw new InvalidOperationException(
                            "Expected two build comparison results.");
                });

                Test("Compare proposed CPU and GPU", () =>
                {
                    var proposed = comparisonService.CompareBuild(
                        "Backend test",
                        compatibleCpu,
                        firstGpu);

                    var expected = compatibleCpu.Price + firstGpu.Price;

                    if (proposed.TotalPrice != expected)
                        throw new InvalidOperationException(
                            "Proposed build total is incorrect.");
                });

                Test("Build report and 20% KDV", () =>
                {
                    var report = reportService.GetReport(build1Id.Value);

                    var expectedSubtotal =
                        compatibleCpu.Price +
                        compatibleBoard.Price +
                        firstGpu.Price;

                    var expectedKdv = Math.Round(
                        expectedSubtotal * 0.20m,
                        2,
                        MidpointRounding.AwayFromZero);

                    if (report.Items.Count != 3)
                        throw new InvalidOperationException(
                            "Report item count is incorrect.");

                    if (report.Subtotal != expectedSubtotal)
                        throw new InvalidOperationException(
                            $"Expected subtotal {expectedSubtotal}, got {report.Subtotal}.");

                    if (report.KdvRate != 0.20m ||
                        report.KdvAmount != expectedKdv)
                    {
                        throw new InvalidOperationException(
                            "KDV rate or amount is incorrect.");
                    }

                    if (report.Total != expectedSubtotal + expectedKdv)
                        throw new InvalidOperationException(
                            "Final total including KDV is incorrect.");
                });

                // Test CPU/Motherboard compatibility enforcement
                if (secondCpu != null)
                {
                    Test("Reject incompatible CPU", () =>
                    {
                        // Find a motherboard with a different socket than secondCpu
                        var incompatibleBoard = motherboards.FirstOrDefault(m =>
                            !string.IsNullOrWhiteSpace(secondCpu.Socket) &&
                            !string.IsNullOrWhiteSpace(m.Socket) &&
                            !string.Equals(
                                secondCpu.Socket.Trim(),
                                m.Socket.Trim(),
                                StringComparison.OrdinalIgnoreCase));

                        if (incompatibleBoard == null)
                            throw new NotSupportedException(
                                "No incompatible motherboard available for testing.");

                        // Create a test build with the incompatible board
                        var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        var testBuild = buildService.CreateBuild(
                            $"BACKEND_TEST_INCOMP_{stamp}");

                        try
                        {
                            // Add the incompatible board
                            buildService.AddComponent(
                                testBuild.Id, incompatibleBoard.ProductId, 1);

                            // Try to add the incompatible CPU - should throw
                            bool exceptionThrown = false;
                            try
                            {
                                buildService.AddComponent(
                                    testBuild.Id, secondCpu.ProductId, 1);
                            }
                            catch (InvalidOperationException ex)
                            {
                                if (ex.Message.Contains("Incompatible"))
                                    exceptionThrown = true;
                                else
                                    throw;
                            }

                            if (!exceptionThrown)
                                throw new InvalidOperationException(
                                    "Incompatible CPU was allowed when it should have been rejected.");
                        }
                        finally
                        {
                            buildService.DeleteBuild(testBuild.Id);
                        }
                    });
                }

                // Test multiple CPU prevention
                if (secondCpu != null)
                {
                    Test("Reject multiple different CPUs", () =>
                    {
                        var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        var testBuild = buildService.CreateBuild(
                            $"BACKEND_TEST_MULTI_CPU_{stamp}");

                        try
                        {
                            // Add first CPU
                            buildService.AddComponent(
                                testBuild.Id, compatibleCpu.ProductId, 1);

                            // Try to add a different CPU - should throw
                            bool exceptionThrown = false;
                            try
                            {
                                buildService.AddComponent(
                                    testBuild.Id, secondCpu.ProductId, 1);
                            }
                            catch (InvalidOperationException ex)
                            {
                                if (ex.Message.Contains("Only one CPU"))
                                    exceptionThrown = true;
                                else
                                    throw;
                            }

                            if (!exceptionThrown)
                                throw new InvalidOperationException(
                                    "Multiple different CPUs were allowed when only one should be permitted.");
                        }
                        finally
                        {
                            buildService.DeleteBuild(testBuild.Id);
                        }
                    });
                }

                // Test multiple Motherboard prevention
                if (motherboards.Count > 1)
                {
                    Test("Reject multiple different motherboards", () =>
                    {
                        var firstBoard = motherboards.FirstOrDefault();
                        var secondBoard = motherboards.FirstOrDefault(m =>
                            m.ProductId != firstBoard?.ProductId);

                        if (secondBoard == null)
                            throw new NotSupportedException(
                                "A second different motherboard is needed for testing.");

                        var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        var testBuild = buildService.CreateBuild(
                            $"BACKEND_TEST_MULTI_MB_{stamp}");

                        try
                        {
                            // Add first motherboard
                            buildService.AddComponent(
                                testBuild.Id, firstBoard.ProductId, 1);

                            // Try to add a different motherboard - should throw
                            bool exceptionThrown = false;
                            try
                            {
                                buildService.AddComponent(
                                    testBuild.Id, secondBoard.ProductId, 1);
                            }
                            catch (InvalidOperationException ex)
                            {
                                if (ex.Message.Contains("Only one motherboard"))
                                    exceptionThrown = true;
                                else
                                    throw;
                            }

                            if (!exceptionThrown)
                                throw new InvalidOperationException(
                                    "Multiple different motherboards were allowed when only one should be permitted.");
                        }
                        finally
                        {
                            buildService.DeleteBuild(testBuild.Id);
                        }
                    });
                }

                // Test duplicate product quantity increment (adding same product twice)
                Test("Increment quantity when adding duplicate product", () =>
                {
                    var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                    var testBuild = buildService.CreateBuild(
                        $"BACKEND_TEST_DUP_QTY_{stamp}");

                    try
                    {
                        var testProduct = products.FirstOrDefault();
                        if (testProduct == null)
                            throw new InvalidOperationException("No product available for testing.");

                        // Add product with quantity 2
                        buildService.AddComponent(
                            testBuild.Id, testProduct.ProductId, 2);

                        // Add same product with quantity 3
                        buildService.AddComponent(
                            testBuild.Id, testProduct.ProductId, 3);

                        var components = buildService.GetComponents(testBuild.Id);
                        var component = components.FirstOrDefault();

                        if (component == null || component.Quantity != 5)
                            throw new InvalidOperationException(
                                $"Expected quantity 5, got {component?.Quantity ?? 0}.");
                    }
                    finally
                    {
                        buildService.DeleteBuild(testBuild.Id);
                    }
                });

                Test("Remove a component", () =>
                {
                    var component = buildService
                        .GetComponents(build2Id.Value)
                        .First(c => c.ProductId == secondGpu.ProductId);

                    if (!buildService.RemoveComponent(
                        build2Id.Value, component.Id))
                    {
                        throw new InvalidOperationException(
                            "Component removal returned false.");
                    }

                    if (buildService.GetComponents(build2Id.Value)
                        .Any(c => c.Id == component.Id))
                    {
                        throw new InvalidOperationException(
                            "Component still exists after removal.");
                    }
                });
            }
        }

        // Always try to clean up the temporary CRUD product if a test failed before deletion.
        if (crudTestCpu != null)
        {
            try
            {
                if (productService.GetProductById(crudTestProductId) != null)
                    productService.DeleteProduct(crudTestProductId);
            }
            catch (Exception ex)
            {
                failed++;
                results.Add($"FAIL  Cleanup CRUD test product: {ex.Message}");
            }
        }

        // Always try to clean up the temporary builds.
        foreach (var id in new[] { build1Id, build2Id })
        {
            if (!id.HasValue)
                continue;

            try
            {
                buildService.DeleteBuild(id.Value);
            }
            catch (Exception ex)
            {
                failed++;
                results.Add(
                    $"FAIL  Cleanup build {id.Value}: {ex.Message}");
            }
        }

        results.Add("");
        results.Add($"TOTAL: {passed} passed, {failed} failed, {skipped} skipped.");

        return string.Join(Environment.NewLine, results);
    }
}
