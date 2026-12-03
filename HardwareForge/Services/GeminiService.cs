using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HardwareForge.Services;

/// <summary>
/// Service for integrating with Google's Gemini API for AI-powered hardware recommendations.
/// Handles all communication with the Gemini API asynchronously.
/// API key is read from the GEMINI_API_KEY environment variable.
/// </summary>
public class GeminiService : IAIResponseProvider
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private const string GeminiApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.8-flash:generateContent";
    private const int RequestTimeoutSeconds = 90;
    private const int MaxRetries = 2;

    /// <summary>
    /// Initializes the GeminiService with API key from environment.
    /// </summary>
    public GeminiService()
    {
        _apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds)
        };
    }

    /// <summary>
    /// Internal constructor for testing with a custom HttpMessageHandler and API key.
    /// </summary>
    internal GeminiService(HttpMessageHandler handler, string? apiKey)
    {
        _apiKey = apiKey;
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds)
        };
    }

    /// <summary>
    /// Checks if the Gemini API is properly configured.
    /// </summary>
    /// <returns>True if API key is set; false otherwise.</returns>
    public bool IsConfigured()
    {
        return !string.IsNullOrWhiteSpace(_apiKey);
    }

    /// <summary>
    /// Generates a hardware recommendation based on a user's requirements.
    /// </summary>
    /// <param name="userQuery">Description of hardware needs and use case.</param>
    /// <param name="cancellationToken">Optional cancellation token for async operation.</param>
    /// <returns>AI-generated recommendation text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when API key is not configured.</exception>
    /// <exception cref="HttpRequestException">Thrown on network errors.</exception>
    /// <exception cref="OperationCanceledException">Thrown on timeout.</exception>
    public async Task<string> GetHardwareRecommendationAsync(
        string userQuery,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured())
        {
            throw new InvalidOperationException(
                "Gemini API key is not configured. " +
                "Set the GEMINI_API_KEY environment variable.");
        }

        if (string.IsNullOrWhiteSpace(userQuery))
        {
            throw new ArgumentException("User query cannot be empty.", nameof(userQuery));
        }

        var requestBody = new GeminiRequest
        {
            Contents = new[]
            {
                new GeminiContent
                {
                    Role = "user",
                    Parts = new[]
                    {
                        new GeminiPart
                        {
                            Text = FormatHardwareQuery(userQuery)
                        }
                    }
                }
            }
        };

        var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNameCaseInsensitive = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, GeminiApiBaseUrl);
                requestMessage.Headers.Add("x-goog-api-key", _apiKey!);
                requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                using var response = await _httpClient.SendAsync(requestMessage, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);

                    // Do not retry authentication, permission, or invalid request errors (400, 401, 403).
                    if (statusCode == HttpStatusCode.BadRequest ||
                        statusCode == HttpStatusCode.Unauthorized ||
                        statusCode == HttpStatusCode.Forbidden)
                    {
                        throw new HttpRequestException(
                            $"Gemini API rejected the request ({(int)statusCode} {statusCode}). Please check your request and API key configuration.",
                            null,
                            statusCode);
                    }

                    // Retry transient HTTP 503 Service Unavailable errors up to MaxRetries.
                    if (statusCode == HttpStatusCode.ServiceUnavailable && attempt < MaxRetries)
                    {
                        await DelayBeforeRetryAsync(attempt, cancellationToken);
                        continue;
                    }

                    if (statusCode == HttpStatusCode.ServiceUnavailable)
                    {
                        throw new HttpRequestException(
                            "Gemini API is temporarily unavailable (HTTP 503) after multiple attempts. Please try again later.",
                            null,
                            statusCode);
                    }

                    throw new HttpRequestException(
                        $"Gemini API error ({(int)statusCode} {statusCode}): {errorContent}",
                        null,
                        statusCode);
                }

                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(
                    responseContent,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (geminiResponse?.Candidates == null || geminiResponse.Candidates.Count == 0)
                {
                    var blockReason = geminiResponse?.PromptFeedback?.BlockReason;
                    throw new InvalidOperationException(
                        string.IsNullOrWhiteSpace(blockReason)
                            ? "Gemini API returned an empty response. No candidates available."
                            : $"Gemini API blocked the prompt: {blockReason}.");
                }

                var firstCandidate = geminiResponse.Candidates.FirstOrDefault();
                if (firstCandidate?.Content?.Parts == null || firstCandidate.Content.Parts.Count == 0)
                {
                    throw new InvalidOperationException(
                        "Gemini API returned no content. Generation may have been blocked.");
                }

                var text = string.Concat(
                    firstCandidate.Content.Parts
                        .Select(p => p.Text)
                        .Where(t => !string.IsNullOrEmpty(t)));

                return string.IsNullOrWhiteSpace(text) ? "No response generated." : text;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Never retry when the caller/user cancels the request.
                throw;
            }
            catch (OperationCanceledException)
            {
                if (attempt < MaxRetries)
                {
                    await DelayBeforeRetryAsync(attempt, cancellationToken);
                    continue;
                }

                throw new OperationCanceledException(
                    $"Gemini API request timed out after {RequestTimeoutSeconds} seconds across {MaxRetries + 1} attempts. Please try again later.");
            }
            catch (HttpRequestException)
            {
                throw;
            }
        }

        throw new InvalidOperationException("Gemini API request failed after maximum retry attempts.");
    }

    private static Task DelayBeforeRetryAsync(int attempt, CancellationToken cancellationToken)
    {
        var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt + 1));
        return Task.Delay(delay, cancellationToken);
    }

    /// <summary>
    /// Formats a user query to ensure Gemini provides hardware-focused recommendations.
    /// </summary>
    /// <param name="userQuery">The original user query.</param>
    /// <returns>Formatted query for Gemini.</returns>
    private static string FormatHardwareQuery(string userQuery)
    {
        return $@"You are an expert hardware advisor. Based on the following requirements, provide a detailed hardware recommendation for building a PC. Include specific CPU, GPU, motherboard, RAM, and SSD recommendations with reasoning for each choice.

User Requirements:
{userQuery}

Return a single valid JSON object first, followed by any optional explanation. Do not invent IDs; use only IDs from the available products summary. The JSON object must have this shape:
{{""message"":""short explanation"",""recommendations"": [{{""productId"":""database ID"",""category"":""cpu|gpu|motherboard|ram|ssd|monitor"",""name"":""optional"",""price"":0,""specifications"":""optional""}}]}}

Please provide:
1. Recommended CPU with specifications and price estimate
2. Recommended GPU with specifications and price estimate
3. Recommended motherboard with specifications
4. RAM configuration with capacity and type
5. SSD configuration with capacity
6. Total estimated build cost
7. Suitability for the user's workload
8. Alternative options if budget is a concern

Format your response clearly with sections for each component.";
    }
}

