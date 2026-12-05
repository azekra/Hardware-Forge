using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Windows.Forms;
using HardwareForge.Models;
using HardwareForge.Services;

namespace HardwareForge
{
    /// <summary>
    /// Partial class encapsulating AI Advisor Chat UI functionality.
    /// Handles chat interface, message processing, and "Add to My Builds" integration.
    /// </summary>
    public partial class MainForm : Form
    {
        // AI Advisor page controls (persisted across page navigation)
        private Panel? _aiAdvisorPanel;
        private RichTextBox _chatDisplayBox = null!;
        private TextBox _messageInput = null!;
        private Button _sendButton = null!;
        private Label _loadingLabel = null!;
        private ComboBox _languageSelector = null!;
        private NumericUpDown _budgetInput = null!;
        private TextBox _useCaseInput = null!;
        private Panel _recommendationsPanel = null!;
        private Label _aiTitleLabel = null!;
        private Label _aiDescLabel = null!;
        private Label _langLabel = null!;
        private Label _budgetLabel = null!;
        private Label _useCaseLabel = null!;
        private Label _messageLabel = null!;

        private AIAdvisorService? _aiAdvisorService;
        private AIAdvisorResponse? _lastAdvisorResponse;

        /// <summary>
        /// Shows the AI Advisor chat page while preserving service state and chat history.
        /// </summary>
        private void ShowAIAdvisorPage()
        {
            _currentPage = "AI Advisor";
            _contentPanel.AutoScroll = false;
            _contentPanel.Controls.Clear();

            _aiAdvisorService ??= new AIAdvisorService(
                new FallbackAIResponseProvider(new OpenRouterService(), new GeminiService()),
                _productService,
                _comparisonService,
                _compatibilityService);

            if (_aiAdvisorPanel == null)
            {
                InitializeAIAdvisorPanel();
            }

            _contentPanel.Controls.Add(_aiAdvisorPanel);
            _aiAdvisorPanel!.BringToFront();
            _messageInput.Focus();
        }

