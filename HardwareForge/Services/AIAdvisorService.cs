using System.Net.Http;
using HardwareForge.Models;
using System.Text.Json;

namespace HardwareForge.Services;

/// <summary>
/// AI Advisor Service that combines Gemini API with real product data.
/// Handles hardware recommendations in English and Turkish.
/// Maintains conversation context for multi-turn interactions.
/// </summary>
public class AIAdvisorService
{
    private readonly IAIResponseProvider _geminiService;
    private readonly ProductService _productService;
    private readonly CompatibilityService _compatibilityService;
    private readonly ComparisonService _comparisonService;
    private readonly AIAdvisorContext _context;

    /// <summary>
    /// Initializes the AI Advisor Service with required dependencies.
    /// </summary>
    /// <param name="geminiService">Service for Gemini API communication.</param>
    /// <param name="productService">Service for accessing product database.</param>
    /// <param name="comparisonService">Service for comparing products.</param>
    public AIAdvisorService(
        GeminiService geminiService,
        ProductService productService,
        ComparisonService comparisonService)
        : this(geminiService as IAIResponseProvider ?? throw new ArgumentNullException(nameof(geminiService)), productService, comparisonService, new CompatibilityService(productService.DatabaseContext))
    {
    }

    public AIAdvisorService(
        IAIResponseProvider aiResponseProvider,
        ProductService productService,
        ComparisonService comparisonService,
        CompatibilityService compatibilityService)
    {
        _geminiService = aiResponseProvider ?? throw new ArgumentNullException(nameof(aiResponseProvider));
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        _comparisonService = comparisonService ?? throw new ArgumentNullException(nameof(comparisonService));
        _compatibilityService = compatibilityService ?? throw new ArgumentNullException(nameof(compatibilityService));
        _context = new AIAdvisorContext();
    }


