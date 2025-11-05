# SpendPlan MCP (Model Context Protocol)

A Model Context Protocol implementation for SpendPlan, enabling AI assistants to interact with the SpendPlan API through standardized MCP tools.

## Project Structure

This solution consists of two main projects:

- **SpendPlan.MCP.Client** - Web client with AI chat interface using Gemini and SignalR
- **SpendPlan.MCP.Server** - MCP server that provides tools for SpendPlan API operations

## Setup Instructions

### Project Placement

Place the `SpendPlan.MCP.Client` and `SpendPlan.MCP.Server` folders (not the root directory) in the same `src` folder of your SpendPlan backend project.

**Expected structure:**
```
src/
├── SpendPlan.API
├── SpendPlan.MCP.Client/
└── SpendPlan.MCP.Server/
```

### Running the Full Application

1. **Build the solution:**
   ```bash
   dotnet build
   ```

2. **Run the SpendPlan.MCP.Client:**
   ```bash
   cd SpendPlan.MCP.Client
   dotnet run
   ```

3. **Access the application:**
   Open your browser and navigate to `https://localhost:44383`

The client will automatically start the MCP server as a subprocess.

## Using MCP Server with External MCP Clients

If you want to run only the MCP server and connect it with other MCP clients (like Claude Desktop, VS Code Copilot, etc.):

### Configuration

1. **Create `.vscode/mcp.json` in your workspace root:**

```json
{
  "mcpServers": {
    "spendplan": {
      "command": "dotnet",
      "args": ["run", "--project", "src/SpendPlan.MCP.Server/SpendPlan.MCP.Server.csproj"],
      "cwd": "src/SpendPlan.MCP.Server"
    }
  }
}
```

2. **Configure authentication in `appsettings.json`:**

Update `SpendPlan.MCP.Server/appsettings.json`:

```json
{
  "SpendPlanApi": {
    "BaseUrl": "https://localhost:7254/api/v1",
    "Mode": "apikey",
    "ApiKey": "your-jwt-bearer-token-here"
  }
}
```

**Authentication Modes:**
- `"authenticate"` - Uses Auth0 OAuth2/JWT token flow (default for web client)
- `"apikey"` - Uses JWT Bearer token in API key header (recommended for external MCP clients)

### Running with MCP Client

Once configured, your MCP client (VS Code Copilot, Claude Desktop, etc.) will automatically detect and connect to the SpendPlan MCP server.

## Configuration Files

### Client Configuration (`SpendPlan.MCP.Client/appsettings.json`)

See `appsettings.README.md` in the Client project for detailed configuration options:
- Gemini API settings
- Auth0 authentication
- MCP server connection settings

### Server Configuration (`SpendPlan.MCP.Server/appsettings.json`)

See `appsettings.README.md` in the Server project for detailed configuration options:
- SpendPlan API endpoint
- Authentication mode (authenticate/apikey)
- JWT Bearer token configuration

## Auth0 configuration

The client front-end needs to include your Auth0 configuration so authentication works correctly. Add the following (with your own values) to `SpendPlan.MCP.Client/wwwroot/app.js` — typically near the top of the file before app initialization:

```js
// Auth0 configuration - replace placeholders with your Auth0 values
const authConfig = {
  domain: "<YOUR_AUTH0_DOMAIN>",
  clientId: "<YOUR_CLIENT_ID>",
  audience: "<YOUR_API_AUDIENCE>", 
  redirectUri: ""
};
```