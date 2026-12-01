# Gemini API Integration - Quick Start Guide

## Installation & Configuration

### 1. Set Environment Variable

**Windows (Command Prompt):**
```cmd
setx GEMINI_API_KEY "your-api-key-here"
```

**Windows (PowerShell):**
```powershell
[System.Environment]::SetEnvironmentVariable('GEMINI_API_KEY', 'your-api-key-here', [System.EnvironmentVariableTarget]::User)
```

**Linux/Mac (Bash):**
```bash
export GEMINI_API_KEY="your-api-key-here"
echo 'export GEMINI_API_KEY="your-api-key-here"' >> ~/.bashrc
source ~/.bashrc
```

**Verification:**
- **Windows:** `echo %GEMINI_API_KEY%`
- **Linux/Mac:** `echo $GEMINI_API_KEY`

### 2. Restart Application

After setting the API key, restart Visual Studio or the application for the changes to take effect.

## Usage Example

```csharp
using HardwareForge.Services;

// Create service instance
var geminiService = new GeminiService();

// Check if configured
if (!geminiService.IsConfigured())
{
	Console.WriteLine("Gemini API not configured");
	return;
}

// Get recommendation
try
{
	string recommendation = await geminiService.GetHardwareRecommendationAsync(
		"I need a workstation PC for 3D rendering and video editing. " +
		"Budget is $3000. I prefer NVIDIA GPUs for CUDA support.");

	Console.WriteLine("AI Recommendation:");
	Console.WriteLine(recommendation);
}
catch (InvalidOperationException ex)
{
	Console.WriteLine($"Configuration Error: {ex.Message}");
}
catch (HttpRequestException ex)
{
	Console.WriteLine($"Network Error: {ex.Message}");
}
catch (OperationCanceledException ex)
{
	Console.WriteLine($"Request Timeout: {ex.Message}");
}
catch (Exception ex)
{
	Console.WriteLine($"Error: {ex.Message}");
}
```

## Integration with MainForm (Example)

```csharp
// In MainForm.cs
private GeminiService? _geminiService;

private void Form1_Load(object sender, EventArgs e)
{
	_geminiService = new GeminiService();

	if (_geminiService.IsConfigured())
	{
		// Enable AI Advisor features
		btnAIAdvisor.Enabled = true;
	}
	else
	{
		btnAIAdvisor.Enabled = false;
		btnAIAdvisor.Text = "AI Advisor (Not Configured)";
	}
}

private async void btnAIAdvisor_Click(object sender, EventArgs e)
{
	if (_geminiService == null || !_geminiService.IsConfigured())
	{
		MessageBox.Show("Gemini API is not configured.");
		return;
	}

	string userQuery = GetUserHardwareRequirements(); // Your implementation

	try
	{
		string recommendation = await _geminiService.GetHardwareRecommendationAsync(userQuery);
		MessageBox.Show(recommendation, "AI Hardware Recommendation");
	}
	catch (Exception ex)
	{
		MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
	}
}
```

## What's Included

### GeminiService Class
- **Public Constructor:** `GeminiService()`
- **Public Method:** `IsConfigured() : bool`
- **Public Method:** `GetHardwareRecommendationAsync(string, CancellationToken?) : Task<string>`

### Features
✅ Async HTTP requests with configurable timeout
✅ Automatic API key reading from environment variable
✅ Comprehensive error handling
✅ JSON serialization/deserialization
✅ Hardware-focused prompt engineering
✅ No external dependencies (uses built-in .NET libraries)

### Error Handling
- **Missing API Key:** `InvalidOperationException`
- **Network Issues:** `HttpRequestException`
- **Timeouts:** `OperationCanceledException`
- **Invalid Input:** `ArgumentException`

## Build Status

✅ **Build Successful**
- Compiles without errors
- Compiles without warnings
- Ready for integration

## Files

- `HardwareForge/Services/GeminiService.cs` - Main service implementation
- `HardwareForge/GEMINI_API_INTEGRATION.md` - Detailed documentation
- `HardwareForge/GEMINI_API_QUICK_START.md` - This file

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "API key is not configured" | Set `GEMINI_API_KEY` environment variable and restart |
| "401 Unauthorized" | Verify API key is valid in Google Cloud Console |
| "Request timed out" | Check internet connection; increase timeout if needed |
| "No candidates available" | Rephrase query; try simpler/clearer wording |
| "Connection refused" | Verify Google Cloud API endpoint is accessible |

## API Limits

- **Free Tier:** ~60 requests per minute
- **Quotas:** Managed in Google Cloud Console
- **Rate Limits:** implemented by Google's infrastructure

Check your usage at: https://console.cloud.google.com/

## Security Notes

✅ API key is NEVER hardcoded
✅ API key is NEVER logged
✅ API key is read from environment variable only
✅ All traffic is HTTPS encrypted
✅ User queries are sent over HTTPS

## Next Steps

Ready for Stage 2? We can:
1. Create AIAdvisorService wrapper
2. Add product database context
3. Build comparison with seeded products
4. Create UI for AI Advisor
5. Add recommendation caching
6. Add user feedback mechanism

## Support

For issues or questions:
1. Check GEMINI_API_INTEGRATION.md for detailed documentation
2. Verify API key is set correctly
3. Check internet connection
4. Review error messages carefully