/// <summary>
/// Request structure for the Gemini API.
/// </summary>
internal class GeminiRequest
{
    [JsonPropertyName("contents")]
    public GeminiContent[]? Contents { get; set; }
}

/// <summary>
/// Content structure for Gemini requests.
/// </summary>
internal class GeminiContent
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("parts")]
    public GeminiPart[]? Parts { get; set; }
}

/// <summary>
/// Individual part (text) in Gemini request content.
/// </summary>
internal class GeminiPart
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

/// <summary>
/// Response structure from the Gemini API.
/// </summary>
internal class GeminiResponse
{
    [JsonPropertyName("candidates")]
    public List<GeminiCandidate>? Candidates { get; set; }

    [JsonPropertyName("promptFeedback")]
    public GeminiPromptFeedback? PromptFeedback { get; set; }
}

/// <summary>
/// Prompt feedback returned when generation is blocked.
/// </summary>
internal class GeminiPromptFeedback
{
    [JsonPropertyName("blockReason")]
    public string? BlockReason { get; set; }
}

/// <summary>
/// Candidate response from Gemini API.
/// </summary>
internal class GeminiCandidate
{
    [JsonPropertyName("content")]
    public GeminiResponseContent? Content { get; set; }
}

/// <summary>
/// Response content structure from Gemini.
/// </summary>
internal class GeminiResponseContent
{
    [JsonPropertyName("parts")]
    public List<GeminiResponsePart>? Parts { get; set; }
}

/// <summary>
/// Individual response part from Gemini.
/// </summary>
internal class GeminiResponsePart
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }
}
