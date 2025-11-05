namespace SpendPlan.MCP.Server.Exceptions;

public class SpendPlanApiException : Exception
{
    public int StatusCode { get; }
    public Dictionary<string, object>? Errors { get; }

    public SpendPlanApiException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }

    public SpendPlanApiException(string message, int statusCode, Dictionary<string, object>? errors) 
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }
}