
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using ComboBox = System.Windows.Forms.ComboBox;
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
        private readonly BuildService _buildService;
        private readonly BuildReportService _buildReportService;
        private readonly CompatibilityService _compatibilityService;

        private Panel _contentPanel = null!;
        private TextBox _searchBox = null!;
        private ComboBox _categoryBox = null!;
        private ComboBox _sortBox = null!;
        private DataGridView _productsGrid = null!;
        private Label _statusLabel = null!;

        private AccordionControl _sidebarAccordion = null!;
        private PanelControl _headerPanel = null!;
        private LabelControl _headerTitleLabel = null!;
        private LabelControl _headerSubtitleLabel = null!;
        private ComboBox _compareCategoryBox = null!;
        private ComboBox _firstProductBox = null!;
        private ComboBox _secondProductBox = null!;
        private DataGridView _comparisonGrid = null!;
        private Label _comparisonStatus = null!;

        // My Builds page controls.
        private TextBox _buildNameBox = null!;
        private ComboBox _buildSelector = null!;
        private ComboBox _buildCategoryBox = null!;
        private ComboBox _buildProductBox = null!;
        private NumericUpDown _buildQuantity = null!;
        private DataGridView _buildComponentsGrid = null!;
        private Label _buildStatusLabel = null!;
        private Label _buildSubtotalLabel = null!;
        private Label _buildKdvLabel = null!;
        private Label _buildTotalLabel = null!;

        private string _currentPage = "Home";

        public MainForm()
        {
            InitializeComponent();

            _context = new AppDbContext();
            _productService = new ProductService(_context);
            _comparisonService = new ComparisonService(_context);
            _buildService = new BuildService(_context);
            _buildReportService = new BuildReportService(_context);
            _compatibilityService = new CompatibilityService(_context);

            InitializeSidebarNavigation();
            InitializeApplicationHeader();

            // Create the content area to the right of the sidebar.
            _contentPanel = new Panel
            {
                BackColor = Color.White
            };

            Controls.Add(_contentPanel);

            PositionContentPanel();

            Resize += (_, _) => PositionContentPanel();
            FormClosed += (_, _) => _context.Dispose();

            NavigateToPage("Home");
        }

        private void InitializeSidebarNavigation()
        {
            var navyBg = Color.FromArgb(20, 28, 46);
            var navyHover = Color.FromArgb(30, 41, 66);
            var blueAccent = Color.FromArgb(37, 99, 235);
            var textLight = Color.FromArgb(226, 232, 240);

            SidebarPanel.Controls.Remove(button1);
            SidebarPanel.BackColor = navyBg;
            SidebarPanel.Width = 250;

            var logoPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = navyBg
            };

            lblLogo.Parent = logoPanel;
            lblLogo.ForeColor = Color.White;
            lblLogo.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblLogo.Location = new Point(18, 18);

            var accentBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 3,
                BackColor = blueAccent
            };
            logoPanel.Controls.Add(accentBar);

            _sidebarAccordion = new AccordionControl
            {
                Dock = DockStyle.Fill,
                ViewType = AccordionControlViewType.Standard,
                ShowFilterControl = ShowFilterControl.Never,
                ScrollBarMode = ScrollBarMode.Auto,
                BackColor = navyBg,
                ForeColor = textLight,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            _sidebarAccordion.Appearance.Item.Normal.BackColor = navyBg;
            _sidebarAccordion.Appearance.Item.Normal.ForeColor = textLight;
            _sidebarAccordion.Appearance.Item.Normal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            _sidebarAccordion.Appearance.Item.Hovered.BackColor = navyHover;
            _sidebarAccordion.Appearance.Item.Hovered.ForeColor = Color.White;
            _sidebarAccordion.Appearance.Item.Pressed.BackColor = blueAccent;
            _sidebarAccordion.Appearance.Item.Pressed.ForeColor = Color.White;

            var navItems = new[] { "Home", "Compare", "My Builds", "AI Advisor" };
            foreach (var itemText in navItems)
            {
                var element = new AccordionControlElement
                {
                    Text = itemText,
                    Tag = itemText,
                    Style = ElementStyle.Item
                };
                _sidebarAccordion.Elements.Add(element);
            }

            _sidebarAccordion.ElementClick += (_, e) =>
            {
                if (e.Element?.Tag is string pageName)
                {
                    NavigateToPage(pageName);
                }
            };

            SidebarPanel.Controls.Add(_sidebarAccordion);
            SidebarPanel.Controls.Add(logoPanel);
        }

        private void InitializeApplicationHeader()
        {
            _headerPanel = new PanelControl
            {
                Height = 56,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                Appearance = { BackColor = Color.FromArgb(248, 250, 252) }
            };

            _headerTitleLabel = new LabelControl
            {
                Text = "Home",
                Location = new Point(20, 10),
                Appearance =
                {
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 28, 46)
                }
            };

            _headerSubtitleLabel = new LabelControl
            {
                Text = "Hardware Forge — PC Builder, Compatibility & AI Advisor",
                Location = new Point(20, 34),
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5F),
                    ForeColor = Color.FromArgb(100, 116, 139)
                }
            };

            var headerBorder = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = Color.FromArgb(37, 99, 235)
            };

            _headerPanel.Controls.Add(_headerTitleLabel);
            _headerPanel.Controls.Add(_headerSubtitleLabel);
            _headerPanel.Controls.Add(headerBorder);
            Controls.Add(_headerPanel);
        }

        private void NavigateToPage(string pageName)
        {
            if (_headerTitleLabel != null)
            {
                _headerTitleLabel.Text = pageName;
            }

            switch (pageName)
            {
                case "Home":
                    ShowHomePage();
                    break;
                case "Compare":
                    ShowComparePage();
                    break;
                case "My Builds":
                    ShowBuildsPage();
                    break;
                case "AI Advisor":
                    ShowAIAdvisorPage();
                    break;
            }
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

            int headerHeight = _headerPanel?.Height ?? 0;
            int contentWidth = Math.Max(100, ClientSize.Width - SidebarPanel.Width);

            if (_headerPanel != null)
            {
                _headerPanel.Location = new Point(SidebarPanel.Width, 0);
                _headerPanel.Size = new Size(contentWidth, headerHeight);
                _headerPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                _headerPanel.BringToFront();
            }

            _contentPanel.Location = new Point(SidebarPanel.Width, headerHeight);
            _contentPanel.Size = new Size(
                contentWidth,
                Math.Max(100, ClientSize.Height - headerHeight)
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
            _contentPanel.AutoScroll = false;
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
            _contentPanel.AutoScroll = false;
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
        // MY BUILDS PAGE
        // ---------------------------------------------------------

        private void ShowBuildsPage()
        {
            _currentPage = "My Builds";
            _contentPanel.Controls.Clear();
            _contentPanel.AutoScroll = true;

            var title = new Label
            {
                Text = "My Builds",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(25, 18)
            };

            var description = new Label
            {
                Text = "Create a PC build, select its components and review the final price including 20% KDV.",
                Font = new Font("Segoe UI", 9.5F),
                AutoSize = true,
                Location = new Point(28, 62)
            };

            var newBuildLabel = new Label
            {
                Text = "New build name",
                AutoSize = true,
                Location = new Point(28, 97)
            };

            _buildNameBox = new TextBox
            {
                Location = new Point(28, 120),
                Width = 195,
                Font = new Font("Segoe UI", 10)
            };

            var createButton = new Button
            {
                Text = "Create Build",
                Location = new Point(233, 118),
                Size = new Size(125, 32)
            };

            var savedBuildLabel = new Label
            {
                Text = "Saved builds",
                AutoSize = true,
                Location = new Point(385, 97)
            };

            _buildSelector = new ComboBox
            {
                Location = new Point(385, 120),
                Width = 250,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };

            var renameButton = new Button
            {
                Text = "Rename",
                Location = new Point(650, 118),
                Size = new Size(95, 32)
            };

            var deleteBuildButton = new Button
            {
                Text = "Delete Build",
                Location = new Point(755, 118),
                Size = new Size(115, 32)
            };

            var categoryLabel = new Label
            {
                Text = "Component category",
                AutoSize = true,
                Location = new Point(28, 166)
            };

            _buildCategoryBox = new ComboBox
            {
                Location = new Point(28, 189),
                Width = 165,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };
            _buildCategoryBox.Items.AddRange(new object[]
            {
                "CPU", "GPU", "Motherboard", "RAM", "SSD", "Monitor"
            });
            _buildCategoryBox.SelectedIndex = 0;

            var productLabel = new Label
            {
                Text = "Product",
                AutoSize = true,
                Location = new Point(210, 166)
            };

            _buildProductBox = new ComboBox
            {
                Location = new Point(210, 189),
                Width = 325,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };

            var quantityLabel = new Label
            {
                Text = "Quantity",
                AutoSize = true,
                Location = new Point(550, 166)
            };

            _buildQuantity = new NumericUpDown
            {
                Location = new Point(550, 189),
                Width = 75,
                Minimum = 1,
                Maximum = 999,
                Value = 1,
                Font = new Font("Segoe UI", 10)
            };

            var addProductButton = new Button
            {
                Text = "Add Product",
                Location = new Point(645, 187),
                Size = new Size(125, 32),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            var componentsTitle = new Label
            {
                Text = "Build Components",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(28, 238)
            };

            var updateQuantityButton = new Button
            {
                Text = "Update Quantity",
                Location = new Point(220, 234),
                Size = new Size(125, 30)
            };

            var replaceButton = new Button
            {
                Text = "Replace Selected",
                Location = new Point(355, 234),
                Size = new Size(135, 30)
            };

            var removeButton = new Button
            {
                Text = "Remove Selected",
                Location = new Point(500, 234),
                Size = new Size(135, 30)
            };

            _buildComponentsGrid = new DataGridView
            {
                Location = new Point(28, 290),
                Size = new Size(Math.Max(700, _contentPanel.ClientSize.Width - 56),
                    Math.Max(220, _contentPanel.ClientSize.Height - 420)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F)
            };

            _buildStatusLabel = new Label
            {
                Text = "Create a build or select one of your saved builds.",
                AutoSize = true,
                Location = new Point(28, 267),
                ForeColor = Color.DimGray
            };

            _buildSubtotalLabel = CreateBuildSummaryLabel("Subtotal: 0.00 TL", 28);
            _buildKdvLabel = CreateBuildSummaryLabel("KDV (20%): 0.00 TL", 300);
            _buildTotalLabel = CreateBuildSummaryLabel("Total: 0.00 TL", 570);

            // Keep the summary at the bottom when the form is resized.
            int summaryY = Math.Max(600, _contentPanel.ClientSize.Height - 78);
            _buildSubtotalLabel.Location = new Point(28, summaryY);
            _buildKdvLabel.Location = new Point(300, summaryY);
            _buildTotalLabel.Location = new Point(570, summaryY);
            _buildSubtotalLabel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _buildKdvLabel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _buildTotalLabel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;

            _contentPanel.Controls.Add(title);
            _contentPanel.Controls.Add(description);
            _contentPanel.Controls.Add(newBuildLabel);
            _contentPanel.Controls.Add(_buildNameBox);
            _contentPanel.Controls.Add(createButton);
            _contentPanel.Controls.Add(savedBuildLabel);
            _contentPanel.Controls.Add(_buildSelector);
            _contentPanel.Controls.Add(renameButton);
            _contentPanel.Controls.Add(deleteBuildButton);
            _contentPanel.Controls.Add(categoryLabel);
            _contentPanel.Controls.Add(_buildCategoryBox);
            _contentPanel.Controls.Add(productLabel);
            _contentPanel.Controls.Add(_buildProductBox);
            _contentPanel.Controls.Add(quantityLabel);
            _contentPanel.Controls.Add(_buildQuantity);
            _contentPanel.Controls.Add(addProductButton);
            _contentPanel.Controls.Add(componentsTitle);
            _contentPanel.Controls.Add(updateQuantityButton);
            _contentPanel.Controls.Add(replaceButton);
            _contentPanel.Controls.Add(removeButton);
            _contentPanel.Controls.Add(_buildComponentsGrid);
            _contentPanel.Controls.Add(_buildStatusLabel);
            _contentPanel.Controls.Add(_buildSubtotalLabel);
            _contentPanel.Controls.Add(_buildKdvLabel);
            _contentPanel.Controls.Add(_buildTotalLabel);

            createButton.Click += (_, _) => CreateNewBuild();
            renameButton.Click += (_, _) => RenameSelectedBuild();
            deleteBuildButton.Click += (_, _) => DeleteSelectedBuild();
            addProductButton.Click += (_, _) => AddSelectedProductToBuild();
            updateQuantityButton.Click += (_, _) => UpdateSelectedComponentQuantity();
            removeButton.Click += (_, _) => RemoveSelectedComponent();
            replaceButton.Click += (_, _) => ReplaceSelectedComponent();

            _buildSelector.SelectedIndexChanged += (_, _) => RefreshSelectedBuild();
            _buildCategoryBox.SelectedIndexChanged += (_, _) => LoadBuildProducts();
            _buildComponentsGrid.SelectionChanged += (_, _) => UpdateQuantityFromSelectedRow();

            LoadBuildProducts();
            LoadBuilds();
        }

        private Label CreateBuildSummaryLabel(string text, int x)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(x, 600)
            };
        }

        private void LoadBuilds(int? selectedBuildId = null)
        {
            if (_buildSelector == null)
                return;

            var builds = _buildService.GetAllBuilds();
            var options = builds.Select(build => new BuildOption
            {
                Id = build.Id,
                Label = $"{build.Name} (#{build.Id})"
            }).ToList();

            _buildSelector.DataSource = null;
            _buildSelector.DisplayMember = nameof(BuildOption.Label);
            _buildSelector.DataSource = options;

            if (options.Count == 0)
            {
                RefreshSelectedBuild();
                return;
            }

            int index = selectedBuildId.HasValue
                ? options.FindIndex(option => option.Id == selectedBuildId.Value)
                : 0;

            _buildSelector.SelectedIndex = index >= 0 ? index : 0;
            RefreshSelectedBuild();
        }

        private int? GetSelectedBuildId()
        {
            return _buildSelector?.SelectedItem is BuildOption option
                ? option.Id
                : null;
        }

        private void RefreshSelectedBuild()
        {
            if (_currentPage != "My Builds" || _buildComponentsGrid == null)
                return;

            int? buildId = GetSelectedBuildId();
            if (!buildId.HasValue)
            {
                _buildComponentsGrid.DataSource = null;
                _buildSubtotalLabel.Text = "Subtotal: 0.00 TL";
                _buildKdvLabel.Text = "KDV (20%): 0.00 TL";
                _buildTotalLabel.Text = "Total: 0.00 TL";
                _buildStatusLabel.Text = "No saved builds yet. Create your first build above.";
                return;
            }

            try
            {
                var components = _buildService.GetComponents(buildId.Value);
                var products = _productService.GetAllProducts()
                    .ToDictionary(product => product.ProductId);

                var rows = new List<BuildComponentRow>();
                foreach (var component in components)
                {
                    if (!products.TryGetValue(component.ProductId, out var product))
                    {
                        throw new InvalidOperationException(
                            $"Product not found: {component.ProductId}");
                    }

                    int? benchmark = product is Cpu cpu
                        ? cpu.CpuBenchmark
                        : product is Gpu gpu
                            ? gpu.GpuBenchmark
                            : null;

                    rows.Add(new BuildComponentRow
                    {
                        ComponentId = component.Id,
                        ProductId = product.ProductId,
                        Category = GetProductCategory(product),
                        Name = GetFallbackNameOrActual(product),
                        Brand = string.IsNullOrWhiteSpace(product.Brand) ? "-" : product.Brand!,
                        BenchmarkScore = benchmark,
                        Quantity = component.Quantity,
                        UnitPrice = product.Price,
                        LineTotal = product.Price * component.Quantity
                    });
                }

                _buildComponentsGrid.DataSource = null;
                _buildComponentsGrid.DataSource = rows;

                if (_buildComponentsGrid.Columns[nameof(BuildComponentRow.ComponentId)] != null)
                    _buildComponentsGrid.Columns[nameof(BuildComponentRow.ComponentId)].Visible = false;

                if (_buildComponentsGrid.Columns[nameof(BuildComponentRow.ProductId)] != null)
                    _buildComponentsGrid.Columns[nameof(BuildComponentRow.ProductId)].HeaderText = "Product ID";
                if (_buildComponentsGrid.Columns[nameof(BuildComponentRow.BenchmarkScore)] != null)
                    _buildComponentsGrid.Columns[nameof(BuildComponentRow.BenchmarkScore)].HeaderText = "Benchmark";
                if (_buildComponentsGrid.Columns[nameof(BuildComponentRow.UnitPrice)] != null)
                    _buildComponentsGrid.Columns[nameof(BuildComponentRow.UnitPrice)].DefaultCellStyle.Format = "N2";
                if (_buildComponentsGrid.Columns[nameof(BuildComponentRow.LineTotal)] != null)
                    _buildComponentsGrid.Columns[nameof(BuildComponentRow.LineTotal)].DefaultCellStyle.Format = "N2";

                var report = _buildReportService.GetReport(buildId.Value);
                _buildSubtotalLabel.Text = $"Subtotal: {report.Subtotal:N2} TL";
                _buildKdvLabel.Text = $"KDV ({report.KdvRate:P0}): {report.KdvAmount:N2} TL";
                _buildTotalLabel.Text = $"Total: {report.Total:N2} TL";

                _buildStatusLabel.Text = rows.Count == 0
                    ? "This build is empty. Select products above to add components."
                    : $"{report.BuildName}: {rows.Count} component type(s) saved.";
            }
            catch (Exception ex)
            {
                _buildStatusLabel.Text = "Could not load this build.";
                MessageBox.Show(
                    "Failed to load build details.\n\n" + ex.Message,
                    "Hardware Forge - My Builds",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadBuildProducts()
        {
            if (_buildCategoryBox == null || _buildProductBox == null)
                return;

            string category = _buildCategoryBox.SelectedItem?.ToString() ?? "CPU";
            var options = _productService.GetProductsByCategory(category)
                .Select(product => new ProductOption
                {
                    Product = product,
                    Label = $"{GetFallbackNameOrActual(product)} — {product.Price:N2} TL"
                })
                .ToList();

            _buildProductBox.DataSource = null;
            _buildProductBox.DisplayMember = nameof(ProductOption.Label);
            _buildProductBox.DataSource = options;
        }

        private void CreateNewBuild()
        {
            try
            {
                var build = _buildService.CreateBuild(_buildNameBox.Text);
                _buildNameBox.Clear();
                LoadBuilds(build.Id);
                _buildStatusLabel.Text = $"Build '{build.Name}' created successfully.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Create Build",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void RenameSelectedBuild()
        {
            int? buildId = GetSelectedBuildId();
            if (!buildId.HasValue)
            {
                MessageBox.Show("Select a build first.", "Rename Build",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string newName = _buildNameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show("Enter the new name in the New build name box.",
                    "Rename Build", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                if (_buildService.RenameBuild(buildId.Value, newName))
                {
                    LoadBuilds(buildId.Value);
                    _buildNameBox.Clear();
                    _buildStatusLabel.Text = "Build renamed successfully.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Rename Build",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DeleteSelectedBuild()
        {
            int? buildId = GetSelectedBuildId();
            if (!buildId.HasValue)
            {
                MessageBox.Show("Select a build first.", "Delete Build",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var answer = MessageBox.Show(
                "Delete this build and all its saved components?",
                "Delete Build",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            try
            {
                _buildService.DeleteBuild(buildId.Value);
                LoadBuilds();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Delete Build",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddSelectedProductToBuild()
        {
            int? buildId = GetSelectedBuildId();
            if (!buildId.HasValue)
            {
                MessageBox.Show("Create or select a build first.", "Add Product",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_buildProductBox.SelectedItem is not ProductOption option)
            {
                MessageBox.Show("Select a product first.", "Add Product",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                EnsureBuildCompatibility(buildId.Value, option.Product, null);
                _buildService.AddComponent(
                    buildId.Value,
                    option.Product.ProductId,
                    Convert.ToInt32(_buildQuantity.Value));

                RefreshSelectedBuild();
                _buildStatusLabel.Text = $"Added {GetFallbackNameOrActual(option.Product)} to the build.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Cannot Add Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private BuildComponentRow? GetSelectedBuildComponent()
        {
            return _buildComponentsGrid?.CurrentRow?.DataBoundItem as BuildComponentRow;
        }

        private void UpdateQuantityFromSelectedRow()
        {
            var row = GetSelectedBuildComponent();
            if (row == null || _buildQuantity == null)
                return;

            decimal quantity = Math.Min(_buildQuantity.Maximum,
                Math.Max(_buildQuantity.Minimum, row.Quantity));
            _buildQuantity.Value = quantity;
        }

        private void UpdateSelectedComponentQuantity()
        {
            int? buildId = GetSelectedBuildId();
            var row = GetSelectedBuildComponent();
            if (!buildId.HasValue || row == null)
            {
                MessageBox.Show("Select a component in the table first.", "Update Quantity",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _buildService.UpdateComponentQuantity(
                    buildId.Value, row.ComponentId, Convert.ToInt32(_buildQuantity.Value));
                RefreshSelectedBuild();
                _buildStatusLabel.Text = "Component quantity updated.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Update Quantity",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RemoveSelectedComponent()
        {
            int? buildId = GetSelectedBuildId();
            var row = GetSelectedBuildComponent();
            if (!buildId.HasValue || row == null)
            {
                MessageBox.Show("Select a component in the table first.", "Remove Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _buildService.RemoveComponent(buildId.Value, row.ComponentId);
                RefreshSelectedBuild();
                _buildStatusLabel.Text = "Component removed from the build.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Remove Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReplaceSelectedComponent()
        {
            int? buildId = GetSelectedBuildId();
            var row = GetSelectedBuildComponent();
            if (!buildId.HasValue || row == null)
            {
                MessageBox.Show("Select a component in the table first.", "Replace Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_buildProductBox.SelectedItem is not ProductOption option)
            {
                MessageBox.Show("Choose the replacement product above.", "Replace Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var oldProduct = _productService.GetProductById(row.ProductId);
                if (oldProduct == null)
                    throw new InvalidOperationException("The selected component product no longer exists.");

                if (!string.Equals(GetProductCategory(oldProduct), GetProductCategory(option.Product),
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Replacement must be from the same category as the selected component.");
                }

                EnsureBuildCompatibility(buildId.Value, option.Product, row.ComponentId);
                _buildService.ReplaceComponent(buildId.Value, row.ComponentId, option.Product.ProductId);
                RefreshSelectedBuild();
                _buildStatusLabel.Text = "Component replaced successfully.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Replace Component",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Check only the CPU <-> motherboard socket relationship.
        private void EnsureBuildCompatibility(
            int buildId,
            Product candidate,
            int? excludedComponentId)
        {
            var existingComponents = _buildService.GetComponents(buildId)
                .Where(component => !excludedComponentId.HasValue ||
                                    component.Id != excludedComponentId.Value)
                .ToList();

            var existingIds = existingComponents
                .Select(component => component.ProductId)
                .ToHashSet();

            var existingProducts = _productService.GetAllProducts()
                .Where(product => existingIds.Contains(product.ProductId))
                .ToList();

            if (candidate is Cpu candidateCpu)
            {
                foreach (var motherboard in existingProducts.OfType<Motherboard>())
                {
                    if (!_compatibilityService.AreCpuAndMotherboardCompatible(
                        candidateCpu.ProductId, motherboard.ProductId))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible CPU and motherboard sockets: {candidateCpu.Socket} / {motherboard.Socket}.");
                    }
                }
            }
            else if (candidate is Motherboard candidateMotherboard)
            {
                foreach (var cpu in existingProducts.OfType<Cpu>())
                {
                    if (!_compatibilityService.AreCpuAndMotherboardCompatible(
                        cpu.ProductId, candidateMotherboard.ProductId))
                    {
                        throw new InvalidOperationException(
                            $"Incompatible CPU and motherboard sockets: {cpu.Socket} / {candidateMotherboard.Socket}.");
                    }
                }
            }
        }

        private static string GetProductCategory(Product product)
        {
            return product switch
            {
                Cpu => "CPU",
                Gpu => "GPU",
                Motherboard => "Motherboard",
                Ram => "RAM",
                Ssd => "SSD",
                HardwareForge.Models.Monitor => "Monitor",
                _ => "Other"
            };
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

        private class BuildOption
        {
            public int Id { get; set; }
            public string Label { get; set; } = "";
        }

        private class BuildComponentRow
        {
            public int ComponentId { get; set; }
            public string ProductId { get; set; } = "";
            public string Category { get; set; } = "";
            public string Name { get; set; } = "";
            public string Brand { get; set; } = "";
            public int? BenchmarkScore { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal { get; set; }
        }

        private class ComparisonRow
        {
            public string Attribute { get; set; } = "";
            public string ProductA { get; set; } = "";
            public string ProductB { get; set; } = "";
        }
    }
}
