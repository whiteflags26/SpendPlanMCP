using MaIN.Core;
using MaIN.Domain.Configuration;
using SpendPlan.MCP.Client.Hubs;
using SpendPlan.MCP.Client.Services;
using SpendPlan.MCP.Client.StartupServices;

namespace SpendPlan.MCP.Client;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add Authentication & Authorization
        builder.Services.AddAuth0Authentication(builder.Configuration);
        builder.Services.AddAuth0Authorization(builder.Configuration);

        // Add services to the container
        builder.Services.AddSignalR();
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(
                        "https://localhost:44383",
                        "http://localhost:5000")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials(); // Required for SignalR with authentication
            });
        });

        // Register MCP and AI services as singletons
        builder.Services.AddSingleton<IMcpServerService, McpServerService>();
        builder.Services.AddSingleton<IAiService>(serviceProvider =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var logger = serviceProvider.GetRequiredService<ILogger<GeminiAiService>>();
            var geminiModel = configuration["Gemini:Model"] ?? "gemini-2.0-flash-exp";
            return new GeminiAiService(logger, geminiModel);
        });

        // Register Chat Service
        builder.Services.AddSingleton<ChatService>();

        var app = builder.Build();

        // Initialize Gemini on startup
        var configuration = app.Services.GetRequiredService<IConfiguration>();
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        var geminiKey = configuration["Gemini:ApiKey"];

        if (string.IsNullOrEmpty(geminiKey))
        {
            logger.LogError("Gemini API key not configured!");
            throw new InvalidOperationException("Gemini API key must be set in appsettings.json");
        }

        MaINBootstrapper.Initialize(configureSettings: (options) =>
        {
            options.BackendType = BackendType.Gemini;
            options.GeminiKey = geminiKey;
        });

        logger.LogInformation("Gemini AI initialized with model: {Model}", configuration["Gemini:Model"] ?? "gemini-2.0-flash-exp");

        // Initialize MCP Server connection
        var mcpService = app.Services.GetRequiredService<IMcpServerService>();

        // Connect to MCP Server in background
        _ = Task.Run(async () =>
        {
            try
            {
                logger.LogInformation("Connecting to SpendPlan MCP Server...");
                var executablePath = configuration["McpServer:ExecutablePath"] ?? "dotnet";
                var argumentsString = configuration["McpServer:Arguments"] ??
                    "run --project ../SpendPlan.MCP.Server/SpendPlan.MCP.Server.csproj";
                var workingDirectory = configuration["McpServer:WorkingDirectory"];

                await mcpService.ConnectAsync(executablePath, argumentsString, workingDirectory);
                logger.LogInformation("Connected successfully. Found {Count} tools", mcpService.AvailableTools.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to connect to MCP server");
            }
        });

        // Configure the HTTP request pipeline
        app.UseCors();
        app.UseDefaultFiles();
        app.UseStaticFiles();

        // Add Authentication & Authorization middleware
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHub<ChatHub>("/chathub");

        app.MapGet("/", () => Results.Redirect("/index.html"));

        logger.LogInformation("SpendPlan Chat Application starting...");
        app.Run();
    }
}
