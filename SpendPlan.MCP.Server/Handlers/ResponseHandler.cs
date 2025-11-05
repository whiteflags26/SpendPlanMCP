using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SpendPlan.MCP.Server.Exceptions;

namespace SpendPlan.MCP.Server.Handlers;

public class ResponseHandler
{
    private readonly ILogger<ResponseHandler> _logger;

    public ResponseHandler(ILogger<ResponseHandler> logger)
    {
        _logger = logger;
    }

    public async Task<T> HandleResponse<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "API request failed with status {StatusCode}. Response: {Content}", 
                response.StatusCode, 
                content);
            
            await HandleErrorResponse(response, content);
            throw new SpendPlanApiException(
                "Unexpected error", 
                (int)response.StatusCode);
        }

        try
        {
            var result = JsonConvert.DeserializeObject<T>(content);
            if (result == null)
            {
                throw new SpendPlanApiException(
                    "Failed to deserialize API response - result is null", 
                    (int)response.StatusCode);
            }
            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize response: {Content}", content);
            throw new SpendPlanApiException(
                "Invalid API response format",
                500);
        }
    }

    public async Task HandleErrorResponse(HttpResponseMessage response, string? content = null)
    {
        content ??= await response.Content.ReadAsStringAsync();

        try
        {
            var errorResponse = JsonConvert.DeserializeObject<Dictionary<string, object>>(content);
            var message = errorResponse?.ContainsKey("message") == true 
                ? errorResponse["message"].ToString() 
                : "API request failed";

            throw new SpendPlanApiException(
                message ?? "API request failed",
                (int)response.StatusCode,
                errorResponse);
        }
        catch (JsonException)
        {
            throw new SpendPlanApiException(
                content ?? "API request failed",
                (int)response.StatusCode);
        }
    }
}
