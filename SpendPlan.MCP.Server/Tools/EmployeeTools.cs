using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Newtonsoft.Json;
using SpendPlan.MCP.Server.Exceptions;
using SpendPlan.MCP.Server.Models;
using SpendPlan.MCP.Server.Services;
using SpendPlan.Shared.Models.Employees;
using System.Text.Json;

namespace SpendPlan.MCP.Server.Tools;

public class EmployeeTools
{
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<EmployeeTools> _logger;

    public EmployeeTools(IEmployeeService employeeService, ILogger<EmployeeTools> logger)
    {
        _employeeService = employeeService;
        _logger = logger;
    }

    public List<Tool> GetTools()
    {
        return new List<Tool>
        {
            new Tool
            {
                Name = "get_employee_roster",
                Description = "Retrieves the complete employee roster for a company including all employees, labor categories, and employee types. Use this to view all employees in a company.",
                InputSchema = System.Text.Json.JsonSerializer.Deserialize<JsonElement>("""
                    {
                        "type": "object",
                        "properties": {
                            "companyId": {
                                "type": "string",
                                "description": "The unique identifier of the company"
                            }
                        },
                        "required": ["companyId"]
                    }
                    """)
            },
            new Tool
            {
                Name = "add_employee",
                Description = "Adds a new employee to the company roster. Requires name, employee ID/code, labor category ID, and employee type ID. Use this to create a new employee record.",
                InputSchema = System.Text.Json.JsonSerializer.Deserialize<JsonElement>("""
                    {
                        "type": "object",
                        "properties": {
                            "companyId": {
                                "type": "string",
                                "description": "The unique identifier of the company"
                            },
                            "name": {
                                "type": "string",
                                "description": "Employee's full name"
                            },
                            "employeeId": {
                                "type": "string",
                                "description": "Employee's unique code/number (e.g., 'EMP001', 'JD-2025')"
                            },
                            "laborCategoryId": {
                                "type": "string",
                                "description": "ID of the labor category for this employee"
                            },
                            "employeeTypeId": {
                                "type": "string",
                                "description": "ID of the employee type (e.g., full-time, part-time, contractor)"
                            }
                        },
                        "required": ["companyId", "name", "employeeId", "laborCategoryId", "employeeTypeId"]
                    }
                    """)
            },
            new Tool
            {
                Name = "edit_employee",
                Description = "Updates an existing employee's information. You can modify name, employee ID/code, employee type, salary, and job title type. Use this to update employee details.",
                InputSchema = System.Text.Json.JsonSerializer.Deserialize<JsonElement>("""
                    {
                        "type": "object",
                        "properties": {
                            "companyId": {
                                "type": "string",
                                "description": "The unique identifier of the company"
                            },
                            "employeeId": {
                                "type": "string",
                                "description": "The employee's record ID (GUID 'id' field from roster) - NOT the employee code"
                            },
                            "name": {
                                "type": "string",
                                "description": "Employee's updated full name"
                            },
                            "employeeCode": {
                                "type": "string",
                                "description": "Employee's updated code/number (updates the 'employeeId' field in database)"
                            },
                            "employeeTypeId": {
                                "type": "string",
                                "description": "Updated employee type ID"
                            },
                            "salary": {
                                "type": "number",
                                "description": "Updated annual salary amount"
                            },
                            "jobTitleTypeId": {
                                "type": "string",
                                "description": "Updated job title type ID (labor category ID)"
                            }
                        },
                        "required": ["companyId", "employeeId"]
                    }
                    """)
            },
            new Tool
            {
                Name = "delete_employee",
                Description = "Removes an employee from the roster. This operation cannot be undone. Use this to delete an employee record permanently.",
                InputSchema = System.Text.Json.JsonSerializer.Deserialize<JsonElement>("""
                    {
                        "type": "object",
                        "properties": {
                            "companyId": {
                                "type": "string",
                                "description": "The unique identifier of the company"
                            },
                            "employeeId": {
                                "type": "string",
                                "description": "The unique identifier of the employee to delete"
                            }
                        },
                        "required": ["companyId", "employeeId"]
                    }
                    """)
            }
        };
    }

    public async Task<string> ExecuteTool(string toolName, Dictionary<string, object> arguments)
    {
        try
        {
            return toolName switch
            {
                "get_employee_roster" => await GetEmployeeRoster(arguments),
                "add_employee" => await AddEmployee(arguments),
                "edit_employee" => await EditEmployee(arguments),
                "delete_employee" => await DeleteEmployee(arguments),
                _ => throw new ArgumentException($"Unknown tool: {toolName}")
            };
        }
        catch (Exception ex)
        {
            var errorMessage = GlobalExceptionHandler.HandleException(ex, _logger);
            return JsonConvert.SerializeObject(new { error = errorMessage });
        }
    }

