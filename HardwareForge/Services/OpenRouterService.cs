using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HardwareForge.Services;

/// <summary>
/// Service for integrating with OpenRouter's OpenAI-compatible chat completions API.
/// Reads the API key from the OPENROUTER_API_KEY environment variable.
/// </summary>
public class OpenRouterService : IAIResponseProvider
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private const string OpenRouterApiUrl = "https://openrouter.ai/api/v1/chat/completions";
    private const string OpenRouterModel = "openrouter/free";
    private const int RequestTimeoutSeconds = 90;

    /// <summary>
    /// Initializes OpenRouterService with the API key from OPENROUTER_API_KEY.
    /// </summary>
    public OpenRouterService()
    {
        _apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds)
        };
    }

    /// <summary>
    /// Internal constructor for testing with a custom HttpMessageHandler and API key.
    /// </summary>
    internal OpenRouterService(HttpMessageHandler handler, string? apiKey)
    {
        _apiKey = apiKey;
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds)
        };
    }

    /// <summary>
    /// Checks if the OpenRouter API key is configured.
    /// </summary>
    public bool IsConfigured()
    {
        return !string.IsNullOrWhiteSpace(_apiKey);
    }

    /// <summary>
    /// Generates a hardware recommendation using OpenRouter.
    /// </summary>
    public async Task<string> GetHardwareRecommendationAsync(
        string userQuery,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured())
        {
            throw new InvalidOperationException(
                "OpenRouter API key is not configured. " +
                "Set the OPENROUTER_API_KEY environment variable.");
        }

        if (string.IsNullOrWhiteSpace(userQuery))
        {
            throw new ArgumentException("User query cannot be empty.", nameof(userQuery));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var requestBody = new OpenRouterChatRequest
        {
            Model = OpenRouterModel,
            Messages = new[]
            {
                new OpenRouterMessage
                {
                    Role = "user",
                    Content = FormatHardwareQuery(userQuery)
                }
            }
        };

        var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, OpenRouterApiUrl);
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey!);
            requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(requestMessage, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = response.StatusCode;
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (statusCode == HttpStatusCode.BadRequest ||
                    statusCode == HttpStatusCode.Unauthorized ||
                    statusCode == HttpStatusCode.Forbidden)
                {
                    throw new HttpRequestException(
                        $"OpenRouter API rejected the request ({(int)statusCode} {statusCode}). Please check your request and API key configuration.",
                        null,
                        statusCode);
                }

                throw new HttpRequestException(
                    $"OpenRouter API error ({(int)statusCode} {statusCode}): {errorContent}",
                    null,
                    statusCode);
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var openRouterResponse = JsonSerializer.Deserialize<OpenRouterChatResponse>(
                responseContent,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (openRouterResponse?.Error != null && !string.IsNullOrWhiteSpace(openRouterResponse.Error.Message))
            {
                throw new InvalidOperationException(
                    $"OpenRouter API returned an error: {openRouterResponse.Error.Message}");
            }

            var firstChoice = openRouterResponse?.Choices?.FirstOrDefault();
            var content = firstChoice?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException(
                    "OpenRouter API returned an empty response.");
            }

            return content;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new OperationCanceledException(
                $"OpenRouter API request timed out after {RequestTimeoutSeconds} seconds.");
        }
    }

    private static string FormatHardwareQuery(string userQuery)
    {
        return $@"You are an expert hardware advisor. Based on the following requirements, provide a detailed hardware recommendation for building a PC. Include specific CPU, GPU, motherboard, RAM, and SSD recommendations with reasoning for each choice.

User Requirements:
{userQuery}

Return a single valid JSON object first, followed by any optional explanation. Do not invent IDs; use only IDs from the available products summary. The JSON object must have this shape:
{{""message"":""short explanation"",""recommendations"": [{{""productId"":""database ID"",""category"":""cpu|gpu|motherboard|ram|ssd|monitor"",""name"":""optional"",""price"":0,""specifications"":""optional""}}]}}";
    }
}

internal class OpenRouterChatRequest
{
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("messages")]
    public OpenRouterMessage[]? Messages { get; set; }
}

internal class OpenRouterMessage
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

internal class OpenRouterChatResponse
{
    [JsonPropertyName("choices")]
    public List<OpenRouterChoice>? Choices { get; set; }

    [JsonPropertyName("error")]
    public OpenRouterError? Error { get; set; }
}

internal class OpenRouterChoice
{
    [JsonPropertyName("message")]
    public OpenRouterMessage? Message { get; set; }
}

internal class OpenRouterError
{
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
