namespace SpendPlan.MCP.Server.Services;

/// <summary>
/// Service for managing authentication context during tool execution.
/// Uses AsyncLocal to ensure thread-safe per-request token storage.
/// </summary>
public class AuthenticationContextService : IAuthenticationContextService
{
    private static readonly AsyncLocal<string?> _bearerToken = new();

    public void SetBearerToken(string? bearerToken)
    {
        _bearerToken.Value = bearerToken;
    }

    public string? GetBearerToken()
    {
        return _bearerToken.Value;
    }

    public void ClearBearerToken()
    {
        _bearerToken.Value = null;
    }
}