    private async Task<string> GetEmployeeRoster(Dictionary<string, object> arguments)
    {
        var companyId = arguments["companyId"].ToString() 
            ?? throw new ArgumentException("companyId is required");

        var result = await _employeeService.GetEmployeeRosterAsync(companyId);
        return JsonConvert.SerializeObject(result, Formatting.Indented);
    }

    private async Task<string> AddEmployee(Dictionary<string, object> arguments)
    {
        var companyId = arguments["companyId"].ToString() ?? throw new ArgumentException("companyId is required");
        var name = arguments["name"].ToString() ?? throw new ArgumentException("name is required");
        var employeeId = arguments["employeeId"].ToString() ?? throw new ArgumentException("employeeId is required");
        var employeeTypeId = arguments["employeeTypeId"].ToString() ?? throw new ArgumentException("employeeTypeId is required");
        
        var salary = 0m; // Default salary
        
        var employeeModel = new EmployeeRosterModel
        {
            Id = Guid.NewGuid().ToString(),
            EmployeeId = employeeId,
            Name = name,
            Salary = salary,
            EmployeeTypeId = employeeTypeId,
            JobTitle = "random job",
            SalaryAmount = salary,
            SalaryStartDate = null,
            SalaryEndDate = null
        };

        var payload = new AddEmployeeToRosterPayload
        {
            CompanyId = companyId,
            EmployeeRoster = new List<EmployeeRosterModel> { employeeModel }
        };

        var result = await _employeeService.AddEmployeeToRosterAsync(payload);
        return JsonConvert.SerializeObject(new 
        { 
            success = result.IsSuccess, 
            message = result.Message ?? "Employee added successfully"
        }, Formatting.Indented);
    }

    private async Task<string> EditEmployee(Dictionary<string, object> arguments)
    {
        var companyId = arguments["companyId"].ToString() ?? throw new ArgumentException("companyId is required");
        var employeeId = arguments["employeeId"].ToString() ?? throw new ArgumentException("employeeId is required");
        
        // Get the existing employee roster to find the employee
        var roster = await _employeeService.GetEmployeeRosterAsync(companyId);
        var existingEmployee = roster.EmployeeRoster.FirstOrDefault(e => e.Id == employeeId)
            ?? throw new ArgumentException($"Employee with ID {employeeId} not found");
        
        var name = arguments.ContainsKey("name") 
            ? arguments["name"].ToString() ?? existingEmployee.Name
            : existingEmployee.Name;
        
        var employeeCode = arguments.ContainsKey("employeeCode")
            ? arguments["employeeCode"].ToString() ?? existingEmployee.EmployeeId
            : existingEmployee.EmployeeId;
        
        // Handle salary updates
        var salary = existingEmployee.Salary;
        var salaries = new List<SalaryModel>();
        
        if (arguments.ContainsKey("salary"))
        {
            // Extract salary value from arguments
            var salaryValue = arguments["salary"];
            salary = salaryValue switch
            {
                decimal d => d,
                double dbl => (decimal)dbl,
                int i => i,
                long l => l,
                string s when decimal.TryParse(s, out var parsed) => parsed,
                _ => existingEmployee.Salary
            };
            
            // Use current month as the period
            DateTime startDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            
            // Create salary record
            salaries.Add(new SalaryModel
            {
                SalaryId = Guid.NewGuid().ToString(),
                Salary = salary,
                Period = startDate
            });
        }
        
        var updateModel = new EmployeeRosterUpdateModel
        {
            Id = employeeId,
            EmployeeId = employeeCode,
            Name = name,
            Salary = salary,
            EmployeeTypeId = arguments.ContainsKey("employeeTypeId") 
                ? arguments["employeeTypeId"].ToString() ?? existingEmployee.EmployeeTypeId
                : existingEmployee.EmployeeTypeId,
            JobTitle = existingEmployee.JobTitle,
            JobTitleTypeId = arguments.ContainsKey("jobTitleTypeId")
                ? arguments["jobTitleTypeId"].ToString()
                : existingEmployee.JobTitleTypeId,
            Salaries = salaries
        };

        var payload = new EditEmployeeInRosterPayload
        {
            CompanyId = companyId,
            UpdateModels = new List<EmployeeRosterUpdateModel> { updateModel }
        };

        var result = await _employeeService.EditEmployeeInRosterAsync(payload);
        return JsonConvert.SerializeObject(new 
        { 
            success = result.IsSuccess, 
            message = result.Message ?? "Employee updated successfully"
        }, Formatting.Indented);
    }

    private async Task<string> DeleteEmployee(Dictionary<string, object> arguments)
    {
        var companyId = arguments["companyId"].ToString() 
            ?? throw new ArgumentException("companyId is required");
        var employeeId = arguments["employeeId"].ToString() 
            ?? throw new ArgumentException("employeeId is required");

        var result = await _employeeService.DeleteEmployeeAsync(companyId, employeeId);
        return JsonConvert.SerializeObject(new 
        { 
            success = result, 
            message = result ? "Employee deleted successfully" : "Failed to delete employee"
        }, Formatting.Indented);
    }
}