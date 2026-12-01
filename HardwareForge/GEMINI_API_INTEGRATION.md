# Hardware Forge - Gemini API Integration (Stage 1)

## Implementation Summary

Successfully implemented Google Gemini API integration for AI-powered hardware recommendations.

## Files Created

### 1. `HardwareForge/Services/GeminiService.cs` (228 lines)
Main service for Gemini API integration with the following key features:

#### Public Methods

**`IsConfigured() : bool`**
- Checks if the API key is properly configured
- Returns `true` if `GEMINI_API_KEY` environment variable is set
- Returns `false` if not configured
- Used to verify availability before calling the API

**`GetHardwareRecommendationAsync(string userQuery, CancellationToken cancellationToken) : Task<string>`**
- Main async method for getting hardware recommendations from Gemini
- **Parameters:**
  - `userQuery`: User's hardware requirements and use case
  - `cancellationToken`: Optional cancellation token for async operations
- **Returns:** AI-generated recommendation as a string
- **Throws:**
  - `InvalidOperationException`: When API key is not configured
  - `HttpRequestException`: On network errors or API failures
  - `OperationCanceledException`: On timeout (30 seconds)
  - `ArgumentException`: When user query is empty

#### Configuration Details

- **API Endpoint:** `https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateContent`
- **API Key Source:** `GEMINI_API_KEY` environment variable
- **Request Timeout:** 30 seconds
- **HTTP Client:** Async HttpClient with proper timeout configuration
- **Serialization:** System.Text.Json with CamelCase naming policy

#### Error Handling

1. **Missing API Key**
   - Checks if API key is set before making requests
   - Throws `InvalidOperationException` with clear message

2. **Network Errors**
   - Catches `HttpRequestException`
   - Wraps with descriptive error message
   - Preserves original exception for debugging

3. **Request Timeouts**
   - 30-second timeout configured
   - Throws `OperationCanceledException` with timeout duration

4. **API Errors**
   - Checks HTTP response status code
   - Includes API response in error message for debugging
   - Handles empty or malformed responses

5. **Invalid Responses**
   - Validates response structure
   - Checks for candidates and content
   - Returns clear error if no content is available

#### Query Formatting

The service formats user queries using the `FormatHardwareQuery()` private method:
- Instructs Gemini to act as a hardware advisor
- Requests specific component recommendations (CPU, GPU, Motherboard, RAM, SSD)
- Asks for specifications, pricing, and suitability analysis
- Requests alternative options if budget is concerned
- Ensures consistent and detailed response format

#### JSON Serialization Classes

All JSON classes use `[JsonPropertyName]` attributes for proper API integration:

- `GeminiRequest` - Request wrapper
- `GeminiContent` - Content container
- `GeminiPart` - Individual text parts
- `GeminiResponse` - Response wrapper
- `GeminiCandidate` - Response candidates
- `GeminiResponseContent` - Response content container
- `GeminiResponsePart` - Response text parts

All classes are marked `internal` to keep them hidden from public API.

## How Gemini Configuration Works

### Step 1: Set Environment Variable

On your development machine or server:

**Windows (Command Prompt):**
```cmd
set GEMINI_API_KEY=your-actual-api-key-here
```

**Windows (PowerShell):**
```powershell
$env:GEMINI_API_KEY="your-actual-api-key-here"
```

**Linux/Mac (Bash):**
```bash
export GEMINI_API_KEY="your-actual-api-key-here"
```

### Step 2: Get Your API Key

