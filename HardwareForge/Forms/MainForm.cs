
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HardwareForge.Data;
using HardwareForge.Models;
using HardwareForge.Services;

namespace HardwareForge
{
    public partial class MainForm : Form
    {
        private readonly AppDbContext _context;
        private readonly ProductService _productService;
        private readonly ComparisonService _comparisonService;

        private Panel _contentPanel = null!;
        private TextBox _searchBox = null!;
        private ComboBox _categoryBox = null!;
        private ComboBox _sortBox = null!;
        private DataGridView _productsGrid = null!;
        private Label _statusLabel = null!;

        private Button _compareButton = null!;
        private ComboBox _compareCategoryBox = null!;
        private ComboBox _firstProductBox = null!;
        private ComboBox _secondProductBox = null!;
        private DataGridView _comparisonGrid = null!;
        private Label _comparisonStatus = null!;

        private string _currentPage = "Home";

        public MainForm()
        {
            InitializeComponent();

            _context = new AppDbContext();
            _productService = new ProductService(_context);
            _comparisonService = new ComparisonService(_context);

            // Create the Compare navigation button.
            _compareButton = new Button
            {
                Text = "Compare",
                Name = "btnCompare",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(0, 130),
                Size = new Size(SidebarPanel.Width, 59),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Cursor = Cursors.Hand
            };

            _compareButton.FlatAppearance.BorderSize = 0;
            SidebarPanel.Controls.Add(_compareButton);

            // Create the content area to the right of the sidebar.
            _contentPanel = new Panel
            {
                BackColor = Color.White
            };

            Controls.Add(_contentPanel);

            PositionContentPanel();

            button1.Click += (_, _) => ShowHomePage();
            _compareButton.Click += (_, _) => ShowComparePage();

            Resize += (_, _) => PositionContentPanel();
            FormClosed += (_, _) => _context.Dispose();

            ShowHomePage();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            if (_currentPage == "Home")
                LoadProducts();
        }

        private void PositionContentPanel()
        {
            if (_contentPanel == null || SidebarPanel == null)
                return;

            _contentPanel.Location = new Point(SidebarPanel.Width, 0);
            _contentPanel.Size = new Size(
                Math.Max(100, ClientSize.Width - SidebarPanel.Width),
                ClientSize.Height
            );

            _contentPanel.Anchor =
                AnchorStyles.Top |
                AnchorStyles.Bottom |
                AnchorStyles.Left |
                AnchorStyles.Right;

            _contentPanel.BringToFront();
            SidebarPanel.BringToFront();
        }

        // ---------------------------------------------------------
        // HOME PAGE
        // ---------------------------------------------------------

        private void ShowHomePage()
        {
            _currentPage = "Home";
            _contentPanel.Controls.Clear();

            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 155
            };

            var titleLabel = new Label
            {
                Text = "Hardware Forge | Products",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 0)
            };

            var searchLabel = new Label
            {
                Text = "Search",
                AutoSize = true,
                Location = new Point(3, 55)
            };

            _searchBox = new TextBox
            {
                Location = new Point(3, 78),
                Width = 220,
                Font = new Font("Segoe UI", 10)
            };

            var categoryLabel = new Label
            {
                Text = "Category",
                AutoSize = true,
                Location = new Point(240, 55)
            };

            _categoryBox = new ComboBox
            {
                Location = new Point(240, 78),
                Width = 165,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };

            _categoryBox.Items.AddRange(new object[]
            {
                "All Products",
                "CPU",
                "GPU",
                "Motherboard",
                "RAM",
                "SSD",
                "Monitor"
            });

            _categoryBox.SelectedIndex = 0;

            var sortLabel = new Label
            {
                Text = "Sort by price",
                AutoSize = true,
                Location = new Point(425, 55)
            };

            _sortBox = new ComboBox
            {
                Location = new Point(425, 78),
                Width = 175,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };

            _sortBox.Items.AddRange(new object[]
            {
                "Price: Low to High",
                "Price: High to Low"
            });

            _sortBox.SelectedIndex = 0;

            var refreshButton = new Button
            {
                Text = "Refresh",
                Location = new Point(620, 76),
                Size = new Size(110, 32)
            };