    /// <summary>
    /// Processes a user message and returns an AI recommendation response.
    /// Integrates with the database to provide real product recommendations.
    /// </summary>
    /// <param name="request">User's request containing message, language, budget, and use case.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>AI advisor response with recommendations.</returns>
    public async Task<AIAdvisorResponse> ProcessMessageAsync(
        AIAdvisorRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = new AIAdvisorResponse();

        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request?.Message))
            {
                response.Error = "Message cannot be empty.";
                response.IsGeminiAvailable = _geminiService.IsConfigured();
                return response;
            }

            // Check AI provider availability
            if (!_geminiService.IsConfigured())
            {
                response.Error = "AI provider is not configured. Set OPENROUTER_API_KEY or GEMINI_API_KEY environment variable.";
                response.IsGeminiAvailable = false;
                return response;
            }

            response.IsGeminiAvailable = true;

            // Update context with new information
            UpdateContext(request);

            // Build prompt with database context
            string enrichedPrompt = BuildEnrichedPrompt(request);

            // Get AI recommendation from Gemini
            string aiResponse = await _geminiService.GetHardwareRecommendationAsync(
                enrichedPrompt,
                cancellationToken);

            // Add user message to history
            _context.History.Add(new ConversationMessage
            {
                Role = "user",
                Content = request.Message,
                Timestamp = DateTime.UtcNow
            });

            // Add assistant response to history
            _context.History.Add(new ConversationMessage
            {
                Role = "assistant",
                Content = aiResponse,
                Timestamp = DateTime.UtcNow
            });

            var envelope = ParseRecommendationEnvelope(aiResponse);
            ValidateRecommendations(envelope, response);
            response.Message = BuildValidatedMessage(envelope, response);
        }
        catch (InvalidOperationException ex)
        {
            response.Error = ex.Message;
            response.Message = ex.Message;
            response.IsGeminiAvailable = _geminiService.IsConfigured();
        }
        catch (JsonException ex)
        {
            response.Error = $"The AI recommendation contains malformed JSON: {ex.Message}";
            response.Message = response.Error;
            response.IsGeminiAvailable = _geminiService.IsConfigured();
        }
        catch (HttpRequestException ex)
        {
            response.Error = $"Network error: {ex.Message}";
            response.IsGeminiAvailable = _geminiService.IsConfigured();
        }
        catch (OperationCanceledException ex)
        {
            response.Error = $"Request timeout: {ex.Message}";
            response.IsGeminiAvailable = _geminiService.IsConfigured();
        }
        catch (Exception ex)
        {
            response.Error = $"Unexpected error: {ex.Message}";
            response.IsGeminiAvailable = _geminiService.IsConfigured();
        }

        return response;
    }

    private static AIRecommendationEnvelope ParseRecommendationEnvelope(string aiResponse)
    {
        if (string.IsNullOrWhiteSpace(aiResponse))
            throw new InvalidOperationException("The AI returned an empty recommendation.");

        int start = aiResponse.IndexOf('{');
        int end = aiResponse.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new InvalidOperationException("The AI recommendation is not valid structured JSON.");

        string json = aiResponse[start..(end + 1)];
        var envelope = JsonSerializer.Deserialize<AIRecommendationEnvelope>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (envelope?.Recommendations == null || envelope.Recommendations.Count == 0)
            throw new InvalidOperationException("The AI recommendation contains no products.");

        return envelope;
    }

    private void ValidateRecommendations(
        AIRecommendationEnvelope envelope,
        AIAdvisorResponse response)
    {
        foreach (var item in envelope.Recommendations!)
        {
            string productId = item.ProductId?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(productId))
            {
                response.RejectedRecommendations["<missing>"] = "The recommendation does not contain a product ID.";
                continue;
            }

            var product = _productService.GetProductById(productId);
            if (product == null)
            {
                response.RejectedRecommendations[productId] = "Product ID does not exist in the database.";
                continue;
            }

            if (response.ValidatedRecommendations.Any(r =>
                    string.Equals(r.ProductId, product.ProductId, StringComparison.OrdinalIgnoreCase)))
            {
                response.RejectedRecommendations[productId] = "Product ID was recommended more than once.";
                continue;
            }

            string actualCategory = GetProductCategory(product);
            if (!string.Equals(actualCategory, NormalizeCategory(item.Category), StringComparison.OrdinalIgnoreCase))
            {
                response.RejectedRecommendations[productId] =
                    $"Category mismatch. Database category is '{actualCategory}'.";
                continue;
            }

            response.RecommendedProductIds.Add(product.ProductId);
            response.ValidatedRecommendations.Add(new ValidatedRecommendation
            {
                ProductId = product.ProductId,
                Category = actualCategory,
                Name = product.Name ?? product.ProductId,
                Price = product.Price,
                Specifications = GetDatabaseSpecifications(product),
                Product = product
            });
        }

        var cpus = response.ValidatedRecommendations
            .Where(r => r.Product is Cpu)
            .ToList();
        var motherboards = response.ValidatedRecommendations
            .Where(r => r.Product is Motherboard)
            .ToList();

        response.IsCompatible = true;
        foreach (var cpu in cpus)
        {
            foreach (var motherboard in motherboards)
            {
                if (!_compatibilityService.AreCpuAndMotherboardCompatible(
                        cpu.ProductId, motherboard.ProductId))
                {
                    response.IsCompatible = false;
                    response.RejectedRecommendations[motherboard.ProductId] =
                        _compatibilityService.GetCpuMotherboardCompatibilityMessage(
                            cpu.ProductId, motherboard.ProductId);
                }
            }
        }

        response.DatabaseTotal = response.ValidatedRecommendations.Sum(r => r.Price);
        if (_context.Budget.HasValue)
        {
            response.IsWithinBudget = response.DatabaseTotal <= _context.Budget.Value;
        }

        response.IncludesRecommendations = response.ValidatedRecommendations.Count > 0 &&
            response.IsCompatible != false && response.IsWithinBudget != false;
    }

    private string BuildValidatedMessage(
        AIRecommendationEnvelope envelope,
        AIAdvisorResponse response)
    {
        bool isTurkish = string.Equals(_context.Language, "tr", StringComparison.OrdinalIgnoreCase);
        var message = new System.Text.StringBuilder();
        if (!string.IsNullOrWhiteSpace(envelope.Message))
            message.AppendLine(envelope.Message.Trim());

        if (response.ValidatedRecommendations.Count == 0)
        {
            message.AppendLine(isTurkish
                ? "Öneride geçerli bir veritabanı ürünü bulunamadı."
                : "No valid database products were found in the recommendation.");
        }

        foreach (var recommendation in response.ValidatedRecommendations)
        {
            message.AppendLine($"{recommendation.Category}: {recommendation.Name} " +
                               $"({recommendation.ProductId}) - ${recommendation.Price:F2}");
            if (!string.IsNullOrWhiteSpace(recommendation.Specifications))
            {
                message.AppendLine(isTurkish
                    ? $"  Özellikler: {recommendation.Specifications}"
                    : $"  Specifications: {recommendation.Specifications}");
            }
        }

        if (response.DatabaseTotal.HasValue)
        {
            message.AppendLine(isTurkish
                ? $"Veritabanı toplamı: ${response.DatabaseTotal.Value:F2}"
                : $"Database total: ${response.DatabaseTotal.Value:F2}");
        }

        if (response.IsWithinBudget == false)
        {
            message.AppendLine(isTurkish
                ? $"Doğrulanan toplam ${_context.Budget:F2} bütçesini aşıyor. Bu yapılandırma kabul edilmedi; daha düşük fiyatlı veritabanı ürünleri seçin."
                : $"The validated total exceeds the budget of ${_context.Budget:F2}. This configuration was not accepted; choose lower-priced database products as alternatives.");
        }

        if (response.IsCompatible == false)
        {
            message.AppendLine(isTurkish
                ? "Önerilen CPU ve anakart veritabanı soket bilgilerine göre uyumlu değil."
                : "The recommended CPU and motherboard are not compatible according to the database sockets.");
        }

        if (response.RejectedRecommendations.Count > 0)
        {
            message.AppendLine(isTurkish ? "Reddedilen öneriler:" : "Rejected recommendations:");
            foreach (var rejected in response.RejectedRecommendations)
                message.AppendLine($"- {rejected.Key}: {rejected.Value}");
        }

        return message.ToString().Trim();
    }

    private static string NormalizeCategory(string? category)
    {
        return category?.Trim().ToLowerInvariant() switch
        {
            "cpu" => "cpu",
            "gpu" => "gpu",
            "motherboard" or "mainboard" => "motherboard",
            "ram" or "memory" => "ram",
            "ssd" or "storage" => "ssd",
            "monitor" => "monitor",
            _ => string.Empty
        };
    }

    private static string GetProductCategory(Product product) => product switch
    {
        Cpu => "cpu",
        Gpu => "gpu",
        Motherboard => "motherboard",
        Ram => "ram",
        Ssd => "ssd",
        HardwareForge.Models.Monitor => "monitor",
        _ => string.Empty
    };

    private static string GetDatabaseSpecifications(Product product) => product switch
    {
        Cpu cpu => $"Socket: {cpu.Socket}; Benchmark: {cpu.CpuBenchmark}",
        Gpu gpu => $"Benchmark: {gpu.GpuBenchmark}",
        Motherboard motherboard => $"Socket: {motherboard.Socket}",
        Ram ram => $"Capacity: {ram.capacity}",
        Ssd ssd => $"Capacity: {ssd.capacity}",
        HardwareForge.Models.Monitor monitor =>
            $"Resolution: {monitor.Resolution}; Refresh Rate: {monitor.RefreshRate}",
        _ => string.Empty
    };

    /// <summary>
    /// Resets the conversation context, clearing history and preferences.
    /// </summary>
    public void ResetContext()
    {
        _context.History.Clear();
        _context.Budget = null;
        _context.UseCase = null;
        _context.Language = "en";
    }

    /// <summary>
    /// Sets the conversation language.
    /// </summary>
    /// <param name="language">Language code: "en" or "tr".</param>
    public void SetLanguage(string language)
    {
        if (language == "en" || language == "tr")
            _context.Language = language;
    }

    private static readonly string[] SupportedCategories =
        { "cpu", "gpu", "motherboard", "ram", "ssd", "monitor" };

    private const int MaxProductsPerCategoryInContext = 15;

    /// <summary>
    /// Gets the current conversation language.
    /// </summary>
    public string CurrentLanguage => _context.Language;

    /// <summary>
    /// Gets the current conversation budget.
    /// </summary>
    public decimal? CurrentBudget => _context.Budget;

    /// <summary>
    /// Gets the current conversation use case.
    /// </summary>
    public string? CurrentUseCase => _context.UseCase;

    /// <summary>
    /// Gets the current conversation history.
    /// </summary>
    /// <returns>List of messages in the conversation.</returns>
    public List<ConversationMessage> GetHistory()
    {
        return _context.History.ToList();
    }

    /// <summary>
    /// Updates the context with information from the request.
    /// </summary>
    private void UpdateContext(AIAdvisorRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Language))
            _context.Language = request.Language;

        if (request.Budget.HasValue && request.Budget.Value > 0)
            _context.Budget = request.Budget.Value;
        else if (request.Budget == null && _context.History.Count == 0)
            _context.Budget = null;

        if (!string.IsNullOrWhiteSpace(request.UseCase))
            _context.UseCase = request.UseCase;
    }

    /// <summary>
    /// Builds an enriched prompt that includes real database information and recent history.
    /// </summary>
    private string BuildEnrichedPrompt(AIAdvisorRequest request)
    {
        var systemPrompt = _context.Language == "tr"
            ? GetTurkishSystemPrompt()
            : GetEnglishSystemPrompt();

        var contextInfo = BuildContextInformation(request.Message);
        var prompt = new System.Text.StringBuilder();
        prompt.AppendLine(systemPrompt);
        prompt.AppendLine();
        prompt.AppendLine(contextInfo);

        if (_context.History.Count > 0)
        {
            prompt.AppendLine();
            prompt.AppendLine(_context.Language == "tr"
                ? "Önceki Sohbet Geçmişi (Recent Conversation History):"
                : "Recent Conversation History:");

            foreach (var entry in _context.History.TakeLast(6))
            {
                string trimmedContent = entry.Content.Length > 400
                    ? entry.Content[..400] + "..."
                    : entry.Content;
                prompt.AppendLine($"{entry.Role}: {trimmedContent}");
            }
        }

        prompt.AppendLine();
        prompt.AppendLine(_context.Language == "tr"
            ? "Kullanıcı Mesajı:"
            : "User Message:");
        prompt.AppendLine(request.Message);

        return prompt.ToString();
    }

    /// <summary>
    /// Builds concise, relevant context information about available products in the database.
    /// </summary>
    internal string BuildContextInformation(string? userMessage = null)
    {
        var info = new System.Text.StringBuilder();

        info.AppendLine(_context.Language == "tr"
            ? "Mevcut Veritabanı Ürünleri (Yalnızca bu listedeki gerçek Product ID ve fiyatları kullanın):"
            : "Available Database Products (Use ONLY exact Product IDs and prices from this list):");

        var searchTokens = ExtractQueryTokens(userMessage, _context.UseCase);

        foreach (var category in SupportedCategories)
        {
            var products = _productService.GetProductsByCategory(category);
            if (products.Count == 0)
                continue;

            var selected = SelectRelevantProducts(products, searchTokens, _context.Budget);
            info.AppendLine();
            info.AppendLine($"[{category.ToUpperInvariant()}] ({selected.Count}/{products.Count} shown):");

            foreach (var product in selected)
            {
                string specs = GetDatabaseSpecifications(product);
                info.AppendLine(
                    $"- ID: {product.ProductId} | Name: {product.Name ?? product.ProductId} | " +
                    $"Category: {category} | Price: ${product.Price:F2} | Specs: {specs}");
            }
        }

        info.AppendLine();
        if (_context.Budget.HasValue)
        {
            info.AppendLine($"User Budget: ${_context.Budget.Value:F2}");
        }

        if (!string.IsNullOrWhiteSpace(_context.UseCase))
        {
            info.AppendLine($"Primary Use Case: {_context.UseCase}");
        }

        return info.ToString();
    }

    private static List<string> ExtractQueryTokens(string? userMessage, string? useCase)
    {
        var combined = $"{userMessage} {useCase}";
        return combined
            .Split(new[] { ' ', ',', '.', ';', ':', '/', '\\', '-', '\n', '\r', '\t' },
                StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .Select(t => t.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();
    }

    private static List<Product> SelectRelevantProducts(
        List<Product> products,
        List<string> searchTokens,
        decimal? budget)
    {
        if (products.Count <= MaxProductsPerCategoryInContext)
            return products.OrderBy(p => p.Price).ToList();

        return products
            .OrderByDescending(p => ScoreProductRelevance(p, searchTokens, budget))
            .ThenBy(p => p.Price)
            .Take(MaxProductsPerCategoryInContext)
            .OrderBy(p => p.Price)
            .ToList();
    }

    private static int ScoreProductRelevance(
        Product product,
        List<string> searchTokens,
        decimal? budget)
    {
        int score = 0;

        if (budget.HasValue && budget.Value > 0 && product.Price <= budget.Value)
            score += 5;

        if (searchTokens.Count > 0)
        {
            string searchable = $"{product.ProductId} {product.Name} {product.Brand} {GetDatabaseSpecifications(product)}"
                .ToLowerInvariant();

            foreach (var token in searchTokens)
            {
                if (searchable.Contains(token, StringComparison.Ordinal))
                    score += 10;
            }
        }

        return score;
    }

    /// <summary>
    /// Gets the English system prompt for the AI advisor.
    /// </summary>
    private string GetEnglishSystemPrompt()
    {
        return @"You are an expert hardware advisor for PC builds.
Your role is to provide hardware recommendations based on user requirements.
CRITICAL RULES:
- Recommend ONLY products that appear in the Available Database Products list below, using their exact Product ID and exact database Price.
- NEVER invent product IDs, product names, specifications, or prices.
- Support CPU, GPU, Motherboard, RAM, SSD, and Monitor categories as needed.
- Always ensure recommended CPU and Motherboard sockets match.
- Always respect the user's budget constraint using the database prices.
- Provide practical advice on component compatibility and performance.";
    }

    /// <summary>
    /// Gets the Turkish system prompt for the AI advisor.
    /// </summary>
    private string GetTurkishSystemPrompt()
    {
        return @"Bilgisayar donanım tavsiye uzmanısınız.
Kullanıcı taleplerine göre donanım önerileri vermeniz gerekir.
KRİTİK KURALLAR:
- YALNIZCA aşağıdaki Mevcut Veritabanı Ürünleri listesinde yer alan ürünleri, tam Product ID ve veritabanı fiyatları ile önerin.
- ASLA ürün ID'si, ürün adı, özellik veya fiyat uydurmayın.
- Gerektiğinde CPU, GPU, Motherboard, RAM, SSD ve Monitor kategorilerinden seçim yapın.
- Önerilen CPU ve anakart soketlerinin her zaman uyumlu olduğundan emin olun.
- Veritabanı fiyatlarını kullanarak kullanıcının bütçe kısıtına her zaman uyun.
- Bileşen uyumluluğu ve performansı hakkında Türkçe pratik tavsiyeler verin.";
    }

    /// <summary>
    /// Extracts product IDs mentioned in the AI response.
    /// Looks for patterns like "cpu-123" or "gpu-456".
    /// </summary>
    private List<string> ExtractProductIds(string response)
    {
        var productIds = new List<string>();
        var allProducts = _productService.GetAllProducts();
        var productIdSet = new HashSet<string>(allProducts.Select(p => p.ProductId));

        // Split response into words and check each
        var words = response.Split(new[] { ' ', '\n', '\r', '.', ',', ';', ':', '(', ')', '[', ']' },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var word in words)
        {
            // Normalize the word (remove punctuation)
            var normalized = System.Text.RegularExpressions.Regex.Replace(word, @"[^a-zA-Z0-9\-]", "").ToLower();

            // Check if it matches a known product ID
            if (!string.IsNullOrEmpty(normalized) && productIdSet.Contains(normalized))
            {
                if (!productIds.Contains(normalized))
                    productIds.Add(normalized);
            }
        }

        return productIds;
    }

    /// <summary>
    /// Enhances the AI response by appending real product data for recommended entries.
    /// </summary>
    private string EnhanceResponseWithProductData(string aiResponse, List<string> productIds)
    {
        if (productIds.Count == 0)
            return aiResponse;

        var enhancement = new System.Text.StringBuilder();
        enhancement.AppendLine(aiResponse);
        enhancement.AppendLine();

        if (_context.Language == "tr")
        {
            enhancement.AppendLine("=== Önerilen Ürün Detayları (Recommended Product Details) ===");
        }
        else
        {
            enhancement.AppendLine("=== Recommended Product Details ===");
        }

        foreach (var productId in productIds.Take(5))  // Limit to 5 products
        {
            var product = _productService.GetProductById(productId);
            if (product != null)
            {
                enhancement.AppendLine($"\nProduct ID: {product.ProductId}");
                enhancement.AppendLine($"Name: {product.Name}");
                enhancement.AppendLine($"Brand: {product.Brand}");
                enhancement.AppendLine($"Price: ${product.Price:F2}");

                // Add category-specific details
                AddCategorySpecificDetails(enhancement, product);
            }
        }

        return enhancement.ToString();
    }

    /// <summary>
    /// Adds category-specific details for products in the enhancement.
    /// </summary>
    private void AddCategorySpecificDetails(System.Text.StringBuilder sb, Product product)
    {
        if (product is Cpu cpu)
        {
            sb.AppendLine($"Socket: {cpu.Socket}");
            sb.AppendLine($"Benchmark Score: {cpu.CpuBenchmark}");
        }
        else if (product is Gpu gpu)
        {
            sb.AppendLine($"GPU Benchmark Score: {gpu.GpuBenchmark}");
        }
        else if (product is Motherboard mb)
        {
            sb.AppendLine($"Socket: {mb.Socket}");
        }
        else if (product is Ram ram)
        {
            sb.AppendLine($"Capacity: {ram.capacity}");
        }
        else if (product is Ssd ssd)
        {
            sb.AppendLine($"Capacity: {ssd.capacity}");
        }
        else if (product is HardwareForge.Models.Monitor monitor)
        {
            sb.AppendLine($"Resolution: {monitor.Resolution}");
            sb.AppendLine($"Refresh Rate: {monitor.RefreshRate}");
        }
    }
}