1. Visit [Google AI Studio](https://aistudio.google.com/)
2. Click "Get API Key"
3. Create a new API key in your Google Cloud project
4. Copy the key and set it as the environment variable

### Step 3: Use in Application

The service automatically reads the environment variable on initialization:

```csharp
// Create service instance
var geminiService = new GeminiService();

// Check if configured
if (!geminiService.IsConfigured())
{
	MessageBox.Show("Gemini API is not configured.");
	return;
}

// Get recommendation
try
{
	string recommendation = await geminiService.GetHardwareRecommendationAsync(
		"I need a gaming PC for 1440p gaming. Budget is $1500.");

	MessageBox.Show(recommendation, "Hardware Recommendation");
}
catch (InvalidOperationException ex)
{
	MessageBox.Show($"Configuration error: {ex.Message}");
}
catch (HttpRequestException ex)
{
	MessageBox.Show($"Network error: {ex.Message}");
}
catch (OperationCanceledException ex)
{
	MessageBox.Show($"Request timeout: {ex.Message}");
}
```

## API Security

✅ **API Key Protection**
- Never hardcoded or exposed in code
- Read from environment variable only
- Securely disposed after use

✅ **URL Encoding**
- API key is URL-encoded when building request URI
- Prevents injection vulnerabilities

✅ **HTTPS Only**
- Uses HTTPS endpoint for all API communication
- All data encrypted in transit

✅ **No Logging of Sensitive Data**
- API key not logged or printed
- User queries not logged by default

## Architecture & Design

✅ **Independent from UI**
- No WinForms dependencies
- Pure service layer
- Can be used from any context (UI, tests, background services)

✅ **Async/Await Pattern**
- Full async/await implementation
- Non-blocking HTTP operations
- Supports cancellation tokens

✅ **Error Handling**
- Specific exception types for different error scenarios
- Informative error messages for debugging
- Graceful degradation

✅ **Resource Management**
- HttpClient reused (single instance)
- Proper timeout configuration (30 seconds)
- Manual disposal available if needed

✅ **No Additional Dependencies**
- Uses only built-in .NET libraries
- `System.Text.Json` for serialization (included in .NET 10)
- `System.Net.Http` for HTTP (included in .NET 10)

## Build Result

✅ **Build Successful**
- Zero compilation errors
- Zero warnings
- All dependencies properly resolved
- Ready for immediate use

## Project Structure

```
HardwareForge/
├── Services/
│   ├── GeminiService.cs ................... NEW - Gemini API integration
│   ├── ProductService.cs
│   ├── BuildService.cs
│   ├── ComparisonService.cs
│   └── ... (other services)
├── Program.cs
└── ... (other folders)
```

## Files Modified

**None** - No existing files were modified. The implementation is purely additive.

## Known Limitations & Notes

1. **API Quotas**
   - Google Gemini API has usage quotas
   - Free tier includes limited requests per day
   - Monitor usage via Google Cloud Console

2. **API Model Version**
   - Uses `gemini-pro` model (latest stable)
   - Different models may be available in the future

3. **Response Quality**
   - Response quality depends on user query clarity
   - Formatted queries guide Gemini for better results
   - User feedback can improve recommendations over time

4. **Network Requirements**
   - Requires active internet connection
   - Firewall must allow outbound HTTPS to Google APIs

5. **Timeout Handling**
   - 30-second timeout for all requests
   - Long requests may timeout
   - Timeouts are not retried automatically

## Next Steps (Stage 2)

When ready for the next stage:
1. Create an `AIAdvisorService` that uses `GeminiService`
2. Add domain-specific hardware knowledge/context
3. Integrate with existing backend services (ProductService, ComparisonService)
4. Cache recommendations for performance
5. Add UI components for the AI Advisor feature

## Testing Recommendations

Before integrating into UI:

1. **Test API Connectivity:**
   ```csharp
   var service = new GeminiService();
   if (service.IsConfigured())
   {
	   var result = await service.GetHardwareRecommendationAsync(
		   "Test query");
	   Console.WriteLine(result);
   }
   ```

2. **Test Error Handling:**
   - Test without setting API key
   - Test with invalid API key
   - Test with network disconnected
   - Test with empty query

3. **Test Timeouts:**
   - Monitor timeout behavior
   - Ensure timeout doesn't crash application

## Troubleshooting

**"Gemini API key is not configured"**
- Solution: Set `GEMINI_API_KEY` environment variable
- Restart application after setting variable

**"Gemini API error (401)"**
- Solution: Verify API key is correct
- Check API key has correct permissions in Google Cloud Console

**"Request timed out"**
- Solution: Check internet connection
- Verify Google Cloud API service is accessible
- Consider increasing timeout if needed

**"No candidates available"**
- Solution: Verify user query is valid
- Try with a different/simpler query

## Additional Resources

- [Google Gemini API Docs](https://ai.google.dev/docs)
- [AI Studio](https://aistudio.google.com/)
- [Google Cloud Console](https://console.cloud.google.com/)
