using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HardwareForge.Data;
using HardwareForge.Helpers;
using HardwareForge.Models;
using HardwareForge.Services;

namespace HardwareForge;

/// <summary>
/// Modern DevExpress-based application shell. The existing MainForm is retained
/// as a fallback; Program.cs launches this form after the redesign is enabled.
/// All business operations are delegated to the existing services.
/// </summary>
public sealed class ModernMainForm : XtraForm
{
    private readonly AppDbContext _context;
    private readonly ProductService _productService;
    private readonly ComparisonService _comparisonService;
    private readonly BuildService _buildService;
    private readonly BuildReportService _buildReportService;
    private readonly CompatibilityService _compatibilityService;

    private readonly Dictionary<string, Control> _pageCache = new(StringComparer.OrdinalIgnoreCase);
    private PanelControl _sidebar = null!;
    private PanelControl _contentColumn = null!;
    private PanelControl _pageHost = null!;
    private PanelControl _headerPanel = null!;
    private AccordionControl _navigation = null!;
    private LabelControl _pageTitle = null!;
    private LabelControl _pageSubtitle = null!;

    private string _currentPage = "Home";
    private string? _pendingCompareProductId;
    private string? _pendingCompareCategory;

    // Home controls and state.
    private TextEdit? _homeSearch;
    private ComboBoxEdit? _homeCategory;
    private ComboBoxEdit? _homeSort;
    private LabelControl? _homeCount;
    private FlowLayoutPanel? _homeCards;
    private PanelControl? _homeToolbar;
    private SimpleButton? _homeResetButton;

    // Compare controls and state.
    private ComboBoxEdit? _compareCategory;
    private LookUpEdit? _compareFirst;
    private LookUpEdit? _compareSecond;
    private XtraScrollableControl? _compareResults;
    private GridControl? _compareGrid;

    // My Builds controls and state.
    private LookUpEdit? _buildSelector;
    private TextEdit? _newBuildName;
    private ComboBoxEdit? _buildCategory;
    private LookUpEdit? _buildProduct;
    private SpinEdit? _buildQuantity;
    private GridControl? _buildGrid;
    private GridView? _buildGridView;
    private LabelControl? _buildSubtotal;
    private LabelControl? _buildKdv;
    private LabelControl? _buildTotal;
    private LabelControl? _buildCompatibility;

    // AI Advisor controls and state.
    private AIAdvisorService? _aiAdvisorService;
    private AIAdvisorResponse? _lastAdvisorResponse;
    private ComboBoxEdit? _aiLanguage;
    private SpinEdit? _aiBudget;
    private TextEdit? _aiUseCase;
    private MemoEdit? _aiMessageInput;
    private SimpleButton? _aiSendButton;
    private LabelControl? _aiLoadingLabel;
    private FlowLayoutPanel? _aiConversation;
    private FlowLayoutPanel? _aiRecommendations;

    public ModernMainForm()
    {
        ThemeManager.Initialize();

        Text = "Hardware Forge";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 700);
        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        BackColor = ThemeManager.PaleBlue;

        _context = new AppDbContext();
        _productService = new ProductService(_context);
        _comparisonService = new ComparisonService(_context);
        _buildService = new BuildService(_context);
        _buildReportService = new BuildReportService(_context);
        _compatibilityService = new CompatibilityService(_context);

        BuildApplicationShell();
        FormClosed += (_, _) => _context.Dispose();

