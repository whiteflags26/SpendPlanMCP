using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SpendPlan.MCP.Server.Handlers;
using SpendPlan.MCP.Server.Models;
using SpendPlan.Shared.Dtos;
using SpendPlan.Shared.Models.Employees;

namespace SpendPlan.MCP.Server.Services;

public class EmployeeService : IEmployeeService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EmployeeService> _logger;
    private readonly string _baseUrl;
    private readonly ResponseHandler _responseHandler;
    private readonly IAuthenticationContextService _authContextService;
    private readonly string _mode;
    private readonly string? _defaultApiKey;

    public EmployeeService(
        HttpClient httpClient, 
        IConfiguration configuration, 
        ILogger<EmployeeService> logger,
        ResponseHandler responseHandler,
        IAuthenticationContextService authContextService)
    {
        _httpClient = httpClient;
        _logger = logger;
        _responseHandler = responseHandler;
        _authContextService = authContextService;
        _baseUrl = configuration["SpendPlanApi:BaseUrl"] 
            ?? throw new InvalidOperationException("SpendPlanApi:BaseUrl not configured");

        _mode = configuration["SpendPlanApi:Mode"] ?? "standalone";
        
        // In standalone mode, API key is required and set as default
        // In authenticate mode, API key is optional and will be provided per-request
        if (_mode.Equals("standalone", StringComparison.OrdinalIgnoreCase))
        {
            _defaultApiKey = configuration["SpendPlanApi:ApiKey"]
                ?? throw new InvalidOperationException("SpendPlanApi:ApiKey not configured for standalone mode");
            
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", _defaultApiKey);
        }
        else if (_mode.Equals("authenticate", StringComparison.OrdinalIgnoreCase))
        {
            _defaultApiKey = configuration["SpendPlanApi:ApiKey"]; // Optional in authenticate mode
            _logger.LogInformation("Running in authenticate mode - bearer token will be provided per-request");
        }
        else
        {
            throw new InvalidOperationException($"Invalid mode: {_mode}. Must be 'standalone' or 'authenticate'");
        }
    }
    
    private void SetAuthorizationHeader()
    {
        if (_mode.Equals("authenticate", StringComparison.OrdinalIgnoreCase))
        {
            var token = _authContextService.GetBearerToken();
            if (string.IsNullOrEmpty(token) && string.IsNullOrEmpty(_defaultApiKey))
            {
                throw new InvalidOperationException("Bearer token is required in authenticate mode but was not provided");
            }
            
            // Use the token from context, or fall back to default if available
            var effectiveToken = token ?? _defaultApiKey;
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", effectiveToken);
        }
        // In standalone mode, the token is already set in the constructor
    }

    public async Task<EmployeeRosterDetailsDto> GetEmployeeRosterAsync(string companyId)
    {
        try
        {
            SetAuthorizationHeader();
            _logger.LogInformation("Fetching employee roster for company: {CompanyId}", companyId);
            
            var response = await _httpClient.GetAsync(
                $"{_baseUrl}/Employees/EmployeeDetails?companyId={companyId}");

            return await _responseHandler.HandleResponse<EmployeeRosterDetailsDto>(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching employee roster for company {CompanyId}", companyId);
            throw;
        }
    }

    public async Task<ApiResponse> AddEmployeeToRosterAsync(AddEmployeeToRosterPayload payload)
    {
        try
        {
            SetAuthorizationHeader();
            _logger.LogInformation("Adding {Count} employee(s) to roster", payload.EmployeeRoster.Count);
            
            var content = new StringContent(
                JsonConvert.SerializeObject(payload),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(
                $"{_baseUrl}/Employees/Roster", 
                content);

            return await _responseHandler.HandleResponse<ApiResponse>(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding employee(s) to roster");
            throw;
        }
    }

    public async Task<ApiResponse> EditEmployeeInRosterAsync(EditEmployeeInRosterPayload payload)
    {
        try
        {
            SetAuthorizationHeader();
            _logger.LogInformation("Editing {Count} employee(s)", payload.UpdateModels.Count);
            
            var content = new StringContent(
                JsonConvert.SerializeObject(payload),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PutAsync(
                $"{_baseUrl}/Employees/Roster", 
                content);

            return await _responseHandler.HandleResponse<ApiResponse>(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error editing employee(s)");
            throw;
        }
    }

    public async Task<bool> DeleteEmployeeAsync(string companyId, string employeeId)
    {
        try
        {
            SetAuthorizationHeader();
            _logger.LogInformation("Deleting employee: {EmployeeId} from company: {CompanyId}", employeeId, companyId);
            
            var employeeIds = new List<string> { employeeId };
            var content = new StringContent(
                JsonConvert.SerializeObject(employeeIds),
                Encoding.UTF8,
                "application/json");

            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Delete,
                RequestUri = new Uri($"{_baseUrl}/Employees/{companyId}"),
                Content = content
            };

            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            await _responseHandler.HandleErrorResponse(response);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee: {EmployeeId}", employeeId);
            throw;
        }
    }
}

