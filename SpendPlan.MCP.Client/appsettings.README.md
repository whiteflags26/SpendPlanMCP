# Application Settings Documentation

## Gemini Configuration

### ApiKey
Your Google Gemini API key for accessing the Gemini AI service.
- Obtain from: [Google AI Studio](https://makersuite.google.com/app/apikey)
- Required for AI chat functionality

### Model
The Gemini model to use for AI responses.
- Default: `"gemini-2.5-flash"`
- Other options: `"gemini-pro"`, `"gemini-1.5-pro"`, etc.

## Auth0 Configuration

Authentication settings for securing the application using Auth0.

### Domain
Your Auth0 tenant domain.
- Format: `your-tenant.region.auth0.com`
- Obtain from your Auth0 Dashboard → Applications → Settings

### Audience
The API identifier/audience for JWT token validation.
- This should match the API identifier configured in Auth0
- Used to validate that tokens are intended for your API

### ClientId
The Auth0 application client ID.
- Obtain from Auth0 Dashboard → Applications → Settings
- Unique identifier for your Auth0 application

