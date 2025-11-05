# Application Settings Documentation

## SpendPlanApi Configuration

### Mode
Specifies the authentication method for SpendPlan API requests.

**Valid values:**
- `"authenticate"` - Use Auth0 JWT token authentication
  - When set to "authenticate", the server will use OAuth2/JWT tokens for authentication
  - The server will obtain and use JWT tokens from Auth0 for API requests
  
- `"apikey"` - Use API key authentication
  - When set to "apikey", the server will use the ApiKey value in request headers
  - The ApiKey value below will be sent as a header in API requests

### BaseUrl
The base URL for the SpendPlan API endpoints.

### ApiKey
The API key to use when Mode is set to "apikey". Leave empty when using "authenticate" mode.
