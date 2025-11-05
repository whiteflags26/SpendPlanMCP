using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SpendPlan.MCP.Client.Services;
using System.IdentityModel.Tokens.Jwt;

namespace SpendPlan.MCP.Client.Hubs;

/// <summary>
/// SignalR Hub for handling real-time chat communication
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chatService;
    private readonly IMcpServerService _mcpServerService;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(ChatService chatService, IMcpServerService mcpServerService, ILogger<ChatHub> logger)
    {
        _chatService = chatService;
        _mcpServerService = mcpServerService;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userEmail = GetUserEmail();
        _logger.LogInformation("Client connected: {ConnectionId}, User: {UserEmail}", Context.ConnectionId, userEmail);
        
        // Extract and set bearer token from authenticated user
        var bearerToken = GetBearerToken();
        if (!string.IsNullOrEmpty(bearerToken))
        {
            _mcpServerService.SetBearerToken(bearerToken);
            _logger.LogInformation("Bearer token set for user: {UserEmail}", userEmail);
        }
        
        // Send welcome message
        await Clients.Caller.SendAsync("ReceiveMessage", "system", 
            $"Welcome to SpendPlan Chat, {userEmail}! I can help you manage employees, labor categories, and more. How can I assist you today?");
        
        // Send available tools info
        var tools = _chatService.GetAvailableTools();
        if (tools.Any())
        {
            await Clients.Caller.SendAsync("ReceiveTools", tools);
        }
        
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userEmail = GetUserEmail();
        _logger.LogInformation("Client disconnected: {ConnectionId}, User: {UserEmail}", Context.ConnectionId, userEmail);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Handle incoming user messages
    /// </summary>
    public async Task SendMessage(string message)
    {
        try
        {
            _logger.LogInformation("Received message from {ConnectionId}: {Message}", Context.ConnectionId, message);

            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            // Echo user message back
            await Clients.Caller.SendAsync("ReceiveMessage", "user", message);

            // Show typing indicator
            await Clients.Caller.SendAsync("Typing", true);

            // Process the message with actual connection ID
            await _chatService.ProcessUserMessageAsync(Context.ConnectionId, message, async (sender, content, isError) =>
            {
                await Clients.Caller.SendAsync("ReceiveMessage", sender, content, isError);
            });

            // Hide typing indicator
            await Clients.Caller.SendAsync("Typing", false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message from {ConnectionId}", Context.ConnectionId);
            await Clients.Caller.SendAsync("ReceiveMessage", "system", 
                $"An error occurred: {ex.Message}", true);
            await Clients.Caller.SendAsync("Typing", false);
        }
    }

    /// <summary>
    /// Get list of available tools
    /// </summary>
    public async Task GetTools()
    {
        try
        {
            var tools = _chatService.GetAvailableTools();
            await Clients.Caller.SendAsync("ReceiveTools", tools);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tools for {ConnectionId}", Context.ConnectionId);
        }
    }

    /// <summary>
    /// Clear conversation history for this connection
    /// </summary>
    public async Task ClearHistory()
    {
        try
        {
            _chatService.ClearHistory(Context.ConnectionId);
            await Clients.Caller.SendAsync("ReceiveMessage", "system", "Conversation history cleared.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing history for {ConnectionId}", Context.ConnectionId);
        }
    }

    /// <summary>
    /// Extract bearer token from the user's HTTP context
    /// </summary>
    private string? GetBearerToken()
    {
        try
        {
            // Try to get from query string (SignalR connection)
            var token = Context.GetHttpContext()?.Request.Query["access_token"].ToString();
            
            if (string.IsNullOrEmpty(token))
            {
                // Try to get from Authorization header
                var authHeader = Context.GetHttpContext()?.Request.Headers["Authorization"].ToString();
                if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                {
                    token = authHeader.Substring("Bearer ".Length).Trim();
                }
            }

            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting bearer token");
            return null;
        }
    }

    /// <summary>
    /// Get user email from claims
    /// </summary>
    private string GetUserEmail()
    {
        try
        {
            var emailClaim = Context.User?.Claims.FirstOrDefault(c => 
                c.Type == "https://spendplan.com/email" || 
                c.Type == "email" ||
                c.Type == System.Security.Claims.ClaimTypes.Email);
            
            return emailClaim?.Value ?? "Unknown User";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user email");
            return "Unknown User";
        }
    }
}