        private void InitializeAIAdvisorPanel()
        {
            _aiAdvisorPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            // Top settings panel with clean non-overlapping rows
            var settingsPanel = new Panel
            {
                Height = 122,
                Dock = DockStyle.Top,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _aiTitleLabel = new Label
            {
                Text = "AI Advisor Chat",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 10)
            };

            _aiDescLabel = new Label
            {
                Text = "Get AI-powered hardware recommendations based on your needs.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.DimGray,
                AutoSize = true,
                Location = new Point(20, 46)
            };

            _langLabel = new Label
            {
                Text = "Language:",
                AutoSize = true,
                Location = new Point(20, 81)
            };

            _languageSelector = new ComboBox
            {
                Location = new Point(95, 78),
                Width = 110,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };
            _languageSelector.Items.AddRange(new object[] { "English", "Turkish" });
            _languageSelector.SelectedIndex = 0;

            _budgetLabel = new Label
            {
                Text = "Budget (USD):",
                AutoSize = true,
                Location = new Point(220, 81)
            };

            _budgetInput = new NumericUpDown
            {
                Location = new Point(325, 78),
                Width = 100,
                Minimum = 0,
                Maximum = 100000,
                Value = 0,
                Font = new Font("Segoe UI", 10)
            };

            _useCaseLabel = new Label
            {
                Text = "Use Case:",
                AutoSize = true,
                Location = new Point(440, 81)
            };

            _useCaseInput = new TextBox
            {
                Location = new Point(515, 78),
                Width = 250,
                Font = new Font("Segoe UI", 10),
                PlaceholderText = "e.g., gaming, workstation, streaming"
            };

            settingsPanel.Controls.Add(_aiTitleLabel);
            settingsPanel.Controls.Add(_aiDescLabel);
            settingsPanel.Controls.Add(_langLabel);
            settingsPanel.Controls.Add(_languageSelector);
            settingsPanel.Controls.Add(_budgetLabel);
            settingsPanel.Controls.Add(_budgetInput);
            settingsPanel.Controls.Add(_useCaseLabel);
            settingsPanel.Controls.Add(_useCaseInput);

            // Recommendations panel (hidden until recommendations arrive)
            _recommendationsPanel = new Panel
            {
                Height = 0,
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(240, 248, 255),
                AutoScroll = true,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            // Chat display area
            _chatDisplayBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(5)
            };

            // Input area at bottom with responsive anchoring (thin, single-line bar)
            var inputPanel = new Panel
            {
                Height = 60,
                Width = 860,
                Dock = DockStyle.Bottom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _messageLabel = new Label
            {
                Text = "Your message (Ctrl+Enter to send):",
                AutoSize = true,
                Location = new Point(15, 4)
            };

            _messageInput = new TextBox
            {
                Location = new Point(15, 24),
                Width = 715,
                Height = 22,
                Multiline = true,
                Font = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.FixedSingle,
                AcceptsTab = false,
                AcceptsReturn = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _sendButton = new Button
            {
                Text = "Send",
                Location = new Point(745, 24),
                Size = new Size(100, 22),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _sendButton.FlatAppearance.BorderSize = 0;
            _sendButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 90, 180);

            _loadingLabel = new Label
            {
                Text = "Processing...",
                AutoSize = true,
                Location = new Point(15, 46),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8, FontStyle.Italic),
                Visible = false
            };

            inputPanel.Controls.Add(_messageLabel);
            inputPanel.Controls.Add(_messageInput);
            inputPanel.Controls.Add(_sendButton);
            inputPanel.Controls.Add(_loadingLabel);

            // Dock order: Fill first, then Top/Bottom
            _aiAdvisorPanel.Controls.Add(_chatDisplayBox);
            _aiAdvisorPanel.Controls.Add(_recommendationsPanel);
            _aiAdvisorPanel.Controls.Add(inputPanel);
            _aiAdvisorPanel.Controls.Add(settingsPanel);

            // Wire up event handlers once
            _sendButton.Click += SendButton_Click;
            _messageInput.KeyDown += MessageInput_KeyDown;
            _languageSelector.SelectedIndexChanged += LanguageSelector_SelectedIndexChanged;

            AppendChatMessage("Assistant", "Welcome to AI Advisor! Tell me what kind of hardware you need.", Color.Blue);
        }

        private bool IsTurkishSelected()
        {
            return string.Equals(_languageSelector?.SelectedItem?.ToString(), "Turkish", StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyAIAdvisorLanguage()
        {
            bool isTurkish = IsTurkishSelected();
            _aiAdvisorService?.SetLanguage(isTurkish ? "tr" : "en");

            if (_aiTitleLabel == null)
                return;

            _aiTitleLabel.Text = isTurkish ? "AI Donanım Danışmanı" : "AI Advisor Chat";
            _aiDescLabel.Text = isTurkish
                ? "İhtiyaçlarınıza göre yapay zeka destekli donanım önerileri alın."
                : "Get AI-powered hardware recommendations based on your needs.";
            _langLabel.Text = isTurkish ? "Dil:" : "Language:";
            _budgetLabel.Text = isTurkish ? "Bütçe (USD):" : "Budget (USD):";
            _useCaseLabel.Text = isTurkish ? "Kullanım:" : "Use Case:";
            _useCaseInput.PlaceholderText = isTurkish
                ? "ör. oyun, iş istasyonu, yayın"
                : "e.g., gaming, workstation, streaming";
            _messageLabel.Text = isTurkish
                ? "Mesajınız (Göndermek için Ctrl+Enter):"
                : "Your message (Ctrl+Enter to send):";
            _sendButton.Text = isTurkish ? "Gönder" : "Send";
            _loadingLabel.Text = isTurkish ? "İşleniyor..." : "Processing...";

            if (_lastAdvisorResponse != null && _lastAdvisorResponse.ValidatedRecommendations.Count > 0)
            {
                DisplayValidatedRecommendations(_lastAdvisorResponse);
            }
        }

        /// <summary>
        /// Appends a message to the chat display.
        /// </summary>
        private void AppendChatMessage(string role, string message, Color color)
        {
            try
            {
                _chatDisplayBox.SelectionStart = _chatDisplayBox.TextLength;
                _chatDisplayBox.SelectionLength = 0;
                _chatDisplayBox.SelectionColor = color;
                _chatDisplayBox.SelectionFont = new Font("Segoe UI", 10, role == "Assistant" ? FontStyle.Bold : FontStyle.Regular);
                _chatDisplayBox.AppendText($"{role}: ");
                _chatDisplayBox.SelectionColor = Color.Black;
                _chatDisplayBox.SelectionFont = new Font("Segoe UI", 10);
                _chatDisplayBox.AppendText($"{message}\n\n");
                _chatDisplayBox.SelectionStart = _chatDisplayBox.TextLength;
                _chatDisplayBox.ScrollToCaret();
            }
            catch
            {
                // Failsafe if display fails
            }
        }

        /// <summary>
        /// Sends the user's message to the AI Advisor asynchronously.
        /// </summary>
        private async void SendButton_Click(object? sender, EventArgs? e)
        {
            try
            {
                bool isTurkish = IsTurkishSelected();
                string message = _messageInput.Text.Trim();

                if (string.IsNullOrEmpty(message))
                {
                    MessageBox.Show(
                        isTurkish ? "Lütfen bir mesaj girin." : "Please enter a message.",
                        isTurkish ? "Boş Mesaj" : "Empty Message",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                AppendChatMessage(isTurkish ? "Siz" : "You", message, Color.Green);
                _messageInput.Clear();

                _loadingLabel.Visible = true;
                _sendButton.Enabled = false;

                try
                {
                    string language = isTurkish ? "tr" : "en";
                    decimal? budget = _budgetInput.Value > 0 ? _budgetInput.Value : null;
                    string? useCase = string.IsNullOrWhiteSpace(_useCaseInput.Text) ? null : _useCaseInput.Text.Trim();

                    var request = new AIAdvisorRequest
                    {
                        Message = message,
                        Language = language,
                        Budget = budget,
                        UseCase = useCase
                    };

                    var response = await _aiAdvisorService!.ProcessMessageAsync(request);
                    _lastAdvisorResponse = response;

                    if (response.Error != null)
                    {
                        AppendChatMessage("Assistant", $"Error: {response.Error}", Color.Red);
                    }
                    else
                    {
                        AppendChatMessage("Assistant", response.Message, Color.Blue);

                        if (response.ValidatedRecommendations.Count > 0)
                        {
                            DisplayValidatedRecommendations(response);
                        }
                        else
                        {
                            _recommendationsPanel.Controls.Clear();
                            _recommendationsPanel.Visible = false;
                            _recommendationsPanel.Height = 0;
                        }

                        if (response.RejectedRecommendations.Count > 0)
                        {
                            DisplayRejectedRecommendations(response.RejectedRecommendations);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    AppendChatMessage("Assistant",
                        isTurkish ? "İstek zaman aşımına uğradı. Lütfen tekrar deneyin." : "Request timed out. Please try again.",
                        Color.Red);
                }
                catch (HttpRequestException ex)
                {
                    AppendChatMessage("Assistant", $"Network error: {ex.Message}", Color.Red);
                }
                catch (Exception ex)
                {
                    AppendChatMessage("Assistant", $"Unexpected error: {ex.Message}", Color.Red);
                }
                finally
                {
                    _loadingLabel.Visible = false;
                    _sendButton.Enabled = true;
                    _messageInput.Focus();
                }
            }
            catch
            {
                MessageBox.Show("An error occurred while processing your message.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Handles Ctrl+Enter key in message input.
        /// </summary>
        private void MessageInput_KeyDown(object? sender, KeyEventArgs? e)
        {
            if (e == null) return;

            if (e.KeyCode == Keys.Return && e.Control)
            {
                SendButton_Click(null, null);
                e.Handled = true;
            }
        }

        /// <summary>
        /// Handles language selection change.
        /// </summary>
        private void LanguageSelector_SelectedIndexChanged(object? sender, EventArgs e)
        {
            ApplyAIAdvisorLanguage();
        }

        /// <summary>
        /// Displays validated recommendations and an "Add All to My Builds" action.
        /// </summary>
        private void DisplayValidatedRecommendations(AIAdvisorResponse response)
        {
            try
            {
                bool isTurkish = IsTurkishSelected();
                var recommendations = response.ValidatedRecommendations;

                _recommendationsPanel.Controls.Clear();
                _recommendationsPanel.Visible = true;

                int panelWidth = Math.Max(600, _recommendationsPanel.ClientSize.Width);
                int yPos = 10;

                var titleLabel = new Label
                {
                    Text = isTurkish ? "✓ Doğrulanmış Öneriler" : "✓ Verified Recommendations",
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    ForeColor = Color.DarkGreen,
                    AutoSize = true,
                    Location = new Point(12, yPos)
                };

                var addAllButton = new Button
                {
                    Text = isTurkish ? "Tümünü Yapılarıma Ekle" : "Add All to My Builds",
                    Location = new Point(panelWidth - 205, yPos - 2),
                    Size = new Size(185, 30),
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    BackColor = Color.FromArgb(0, 120, 215),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Enabled = response.IsCompatible != false
                };
                addAllButton.FlatAppearance.BorderSize = 0;
                addAllButton.Click += (s, e) => AddAllToBuildButton_Click(response);

                _recommendationsPanel.Controls.Add(titleLabel);
                _recommendationsPanel.Controls.Add(addAllButton);
                yPos += 34;

                string summaryText = BuildRecommendationSummaryText(response, isTurkish);
                var summaryLabel = new Label
                {
                    Text = summaryText,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(40, 40, 40),
                    AutoSize = true,
                    MaximumSize = new Size(Math.Max(400, panelWidth - 40), 0),
                    Location = new Point(12, yPos)
                };
                _recommendationsPanel.Controls.Add(summaryLabel);
                yPos += Math.Max(24, summaryLabel.PreferredHeight + 8);

                foreach (var rec in recommendations)
                {
                    int cardWidth = Math.Max(480, panelWidth - 36);
                    var frame = new Panel
                    {
                        Location = new Point(12, yPos),
                        Width = cardWidth,
                        Height = 96,
                        BorderStyle = BorderStyle.FixedSingle,
                        BackColor = Color.White,
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };

                    var nameLabel = new Label
                    {
                        Text = $"{rec.Name} ({rec.Category})",
                        Font = new Font("Segoe UI", 10, FontStyle.Bold),
                        AutoSize = true,
                        Location = new Point(10, 8)
                    };

                    var priceLabel = new Label
                    {
                        Text = isTurkish
                            ? $"Fiyat: ${rec.Price:F2} | ID: {rec.ProductId}"
                            : $"Price: ${rec.Price:F2} | ID: {rec.ProductId}",
                        Font = new Font("Segoe UI", 9),
                        AutoSize = true,
                        Location = new Point(10, 32)
                    };

                    var specsLabel = new Label
                    {
                        Text = isTurkish ? $"Özellikler: {rec.Specifications}" : $"Specs: {rec.Specifications}",
                        Font = new Font("Segoe UI", 9),
                        AutoSize = true,
                        Location = new Point(10, 54),
                        MaximumSize = new Size(Math.Max(250, cardWidth - 180), 36)
                    };

                    var addButton = new Button
                    {
                        Text = isTurkish ? "Yapılarıma Ekle" : "Add to My Builds",
                        Location = new Point(cardWidth - 155, 12),
                        Size = new Size(142, 30),
                        Font = new Font("Segoe UI", 9),
                        BackColor = Color.FromArgb(34, 177, 76),
                        ForeColor = Color.White,
                        FlatStyle = FlatStyle.Flat,
                        Cursor = Cursors.Hand,
                        Tag = rec.ProductId,
                        Anchor = AnchorStyles.Top | AnchorStyles.Right
                    };
                    addButton.FlatAppearance.BorderSize = 0;
                    addButton.Click += (s, e) => AddToBuildButton_Click(rec);

                    frame.Controls.Add(nameLabel);
                    frame.Controls.Add(priceLabel);
                    frame.Controls.Add(specsLabel);
                    frame.Controls.Add(addButton);

                    _recommendationsPanel.Controls.Add(frame);
                    yPos += 104;
                }

                _recommendationsPanel.Height = Math.Min(yPos + 12, 360);
            }
            catch (Exception ex)
            {
                AppendChatMessage("System", $"Error displaying recommendations: {ex.Message}", Color.Red);
            }
        }

        private string BuildRecommendationSummaryText(AIAdvisorResponse response, bool isTurkish)
        {
            decimal total = response.DatabaseTotal ?? response.ValidatedRecommendations.Sum(r => r.Price);
            string budgetStatus = response.IsWithinBudget switch
            {
                true => isTurkish ? "Bütçe içinde" : "Within budget",
                false => isTurkish ? "Bütçeyi aşıyor" : "Exceeds budget",
                null => isTurkish ? "Bütçe belirtilmedi" : "No budget set"
            };
            string compatStatus = response.IsCompatible switch
            {
                true => isTurkish ? "Uyumlu" : "Compatible",
                false => isTurkish ? "Uyumsuz (CPU/Anakart)" : "Incompatible (CPU/Motherboard)",
                null => isTurkish ? "Kontrol edilmedi" : "Not checked"
            };

            return isTurkish
                ? $"Ürün Sayısı: {response.ValidatedRecommendations.Count} | Veritabanı Toplamı: ${total:F2} | Bütçe: {budgetStatus} | Uyumluluk: {compatStatus}"
                : $"Products: {response.ValidatedRecommendations.Count} | Database Total: ${total:F2} | Budget: {budgetStatus} | Compatibility: {compatStatus}";
        }

        /// <summary>
        /// Displays rejected recommendations.
        /// </summary>
        private void DisplayRejectedRecommendations(Dictionary<string, string> rejections)
        {
            try
            {
                bool isTurkish = IsTurkishSelected();
                AppendChatMessage(
                    "Assistant",
                    isTurkish ? "⚠ Bazı ürünler önerilemedi:" : "⚠ Some products could not be recommended:",
                    Color.Orange);

                foreach (var kvp in rejections)
                {
                    AppendChatMessage("System", $"• {kvp.Key}: {kvp.Value}", Color.OrangeRed);
                }
            }
            catch
            {
                // Failsafe
            }
        }

        /// <summary>
        /// Handles "Add to My Builds" button click for a single verified recommendation.
        /// </summary>
        private void AddToBuildButton_Click(ValidatedRecommendation recommendation)
        {
            AddRecommendationsToBuildDialog(new List<ValidatedRecommendation> { recommendation }, isBulk: false);
        }

        /// <summary>
        /// Handles "Add All to My Builds" button click for all validated recommendations.
        /// </summary>
        private void AddAllToBuildButton_Click(AIAdvisorResponse response)
        {
            if (response.ValidatedRecommendations.Count == 0)
            {
                MessageBox.Show("No validated recommendations to add.", "No Products", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AddRecommendationsToBuildDialog(response.ValidatedRecommendations, isBulk: true, response: response);
        }

        /// <summary>
        /// Opens a non-overlapping dialog showing summary, build selection/creation, pre-add validation,
        /// and partial failure reporting when adding one or more recommendations to My Builds.
        /// </summary>
        private void AddRecommendationsToBuildDialog(
            List<ValidatedRecommendation> recommendations,
            bool isBulk,
            AIAdvisorResponse? response = null)
        {
            try
            {
                bool isTurkish = IsTurkishSelected();

                // Pre-validate all products exist in DB and check internal CPU/Motherboard compatibility
                var preValidationErrors = ValidateRecommendationsBeforeAdd(recommendations, out var verifiedList);
                if (verifiedList.Count == 0 || preValidationErrors.Count > 0 && isBulk && !verifiedList.Any())
                {
                    MessageBox.Show(
                        string.Join(Environment.NewLine, preValidationErrors),
                        isTurkish ? "Doğrulama Hatası" : "Validation Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                // Prevent incompatible CPU/Motherboard set from being added together
                if (TryGetInternalCompatibilityError(verifiedList, out string internalCompatError))
                {
                    MessageBox.Show(
                        internalCompatError,
                        isTurkish ? "Uyumluluk Hatası" : "Compatibility Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                var builds = _buildService.GetAllBuilds();

                decimal dbTotal = verifiedList.Sum(r => r.Price);
                decimal? currentBudget = _budgetInput.Value > 0 ? _budgetInput.Value : response?.IsWithinBudget != null ? _aiAdvisorService?.CurrentBudget : null;
                string budgetText = currentBudget.HasValue
                    ? (dbTotal <= currentBudget.Value
                        ? (isTurkish ? $"Bütçe içinde (${currentBudget.Value:F2})" : $"Within budget (${currentBudget.Value:F2})")
                        : (isTurkish ? $"Bütçeyi aşıyor (${currentBudget.Value:F2})" : $"Exceeds budget (${currentBudget.Value:F2})"))
                    : (isTurkish ? "Bütçe belirtilmedi" : "No budget set");

                string compatText = isTurkish ? "Uyumlu" : "Compatible";

                var summarySb = new StringBuilder();
                summarySb.AppendLine(isTurkish ? "Seçilen Ürünler:" : "Selected Products:");
                foreach (var rec in verifiedList)
                {
                    summarySb.AppendLine($"• [{rec.Category.ToUpperInvariant()}] {rec.Name} ({rec.ProductId}) - ${rec.Price:F2}");
                }
                if (preValidationErrors.Count > 0)
                {
                    summarySb.AppendLine();
                    summarySb.AppendLine(isTurkish ? "Atlanan Geçersiz Ürünler:" : "Skipped Invalid Products:");
                    foreach (var err in preValidationErrors)
                        summarySb.AppendLine($"• {err}");
                }
                summarySb.AppendLine();
                summarySb.AppendLine(isTurkish
                    ? $"Veritabanı Toplamı: ${dbTotal:F2}"
                    : $"Database Total: ${dbTotal:F2}");
                summarySb.AppendLine(isTurkish
                    ? $"Bütçe Durumu: {budgetText}"
                    : $"Budget Status: {budgetText}");
                summarySb.AppendLine(isTurkish
                    ? $"Uyumluluk Durumu: {compatText}"
                    : $"Compatibility Status: {compatText}");

                using var dialog = new Form
                {
                    Text = isBulk
                        ? (isTurkish ? "Tümünü Yapılarıma Ekle" : "Add All to My Builds")
                        : (isTurkish ? "Yapılarıma Ekle" : "Add to My Builds"),
                    Width = 520,
                    Height = 450,
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                };

                var summaryBox = new TextBox
                {
                    Location = new Point(20, 15),
                    Size = new Size(465, 185),
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Font = new Font("Segoe UI", 9.5F),
                    BackColor = Color.FromArgb(248, 250, 252),
                    Text = summarySb.ToString()
                };

                var selectLabel = new Label
                {
                    Text = isTurkish ? "Hedef yapı seçin:" : "Select target build:",
                    AutoSize = true,
                    Location = new Point(20, 212)
                };

                var buildCombo = new ComboBox
                {
                    Location = new Point(20, 236),
                    Width = 465,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 10)
                };

                buildCombo.Items.Add(isTurkish ? "[Yeni Yapı Oluştur]" : "[Create New Build]");
                foreach (var b in builds)
                {
                    buildCombo.Items.Add($"{b.Name} (#{b.Id})");
                }
                buildCombo.SelectedIndex = 0;

                var newBuildLabel = new Label
                {
                    Text = isTurkish ? "Yeni yapı adı:" : "New build name:",
                    AutoSize = true,
                    Location = new Point(20, 275),
                    Visible = true
                };

                var newBuildText = new TextBox
                {
                    Location = new Point(20, 299),
                    Width = 465,
                    Font = new Font("Segoe UI", 10),
                    PlaceholderText = isTurkish ? "ör. AI Önerilen Sistem" : "e.g., AI Recommended Build",
                    Visible = true
                };

                buildCombo.SelectedIndexChanged += (s, e) =>
                {
                    bool isNewBuild = buildCombo.SelectedIndex == 0;
                    newBuildLabel.Visible = isNewBuild;
                    newBuildText.Visible = isNewBuild;
                };

                var okButton = new Button
                {
                    Text = isBulk
                        ? (isTurkish ? "Tümünü Ekle" : "Add All")
                        : (isTurkish ? "Ekle" : "Add"),
                    Location = new Point(275, 355),
                    Size = new Size(100, 34),
                    BackColor = Color.FromArgb(34, 177, 76),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                okButton.FlatAppearance.BorderSize = 0;

                var cancelButton = new Button
                {
                    Text = isTurkish ? "İptal" : "Cancel",
                    Location = new Point(385, 355),
                    Size = new Size(100, 34),
                    DialogResult = DialogResult.Cancel
                };

                okButton.Click += (s, e) =>
                {
                    try
                    {
                        Build? targetBuild = null;
                        bool createdNewBuild = false;

                        if (buildCombo.SelectedIndex == 0)
                        {
                            string buildName = newBuildText.Text.Trim();
                            if (string.IsNullOrEmpty(buildName))
                            {
                                MessageBox.Show(
                                    isTurkish ? "Lütfen bir yapı adı girin." : "Please enter a build name.",
                                    isTurkish ? "Yapı Adı Gerekli" : "Build Name Required",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                                return;
                            }

                            targetBuild = _buildService.CreateBuild(buildName);
                            createdNewBuild = true;
                        }
                        else
                        {
                            int buildIndex = buildCombo.SelectedIndex - 1;
                            if (buildIndex >= 0 && buildIndex < builds.Count)
                                targetBuild = builds[buildIndex];
                        }

                        if (targetBuild == null)
                        {
                            MessageBox.Show("Build not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        var addedItems = new List<string>();
                        var failedItems = new List<string>(preValidationErrors);

                        foreach (var rec in verifiedList)
                        {
                            try
                            {
                                _buildService.AddComponent(targetBuild.Id, rec.ProductId, 1);
                                addedItems.Add($"{rec.Name} ({rec.ProductId})");
                            }
                            catch (Exception ex)
                            {
                                failedItems.Add($"{rec.Name} ({rec.ProductId}): {ex.Message}");
                            }
                        }

                        // Refresh My Builds if any item was added or a new build was created
                        if (addedItems.Count > 0 || createdNewBuild)
                        {
                            LoadBuilds(targetBuild.Id);
                        }

                        if (failedItems.Count == 0)
                        {
                            MessageBox.Show(
                                isTurkish
                                    ? $"{addedItems.Count} ürün '{targetBuild.Name}' yapısına eklendi."
                                    : $"Successfully added {addedItems.Count} product(s) to build '{targetBuild.Name}'.",
                                isTurkish ? "Başarılı" : "Success",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);

                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                        else if (addedItems.Count > 0)
                        {
                            var partialMsg = new StringBuilder();
                            partialMsg.AppendLine(isTurkish
                                ? $"'{targetBuild.Name}' yapısına {addedItems.Count} ürün eklendi, {failedItems.Count} ürün eklenemedi:"
                                : $"Added {addedItems.Count} product(s) to '{targetBuild.Name}', but {failedItems.Count} failed:");
                            partialMsg.AppendLine();
                            partialMsg.AppendLine(isTurkish ? "Eklenenler:" : "Added:");
                            foreach (var a in addedItems)
                                partialMsg.AppendLine($"• {a}");
                            partialMsg.AppendLine();
                            partialMsg.AppendLine(isTurkish ? "Eklenemeyenler:" : "Failed:");
                            foreach (var f in failedItems)
                                partialMsg.AppendLine($"• {f}");

                            MessageBox.Show(
                                partialMsg.ToString(),
                                isTurkish ? "Kısmi Başarı" : "Partial Failure",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);

                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                        else
                        {
                            MessageBox.Show(
                                string.Join(Environment.NewLine, failedItems),
                                isTurkish ? "Ekleme Başarısız" : "Add Failed",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                dialog.Controls.Add(summaryBox);
                dialog.Controls.Add(selectLabel);
                dialog.Controls.Add(buildCombo);
                dialog.Controls.Add(newBuildLabel);
                dialog.Controls.Add(newBuildText);
                dialog.Controls.Add(okButton);
                dialog.Controls.Add(cancelButton);
                dialog.CancelButton = cancelButton;

                dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding to builds: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<string> ValidateRecommendationsBeforeAdd(
            List<ValidatedRecommendation> recommendations,
            out List<ValidatedRecommendation> verifiedList)
        {
            var errors = new List<string>();
            verifiedList = new List<ValidatedRecommendation>();

            foreach (var rec in recommendations)
            {
                var dbProduct = _productService.GetProductById(rec.ProductId);
                if (dbProduct == null)
                {
                    errors.Add($"{rec.ProductId}: Product does not exist in the database.");
                    continue;
                }

                verifiedList.Add(rec);
            }

            return errors;
        }

        private bool TryGetInternalCompatibilityError(
            List<ValidatedRecommendation> recommendations,
            out string errorMessage)
        {
            var cpus = recommendations.Where(r => r.Product is Cpu).ToList();
            var motherboards = recommendations.Where(r => r.Product is Motherboard).ToList();

            foreach (var cpu in cpus)
            {
                foreach (var motherboard in motherboards)
                {
                    if (!_compatibilityService.AreCpuAndMotherboardCompatible(cpu.ProductId, motherboard.ProductId))
                    {
                        errorMessage = _compatibilityService.GetCpuMotherboardCompatibilityMessage(
                            cpu.ProductId, motherboard.ProductId);
                        return true;
                    }
                }
            }

            errorMessage = string.Empty;
            return false;
        }
    }
}
