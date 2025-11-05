using SpendPlan.MCP.Server.Models;
using SpendPlan.Shared.Dtos;
using SpendPlan.Shared.Models.Employees;

namespace SpendPlan.MCP.Server.Services;

public interface IEmployeeService
{
    Task<EmployeeRosterDetailsDto> GetEmployeeRosterAsync(string companyId);
    Task<ApiResponse> AddEmployeeToRosterAsync(AddEmployeeToRosterPayload payload);
    Task<ApiResponse> EditEmployeeInRosterAsync(EditEmployeeInRosterPayload payload);
    Task<bool> DeleteEmployeeAsync(string companyId, string employeeId);
}
