namespace SpendPlan.MCP.Client.Services;

/// <summary>
/// Service interface for AI-related operations
/// </summary>
public interface IAiService
{
    /// <summary>
    /// Processes a user request and determines if a tool needs to be called
    /// </summary>
    /// <param name="userInput">The user's input</param>
    /// <param name="conversationContext">Context from conversation history</param>
    /// <param name="toolsContext">Context about available tools</param>
    /// <returns>An AI decision about what action to take</returns>
    Task<AiDecision> ProcessUserRequestAsync(string userInput, string conversationContext, string toolsContext);

    /// <summary>
    /// Formats a tool execution result in a human-readable way
    /// </summary>
    /// <param name="toolName">Name of the tool that was executed</param>
    /// <param name="jsonResult">The JSON result from the tool</param>
    /// <param name="conversationContext">Context from conversation history to understand user's intent</param>
    /// <returns>A formatted, human-readable string</returns>
    Task<string> FormatResultAsync(string toolName, string jsonResult, string conversationContext);

    /// <summary>
    /// Builds a context string describing available tools
    /// </summary>
    /// <returns>A formatted string describing available tools</returns>
    string BuildToolsContext();
}

/// <summary>
/// Represents a decision made by the AI about how to handle a user request
/// </summary>
public class AiDecision
{
    public bool NeedsTool { get; set; }
    public string? ToolName { get; set; }
    public Dictionary<string, object>? Arguments { get; set; }
    public string? Explanation { get; set; }
    public string? Response { get; set; }
}
