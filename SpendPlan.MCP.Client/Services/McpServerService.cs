using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace SpendPlan.MCP.Client.Services;

/// <summary>
/// Service for managing MCP server connection and tool execution
/// </summary>
public class McpServerService : IMcpServerService, IAsyncDisposable
{
    private readonly ILogger<McpServerService> _logger;
    private McpClient? _mcpClient;
    private List<McpClientTool> _availableTools = new();
    private string? _bearerToken;

    public bool IsConnected => _mcpClient != null;
    public IReadOnlyList<McpClientTool> AvailableTools => _availableTools.AsReadOnly();

    public McpServerService(ILogger<McpServerService> logger)
    {
        _logger = logger;
    }
    
    public void SetBearerToken(string? bearerToken)
    {
        _bearerToken = bearerToken;
        _logger.LogDebug("Bearer token configured for MCP tool calls");
    }

    public async Task ConnectAsync(string executablePath, string arguments, string? workingDirectory = null)
    {
        try
        {
            _logger.LogInformation("Connecting to MCP Server...");
            _logger.LogInformation("Executable: {ExecutablePath}", executablePath);
            _logger.LogInformation("Arguments: {Arguments}", arguments);

            // Parse arguments string into list
            var argumentsList = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

            // Resolve working directory
            var resolvedWorkingDirectory = workingDirectory;
            if (!string.IsNullOrEmpty(resolvedWorkingDirectory))
            {
                resolvedWorkingDirectory = Path.GetFullPath(resolvedWorkingDirectory);
            }

            var transportOptions = new StdioClientTransportOptions
            {
                Command = executablePath,
                Arguments = argumentsList,
                WorkingDirectory = resolvedWorkingDirectory ?? Directory.GetCurrentDirectory()
            };

            var transport = new StdioClientTransport(transportOptions);

            var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(LogLevel.Warning);
            });

            _mcpClient = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);
            
            // Get available tools
            var toolsList = await _mcpClient.ListToolsAsync();
            _availableTools = toolsList.ToList();
            
            _logger.LogInformation("Connected successfully. Found {Count} tools", _availableTools.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to MCP server");
            throw;
        }
    }

    public async Task<CallToolResult> ExecuteToolAsync(string toolName, IReadOnlyDictionary<string, object?> arguments)
    {
        if (_mcpClient == null)
        {
            throw new InvalidOperationException("Not connected to MCP server. Call ConnectAsync first.");
        }

        try
        {
            _logger.LogInformation("Executing tool: {ToolName}", toolName);
            _logger.LogDebug("Tool arguments: {@Arguments}", arguments);

            // Add bearer token to arguments if configured
            var argsDict = new Dictionary<string, object?>(arguments);
            if (!string.IsNullOrEmpty(_bearerToken))
            {
                argsDict["bearerToken"] = _bearerToken;
                _logger.LogDebug("Bearer token added to tool arguments");
            }

            var result = await _mcpClient.CallToolAsync(toolName, argsDict);
            
            _logger.LogInformation("Tool executed successfully: {ToolName}", toolName);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing tool: {ToolName}", toolName);
            throw;
        }
    }

    public async Task DisconnectAsync()
    {
        if (_mcpClient != null)
        {
            _logger.LogInformation("Disconnecting from MCP server...");
            await _mcpClient.DisposeAsync();
            _mcpClient = null;
            _availableTools.Clear();
            _logger.LogInformation("Disconnected from MCP server");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
    }
}
