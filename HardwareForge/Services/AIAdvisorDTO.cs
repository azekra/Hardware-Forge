using HardwareForge.Models;

namespace HardwareForge.Services;

/// <summary>
/// Request structure for AI Advisor conversation.
/// </summary>
public class AIAdvisorRequest
{
    /// <summary>
    /// User's message or query.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// User's language preference: "en" (English) or "tr" (Turkish).
    /// Defaults to the current context language (or English) if not specified.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Optional user budget in USD for hardware recommendations.
    /// </summary>
    public decimal? Budget { get; set; }

    /// <summary>
    /// Optional primary use case: "gaming", "workstation", "streaming", "editing", "coding", etc.
    /// Helps guide recommendations.
    /// </summary>
    public string? UseCase { get; set; }
}

/// <summary>
/// Response structure from AI Advisor.
/// </summary>
public class AIAdvisorResponse
{
    /// <summary>
    /// The AI advisor's response message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Recommended product IDs mentioned in the response.
    /// </summary>
    public List<string> RecommendedProductIds { get; set; } = new();

    /// <summary>
    /// Whether the response includes product recommendations from the database.
    /// </summary>
    public bool IncludesRecommendations { get; set; }

    /// <summary>
    /// Error message if the request failed. Null if successful.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Whether Gemini API is configured and available.
    /// </summary>
    public bool IsGeminiAvailable { get; set; }

    /// <summary>
    /// Recommendations that passed database, category, compatibility, and budget validation.
    /// All product fields in this collection come from the database.
    /// </summary>
    public List<ValidatedRecommendation> ValidatedRecommendations { get; set; } = new();

    /// <summary>
    /// Product IDs rejected during server-side validation and the reason for each rejection.
    /// </summary>
    public Dictionary<string, string> RejectedRecommendations { get; set; } = new();

    /// <summary>
    /// Total calculated from database prices only.
    /// </summary>
    public decimal? DatabaseTotal { get; set; }

    /// <summary>
    /// Indicates whether the validated configuration fits the requested budget.
    /// </summary>
    public bool? IsWithinBudget { get; set; }

    /// <summary>
    /// Indicates whether all CPU/motherboard combinations passed validation.
    /// </summary>
    public bool? IsCompatible { get; set; }
}

/// <summary>
/// Structured response expected from the AI provider.
/// AI-supplied names, prices, and specifications are informational only.
/// </summary>
public class AIRecommendationEnvelope
{
    public string? Message { get; set; }
    public List<AIRecommendationItem>? Recommendations { get; set; }
}

/// <summary>
/// One structured AI recommendation.
/// </summary>
public class AIRecommendationItem
{
    public string? ProductId { get; set; }
    public string? Category { get; set; }
    public string? Name { get; set; }
    public decimal? Price { get; set; }
    public string? Specifications { get; set; }
}

/// <summary>
/// A recommendation enriched exclusively with authoritative database values.
/// </summary>
public class ValidatedRecommendation
{
    public string ProductId { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string Specifications { get; init; } = string.Empty;
    public Product Product { get; init; } = null!;
}

/// <summary>
/// Conversation context to maintain history between messages.
/// </summary>
public class AIAdvisorContext
{
    /// <summary>
    /// Conversation history for maintaining context.
    /// </summary>
    public List<ConversationMessage> History { get; set; } = new();

    /// <summary>
    /// User's preferred language.
    /// </summary>
    public string Language { get; set; } = "en";

    /// <summary>
    /// User's stated budget.
    /// </summary>
    public decimal? Budget { get; set; }

    /// <summary>
    /// User's primary use case.
    /// </summary>
    public string? UseCase { get; set; }
}

/// <summary>
/// Individual message in conversation history.
/// </summary>
public class ConversationMessage
{
    /// <summary>
    /// The message sender: "user" or "assistant".
    /// </summary>
    public string Role { get; set; } = "user";

    /// <summary>
    /// The message content.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when the message was created.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
