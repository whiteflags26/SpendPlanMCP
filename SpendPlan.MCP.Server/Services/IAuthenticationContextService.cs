namespace SpendPlan.MCP.Server.Services;

/// <summary>
/// Service for managing authentication context during tool execution
/// </summary>
public interface IAuthenticationContextService
{
    /// <summary>
    /// Sets the bearer token for the current request
    /// </summary>
    void SetBearerToken(string? bearerToken);
    
    /// <summary>
    /// Gets the current bearer token
    /// </summary>
    string? GetBearerToken();
    
    /// <summary>
    /// Clears the current bearer token
    /// </summary>
    void ClearBearerToken();
}