            _productsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10)
            };

            _statusLabel = new Label
            {
                Text = "Loading products...",
                Dock = DockStyle.Bottom,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft
            };

            topPanel.Controls.Add(titleLabel);
            topPanel.Controls.Add(searchLabel);
            topPanel.Controls.Add(_searchBox);
            topPanel.Controls.Add(categoryLabel);
            topPanel.Controls.Add(_categoryBox);
            topPanel.Controls.Add(sortLabel);
            topPanel.Controls.Add(_sortBox);
            topPanel.Controls.Add(refreshButton);

            _contentPanel.Controls.Add(_productsGrid);
            _contentPanel.Controls.Add(_statusLabel);
            _contentPanel.Controls.Add(topPanel);

            refreshButton.Click += (_, _) => LoadProducts();
            _searchBox.TextChanged += (_, _) => LoadProducts();
            _categoryBox.SelectedIndexChanged += (_, _) => LoadProducts();
            _sortBox.SelectedIndexChanged += (_, _) => LoadProducts();

            LoadProducts();
        }

        private void LoadProducts()
        {
            if (_currentPage != "Home" ||
                _productsGrid == null ||
                _categoryBox == null ||
                _sortBox == null ||
                _searchBox == null)
            {
                return;
            }

            try
            {
                string category =
                    _categoryBox.SelectedItem?.ToString() ?? "All Products";

                string search = _searchBox.Text.Trim();

                List<Product> products = category == "All Products"
                    ? _productService.GetAllProducts()
                    : _productService.GetProductsByCategory(category);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    products = products.Where(p =>
                        ContainsText(p.Name, search) ||
                        ContainsText(p.Brand, search) ||
                        ContainsText(p.ProductId, search) ||
                        ContainsText(GetSpecifications(p), search) ||
                        ContainsText(GetFallbackName(p), search)
                    ).ToList();
                }

                products = _sortBox.SelectedIndex == 1
                    ? products.OrderByDescending(p => p.Price).ToList()
                    : products.OrderBy(p => p.Price).ToList();

                _productsGrid.Columns.Clear();

                AddHomeColumn(nameof(ProductRow.ProductId), "Product ID", 100);
                AddHomeColumn(nameof(ProductRow.Name), "Product", 160);
                AddHomeColumn(nameof(ProductRow.Brand), "Brand", 85);

                if (category == "All Products")
                {
                    AddHomeColumn(nameof(ProductRow.Socket), "Socket", 80);
                    AddHomeColumn(nameof(ProductRow.Capacity), "Capacity", 80);
                    AddHomeColumn(nameof(ProductRow.Resolution), "Resolution", 90);
                    AddHomeColumn(nameof(ProductRow.Benchmark), "Benchmark", 90);
                    AddHomeColumn(nameof(ProductRow.RefreshRate), "Refresh Rate", 90);
                }
                else
                {
                    switch (category)
                    {
                        case "CPU":
                            AddHomeColumn(nameof(ProductRow.Socket), "Socket", 100);
                            AddHomeColumn(nameof(ProductRow.Benchmark), "CPU Benchmark", 110);
                            break;

                        case "GPU":
                            AddHomeColumn(nameof(ProductRow.Benchmark), "GPU Benchmark", 110);
                            break;

                        case "Motherboard":
                            AddHomeColumn(nameof(ProductRow.Socket), "Socket", 100);
                            break;

                        case "RAM":
                        case "SSD":
                            AddHomeColumn(nameof(ProductRow.Capacity), "Capacity", 100);
                            break;

                        case "Monitor":
                            AddHomeColumn(nameof(ProductRow.Resolution), "Resolution", 100);
                            AddHomeColumn(nameof(ProductRow.RefreshRate), "Refresh Rate", 110);
                            break;
                    }
                }

                _productsGrid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = nameof(ProductRow.Price),
                    HeaderText = "Price",
                    FillWeight = 90,
                    DefaultCellStyle = new DataGridViewCellStyle
                    {
                        Format = "N2"
                    }
                });

                var rows = products.Select(p => new ProductRow
                {
                    ProductId = p.ProductId,
                    Name = string.IsNullOrWhiteSpace(p.Name)
                        ? GetFallbackName(p)
                        : p.Name!,
                    Brand = string.IsNullOrWhiteSpace(p.Brand) ? "-" : p.Brand!,
                    Socket = GetSocket(p),
                    Capacity = GetCapacity(p),
                    Resolution = GetResolution(p),
                    Benchmark = GetBenchmark(p),
                    RefreshRate = GetRefreshRate(p),
                    Price = p.Price
                }).ToList();

                _productsGrid.DataSource = null;
                _productsGrid.DataSource = rows;

                _statusLabel.Text = $"Products found: {rows.Count}";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Could not load products.";

                MessageBox.Show(
                    "Failed to load products.\n\n" + ex.Message,
                    "Hardware Forge",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void AddHomeColumn(
            string propertyName,
            string header,
            float fillWeight)
        {
            _productsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = header,
                FillWeight = fillWeight
            });
        }

        // ---------------------------------------------------------
        // COMPARE PAGE
        // ---------------------------------------------------------

        private void ShowComparePage()
        {
            _currentPage = "Compare";
            _contentPanel.Controls.Clear();

            var title = new Label
            {
                Text = "Compare Products",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(25, 20)
            };

            var description = new Label
            {
                Text = "Select a category and choose two products to compare.",
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(28, 65)
            };

            var categoryLabel = new Label
            {
                Text = "Category",
                AutoSize = true,
                Location = new Point(28, 115)
            };

            _compareCategoryBox = new ComboBox
            {
                Location = new Point(28, 140),
                Width = 190,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            _compareCategoryBox.Items.AddRange(new object[]
            {
                "CPU",
                "GPU",
                "Motherboard",
                "RAM",
                "SSD",
                "Monitor"
            });

            _compareCategoryBox.SelectedIndex = 0;

            var firstLabel = new Label
            {
                Text = "Product A",
                AutoSize = true,
                Location = new Point(245, 115)
            };

            _firstProductBox = new ComboBox
            {
                Location = new Point(245, 140),
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var secondLabel = new Label
            {
                Text = "Product B",
                AutoSize = true,
                Location = new Point(530, 115)
            };

            _secondProductBox = new ComboBox
            {
                Location = new Point(530, 140),
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var compareButton = new Button
            {
                Text = "Compare",
                Location = new Point(810, 138),
                Size = new Size(120, 32),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            _comparisonGrid = new DataGridView
            {
                Location = new Point(28, 200),
                Size = new Size(900, 350),
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Bottom |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            _comparisonGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(ComparisonRow.Attribute),
                HeaderText = "Attribute",
                FillWeight = 100
            });

            _comparisonGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(ComparisonRow.ProductA),
                HeaderText = "Product A",
                FillWeight = 130
            });

            _comparisonGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(ComparisonRow.ProductB),
                HeaderText = "Product B",
                FillWeight = 130
            });

            _comparisonStatus = new Label
            {
                Text = "Choose two products to begin.",
                Location = new Point(28, 170),
                AutoSize = true
            };

            _contentPanel.Controls.Add(title);
            _contentPanel.Controls.Add(description);
            _contentPanel.Controls.Add(categoryLabel);
            _contentPanel.Controls.Add(_compareCategoryBox);
            _contentPanel.Controls.Add(firstLabel);
            _contentPanel.Controls.Add(_firstProductBox);
            _contentPanel.Controls.Add(secondLabel);
            _contentPanel.Controls.Add(_secondProductBox);
            _contentPanel.Controls.Add(compareButton);
            _contentPanel.Controls.Add(_comparisonStatus);
            _contentPanel.Controls.Add(_comparisonGrid);

            _compareCategoryBox.SelectedIndexChanged += (_, _) =>
                LoadComparisonProducts();

            compareButton.Click += (_, _) => CompareSelectedProducts();

            _firstProductBox.SelectedIndexChanged += (_, _) =>
                UpdateComparisonHeaders();

            _secondProductBox.SelectedIndexChanged += (_, _) =>
                UpdateComparisonHeaders();

            LoadComparisonProducts();
        }

        private void LoadComparisonProducts()
        {
            try
            {
                string category =
                    _compareCategoryBox.SelectedItem?.ToString() ?? "CPU";

                List<Product> products =
                    _productService.GetProductsByCategory(category);

                var options = products.Select(p => new ProductOption
                {
                    Product = p,
                    Label = $"{GetFallbackNameOrActual(p)} — {p.Price:N2}"
                }).ToList();

                _firstProductBox.DataSource = null;
                _secondProductBox.DataSource = null;

                _firstProductBox.DisplayMember = nameof(ProductOption.Label);
                _secondProductBox.DisplayMember = nameof(ProductOption.Label);

                _firstProductBox.DataSource = options.ToList();
                _secondProductBox.DataSource = options.ToList();

                if (options.Count > 1)
                {
                    _firstProductBox.SelectedIndex = 0;
                    _secondProductBox.SelectedIndex = 1;
                }
                else if (options.Count == 1)
                {
                    _firstProductBox.SelectedIndex = 0;
                    _secondProductBox.SelectedIndex = 0;
                }

                _comparisonGrid.DataSource = null;

                _comparisonStatus.Text = options.Count >= 2
                    ? $"Found {options.Count} products in {category}."
                    : "Not enough products in this category to compare two different items.";

                UpdateComparisonHeaders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not load comparison products.\n\n" + ex.Message,
                    "Hardware Forge",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void CompareSelectedProducts()
        {
            if (_firstProductBox.SelectedItem is not ProductOption first ||
                _secondProductBox.SelectedItem is not ProductOption second)
            {
                MessageBox.Show(
                    "Please select two products first.",
                    "Compare Products",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (first.Product.ProductId == second.Product.ProductId)
            {
                MessageBox.Show(
                    "Please select two different products.",
                    "Compare Products",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            // CPU comparisons must use ComparisonService so benchmark ranking
            // and performance-per-price are calculated consistently.
            if (first.Product is Cpu && second.Product is Cpu)
            {
                var results = _comparisonService.CompareCpus(new[]
                {
                    first.Product.ProductId,
                    second.Product.ProductId
                });

                var firstResult = results.FirstOrDefault(
                    result => result.ProductId == first.Product.ProductId);
                var secondResult = results.FirstOrDefault(
                    result => result.ProductId == second.Product.ProductId);

                if (firstResult == null || secondResult == null)
                {
                    MessageBox.Show(
                        "Could not find both CPUs in the comparison service.",
                        "Compare Products",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                ShowBenchmarkComparison(
                    "CPU Benchmark",
                    firstResult.ProductId,
                    secondResult.ProductId,
                    firstResult.Name,
                    secondResult.Name,
                    firstResult.Brand,
                    secondResult.Brand,
                    firstResult.BenchmarkScore,
                    secondResult.BenchmarkScore,
                    firstResult.Price,
                    secondResult.Price,
                    firstResult.PerformancePerDollar,
                    secondResult.PerformancePerDollar,
                    "Socket",
                    ((Cpu)first.Product).Socket,
                    ((Cpu)second.Product).Socket);

                return;
            }

            // GPU comparisons use their own benchmark scale.
            if (first.Product is Gpu && second.Product is Gpu)
            {
                var results = _comparisonService.CompareGpus(new[]
                {
                    first.Product.ProductId,
                    second.Product.ProductId
                });

                var firstResult = results.FirstOrDefault(
                    result => result.ProductId == first.Product.ProductId);
                var secondResult = results.FirstOrDefault(
                    result => result.ProductId == second.Product.ProductId);

                if (firstResult == null || secondResult == null)
                {
                    MessageBox.Show(
                        "Could not find both GPUs in the comparison service.",
                        "Compare Products",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                ShowBenchmarkComparison(
                    "GPU Benchmark",
                    firstResult.ProductId,
                    secondResult.ProductId,
                    firstResult.Name,
                    secondResult.Name,
                    firstResult.Brand,
                    secondResult.Brand,
                    firstResult.BenchmarkScore,
                    secondResult.BenchmarkScore,
                    firstResult.Price,
                    secondResult.Price,
                    firstResult.PerformancePerDollar,
                    secondResult.PerformancePerDollar);

                return;
            }

            var rows = new List<ComparisonRow>
            {
                new() { Attribute = "Product ID", ProductA = first.Product.ProductId, ProductB = second.Product.ProductId },
                new() { Attribute = "Name", ProductA = GetFallbackNameOrActual(first.Product), ProductB = GetFallbackNameOrActual(second.Product) },
                new() { Attribute = "Brand", ProductA = first.Product.Brand ?? "-", ProductB = second.Product.Brand ?? "-" },
                new() { Attribute = "Price", ProductA = first.Product.Price.ToString("N2"), ProductB = second.Product.Price.ToString("N2") }
            };

            if (first.Product is Cpu firstCpu && second.Product is Cpu secondCpu)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "Socket",
                    ProductA = firstCpu.Socket,
                    ProductB = secondCpu.Socket
                });

                rows.Add(new ComparisonRow
                {
                    Attribute = "CPU Benchmark",
                    ProductA = firstCpu.CpuBenchmark.ToString("N0"),
                    ProductB = secondCpu.CpuBenchmark.ToString("N0")
                });
            }
            else if (first.Product is Gpu firstGpu && second.Product is Gpu secondGpu)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "GPU Benchmark",
                    ProductA = firstGpu.GpuBenchmark.ToString("N0"),
                    ProductB = secondGpu.GpuBenchmark.ToString("N0")
                });
            }
            else if (first.Product is Motherboard firstBoard &&
                     second.Product is Motherboard secondBoard)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "Socket",
                    ProductA = firstBoard.Socket,
                    ProductB = secondBoard.Socket
                });
            }
            else if (first.Product is Ram firstRam && second.Product is Ram secondRam)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "Capacity",
                    ProductA = firstRam.capacity,
                    ProductB = secondRam.capacity
                });
            }
            else if (first.Product is Ssd firstSsd && second.Product is Ssd secondSsd)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "Capacity",
                    ProductA = firstSsd.capacity,
                    ProductB = secondSsd.capacity
                });
            }
            else if (first.Product is HardwareForge.Models.Monitor firstMonitor &&
                     second.Product is HardwareForge.Models.Monitor secondMonitor)
            {
                rows.Add(new ComparisonRow
                {
                    Attribute = "Resolution",
                    ProductA = firstMonitor.Resolution,
                    ProductB = secondMonitor.Resolution
                });

                rows.Add(new ComparisonRow
                {
                    Attribute = "Refresh Rate",
                    ProductA = firstMonitor.RefreshRate,
                    ProductB = secondMonitor.RefreshRate
                });
            }

            _comparisonGrid.DataSource = rows;

            _comparisonStatus.Text =
                $"Comparing {GetFallbackNameOrActual(first.Product)} with {GetFallbackNameOrActual(second.Product)}.";
        }

        private void ShowBenchmarkComparison(
            string benchmarkLabel,
            string firstId,
            string secondId,
            string firstName,
            string secondName,
            string firstBrand,
            string secondBrand,
            int firstBenchmark,
            int secondBenchmark,
            decimal firstPrice,
            decimal secondPrice,
            decimal? firstPerformancePerPrice,
            decimal? secondPerformancePerPrice,
            string? extraAttribute = null,
            string? firstExtraValue = null,
            string? secondExtraValue = null)
        {
            var rows = new List<ComparisonRow>
            {
                new()
                {
                    Attribute = "Product ID",
                    ProductA = firstId,
                    ProductB = secondId
                },
                new()
                {
                    Attribute = "Name",
                    ProductA = firstName,
                    ProductB = secondName
                },
                new()
                {
                    Attribute = "Brand",
                    ProductA = firstBrand,
                    ProductB = secondBrand
                },
                new()
                {
                    Attribute = benchmarkLabel,
                    ProductA = firstBenchmark.ToString("N0"),
                    ProductB = secondBenchmark.ToString("N0")
                },
                new()
                {
                    Attribute = "Price",
                    ProductA = firstPrice.ToString("N2"),
                    ProductB = secondPrice.ToString("N2")
                },
                new()
                {
                    Attribute = "Benchmark / Price",
                    ProductA = firstPerformancePerPrice?.ToString("N2") ?? "N/A",
                    ProductB = secondPerformancePerPrice?.ToString("N2") ?? "N/A"
                },
                new()
                {
                    Attribute = "Performance Rank",
                    ProductA = firstBenchmark > secondBenchmark
                        ? "1st"
                        : firstBenchmark < secondBenchmark ? "2nd" : "Tie",
                    ProductB = secondBenchmark > firstBenchmark
                        ? "1st"
                        : secondBenchmark < firstBenchmark ? "2nd" : "Tie"
                }
            };

            if (!string.IsNullOrWhiteSpace(extraAttribute))
            {
                rows.Insert(3, new ComparisonRow
                {
                    Attribute = extraAttribute,
                    ProductA = firstExtraValue ?? "-",
                    ProductB = secondExtraValue ?? "-"
                });
            }

            _comparisonGrid.DataSource = null;
            _comparisonGrid.DataSource = rows;

            _comparisonStatus.Text =
                $"Comparison completed. Higher {benchmarkLabel} means stronger performance.";
        }

        private void UpdateComparisonHeaders()
        {
            if (_comparisonGrid == null ||
                _firstProductBox?.SelectedItem is not ProductOption first ||
                _secondProductBox?.SelectedItem is not ProductOption second)
            {
                return;
            }

            if (_comparisonGrid.Columns.Count >= 3)
            {
                _comparisonGrid.Columns[1].HeaderText =
                    GetFallbackNameOrActual(first.Product);

                _comparisonGrid.Columns[2].HeaderText =
                    GetFallbackNameOrActual(second.Product);
            }
        }

        // ---------------------------------------------------------
        // PRODUCT DETAILS
        // ---------------------------------------------------------

        private string GetFallbackNameOrActual(Product product)
        {
            return string.IsNullOrWhiteSpace(product.Name)
                ? GetFallbackName(product)
                : product.Name!;
        }

        private string GetFallbackName(Product product)
        {
            if (product is Ram ram)
                return $"RAM {ram.capacity}";

            if (product is Ssd ssd)
                return $"SSD {ssd.capacity}";

            if (product is HardwareForge.Models.Monitor monitor)
                return $"Monitor {monitor.Resolution} {monitor.RefreshRate}";

            if (product is Motherboard motherboard)
                return motherboard.Name ?? "Motherboard";

            return product.GetType().Name;
        }

        private string GetSocket(Product product)
        {
            if (product is Cpu cpu)
                return cpu.Socket ?? "-";

            if (product is Motherboard motherboard)
                return motherboard.Socket ?? "-";

            return "-";
        }

        private string GetCapacity(Product product)
        {
            if (product is Ram ram)
                return ram.capacity ?? "-";

            if (product is Ssd ssd)
                return ssd.capacity ?? "-";

            return "-";
        }

        private string GetResolution(Product product)
        {
            if (product is HardwareForge.Models.Monitor monitor)
                return monitor.Resolution ?? "-";

            return "-";
        }

        private string GetRefreshRate(Product product)
        {
            if (product is HardwareForge.Models.Monitor monitor)
                return monitor.RefreshRate ?? "-";

            return "-";
        }

        private string GetBenchmark(Product product)
        {
            if (product is Cpu cpu)
                return cpu.CpuBenchmark.ToString();

            if (product is Gpu gpu)
                return gpu.GpuBenchmark.ToString();

            return "-";
        }

        private string GetSpecifications(Product product)
        {
            return string.Join(" ", new[]
            {
                GetSocket(product),
                GetCapacity(product),
                GetResolution(product),
                GetRefreshRate(product),
                GetBenchmark(product)
            });
        }

        private static bool ContainsText(string? source, string search)
        {
            return source != null &&
                   source.Contains(search, StringComparison.OrdinalIgnoreCase);
        }

        private class ProductRow
        {
            public string ProductId { get; set; } = "";
            public string Name { get; set; } = "";
            public string Brand { get; set; } = "";
            public string Socket { get; set; } = "-";
            public string Capacity { get; set; } = "-";
            public string Resolution { get; set; } = "-";
            public string Benchmark { get; set; } = "-";
            public string RefreshRate { get; set; } = "-";
            public decimal Price { get; set; }
        }

        private class ProductOption
        {
            public Product Product { get; set; } = null!;
            public string Label { get; set; } = "";
        }

        private class ComparisonRow
        {
            public string Attribute { get; set; } = "";
            public string ProductA { get; set; } = "";
            public string ProductB { get; set; } = "";
        }
    }
}
