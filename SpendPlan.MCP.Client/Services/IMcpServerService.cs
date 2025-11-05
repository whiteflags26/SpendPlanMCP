using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace SpendPlan.MCP.Client.Services;

/// <summary>
/// Service interface for managing MCP server connection and tool execution
/// </summary>
public interface IMcpServerService
{
    /// <summary>
    /// Gets whether the service is connected to the MCP server
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Gets the list of available tools from the MCP server
    /// </summary>
    IReadOnlyList<McpClientTool> AvailableTools { get; }

    /// <summary>
    /// Sets the bearer token to be sent with all tool calls
    /// </summary>
    /// <param name="bearerToken">The bearer token for authentication</param>
    void SetBearerToken(string? bearerToken);

    /// <summary>
    /// Connects to the MCP server with the specified configuration
    /// </summary>
    /// <param name="executablePath">Path to the executable</param>
    /// <param name="arguments">Command-line arguments</param>
    /// <param name="workingDirectory">Working directory for the server process</param>
    Task ConnectAsync(string executablePath, string arguments, string? workingDirectory = null);

    /// <summary>
    /// Executes a tool on the MCP server with the specified arguments
    /// </summary>
    /// <param name="toolName">Name of the tool to execute</param>
    /// <param name="arguments">Arguments for the tool</param>
    /// <returns>The tool execution result</returns>
    Task<CallToolResult> ExecuteToolAsync(string toolName, IReadOnlyDictionary<string, object?> arguments);

    /// <summary>
    /// Disconnects from the MCP server
    /// </summary>
    Task DisconnectAsync();
}
