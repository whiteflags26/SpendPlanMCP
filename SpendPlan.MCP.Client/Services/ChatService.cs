using ModelContextProtocol.Protocol;
using Newtonsoft.Json;
using System.Collections.Concurrent;

namespace SpendPlan.MCP.Client.Services;

/// <summary>
/// Service for handling chat interactions and coordinating between AI and MCP services
/// </summary>
public class ChatService
{
    private readonly IMcpServerService _mcpServerService;
    private readonly IAiService _aiService;
    private readonly ILogger<ChatService> _logger;
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _conversationHistory;

    public ChatService(
        IMcpServerService mcpServerService,
        IAiService aiService,
        ILogger<ChatService> logger)
    {
        _mcpServerService = mcpServerService;
        _aiService = aiService;
        _logger = logger;
        _conversationHistory = new ConcurrentDictionary<string, List<ChatMessage>>();
    }

    /// <summary>
    /// Process a user message and send responses through the callback
    /// </summary>
    public async Task ProcessUserMessageAsync(
        string connectionId,
        string userMessage,
        Func<string, string, bool, Task> sendMessageCallback)
    {
        try
        {
            // Add user message to history
            AddToHistory(connectionId, "user", userMessage);

            // Check if MCP is connected
            if (!_mcpServerService.IsConnected)
            {
                await sendMessageCallback("system", 
                    " MCP Server is not connected. Please wait for the connection to be established.", true);
                return;
            }

            // Build context
            var toolsContext = _aiService.BuildToolsContext();
            var conversationContext = BuildConversationContext(connectionId);

            // Process with AI
            var decision = await _aiService.ProcessUserRequestAsync(userMessage, conversationContext, toolsContext);

            if (decision.NeedsTool && !string.IsNullOrEmpty(decision.ToolName))
            {
                // Send explanation
                if (!string.IsNullOrEmpty(decision.Explanation))
                {
                    await sendMessageCallback("assistant", $" {decision.Explanation}", false);
                    AddToHistory(connectionId, "assistant", decision.Explanation);
                }

                // Execute tool
                await ExecuteToolAsync(connectionId, decision.ToolName, decision.Arguments!, sendMessageCallback);
            }
            else if (!string.IsNullOrEmpty(decision.Response))
            {
                // Send direct response
                await sendMessageCallback("assistant", decision.Response, false);
                AddToHistory(connectionId, "assistant", decision.Response);
            }
            else
            {
                await sendMessageCallback("assistant", "I'm not sure how to help with that. Can you rephrase your question?", false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing user message");
            await sendMessageCallback("system", $" Error: {ex.Message}", true);
        }
    }

    /// <summary>
    /// Execute a tool and send results through callback
    /// </summary>
    private async Task ExecuteToolAsync(
        string connectionId,
        string toolName,
        Dictionary<string, object> arguments,
        Func<string, string, bool, Task> sendMessageCallback)
    {
        try
        {
            _logger.LogInformation("Executing tool: {ToolName} with arguments: {Arguments}",
                toolName, JsonConvert.SerializeObject(arguments));

            await sendMessageCallback("system", $" Calling tool: {toolName}...", false);

            var readOnlyArgs = arguments.ToDictionary(kvp => kvp.Key, kvp => (object?)kvp.Value);
            var result = await _mcpServerService.ExecuteToolAsync(toolName, readOnlyArgs);

            if (result.Content.Count > 0 && result.Content[0] is TextContentBlock textContent)
            {
                var resultText = textContent.Text;

                // Check if it's an error
                if (resultText.Contains("\"error\""))
                {
                    try
                    {
                        var errorObj = JsonConvert.DeserializeObject<dynamic>(resultText);
                        var errorMessage = errorObj?.error?.ToString() ?? resultText;
                        await sendMessageCallback("system", $" Error: {errorMessage}", true);
                    }
                    catch
                    {
                        await sendMessageCallback("system", $" Error: {resultText}", true);
                    }
                    return;
                }

                await sendMessageCallback("system", " Processing result...", false);

                // Build conversation context for formatting
                var conversationContext = BuildConversationContext(connectionId);

                // Use AI to format the result in a human-readable way
                var formattedResult = await _aiService.FormatResultAsync(toolName, resultText, conversationContext);
                await sendMessageCallback("assistant", formattedResult, false);

                // Store in history
                AddToHistory(connectionId, "assistant", formattedResult, resultText);
            }
            else
            {
                await sendMessageCallback("assistant", " Operation completed successfully", false);
                AddToHistory(connectionId, "assistant", "Operation completed successfully");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing tool: {ToolName}", toolName);
            await sendMessageCallback("system", $" Tool execution failed: {ex.Message}", true);
        }
    }

    /// <summary>
    /// Get available tools from MCP server
    /// </summary>
    public List<ToolInfo> GetAvailableTools()
    {
        if (!_mcpServerService.IsConnected)
        {
            return new List<ToolInfo>();
        }

        return _mcpServerService.AvailableTools
            .Select(t => new ToolInfo
            {
                Name = t.Name,
                Description = t.Description
            })
            .ToList();
    }

    /// <summary>
    /// Clear conversation history for a connection
    /// </summary>
    public void ClearHistory(string connectionId)
    {
        _conversationHistory.TryRemove(connectionId, out _);
        _logger.LogInformation("Cleared history for connection: {ConnectionId}", connectionId);
    }

    private void AddToHistory(string connectionId, string role, string content, string? rawData = null)
    {
        var history = _conversationHistory.GetOrAdd(connectionId, _ => new List<ChatMessage>());
        history.Add(new ChatMessage
        {
            Role = role,
            Content = content,
            RawData = rawData,
            Timestamp = DateTime.UtcNow
        });

        // Keep only last 50 messages to prevent memory issues
        if (history.Count > 50)
        {
            history.RemoveAt(0);
        }
    }

    private string BuildConversationContext(string connectionId)
    {
        if (!_conversationHistory.TryGetValue(connectionId, out var history) || history.Count == 0)
        {
            return string.Empty;
        }

        var contextLines = new List<string>();
        foreach (var msg in history.TakeLast(10)) // Last 10 messages for context
        {
            contextLines.Add($"{msg.Role}: {msg.Content}");
        }

        return string.Join("\n", contextLines);
    }
}

/// <summary>
/// Chat message model
/// </summary>
public class ChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? RawData { get; set; }
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Tool information model
/// </summary>
public class ToolInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
