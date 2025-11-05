using Microsoft.Extensions.Logging;

namespace SpendPlan.MCP.Server.Exceptions;

public static class GlobalExceptionHandler
{
    public static string HandleException(Exception ex, ILogger logger)
    {
        logger.LogError(ex, "An error occurred");

        return ex switch
        {
            SpendPlanApiException apiEx => FormatApiException(apiEx),
            HttpRequestException httpEx => $"HTTP request failed: {httpEx.Message}",
            ArgumentException argEx => $"Invalid argument: {argEx.Message}",
            _ => $"An unexpected error occurred: {ex.Message}"
        };
    }

    private static string FormatApiException(SpendPlanApiException ex)
    {
        var message = $"API Error (Status {ex.StatusCode}): {ex.Message}";
        
        if (ex.Errors != null && ex.Errors.Count > 0)
        {
            message += "\nValidation Errors:";
            foreach (var error in ex.Errors)
            {
                message += $"\n- {error.Key}: {error.Value}";
            }
        }
        
        return message;
    }
}