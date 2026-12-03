using System.Net;
using System.Net.Http;

namespace HardwareForge.Services;

/// <summary>
/// AI response provider that tries a primary provider (OpenRouter) first
/// and falls back to a secondary provider (Gemini) on transient failures
/// or when the primary provider is not configured.
/// </summary>
public class FallbackAIResponseProvider : IAIResponseProvider
{
    private readonly IAIResponseProvider _primaryProvider;
    private readonly IAIResponseProvider _fallbackProvider;

    public FallbackAIResponseProvider(
        IAIResponseProvider primaryProvider,
        IAIResponseProvider fallbackProvider)
    {
        _primaryProvider = primaryProvider ?? throw new ArgumentNullException(nameof(primaryProvider));
        _fallbackProvider = fallbackProvider ?? throw new ArgumentNullException(nameof(fallbackProvider));
    }

    public bool IsConfigured()
    {
        return _primaryProvider.IsConfigured() || _fallbackProvider.IsConfigured();
    }

    public async Task<string> GetHardwareRecommendationAsync(
        string userQuery,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_primaryProvider.IsConfigured())
        {
            if (_fallbackProvider.IsConfigured())
            {
                return await _fallbackProvider.GetHardwareRecommendationAsync(userQuery, cancellationToken);
            }

            throw new InvalidOperationException(
                "No AI provider is configured. Set OPENROUTER_API_KEY or GEMINI_API_KEY environment variable.");
        }

        try
        {
            return await _primaryProvider.GetHardwareRecommendationAsync(userQuery, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex) when (IsNonRetryableClientError(ex))
        {
            throw;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception primaryEx)
        {
            if (!_fallbackProvider.IsConfigured())
            {
                throw;
            }

            try
            {
                return await _fallbackProvider.GetHardwareRecommendationAsync(userQuery, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception fallbackEx)
            {
                throw new InvalidOperationException(
                    $"Both OpenRouter and Gemini failed. OpenRouter: {primaryEx.Message} | Gemini: {fallbackEx.Message}",
                    fallbackEx);
            }
        }
    }

    private static bool IsNonRetryableClientError(HttpRequestException ex)
    {
        return ex.StatusCode == HttpStatusCode.BadRequest ||
               ex.StatusCode == HttpStatusCode.Unauthorized ||
               ex.StatusCode == HttpStatusCode.Forbidden;
    }
}
