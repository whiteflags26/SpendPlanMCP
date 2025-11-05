using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using SpendPlan.MCP.Server.Handlers;
using SpendPlan.MCP.Server.Services;
using SpendPlan.MCP.Server.Tools;
using System.Text.Json;

var projectDirectory = Path.GetDirectoryName(typeof(Program).Assembly.Location) ?? Directory.GetCurrentDirectory();
var configuration = new ConfigurationBuilder()
    .SetBasePath(projectDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

// Setup dependency injection
var services = new ServiceCollection();

services.AddSingleton<IConfiguration>(configuration);
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

// Register ResponseHandler
services.AddSingleton<ResponseHandler>();

// Register AuthenticationContextService
services.AddSingleton<IAuthenticationContextService, AuthenticationContextService>();

// Configure HttpClient to bypass SSL certificate validation for development
services.AddHttpClient<IEmployeeService, EmployeeService>()
    .ConfigurePrimaryHttpMessageHandler(() =>
    {
        var handler = new HttpClientHandler();
        // WARNING: This bypasses SSL certificate validation - use only in development!
        handler.ServerCertificateCustomValidationCallback = 
            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        return handler;
    });

services.AddSingleton<EmployeeTools>();

var serviceProvider = services.BuildServiceProvider();

var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
var employeeTools = serviceProvider.GetRequiredService<EmployeeTools>();
var authContextService = serviceProvider.GetRequiredService<IAuthenticationContextService>();

logger.LogInformation("Starting SpendPlan MCP Server...");

try
{
    var tools = employeeTools.GetTools();
    
    // Create MCP server options with handlers
    McpServerOptions options = new()
    {
        ServerInfo = new Implementation
        {
            Name = "SpendPlan Employee Management Server",

            Version = "1.0.0"
        },
        Handlers = new McpServerHandlers()
        {
            ListToolsHandler = (request, cancellationToken) =>
                ValueTask.FromResult(new ListToolsResult
                {
                    Tools = tools
                }),

            CallToolHandler = async (request, cancellationToken) =>
            {
                if (request.Params?.Name == null)
                {
                    throw new McpProtocolException("Tool name is required", McpErrorCode.InvalidParams);
                }

                var arguments = new Dictionary<string, object>();
                if (request.Params.Arguments != null)
                {
                    foreach (var kvp in request.Params.Arguments)
                    {
                        // Extract bearer token if provided
                        if (kvp.Key.Equals("bearerToken", StringComparison.OrdinalIgnoreCase))
                        {
                            var token = kvp.Value.ToString();
                            if (!string.IsNullOrEmpty(token))
                            {
                                authContextService.SetBearerToken(token);
                                logger.LogDebug("Bearer token set from tool arguments");
                            }
                        }
                        else
                        {
                            arguments[kvp.Key] = kvp.Value.ToString() ?? string.Empty;
                        }
                    }
                }

                try
                {
                    var result = await employeeTools.ExecuteTool(request.Params.Name, arguments);

                    return new CallToolResult
                    {
                        Content = [new TextContentBlock { Text = result, Type = "text" }]
                    };
                }
                finally
                {
                    // Clear the bearer token after the request
                    authContextService.ClearBearerToken();
                }
            }
        }
    };

    logger.LogInformation("Registered {Count} employee management tools", tools.Count);

    // Create and run the server
    await using McpServer server = McpServer.Create(new StdioServerTransport("SpendPlanMCP"), options);
    
    logger.LogInformation("SpendPlan MCP Server started successfully");
    logger.LogInformation("Waiting for client connections via stdio...");

    await server.RunAsync();
}
catch (Exception ex)
{
    logger.LogError(ex, "Fatal error starting MCP server");
    Environment.Exit(1);
}