        NavigateTo("Home");
    }

    private void BuildApplicationShell()
    {
        var root = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder
        };
        SetPanelBackColor(root, ThemeManager.PaleBlue);
        Controls.Add(root);

        _sidebar = new PanelControl
        {
            Dock = DockStyle.Left,
            Width = 236,
            BorderStyle = BorderStyles.NoBorder
        };
        SetPanelBackColor(_sidebar, ThemeManager.DeepBlue);

        var brandPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 100,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(18, 16, 12, 8)
        };
        SetPanelBackColor(brandPanel, ThemeManager.DeepBlue);
        brandPanel.Controls.Add(new LabelControl
        {
            Text = "HARDWARE FORGE",
            Location = new Point(18, 18),
            Size = new Size(210, 30),
            Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = ThemeManager.White }
        });
        brandPanel.Controls.Add(new LabelControl
        {
            Text = "PC BUILDER  •  HARDWARE HUB",
            Location = new Point(19, 52),
            Size = new Size(210, 18),
            Appearance = { Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), ForeColor = ThemeManager.SoftBlue }
        });

        _navigation = new AccordionControl
        {
            Dock = DockStyle.Fill,
            ViewType = AccordionControlViewType.Standard,
            ShowFilterControl = ShowFilterControl.Never,
            ScrollBarMode = ScrollBarMode.Auto,
            BorderStyle = BorderStyles.NoBorder,
            BackColor = ThemeManager.DeepBlue,
            ForeColor = ThemeManager.White
        };
        _navigation.Appearance.Item.Normal.BackColor = ThemeManager.DeepBlue;
        _navigation.Appearance.Item.Normal.ForeColor = ThemeManager.White;
        _navigation.Appearance.Item.Normal.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        _navigation.Appearance.Item.Hovered.BackColor = ThemeManager.AccentBlue;
        _navigation.Appearance.Item.Hovered.ForeColor = ThemeManager.White;
        _navigation.Appearance.Item.Pressed.BackColor = ThemeManager.SoftBlue;
        _navigation.Appearance.Item.Pressed.ForeColor = ThemeManager.DeepBlue;
        _navigation.Elements.Add(CreateNavigationItem("⌂   Home", "Home"));
        _navigation.Elements.Add(CreateNavigationItem("◈   Compare", "Compare"));
        _navigation.Elements.Add(CreateNavigationItem("▥   My Builds", "My Builds"));
        _navigation.Elements.Add(CreateNavigationItem("✦   AI Advisor", "AI Advisor"));
        _navigation.ElementClick += (_, e) =>
        {
            if (e.Element?.Tag is string pageName)
                NavigateTo(pageName);
        };

        var sidebarFooter = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 62,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 10, 14, 10)
        };
        SetPanelBackColor(sidebarFooter, ThemeManager.DeepBlue);
        var footerNote = new LabelControl
        {
            Text = "Hardware Forge  •  .NET 10",
            Dock = DockStyle.Bottom,
            Height = 22,
            Appearance = { Font = new Font("Segoe UI", 8F), ForeColor = ThemeManager.SoftBlue }
        };
        sidebarFooter.Controls.Add(footerNote);

        _sidebar.Controls.Add(_navigation);
        _sidebar.Controls.Add(sidebarFooter);
        _sidebar.Controls.Add(brandPanel);

        _contentColumn = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder
        };
        SetPanelBackColor(_contentColumn, ThemeManager.PaleBlue);

        _pageHost = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(18)
        };
        SetPanelBackColor(_pageHost, ThemeManager.PaleBlue);

        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 76,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(22, 10, 20, 8)
        };
        SetPanelBackColor(_headerPanel, ThemeManager.White);
        _pageTitle = new LabelControl
        {
            Text = "Home",
            Location = new Point(22, 11),
            Size = new Size(560, 30),
            Appearance = { Font = new Font("Segoe UI", 17F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        _pageSubtitle = new LabelControl
        {
            Text = "Explore components and find the right hardware for your system.",
            Location = new Point(23, 43),
            Size = new Size(760, 20),
            Appearance = { Font = new Font("Segoe UI", 8.7F), ForeColor = ThemeManager.MutedText }
        };
        _headerPanel.Controls.Add(_pageTitle);
        _headerPanel.Controls.Add(_pageSubtitle);

        _contentColumn.Controls.Add(_pageHost);
        _contentColumn.Controls.Add(_headerPanel);
        root.Controls.Add(_contentColumn);
        root.Controls.Add(_sidebar);
    }

    private static AccordionControlElement CreateNavigationItem(string caption, string pageName)
    {
        return new AccordionControlElement
        {
            Text = caption,
            Tag = pageName,
            Style = ElementStyle.Item,
            Expanded = true
        };
    }

    private void NavigateTo(string pageName)
    {
        _currentPage = pageName;
        _pageTitle.Text = pageName;
        _pageSubtitle.Text = pageName switch
        {
            "Home" => "Explore components and find the right hardware for your system.",
            "Compare" => "Compare specifications, performance and value before you choose.",
            "My Builds" => "Create, manage and review your saved PC configurations.",
            "AI Advisor" => "Describe your needs and get database-verified hardware recommendations.",
            _ => "Hardware Forge"
        };

        if (!_pageCache.TryGetValue(pageName, out Control? page))
        {
            page = pageName switch
            {
                "Home" => BuildHomePage(),
                "Compare" => BuildComparePage(),
                "My Builds" => BuildMyBuildsPage(),
                "AI Advisor" => BuildAiAdvisorPage(),
                _ => BuildHomePage()
            };
            _pageCache[pageName] = page;
        }

        _pageHost.Controls.Clear();
        page.Dock = DockStyle.Fill;
        _pageHost.Controls.Add(page);
        page.BringToFront();

        if (pageName == "My Builds")
        {
            RefreshBuildData();
        }
        else if (pageName == "Home")
        {
            RefreshHomeProducts();
        }
        else if (pageName == "Compare" && _pendingCompareProductId != null)
        {
            // The comparison page may already be cached with another category.
            // Switch its category before loading choices so the clicked product
            // is selected rather than silently falling back to the first item.
            string[] categories = { "CPU", "GPU", "Motherboard", "RAM", "SSD", "Monitor" };
            int requestedIndex = Array.FindIndex(categories, item =>
                string.Equals(item, _pendingCompareCategory, StringComparison.OrdinalIgnoreCase));
            if (requestedIndex >= 0 && _compareCategory != null && _compareCategory.SelectedIndex != requestedIndex)
                _compareCategory.SelectedIndex = requestedIndex; // SelectedIndexChanged loads the choices.
            else
                LoadCompareChoices();
        }
    }

    // ---------------------------------------------------------------------
    // HOME STORE - responsive category cards, icon-first product presentation
    // ---------------------------------------------------------------------

    private Control BuildHomePage()
    {
        var page = CreatePageSurface();
        SetPanelBackColor((PanelControl)page, ThemeManager.PaleBlue);

        _homeToolbar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 126,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(4, 4, 4, 8)
        };
        SetPanelBackColor(_homeToolbar, ThemeManager.White);

        var welcome = new LabelControl
        {
            Text = "Find your next upgrade",
            Location = new Point(8, 6),
            Size = new Size(520, 28),
            Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        var helper = new LabelControl
        {
            Text = "Browse verified products and prices from your local Hardware Forge catalog.",
            Location = new Point(9, 37),
            Size = new Size(650, 20),
            Appearance = { ForeColor = ThemeManager.MutedText }
        };

        _homeSearch = new TextEdit();
        _homeSearch.Properties.NullValuePrompt = "Search product, brand, ID or specification...";
        _homeCategory = CreateCombo(new[] { "All Products", "CPU", "GPU", "Motherboard", "RAM", "SSD", "Monitor" }, 0);
        _homeSort = CreateCombo(new[] { "Price: Low to High", "Price: High to Low" }, 0);
        _homeCount = new LabelControl
        {
            Text = "0 products",
            Size = new Size(100, 20),
            Appearance = { ForeColor = ThemeManager.MutedText, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) }
        };
        _homeResetButton = new SimpleButton
        {
            Text = "Reset",
            Size = new Size(76, 34),
            Appearance = { BackColor = ThemeManager.SoftBlue, ForeColor = ThemeManager.DeepBlue }
        };
        _homeToolbar.Controls.AddRange(new Control[]
        {
            welcome, helper, _homeSearch, _homeCategory, _homeSort, _homeCount, _homeResetButton
        });

        _homeCards = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(4, 10, 14, 18),
            BackColor = ThemeManager.PaleBlue
        };

        page.Controls.Add(_homeCards);
        page.Controls.Add(_homeToolbar);

        _homeSearch.EditValueChanged += (_, _) => RefreshHomeProducts();
        _homeCategory.SelectedIndexChanged += (_, _) => RefreshHomeProducts();
        _homeSort.SelectedIndexChanged += (_, _) => RefreshHomeProducts();
        _homeResetButton.Click += (_, _) =>
        {
            _homeSearch.EditValue = string.Empty;
            _homeCategory.SelectedIndex = 0;
            _homeSort.SelectedIndex = 0;
            RefreshHomeProducts();
        };
        _homeToolbar.Resize += (_, _) => LayoutHomeToolbar();
        LayoutHomeToolbar();

        RefreshHomeProducts();
        return page;
    }

    private void LayoutHomeToolbar()
    {
        if (_homeToolbar == null || _homeSearch == null || _homeCategory == null ||
            _homeSort == null || _homeCount == null || _homeResetButton == null)
            return;

        const int left = 8;
        const int gap = 10;
        const int categoryWidth = 148;
        const int sortWidth = 164;
        const int countWidth = 96;
        const int resetWidth = 76;
        int available = Math.Max(640, _homeToolbar.ClientSize.Width - left * 2);
        int searchWidth = Math.Max(190,
            available - categoryWidth - sortWidth - countWidth - resetWidth - (gap * 4));
        int x = left;
        _homeSearch.Location = new Point(x, 76);
        _homeSearch.Size = new Size(searchWidth, 34);
        x += searchWidth + gap;
        _homeCategory.Location = new Point(x, 76);
        _homeCategory.Size = new Size(categoryWidth, 34);
        x += categoryWidth + gap;
        _homeSort.Location = new Point(x, 76);
        _homeSort.Size = new Size(sortWidth, 34);
        x += sortWidth + gap;
        _homeCount.Location = new Point(x, 83);
        x += countWidth + gap;
        _homeResetButton.Location = new Point(x, 76);
    }

    private void RefreshHomeProducts()
    {
        if (_homeCards == null || _homeCategory == null || _homeSort == null || _homeSearch == null)
            return;

        try
        {
            string category = _homeCategory.Text;
            string search = _homeSearch.Text.Trim();
            List<Product> products = category == "All Products"
                ? _productService.GetAllProducts()
                : _productService.GetProductsByCategory(category);

            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p =>
                    Contains(p.Name, search) || Contains(p.Brand, search) ||
                    Contains(p.ProductId, search) || Contains(GetProductSpecifications(p), search) ||
                    Contains(GetProductName(p), search)).ToList();
            }

            products = _homeSort.SelectedIndex == 1
                ? products.OrderByDescending(p => p.Price).ToList()
                : products.OrderBy(p => p.Price).ToList();

            _homeCards.SuspendLayout();
            foreach (Control oldCard in _homeCards.Controls.Cast<Control>().ToList())
            {
                _homeCards.Controls.Remove(oldCard);
                oldCard.Dispose();
            }

            foreach (Product product in products)
                _homeCards.Controls.Add(CreateProductCard(product));

            _homeCards.ResumeLayout(performLayout: true);
            if (_homeCount != null)
                _homeCount.Text = $"{products.Count} products";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, $"Could not load products.\n\n{ex.Message}", "Hardware Forge",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Control CreateProductCard(Product product)
    {
        string category = GetProductCategory(product);
        var card = new PanelControl
        {
            Size = new Size(292, 254),
            Margin = new Padding(8),
            BorderStyle = BorderStyles.Simple
        };
        SetPanelBackColor(card, ThemeManager.White);

        var iconTile = new PanelControl
        {
            Location = new Point(16, 15),
            Size = new Size(56, 56),
            BorderStyle = BorderStyles.NoBorder
        };
        SetPanelBackColor(iconTile, ThemeManager.SoftBlue);
        iconTile.Controls.Add(new HardwareCategoryIcon(category) { Dock = DockStyle.Fill });

        var categoryLabel = new LabelControl
        {
            Text = category.ToUpperInvariant(),
            Location = new Point(84, 18),
            Size = new Size(180, 18),
            Appearance = { Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ThemeManager.AccentBlue }
        };
        var nameLabel = new LabelControl
        {
            Text = GetProductName(product),
            Location = new Point(18, 82),
            Size = new Size(254, 38),
            Appearance = { Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        var brandLabel = new LabelControl
        {
            Text = string.IsNullOrWhiteSpace(product.Brand) ? "Brand not specified" : product.Brand!,
            Location = new Point(19, 120),
            Size = new Size(250, 18),
            Appearance = { ForeColor = ThemeManager.MutedText, Font = new Font("Segoe UI", 8.5F) }
        };
        var specsLabel = new LabelControl
        {
            Text = GetProductSpecifications(product),
            Location = new Point(19, 145),
            Size = new Size(250, 30),
            Appearance = { ForeColor = ThemeManager.MutedText, Font = new Font("Segoe UI", 8F) }
        };
        var priceLabel = new LabelControl
        {
            Text = $"${product.Price:N2}",
            Location = new Point(18, 180),
            Size = new Size(180, 28),
            Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        var detailsButton = new SimpleButton
        {
            Text = "Details",
            Location = new Point(14, 216),
            Size = new Size(78, 28)
        };
        var compareButton = new SimpleButton
        {
            Text = "Compare",
            Location = new Point(101, 216),
            Size = new Size(82, 28),
            Appearance = { BackColor = ThemeManager.SoftBlue, ForeColor = ThemeManager.DeepBlue }
        };
        var addButton = new SimpleButton
        {
            Text = "Add to build",
            Location = new Point(192, 216),
            Size = new Size(86, 28)
        };
        detailsButton.Click += (_, _) => ShowProductDetails(product);
        compareButton.Click += (_, _) =>
        {
            _pendingCompareProductId = product.ProductId;
            _pendingCompareCategory = category;
            NavigateTo("Compare");
        };
        addButton.Click += (_, _) => AddProductToBuild(product);

        card.Controls.AddRange(new Control[]
        {
            iconTile, categoryLabel, nameLabel, brandLabel, specsLabel,
            priceLabel, detailsButton, compareButton, addButton
        });
        return card;
    }

    private void ShowProductDetails(Product product)
    {
        string details = $"{GetProductName(product)}\n\n" +
                         $"Category: {GetProductCategory(product)}\n" +
                         $"Brand: {product.Brand ?? "-"}\n" +
                         $"Product ID: {product.ProductId}\n" +
                         $"Specifications: {GetProductSpecifications(product)}\n" +
                         $"Price: ${product.Price:N2}";
        XtraMessageBox.Show(this, details, "Product details", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AddProductToBuild(Product product)
    {
        var builds = _buildService.GetAllBuilds();
        using var dialog = new XtraForm
        {
            Text = "Add product to My Builds",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Size = new Size(470, 250)
        };
        var title = new LabelControl { Text = $"Add {GetProductName(product)}", Location = new Point(22, 18), Size = new Size(410, 26), Appearance = { Font = new Font("Segoe UI", 12F, FontStyle.Bold) } };
        var buildLabel = new LabelControl { Text = "Select a build", Location = new Point(24, 58), Size = new Size(400, 20) };
        var selector = CreateCombo(new[] { "Create a new build" }.Concat(builds.Select(b => $"{b.Name}  (#{b.Id})")).ToArray(), 0);
        selector.Location = new Point(24, 82);
        selector.Size = new Size(400, 34);
        var newName = new TextEdit { Location = new Point(24, 127), Size = new Size(400, 32) };
        newName.Properties.NullValuePrompt = "New build name";
        var confirm = new SimpleButton { Text = "Add product", Location = new Point(224, 172), Size = new Size(125, 34) };
        var cancel = new SimpleButton { Text = "Cancel", Location = new Point(359, 172), Size = new Size(65, 34), DialogResult = DialogResult.Cancel };
        selector.SelectedIndexChanged += (_, _) => newName.Enabled = selector.SelectedIndex == 0;
        confirm.Click += (_, _) =>
        {
            try
            {
                Build target;
                if (selector.SelectedIndex == 0)
                {
                    if (string.IsNullOrWhiteSpace(newName.Text))
                    {
                        XtraMessageBox.Show(dialog, "Enter a name for the new build.", "Build name required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    target = _buildService.CreateBuild(newName.Text.Trim());
                }
                else
                {
                    target = builds[selector.SelectedIndex - 1];
                }

                _buildService.AddComponent(target.Id, product.ProductId, 1);
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
                XtraMessageBox.Show(this, $"{GetProductName(product)} was added to {target.Name}.", "Added to build", MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (_currentPage == "My Builds") RefreshBuildData();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(dialog, ex.Message, "Could not add product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        dialog.Controls.AddRange(new Control[] { title, buildLabel, selector, newName, confirm, cancel });
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;
        dialog.ShowDialog(this);
    }

    // ---------------------------------------------------------------------
    // COMPARE - clean selectors, side-by-side cards and detailed attributes
    // ---------------------------------------------------------------------

    private Control BuildComparePage()
    {
        var page = CreatePageSurface();
        var top = new PanelControl { Dock = DockStyle.Top, Height = 128, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(top, ThemeManager.White);
        top.Controls.Add(new LabelControl
        {
            Text = "Compare hardware",
            Location = new Point(8, 5),
            Size = new Size(400, 28),
            Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        });
        top.Controls.Add(new LabelControl
        {
            Text = "Compare specifications, verified benchmark scores and performance per price.",
            Location = new Point(9, 36),
            Size = new Size(750, 20),
            Appearance = { ForeColor = ThemeManager.MutedText }
        });

        string[] compareCategories = { "CPU", "GPU", "Motherboard", "RAM", "SSD", "Monitor" };
        int pendingCategoryIndex = _pendingCompareCategory == null
            ? 0
            : Array.FindIndex(compareCategories, item => string.Equals(item, _pendingCompareCategory, StringComparison.OrdinalIgnoreCase));
        _compareCategory = CreateCombo(compareCategories, pendingCategoryIndex < 0 ? 0 : pendingCategoryIndex);
        _compareFirst = CreateLookup();
        _compareSecond = CreateLookup();
        var compareButton = new SimpleButton
        {
            Text = "Compare products",
            Size = new Size(146, 34)
        };
        top.Controls.AddRange(new Control[] { _compareCategory, _compareFirst, _compareSecond, compareButton });

        void LayoutCompareSelectors()
        {
            int width = Math.Max(680, top.ClientSize.Width - 16);
            const int gap = 10;
            const int categoryWidth = 142;
            const int buttonWidth = 146;
            int lookupWidth = Math.Max(150, (width - categoryWidth - buttonWidth - (gap * 3)) / 2);
            int x = 8;
            _compareCategory.Location = new Point(x, 76);
            _compareCategory.Size = new Size(categoryWidth, 34);
            x += categoryWidth + gap;
            _compareFirst.Location = new Point(x, 76);
            _compareFirst.Size = new Size(lookupWidth, 34);
            x += lookupWidth + gap;
            _compareSecond.Location = new Point(x, 76);
            _compareSecond.Size = new Size(lookupWidth, 34);
            x += lookupWidth + gap;
            compareButton.Location = new Point(x, 76);
        }

        _compareResults = new XtraScrollableControl
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeManager.PaleBlue
        };
        page.Controls.Add(_compareResults);
        page.Controls.Add(top);

        top.Resize += (_, _) => LayoutCompareSelectors();
        LayoutCompareSelectors();
        _compareCategory.SelectedIndexChanged += (_, _) => LoadCompareChoices();
        compareButton.Click += (_, _) => RunComparison();
        LoadCompareChoices();
        return page;
    }

    private void LoadCompareChoices()
    {
        if (_compareCategory == null || _compareFirst == null || _compareSecond == null)
            return;

        string category = _compareCategory.Text;
        List<Product> products = _productService.GetProductsByCategory(category);
        var choices = products.Select(p => new ProductLookup
        {
            ProductId = p.ProductId,
            Label = $"{GetProductName(p)} — ${p.Price:N2}"
        }).ToList();
        BindLookup(_compareFirst, choices, nameof(ProductLookup.Label), nameof(ProductLookup.ProductId));
        BindLookup(_compareSecond, choices, nameof(ProductLookup.Label), nameof(ProductLookup.ProductId));

        if (choices.Count > 0)
        {
            _compareFirst.EditValue = _pendingCompareProductId != null && choices.Any(c => c.ProductId == _pendingCompareProductId)
                ? _pendingCompareProductId : choices[0].ProductId;
            _compareSecond.EditValue = choices.Count > 1
                ? choices.First(c => c.ProductId != Convert.ToString(_compareFirst.EditValue)).ProductId
                : choices[0].ProductId;
        }
        _pendingCompareProductId = null;
        _pendingCompareCategory = null;
        if (_compareResults != null)
        {
            foreach (Control oldControl in _compareResults.Controls.Cast<Control>().ToList())
            {
                _compareResults.Controls.Remove(oldControl);
                oldControl.Dispose();
            }
        }
    }

    private void RunComparison()
    {
        if (_compareCategory == null || _compareFirst == null || _compareSecond == null || _compareResults == null)
            return;

        string firstId = Convert.ToString(_compareFirst.EditValue) ?? string.Empty;
        string secondId = Convert.ToString(_compareSecond.EditValue) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(firstId) || string.IsNullOrWhiteSpace(secondId))
        {
            XtraMessageBox.Show(this, "Choose two products first.", "Compare", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (firstId == secondId)
        {
            XtraMessageBox.Show(this, "Choose two different products.", "Compare", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Product? first = _productService.GetProductById(firstId);
        Product? second = _productService.GetProductById(secondId);
        if (first == null || second == null) return;

        var rows = new List<ComparisonAttributeRow>
        {
            new() { Attribute = "Product", ProductA = GetProductName(first), ProductB = GetProductName(second) },
            new() { Attribute = "Brand", ProductA = first.Brand ?? "-", ProductB = second.Brand ?? "-" },
            new() { Attribute = "Price", ProductA = $"${first.Price:N2}", ProductB = $"${second.Price:N2}" },
            new() { Attribute = "Specifications", ProductA = GetProductSpecifications(first), ProductB = GetProductSpecifications(second) }
        };

        int? firstBenchmark = null;
        int? secondBenchmark = null;
        string benchmarkName = string.Empty;
        decimal? firstValue = null;
        decimal? secondValue = null;

        if (first is Cpu && second is Cpu)
        {
            var results = _comparisonService.CompareCpus(new[] { firstId, secondId });
            var a = results.FirstOrDefault(x => x.ProductId == firstId);
            var b = results.FirstOrDefault(x => x.ProductId == secondId);
            if (a != null && b != null)
            {
                firstBenchmark = a.BenchmarkScore;
                secondBenchmark = b.BenchmarkScore;
                firstValue = a.PerformancePerDollar;
                secondValue = b.PerformancePerDollar;
                benchmarkName = "CPU Benchmark";
            }
        }
        else if (first is Gpu && second is Gpu)
        {
            var results = _comparisonService.CompareGpus(new[] { firstId, secondId });
            var a = results.FirstOrDefault(x => x.ProductId == firstId);
            var b = results.FirstOrDefault(x => x.ProductId == secondId);
            if (a != null && b != null)
            {
                firstBenchmark = a.BenchmarkScore;
                secondBenchmark = b.BenchmarkScore;
                firstValue = a.PerformancePerDollar;
                secondValue = b.PerformancePerDollar;
                benchmarkName = "GPU Benchmark";
            }
        }

        if (firstBenchmark.HasValue && secondBenchmark.HasValue)
        {
            rows.Add(new ComparisonAttributeRow
            {
                Attribute = benchmarkName,
                ProductA = firstBenchmark.Value.ToString("N0"),
                ProductB = secondBenchmark.Value.ToString("N0")
            });
            rows.Add(new ComparisonAttributeRow
            {
                Attribute = "Performance / Price",
                ProductA = firstValue?.ToString("N2") ?? "N/A",
                ProductB = secondValue?.ToString("N2") ?? "N/A"
            });
        }

        foreach (Control oldControl in _compareResults.Controls.Cast<Control>().ToList())
        {
            _compareResults.Controls.Remove(oldControl);
            oldControl.Dispose();
        }
        var resultHeader = new LabelControl
        {
            Text = "Comparison result",
            Location = new Point(5, 5),
            Size = new Size(450, 26),
            Appearance = { Font = new Font("Segoe UI", 13F, FontStyle.Bold) }
        };
        _compareResults.Controls.Add(resultHeader);

        int maxBenchmark = Math.Max(firstBenchmark ?? 0, secondBenchmark ?? 0);
        var leftCard = CreateComparisonProductCard(first, firstBenchmark, benchmarkName,
            firstBenchmark.HasValue && secondBenchmark.HasValue && firstBenchmark >= secondBenchmark,
            maxBenchmark);
        var rightCard = CreateComparisonProductCard(second, secondBenchmark, benchmarkName,
            firstBenchmark.HasValue && secondBenchmark.HasValue && secondBenchmark > firstBenchmark,
            maxBenchmark);
        leftCard.Location = new Point(5, 42);
        rightCard.Location = new Point(340, 42);
        _compareResults.Controls.Add(leftCard);
        _compareResults.Controls.Add(rightCard);

        _compareGrid = new GridControl { Location = new Point(5, 310), Size = new Size(Math.Max(400, _compareResults.ClientSize.Width - 25), 230), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        var view = new GridView(_compareGrid)
        {
            OptionsBehavior = { Editable = false },
            OptionsView = { ShowGroupPanel = false, ShowIndicator = false, ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False }
        };
        _compareGrid.MainView = view;
        _compareGrid.ViewCollection.Add(view);
        _compareGrid.DataSource = rows;
        view.BestFitColumns();
        _compareResults.Controls.Add(_compareGrid);

    }

    private PanelControl CreateComparisonProductCard(
        Product product,
        int? benchmark,
        string benchmarkName,
        bool winner,
        int maxBenchmark)
    {
        var card = new PanelControl { Size = new Size(315, 245), BorderStyle = BorderStyles.Simple };
        SetPanelBackColor(card, ThemeManager.White);
        var category = GetProductCategory(product);
        var icon = new HardwareCategoryIcon(category) { Location = new Point(16, 16), Size = new Size(48, 48) };
        var name = new LabelControl
        {
            Text = GetProductName(product),
            Location = new Point(76, 20),
            Size = new Size(220, 42),
            Appearance = { Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        var price = new LabelControl
        {
            Text = $"${product.Price:N2}",
            Location = new Point(20, 82),
            Size = new Size(260, 28),
            Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        };
        var specs = new LabelControl
        {
            Text = GetProductSpecifications(product),
            Location = new Point(20, 120),
            Size = new Size(275, 38),
            Appearance = { ForeColor = ThemeManager.MutedText }
        };
        card.Controls.AddRange(new Control[] { icon, name, price, specs });
        if (benchmark.HasValue)
        {
            var score = new LabelControl
            {
                Text = $"{benchmarkName}: {benchmark.Value:N0}",
                Location = new Point(20, 164),
                Size = new Size(275, 20),
                Appearance = { Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
            };
            var barBackground = new PanelControl
            {
                Location = new Point(20, 189),
                Size = new Size(275, 9),
                BorderStyle = BorderStyles.NoBorder
            };
            SetPanelBackColor(barBackground, ThemeManager.SoftBlue);
            int fillWidth = maxBenchmark <= 0 ? 0 : Math.Clamp((int)Math.Round(275d * benchmark.Value / maxBenchmark), 0, 275);
            var barFill = new PanelControl
            {
                Location = Point.Empty,
                Size = new Size(fillWidth, 9),
                BorderStyle = BorderStyles.NoBorder
            };
            SetPanelBackColor(barFill, ThemeManager.AccentBlue);
            barBackground.Controls.Add(barFill);
            card.Controls.AddRange(new Control[] { score, barBackground });
        }
        var badge = new LabelControl
        {
            Text = winner ? "HIGHER BENCHMARK SCORE" : "COMPARISON PRODUCT",
            Location = new Point(20, 212),
            Size = new Size(275, 20),
            Appearance = { Font = new Font("Segoe UI", 8F, FontStyle.Bold), ForeColor = winner ? ThemeManager.AccentBlue : ThemeManager.MutedText }
        };
        card.Controls.Add(badge);
        return card;
    }

    // ---------------------------------------------------------------------
    // MY BUILDS - component grid, quick actions and price summary cards
    // ---------------------------------------------------------------------

    private Control BuildMyBuildsPage()
    {
        var page = CreatePageSurface();
        var toolbar = new PanelControl { Dock = DockStyle.Top, Height = 146, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(toolbar, ThemeManager.White);
        toolbar.Controls.Add(new LabelControl { Text = "Your PC builds", Location = new Point(4, 0), Size = new Size(400, 28), Appearance = { Font = new Font("Segoe UI", 15F, FontStyle.Bold) } });
        toolbar.Controls.Add(new LabelControl { Text = "Manage saved configurations and review their total cost.", Location = new Point(5, 31), Size = new Size(650, 20), Appearance = { ForeColor = ThemeManager.MutedText } });

        _newBuildName = new TextEdit { Location = new Point(5, 77), Size = new Size(210, 32) };
        _newBuildName.Properties.NullValuePrompt = "New build name";
        var create = new SimpleButton { Text = "Create build", Location = new Point(224, 77), Size = new Size(105, 32) };
        _buildSelector = CreateLookup();
        _buildSelector.Location = new Point(344, 77);
        _buildSelector.Size = new Size(230, 32);
        var rename = new SimpleButton { Text = "Rename", Location = new Point(584, 77), Size = new Size(85, 32) };
        var delete = new SimpleButton { Text = "Delete", Location = new Point(678, 77), Size = new Size(80, 32) };
        toolbar.Controls.AddRange(new Control[] { _newBuildName, create, _buildSelector, rename, delete });
        toolbar.Resize += (_, _) => LayoutBuildToolbar(toolbar, _newBuildName, create, _buildSelector, rename, delete);
        LayoutBuildToolbar(toolbar, _newBuildName, create, _buildSelector, rename, delete);

        var addPanel = new PanelControl { Dock = DockStyle.Top, Height = 76, BorderStyle = BorderStyles.Simple };
        SetPanelBackColor(addPanel, ThemeManager.White);
        _buildCategory = CreateCombo(new[] { "CPU", "GPU", "Motherboard", "RAM", "SSD", "Monitor" }, 0);
        _buildCategory.Location = new Point(12, 20);
        _buildCategory.Size = new Size(150, 32);
        _buildProduct = CreateLookup();
        _buildProduct.Location = new Point(174, 20);
        _buildProduct.Size = new Size(340, 32);
        _buildQuantity = new SpinEdit { Location = new Point(526, 20), Size = new Size(78, 32) };
        _buildQuantity.Properties.MinValue = 1;
        _buildQuantity.Properties.MaxValue = 999;
        _buildQuantity.Value = 1;
        var add = new SimpleButton { Text = "Add component", Location = new Point(616, 20), Size = new Size(130, 32) };
        addPanel.Controls.AddRange(new Control[] { _buildCategory, _buildProduct, _buildQuantity, add });
        addPanel.Resize += (_, _) => LayoutBuildAddPanel(addPanel, _buildCategory, _buildProduct, _buildQuantity, add);
        LayoutBuildAddPanel(addPanel, _buildCategory, _buildProduct, _buildQuantity, add);

        var summaryPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 88, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(summaryPanel, ThemeManager.White);
        _buildSubtotal = CreateMetricLabel("Subtotal", "$0.00", 8, 4, 180);
        _buildKdv = CreateMetricLabel("KDV (20%)", "$0.00", 205, 4, 180);
        _buildTotal = CreateMetricLabel("Total", "$0.00", 402, 4, 180);
        _buildCompatibility = new LabelControl { Text = "Compatibility: select a build", Location = new Point(606, 24), Size = new Size(280, 38), Appearance = { ForeColor = ThemeManager.MutedText, Font = new Font("Segoe UI", 9F, FontStyle.Bold) } };
        summaryPanel.Controls.AddRange(new Control[] { _buildSubtotal, _buildKdv, _buildTotal, _buildCompatibility });
        summaryPanel.Resize += (_, _) => LayoutBuildSummary(summaryPanel);
        LayoutBuildSummary(summaryPanel);

        var actionPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 52, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(actionPanel, ThemeManager.PaleBlue);
        var quantity = new SimpleButton { Text = "Update quantity", Location = new Point(5, 8), Size = new Size(130, 34) };
        var replace = new SimpleButton { Text = "Replace selected", Location = new Point(145, 8), Size = new Size(140, 34) };
        var remove = new SimpleButton { Text = "Remove selected", Location = new Point(295, 8), Size = new Size(140, 34) };
        var report = new SimpleButton { Text = "View build report", Location = new Point(445, 8), Size = new Size(145, 34) };
        actionPanel.Controls.AddRange(new Control[] { quantity, replace, remove, report });

        _buildGrid = new GridControl { Dock = DockStyle.Fill, BackColor = ThemeManager.White };
        _buildGridView = new GridView(_buildGrid)
        {
            OptionsBehavior = { Editable = false },
            OptionsView = { ShowGroupPanel = false, ShowIndicator = false, ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False },
            OptionsSelection = { EnableAppearanceFocusedCell = false }
        };
        _buildGrid.MainView = _buildGridView;
        _buildGrid.ViewCollection.Add(_buildGridView);
        _buildGrid.DataSource = new List<BuildComponentGridRow>();

        page.Controls.Add(_buildGrid);
        page.Controls.Add(actionPanel);
        page.Controls.Add(summaryPanel);
        page.Controls.Add(addPanel);
        page.Controls.Add(toolbar);

        create.Click += (_, _) => CreateBuildFromUi();
        rename.Click += (_, _) => RenameBuildFromUi();
        delete.Click += (_, _) => DeleteBuildFromUi();
        _buildCategory.SelectedIndexChanged += (_, _) => LoadBuildProductChoices();
        add.Click += (_, _) => AddBuildComponentFromUi();
        quantity.Click += (_, _) => UpdateBuildQuantityFromUi();
        replace.Click += (_, _) => ReplaceBuildComponentFromUi();
        remove.Click += (_, _) => RemoveBuildComponentFromUi();
        report.Click += (_, _) => ShowBuildReportFromUi();
        _buildSelector.EditValueChanged += (_, _) => RefreshBuildData();

        LoadBuildProductChoices();
        LoadBuildChoices();
        return page;
    }

    private static void LayoutBuildToolbar(
        PanelControl toolbar,
        TextEdit newName,
        SimpleButton create,
        LookUpEdit buildSelector,
        SimpleButton rename,
        SimpleButton delete)
    {
        const int gap = 8;
        int available = Math.Max(620, toolbar.ClientSize.Width - 16);
        int nameWidth = Math.Clamp(available / 4, 140, 190);
        const int createWidth = 96;
        const int renameWidth = 76;
        const int deleteWidth = 72;
        int selectorWidth = Math.Max(150,
            available - nameWidth - createWidth - renameWidth - deleteWidth - (gap * 4));

        int x = 8;
        newName.Location = new Point(x, 77);
        newName.Size = new Size(nameWidth, 32);
        x += nameWidth + gap;
        create.Location = new Point(x, 77);
        create.Size = new Size(createWidth, 32);
        x += createWidth + gap;
        buildSelector.Location = new Point(x, 77);
        buildSelector.Size = new Size(selectorWidth, 32);
        x += selectorWidth + gap;
        rename.Location = new Point(x, 77);
        rename.Size = new Size(renameWidth, 32);
        x += renameWidth + gap;
        delete.Location = new Point(x, 77);
        delete.Size = new Size(deleteWidth, 32);
    }

    private static void LayoutBuildAddPanel(
        PanelControl panel,
        ComboBoxEdit category,
        LookUpEdit product,
        SpinEdit quantity,
        SimpleButton add)
    {
        const int gap = 8;
        int available = Math.Max(560, panel.ClientSize.Width - 24);
        const int categoryWidth = 140;
        const int quantityWidth = 72;
        const int addWidth = 120;
        int productWidth = Math.Max(160,
            available - categoryWidth - quantityWidth - addWidth - (gap * 3));

        int x = 12;
        category.Location = new Point(x, 20);
        category.Size = new Size(categoryWidth, 32);
        x += categoryWidth + gap;
        product.Location = new Point(x, 20);
        product.Size = new Size(productWidth, 32);
        x += productWidth + gap;
        quantity.Location = new Point(x, 20);
        quantity.Size = new Size(quantityWidth, 32);
        x += quantityWidth + gap;
        add.Location = new Point(x, 20);
        add.Size = new Size(addWidth, 32);
    }

    private void LayoutBuildSummary(PanelControl summaryPanel)
    {
        if (_buildSubtotal == null || _buildKdv == null || _buildTotal == null || _buildCompatibility == null)
            return;

        int available = Math.Max(600, summaryPanel.ClientSize.Width - 20);
        const int statusWidth = 232;
        int metricWidth = Math.Max(145, (available - statusWidth - 18) / 3);
        int x = 8;
        _buildSubtotal.Location = new Point(x, 26);
        _buildSubtotal.Size = new Size(metricWidth, 40);
        x += metricWidth + 6;
        _buildKdv.Location = new Point(x, 26);
        _buildKdv.Size = new Size(metricWidth, 40);
        x += metricWidth + 6;
        _buildTotal.Location = new Point(x, 24);
        _buildTotal.Size = new Size(metricWidth, 42);
        _buildCompatibility.Location = new Point(summaryPanel.ClientSize.Width - statusWidth - 8, 22);
        _buildCompatibility.Size = new Size(statusWidth, 44);
    }

    private void LoadBuildChoices(int? selectedBuildId = null)
    {
        if (_buildSelector == null) return;
        var choices = _buildService.GetAllBuilds()
            .Select(b => new BuildLookup { Id = b.Id, Label = b.Name })
            .ToList();
        BindLookup(_buildSelector, choices, nameof(BuildLookup.Label), nameof(BuildLookup.Id));
        if (choices.Count == 0)
        {
            _buildSelector.EditValue = null;
            RefreshBuildData();
            return;
        }
        _buildSelector.EditValue = selectedBuildId.HasValue && choices.Any(c => c.Id == selectedBuildId.Value)
            ? selectedBuildId.Value : choices[0].Id;
    }

    private int? SelectedBuildId => _buildSelector?.EditValue == null
        ? null
        : Convert.ToInt32(_buildSelector.EditValue);

    private void LoadBuildProductChoices()
    {
        if (_buildCategory == null || _buildProduct == null) return;
        var products = _productService.GetProductsByCategory(_buildCategory.Text);
        var choices = products.Select(p => new ProductLookup
        {
            ProductId = p.ProductId,
            Label = $"{GetProductName(p)} — ${p.Price:N2}"
        }).ToList();
        BindLookup(_buildProduct, choices, nameof(ProductLookup.Label), nameof(ProductLookup.ProductId));
        if (choices.Count > 0) _buildProduct.EditValue = choices[0].ProductId;
    }

    private void RefreshBuildData()
    {
        if (_buildGrid == null || _buildGridView == null || _buildSubtotal == null || _buildKdv == null || _buildTotal == null)
            return;

        int? id = SelectedBuildId;
        if (!id.HasValue)
        {
            _buildGrid.DataSource = new List<BuildComponentGridRow>();
            SetMetricValue(_buildSubtotal, "$0.00");
            SetMetricValue(_buildKdv, "$0.00");
            SetMetricValue(_buildTotal, "$0.00");
            if (_buildCompatibility != null) _buildCompatibility.Text = "Create or select a build";
            return;
        }

        var details = _buildService.GetBuildDetails(id.Value);
        var components = _buildService.GetComponents(id.Value);
        var rows = details.Items.Select(item =>
        {
            var component = components.FirstOrDefault(c => c.ProductId == item.ProductId);
            var product = _productService.GetProductById(item.ProductId);
            return new BuildComponentGridRow
            {
                ComponentId = component?.Id ?? 0,
                ProductId = item.ProductId,
                Category = product == null ? "Component" : GetProductCategory(product),
                Name = item.Name,
                Brand = item.Brand,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            };
        }).ToList();

        _buildGrid.DataSource = rows;
        _buildGridView.BestFitColumns();
        if (_buildGridView.Columns[nameof(BuildComponentGridRow.ComponentId)] != null)
            _buildGridView.Columns[nameof(BuildComponentGridRow.ComponentId)].Visible = false;
        if (_buildGridView.Columns[nameof(BuildComponentGridRow.ProductId)] != null)
            _buildGridView.Columns[nameof(BuildComponentGridRow.ProductId)].Caption = "Product ID";
        if (_buildGridView.Columns[nameof(BuildComponentGridRow.Name)] != null)
            _buildGridView.Columns[nameof(BuildComponentGridRow.Name)].Caption = "Product";
        if (_buildGridView.Columns[nameof(BuildComponentGridRow.UnitPrice)] != null)
            _buildGridView.Columns[nameof(BuildComponentGridRow.UnitPrice)].DisplayFormat.FormatString = "$#,##0.00";
        if (_buildGridView.Columns[nameof(BuildComponentGridRow.LineTotal)] != null)
            _buildGridView.Columns[nameof(BuildComponentGridRow.LineTotal)].DisplayFormat.FormatString = "$#,##0.00";

        var report = _buildReportService.GetReport(id.Value);
        SetMetricValue(_buildSubtotal, $"${report.Subtotal:N2}");
        SetMetricValue(_buildKdv, $"${report.KdvAmount:N2}");
        SetMetricValue(_buildTotal, $"${report.Total:N2}");
        if (_buildCompatibility != null)
        {
            string status = _compatibilityService.CheckBuildCompatibility(id.Value);
            _buildCompatibility.Text = status.StartsWith("Compatible", StringComparison.OrdinalIgnoreCase)
                ? "✓ Compatible"
                : status.StartsWith("Incompatible", StringComparison.OrdinalIgnoreCase)
                    ? "✕ Incompatible"
                    : "! " + status;
        }
    }

    private void CreateBuildFromUi()
    {
        if (_newBuildName == null || string.IsNullOrWhiteSpace(_newBuildName.Text))
        {
            XtraMessageBox.Show(this, "Enter a name for the new build.", "Build name required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            var build = _buildService.CreateBuild(_newBuildName.Text.Trim());
            _newBuildName.Text = string.Empty;
            LoadBuildChoices(build.Id);
            RefreshBuildData();
        }
        catch (Exception ex) { ShowOperationError("Create build", ex); }
    }

    private void RenameBuildFromUi()
    {
        if (!SelectedBuildId.HasValue) return;
        string? name = XtraInputBox.Show("Enter the new build name:", "Rename build", string.Empty);
        if (string.IsNullOrWhiteSpace(name)) return;
        try
        {
            _buildService.RenameBuild(SelectedBuildId.Value, name.Trim());
            LoadBuildChoices(SelectedBuildId.Value);
        }
        catch (Exception ex) { ShowOperationError("Rename build", ex); }
    }

    private void DeleteBuildFromUi()
    {
        if (!SelectedBuildId.HasValue) return;
        var answer = XtraMessageBox.Show(this, "Delete this build and all its components?", "Delete build", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;
        try
        {
            _buildService.DeleteBuild(SelectedBuildId.Value);
            LoadBuildChoices();
        }
        catch (Exception ex) { ShowOperationError("Delete build", ex); }
    }

    private void AddBuildComponentFromUi()
    {
        if (!SelectedBuildId.HasValue || _buildProduct?.EditValue == null || _buildQuantity == null)
        {
            XtraMessageBox.Show(this, "Create or select a build and choose a product.", "Add component", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            _buildService.AddComponent(SelectedBuildId.Value, Convert.ToString(_buildProduct.EditValue)!, (int)_buildQuantity.Value);
            RefreshBuildData();
        }
        catch (Exception ex) { ShowOperationError("Add component", ex); }
    }

    private BuildComponentGridRow? GetFocusedBuildRow() => _buildGridView?.GetFocusedRow() as BuildComponentGridRow;

    private void UpdateBuildQuantityFromUi()
    {
        if (!SelectedBuildId.HasValue || GetFocusedBuildRow() is not BuildComponentGridRow row) return;
        string value = XtraInputBox.Show("Enter the new quantity:", "Update quantity", row.Quantity.ToString()) ?? string.Empty;
        if (!int.TryParse(value, out int quantity) || quantity <= 0) return;
        try { _buildService.UpdateComponentQuantity(SelectedBuildId.Value, row.ComponentId, quantity); RefreshBuildData(); }
        catch (Exception ex) { ShowOperationError("Update quantity", ex); }
    }

    private void ReplaceBuildComponentFromUi()
    {
        if (!SelectedBuildId.HasValue || GetFocusedBuildRow() is not BuildComponentGridRow row || _buildProduct?.EditValue == null)
            return;
        try
        {
            var replacement = _productService.GetProductById(Convert.ToString(_buildProduct.EditValue)!);
            if (replacement == null) throw new InvalidOperationException("Replacement product was not found.");
            if (!string.Equals(row.Category, GetProductCategory(replacement), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Replacement must belong to the same category.");
            _buildService.ReplaceComponent(SelectedBuildId.Value, row.ComponentId, replacement.ProductId);
            RefreshBuildData();
        }
        catch (Exception ex) { ShowOperationError("Replace component", ex); }
    }

    private void RemoveBuildComponentFromUi()
    {
        if (!SelectedBuildId.HasValue || GetFocusedBuildRow() is not BuildComponentGridRow row) return;
        try { _buildService.RemoveComponent(SelectedBuildId.Value, row.ComponentId); RefreshBuildData(); }
        catch (Exception ex) { ShowOperationError("Remove component", ex); }
    }

    private void ShowBuildReportFromUi()
    {
        if (!SelectedBuildId.HasValue) return;
        try
        {
            var report = _buildReportService.GetReport(SelectedBuildId.Value);
            using var dialog = new XtraForm { Text = $"Build report — {report.BuildName}", StartPosition = FormStartPosition.CenterParent, Size = new Size(760, 500), MinimizeBox = false, MaximizeBox = false };
            var grid = new GridControl { Dock = DockStyle.Fill, DataSource = report.Items };
            var view = new GridView(grid) { OptionsBehavior = { Editable = false }, OptionsView = { ShowGroupPanel = false, ShowIndicator = false } };
            grid.MainView = view;
            grid.ViewCollection.Add(view);
            view.BestFitColumns();
            var summary = new LabelControl { Dock = DockStyle.Bottom, Height = 76, Text = $"Subtotal: ${report.Subtotal:N2}     KDV (20%): ${report.KdvAmount:N2}     Total: ${report.Total:N2}", Appearance = { Font = new Font("Segoe UI", 12F, FontStyle.Bold) } };
            dialog.Controls.Add(grid);
            dialog.Controls.Add(summary);
            dialog.ShowDialog(this);
        }
        catch (Exception ex) { ShowOperationError("Build report", ex); }
    }

    // ---------------------------------------------------------------------
    // AI ADVISOR - cached service, chat bubbles, verified recommendation cards
    // ---------------------------------------------------------------------

    private Control BuildAiAdvisorPage()
    {
        _aiAdvisorService ??= new AIAdvisorService(
            new FallbackAIResponseProvider(new OpenRouterService(), new GeminiService()),
            _productService,
            _comparisonService,
            _compatibilityService);

        var page = CreatePageSurface();
        var settings = new PanelControl { Dock = DockStyle.Top, Height = 94, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(settings, ThemeManager.White);
        settings.Controls.Add(new LabelControl { Text = "Conversation settings", Location = new Point(8, 5), Size = new Size(320, 23), Appearance = { Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue } });
        _aiLanguage = CreateCombo(new[] { "English", "Turkish" }, 0);
        _aiLanguage.Location = new Point(5, 34);
        _aiLanguage.Size = new Size(130, 32);
        _aiBudget = new SpinEdit { Location = new Point(148, 34), Size = new Size(135, 32) };
        _aiBudget.Properties.MinValue = 0;
        _aiBudget.Properties.MaxValue = 1000000;
        _aiBudget.Properties.Increment = 50;
        _aiBudget.Properties.NullText = "Optional budget";
        _aiUseCase = new TextEdit { Location = new Point(296, 34), Size = new Size(260, 32) };
        _aiUseCase.Properties.NullValuePrompt = "Use case (gaming, coding, office...)";
        settings.Controls.AddRange(new Control[] { _aiLanguage, _aiBudget, _aiUseCase });

        _aiRecommendations = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 0,
            AutoScroll = true,
            WrapContents = true,
            Visible = false,
            BackColor = ThemeManager.PaleBlue,
            Padding = new Padding(4, 4, 4, 8)
        };

        _aiConversation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = false,
            FlowDirection = FlowDirection.TopDown,
            BackColor = ThemeManager.White,
            Padding = new Padding(8)
        };

        var inputPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 56, BorderStyle = BorderStyles.NoBorder };
        SetPanelBackColor(inputPanel, ThemeManager.White);
        _aiMessageInput = new MemoEdit { Location = new Point(8, 8), Size = new Size(600, 30), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        _aiMessageInput.Properties.NullValuePrompt = "Describe what you need... (Ctrl+Enter to send)";
        _aiMessageInput.Properties.ScrollBars = ScrollBars.None;
        _aiSendButton = new SimpleButton { Text = "Send", Size = new Size(100, 30), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        _aiLoadingLabel = new LabelControl { Text = "AI is preparing your response...", Location = new Point(8, 41), Size = new Size(360, 14), Appearance = { ForeColor = ThemeManager.MutedText, Font = new Font("Segoe UI", 8F, FontStyle.Italic) }, Visible = false };
        inputPanel.Controls.AddRange(new Control[] { _aiMessageInput, _aiSendButton, _aiLoadingLabel });
        void LayoutAiInput()
        {
            int available = Math.Max(320, inputPanel.ClientSize.Width - 16);
            int inputWidth = Math.Max(200, available - _aiSendButton.Width - 12);
            _aiMessageInput.Location = new Point(8, 8);
            _aiMessageInput.Size = new Size(inputWidth, 30);
            _aiSendButton.Location = new Point(8 + inputWidth + 12, 8);
        }
        inputPanel.Resize += (_, _) => LayoutAiInput();
        LayoutAiInput();

        _aiConversation.Resize += (_, _) => ResizeChatBubbles();
        page.Controls.Add(_aiConversation);
        page.Controls.Add(_aiRecommendations);
        page.Controls.Add(inputPanel);
        page.Controls.Add(settings);

        _aiLanguage.SelectedIndexChanged += (_, _) =>
            _aiAdvisorService.SetLanguage(_aiLanguage.SelectedIndex == 1 ? "tr" : "en");
        _aiSendButton.Click += async (_, _) => await SendAiMessageAsync();
        _aiMessageInput.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && e.Control)
            {
                e.SuppressKeyPress = true;
                await SendAiMessageAsync();
            }
        };

        AddChatBubble("Assistant", "Welcome to AI Advisor! Tell me what kind of hardware you need.", false);
        return page;
    }

    private async Task SendAiMessageAsync()
    {
        if (_aiAdvisorService == null || _aiMessageInput == null || _aiSendButton == null || _aiLoadingLabel == null)
            return;

        string message = _aiMessageInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(message)) return;

        bool turkish = _aiLanguage?.SelectedIndex == 1;
        AddChatBubble(turkish ? "You" : "You", message, true);
        _aiMessageInput.Text = string.Empty;
        _aiSendButton.Enabled = false;
        _aiLoadingLabel.Visible = true;

        try
        {
            var response = await _aiAdvisorService.ProcessMessageAsync(new AIAdvisorRequest
            {
                Message = message,
                Language = turkish ? "tr" : "en",
                Budget = _aiBudget != null && _aiBudget.Value > 0 ? _aiBudget.Value : null,
                UseCase = string.IsNullOrWhiteSpace(_aiUseCase?.Text) ? null : _aiUseCase!.Text.Trim()
            });

            _lastAdvisorResponse = response;
            if (!string.IsNullOrWhiteSpace(response.Error))
            {
                AddChatBubble("Assistant", response.Error!, false, true);
                ClearAndDisposeControls(_aiRecommendations!);
                _aiRecommendations.Visible = false;
                _aiRecommendations.Height = 0;
            }
            else
            {
                AddChatBubble("Assistant", response.Message, false);
                if (response.ValidatedRecommendations.Count > 0)
                    DisplayAiRecommendations(response);
                else
                {
                    ClearAndDisposeControls(_aiRecommendations!);
                    _aiRecommendations.Visible = false;
                    _aiRecommendations.Height = 0;
                }
            }
        }
        catch (Exception ex)
        {
            AddChatBubble("Assistant", ex.Message, false, true);
        }
        finally
        {
            _aiLoadingLabel.Visible = false;
            _aiSendButton.Enabled = true;
            _aiMessageInput.Focus();
        }
    }

    private void AddChatBubble(string role, string text, bool isUser, bool isError = false)
    {
        if (_aiConversation == null) return;

        int bubbleWidth = Math.Max(300, _aiConversation.ClientSize.Width - (isUser ? 72 : 30));
        int approximateLines = Math.Max(2, (int)Math.Ceiling(text.Length / (double)Math.Max(48, bubbleWidth / 8)));
        int bubbleHeight = Math.Clamp(48 + approximateLines * 20, 76, 420);
        var bubble = new PanelControl
        {
            Width = bubbleWidth,
            Height = bubbleHeight,
            Margin = new Padding(isUser ? 48 : 4, 6, 4, 6),
            BorderStyle = BorderStyles.Simple,
            Tag = isUser
        };
        SetPanelBackColor(bubble, isUser ? ThemeManager.SoftBlue : ThemeManager.White);

        var roleLabel = new LabelControl
        {
            Text = isError ? "⚠  " + role : role,
            Location = new Point(15, 10),
            Size = new Size(280, 20),
            Appearance =
            {
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = isError ? ThemeManager.DeepBlue : ThemeManager.AccentBlue
            }
        };
        var textLabel = new LabelControl
        {
            Text = text,
            Location = new Point(15, 34),
            Size = new Size(Math.Max(260, bubble.Width - 32), bubble.Height - 42),
            Appearance = { Font = new Font("Segoe UI", 9.5F), ForeColor = ThemeManager.DeepBlue }
        };
        textLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        bubble.Controls.Add(roleLabel);
        bubble.Controls.Add(textLabel);
        _aiConversation.Controls.Add(bubble);
        ResizeChatBubbles();
        _aiConversation.ScrollControlIntoView(bubble);
    }

    private void ResizeChatBubbles()
    {
        if (_aiConversation == null) return;

        foreach (PanelControl bubble in _aiConversation.Controls.OfType<PanelControl>())
        {
            bool isUser = bubble.Tag is bool value && value;
            int width = Math.Max(300, _aiConversation.ClientSize.Width - (isUser ? 72 : 30));
            bubble.Width = width;

            var textLabel = bubble.Controls.OfType<LabelControl>().LastOrDefault();
            if (textLabel == null) continue;

            int approximateLines = Math.Max(2,
                (int)Math.Ceiling(textLabel.Text.Length / (double)Math.Max(48, width / 8)));
            bubble.Height = Math.Clamp(48 + approximateLines * 20, 76, 420);
            textLabel.Size = new Size(Math.Max(260, width - 32), bubble.Height - 42);
        }
    }

    private void DisplayAiRecommendations(AIAdvisorResponse response)
    {
        if (_aiRecommendations == null) return;
        _aiRecommendations.SuspendLayout();
        ClearAndDisposeControls(_aiRecommendations);
        _aiRecommendations.Visible = true;
        _aiRecommendations.Height = 205;

        var verifiedProducts = new List<(ValidatedRecommendation Recommendation, Product Product)>();
        foreach (var recommendation in response.ValidatedRecommendations)
        {
            Product? product = _productService.GetProductById(recommendation.ProductId);
            if (product != null)
                verifiedProducts.Add((recommendation, product));
        }

        if (verifiedProducts.Count == 0)
        {
            _aiRecommendations.Controls.Add(new LabelControl
            {
                Text = "The recommendations could not be matched to current database products.",
                Location = new Point(14, 14),
                Size = new Size(Math.Max(300, _aiRecommendations.ClientSize.Width - 35), 46),
                Appearance = { ForeColor = ThemeManager.MutedText }
            });
            _aiRecommendations.Height = 72;
            _aiRecommendations.ResumeLayout(performLayout: true);
            return;
        }

        foreach (var item in verifiedProducts)
        {
            var recommendation = item.Recommendation;
            Product product = item.Product;
            string categoryName = GetProductCategory(product);
            var card = new PanelControl { Size = new Size(245, 166), Margin = new Padding(6), BorderStyle = BorderStyles.Simple };
            SetPanelBackColor(card, ThemeManager.White);
            var icon = new HardwareCategoryIcon(categoryName) { Location = new Point(14, 12), Size = new Size(42, 42) };
            var category = new LabelControl
            {
                Text = categoryName.ToUpperInvariant(),
                Location = new Point(62, 17),
                Size = new Size(150, 18),
                Appearance = { Font = new Font("Segoe UI", 8F, FontStyle.Bold), ForeColor = ThemeManager.AccentBlue }
            };
            var name = new LabelControl
            {
                Text = GetProductName(product),
                Location = new Point(14, 62),
                Size = new Size(215, 34),
                Appearance = { Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
            };
            var price = new LabelControl
            {
                Text = $"${product.Price:N2}",
                Location = new Point(14, 101),
                Size = new Size(210, 24),
                Appearance = { Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
            };
            var add = new SimpleButton { Text = "Add to My Builds", Location = new Point(14, 130), Size = new Size(215, 27) };
            add.Click += (_, _) => AddRecommendationsToBuild(new List<ValidatedRecommendation> { recommendation });
            card.Controls.AddRange(new Control[] { icon, category, name, price, add });
            _aiRecommendations.Controls.Add(card);
        }

        decimal verifiedTotal = verifiedProducts.Sum(x => x.Product.Price);
        var summary = new PanelControl { Size = new Size(240, 166), Margin = new Padding(6), BorderStyle = BorderStyles.Simple };
        SetPanelBackColor(summary, ThemeManager.SoftBlue);
        summary.Controls.Add(new LabelControl
        {
            Text = "Recommendation summary",
            Location = new Point(14, 14),
            Size = new Size(210, 22),
            Appearance = { Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue }
        });
        string budgetStatus = response.IsWithinBudget == true ? "Within budget" :
            response.IsWithinBudget == false ? "Over budget" : "Not specified";
        string compatibilityStatus = response.IsCompatible == true ? "Compatible" :
            response.IsCompatible == false ? "Check needed" : "Not verified";
        summary.Controls.Add(new LabelControl
        {
            Text = $"Verified products: {verifiedProducts.Count}\nDatabase total: ${verifiedTotal:N2}\nBudget: {budgetStatus}\nCompatibility: {compatibilityStatus}",
            Location = new Point(14, 42),
            Size = new Size(210, 82),
            Appearance = { Font = new Font("Segoe UI", 8.2F), ForeColor = ThemeManager.DeepBlue }
        });
        var addAll = new SimpleButton { Text = "Add all to My Builds", Location = new Point(14, 130), Size = new Size(210, 27) };
        addAll.Enabled = verifiedProducts.Count > 0;
        addAll.Click += (_, _) => AddRecommendationsToBuild(verifiedProducts.Select(x => x.Recommendation).ToList());
        summary.Controls.Add(addAll);
        _aiRecommendations.Controls.Add(summary);
        _aiRecommendations.ResumeLayout(performLayout: true);
    }

    private void AddRecommendationsToBuild(List<ValidatedRecommendation> recommendations)
    {
        if (recommendations == null || recommendations.Count == 0) return;

        var verified = new List<(ValidatedRecommendation Recommendation, Product Product)>();
        foreach (var recommendation in recommendations)
        {
            Product? currentProduct = _productService.GetProductById(recommendation.ProductId);
            if (currentProduct != null)
                verified.Add((recommendation, currentProduct));
        }
        if (verified.Count == 0)
        {
            XtraMessageBox.Show(this, "No valid products are available to add.", "AI Advisor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var builds = _buildService.GetAllBuilds();
        using var dialog = new XtraForm { Text = "Add recommendations to My Builds", StartPosition = FormStartPosition.CenterParent, Size = new Size(500, 285), FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false };
        var heading = new LabelControl { Text = $"Add {verified.Count} verified product(s)", Location = new Point(22, 18), Size = new Size(430, 25), Appearance = { Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = ThemeManager.DeepBlue } };
        var selectorLabel = new LabelControl { Text = "Target build", Location = new Point(24, 58), Size = new Size(420, 20), Appearance = { ForeColor = ThemeManager.MutedText } };
        var selector = CreateCombo(new[] { "Create a new build" }.Concat(builds.Select(b => $"{b.Name} (#{b.Id})")).ToArray(), 0);
        selector.Location = new Point(24, 82);
        selector.Size = new Size(430, 32);
        var newName = new TextEdit { Location = new Point(24, 128), Size = new Size(430, 32) };
        newName.Properties.NullValuePrompt = "New build name";
        decimal total = verified.Sum(x => x.Product.Price);
        var summary = new LabelControl { Text = $"Verified database total: ${total:N2}", Location = new Point(24, 168), Size = new Size(430, 20), Appearance = { ForeColor = ThemeManager.MutedText } };
        var ok = new SimpleButton { Text = "Add products", Location = new Point(254, 205), Size = new Size(110, 34) };
        var cancel = new SimpleButton { Text = "Cancel", Location = new Point(374, 205), Size = new Size(80, 34), DialogResult = DialogResult.Cancel };
        selector.SelectedIndexChanged += (_, _) => newName.Enabled = selector.SelectedIndex == 0;
        ok.Click += (_, _) =>
        {
            try
            {
                Build target;
                if (selector.SelectedIndex == 0)
                {
                    if (string.IsNullOrWhiteSpace(newName.Text))
                    {
                        XtraMessageBox.Show(dialog, "Enter a name for the new build.", "Build name required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    target = _buildService.CreateBuild(newName.Text.Trim());
                }
                else
                {
                    target = builds[selector.SelectedIndex - 1];
                }

                var added = new List<string>();
                var failed = new List<string>();
                foreach (var item in verified)
                {
                    try
                    {
                        _buildService.AddComponent(target.Id, item.Product.ProductId, 1);
                        added.Add(GetProductName(item.Product));
                    }
                    catch (Exception ex) { failed.Add($"{GetProductName(item.Product)}: {ex.Message}"); }
                }

                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
                string message = $"Added: {added.Count}\nFailed: {failed.Count}";
                if (failed.Count > 0) message += "\n\n" + string.Join("\n", failed);
                XtraMessageBox.Show(this, message, "AI recommendations", MessageBoxButtons.OK, failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                LoadBuildChoices(target.Id);
                RefreshBuildData();
            }
            catch (Exception ex) { XtraMessageBox.Show(dialog, ex.Message, "Add recommendations", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        dialog.Controls.AddRange(new Control[] { heading, selectorLabel, selector, newName, summary, ok, cancel });
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        dialog.ShowDialog(this);
    }

    // ---------------------------------------------------------------------
    // Shared UI helpers and data projections
    // ---------------------------------------------------------------------

    private static PanelControl CreatePageSurface()
    {
        var page = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(8)
        };
        SetPanelBackColor(page, ThemeManager.PaleBlue);
        return page;
    }

    private static void SetPanelBackColor(PanelControl panel, Color color)
    {
        panel.Appearance.Options.UseBackColor = true;
        panel.Appearance.BackColor = color;
    }

    private static void ClearAndDisposeControls(Control parent)
    {
        foreach (Control child in parent.Controls.Cast<Control>().ToList())
        {
            parent.Controls.Remove(child);
            child.Dispose();
        }
    }

    private static ComboBoxEdit CreateCombo(IEnumerable<string> items, int selectedIndex)
    {
        var combo = new ComboBoxEdit();
        combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        combo.Properties.Items.AddRange(items.Cast<object>().ToArray());
        if (combo.Properties.Items.Count > 0)
            combo.SelectedIndex = Math.Clamp(selectedIndex, 0, combo.Properties.Items.Count - 1);
        return combo;
    }

    private static LookUpEdit CreateLookup()
    {
        var lookup = new LookUpEdit();
        lookup.Properties.NullText = "Select...";
        lookup.Properties.ShowHeader = false;
        lookup.Properties.ShowFooter = false;
        lookup.Properties.TextEditStyle = TextEditStyles.Standard;
        return lookup;
    }

    private static void BindLookup<T>(LookUpEdit lookup, List<T> data, string displayMember, string valueMember)
    {
        lookup.Properties.DataSource = null;
        lookup.Properties.Columns.Clear();
        lookup.Properties.DataSource = data;
        lookup.Properties.DisplayMember = displayMember;
        lookup.Properties.ValueMember = valueMember;
        lookup.Properties.Columns.Add(new LookUpColumnInfo(displayMember));
        lookup.Properties.NullText = data.Count == 0 ? "No products available" : "Select...";
    }

    private LabelControl CreateMetricLabel(string caption, string value, int x, int y, int width)
    {
        bool isTotal = string.Equals(caption, "Total", StringComparison.OrdinalIgnoreCase);
        return new LabelControl
        {
            Text = $"{caption}: {value}",
            Location = new Point(x, y + 22),
            Size = new Size(width, 32),
            Tag = caption,
            Appearance =
            {
                Font = new Font("Segoe UI", isTotal ? 13F : 11.5F, FontStyle.Bold),
                ForeColor = isTotal ? ThemeManager.DeepBlue : ThemeManager.MutedText
            }
        };
    }

    private static void SetMetricValue(LabelControl valueLabel, string value)
    {
        string caption = Convert.ToString(valueLabel.Tag) ?? string.Empty;
        valueLabel.Text = $"{caption}: {value}";
    }

    private static string GetProductCategory(Product product) => product switch
    {
        Cpu => "CPU",
        Gpu => "GPU",
        Motherboard => "Motherboard",
        Ram => "RAM",
        Ssd => "SSD",
        HardwareForge.Models.Monitor => "Monitor",
        _ => "Product"
    };

    private static string GetProductName(Product product)
    {
        if (!string.IsNullOrWhiteSpace(product.Name)) return product.Name!;
        return product switch
        {
            Ram ram => $"RAM {ram.capacity}",
            Ssd ssd => $"SSD {ssd.capacity}",
            HardwareForge.Models.Monitor monitor => $"Monitor {monitor.Resolution} {monitor.RefreshRate}",
            _ => product.GetType().Name
        };
    }

    private static string GetProductSpecifications(Product product) => product switch
    {
        Cpu cpu => $"Socket: {cpu.Socket}  •  Benchmark: {cpu.CpuBenchmark:N0}",
        Gpu gpu => $"GPU Benchmark: {gpu.GpuBenchmark:N0}",
        Motherboard board => $"Socket: {board.Socket}",
        Ram ram => $"Capacity: {ram.capacity}",
        Ssd ssd => $"Capacity: {ssd.capacity}",
        HardwareForge.Models.Monitor monitor => $"{monitor.Resolution}  •  {monitor.RefreshRate}",
        _ => "Specifications unavailable"
    };

    private static Color AccentForCategory(string category) => ThemeManager.AccentBlue;

    private static bool Contains(string? source, string search) =>
        source != null && source.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static void ShowOperationError(string operation, Exception exception) =>
        XtraMessageBox.Show($"{operation} failed.\n\n{exception.Message}", "Hardware Forge", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private sealed class ProductLookup
    {
        public string ProductId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
    }

    private sealed class BuildLookup
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    private sealed class ComparisonAttributeRow
    {
        public string Attribute { get; set; } = string.Empty;
        public string ProductA { get; set; } = string.Empty;
        public string ProductB { get; set; } = string.Empty;
    }

    private sealed class BuildComponentGridRow
    {
        public int ComponentId { get; set; }
        public string ProductId { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    /// <summary>
    /// Small vector-style hardware glyph, painted directly by WinForms.
    /// It uses a solid theme surface (never Color.Transparent), avoiding the
    /// unsupported transparent-background path that caused the reported crash.
    /// </summary>
    private sealed class HardwareCategoryIcon : Control
    {
        private readonly string _category;

        public HardwareCategoryIcon(string category)
        {
            _category = category;
            BackColor = ThemeManager.SoftBlue;
            ForeColor = ThemeManager.DeepBlue;
            Size = new Size(56, 56);
            Margin = Padding.Empty;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(ClientSize.Width, ClientSize.Height) / 56f;
            graphics.TranslateTransform(
                (ClientSize.Width - 56f * scale) / 2f,
                (ClientSize.Height - 56f * scale) / 2f);
            graphics.ScaleTransform(scale, scale);

            using var pen = new Pen(ForeColor, 2.4f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            switch (_category)
            {
                case "CPU":
                    graphics.DrawRectangle(pen, 17, 17, 22, 22);
                    graphics.DrawRectangle(pen, 23, 23, 10, 10);
                    for (int offset = 0; offset <= 16; offset += 8)
                    {
                        graphics.DrawLine(pen, 21 + offset, 11, 21 + offset, 17);
                        graphics.DrawLine(pen, 21 + offset, 39, 21 + offset, 45);
                        graphics.DrawLine(pen, 11, 21 + offset, 17, 21 + offset);
                        graphics.DrawLine(pen, 39, 21 + offset, 45, 21 + offset);
                    }
                    break;

                case "GPU":
                    graphics.DrawRectangle(pen, 6, 16, 44, 25);
                    graphics.DrawEllipse(pen, 16, 20, 17, 17);
                    graphics.DrawEllipse(pen, 22, 26, 5, 5);
                    graphics.DrawLine(pen, 39, 20, 39, 36);
                    graphics.DrawLine(pen, 44, 22, 44, 34);
                    graphics.DrawLine(pen, 14, 41, 14, 46);
                    graphics.DrawLine(pen, 20, 41, 20, 46);
                    break;

                case "Motherboard":
                    graphics.DrawRectangle(pen, 10, 6, 36, 44);
                    graphics.DrawRectangle(pen, 20, 17, 16, 16);
                    graphics.DrawRectangle(pen, 14, 11, 4, 4);
                    graphics.DrawRectangle(pen, 38, 37, 4, 6);
                    graphics.DrawLine(pen, 28, 6, 28, 13);
                    graphics.DrawLine(pen, 36, 25, 43, 25);
                    graphics.DrawLine(pen, 12, 39, 20, 39);
                    graphics.DrawLine(pen, 28, 33, 28, 46);
                    break;

                case "RAM":
                    graphics.DrawRectangle(pen, 5, 18, 46, 19);
                    for (int x = 10; x <= 40; x += 10)
                        graphics.DrawRectangle(pen, x, 22, 6, 9);
                    for (int x = 10; x <= 42; x += 8)
                        graphics.DrawLine(pen, x, 37, x, 43);
                    graphics.DrawLine(pen, 9, 43, 45, 43);
                    break;

                case "SSD":
                    graphics.DrawRectangle(pen, 12, 6, 32, 44);
                    graphics.DrawRectangle(pen, 19, 16, 18, 17);
                    graphics.DrawLine(pen, 19, 39, 37, 39);
                    graphics.DrawEllipse(pen, 25, 10, 6, 3);
                    break;

                case "Monitor":
                    graphics.DrawRectangle(pen, 6, 7, 44, 30);
                    graphics.DrawRectangle(pen, 11, 12, 34, 20);
                    graphics.DrawLine(pen, 28, 37, 28, 45);
                    graphics.DrawLine(pen, 18, 48, 38, 48);
                    graphics.DrawLine(pen, 22, 45, 34, 45);
                    break;

                default:
                    graphics.DrawEllipse(pen, 10, 10, 36, 36);
                    graphics.DrawLine(pen, 18, 28, 38, 28);
                    graphics.DrawLine(pen, 28, 18, 28, 38);
                    break;
            }
        }
    }
}
