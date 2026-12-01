namespace HardwareForge.Services;

/// <summary>
/// Provides AI responses to the advisor. Implementations may use Gemini or a test response.
/// </summary>
public interface IAIResponseProvider
{
    bool IsConfigured();

    Task<string> GetHardwareRecommendationAsync(
        string userQuery,
        CancellationToken cancellationToken = default);
}
