using System.Text;
using MaIN.Core.Hub;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace SpendPlan.MCP.Client.Services;

/// <summary>
/// Service for AI-related operations using Gemini
/// </summary>
public class GeminiAiService : IAiService
{
    private readonly ILogger<GeminiAiService> _logger;
    private readonly string _geminiModel;

    public GeminiAiService(ILogger<GeminiAiService> logger, string geminiModel = "gemini-2.0-flash-exp")
    {
        _logger = logger;
        _geminiModel = geminiModel;
    }

    public async Task<AiDecision> ProcessUserRequestAsync(string userInput, string conversationContext, string toolsContext)
    {
        try
        {
            var prompt = BuildProcessingPrompt(userInput, conversationContext, toolsContext);

            var response = await AIHub.Chat()
                .WithModel(_geminiModel)
                .WithMessage(prompt)
                .CompleteAsync(interactive: false);

            var aiResponse = response.Message.Content;
            return ParseAiResponse(aiResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing user request with AI");
            throw;
        }
    }

    public async Task<string> FormatResultAsync(string toolName, string jsonResult, string conversationContext)
    {
        try
        {
            var prompt = BuildFormattingPrompt(toolName, jsonResult, conversationContext);

            var response = await AIHub.Chat()
                .WithModel(_geminiModel)
                .WithMessage(prompt)
                .CompleteAsync(interactive: false);

            return response.Message.Content;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to format result with AI, returning formatted JSON");
            
            // Fallback to formatted JSON
            try
            {
                var jsonObj = JsonConvert.DeserializeObject(jsonResult);
                return JsonConvert.SerializeObject(jsonObj, Formatting.Indented);
            }
            catch
            {
                return jsonResult;
            }
        }
    }

    public string BuildToolsContext()
    {
        var sb = new StringBuilder();
        
        sb.AppendLine("Tool: get_employee_roster");
        sb.AppendLine("  Required: companyId");
        sb.AppendLine("  Returns: Employee array with:");
        sb.AppendLine("    - id (GUID): Record ID - USE THIS for edit/delete operations");
        sb.AppendLine("    - employeeId: Employee code/number (e.g., 'EMP001', 'JD-2025')");
        sb.AppendLine("    - name, salary, hourlyRate, jobTitle, jobTitleTypeId, employeeTypeId, photoPath, isAssignedToProject");
        sb.AppendLine();
        
        sb.AppendLine("Tool: add_employee");
        sb.AppendLine("  Required: companyId, name, employeeId (employee code/number), laborCategoryId, employeeTypeId");
        sb.AppendLine("  Default employeeTypeId: d3394213-0365-4412-ab4e-316628c361d3");
        sb.AppendLine();
        
        sb.AppendLine("Tool: edit_employee");
        sb.AppendLine("  Required: companyId, employeeId (the GUID 'id' field from roster)");
        sb.AppendLine("  Optional: name, employeeCode (to change the employee code/number), employeeTypeId, jobTitleTypeId, salary");
        sb.AppendLine("  CRITICAL: 'employeeId' parameter = the GUID 'id' field | 'employeeCode' parameter = the 'employeeId' field");
        sb.AppendLine();
        
        sb.AppendLine("Tool: delete_employee");
        sb.AppendLine("  Required: companyId, employeeId (the GUID 'id' field from roster)");
        sb.AppendLine();
        
        return sb.ToString();
    }

    private string BuildProcessingPrompt(string userInput, string conversationContext, string toolsContext)
    {
        return $@"You are an AI assistant helping with employee management tasks through the SpendPlan system.

Available Tools:
{toolsContext}

{conversationContext}

Current User Request: {userInput}

Based on the user's request and the conversation history, determine if you need to use any of the available tools. 

CRITICAL OUTPUT REQUIREMENT: You MUST respond with ONLY a valid JSON object. NO additional text, explanations, markdown, or formatting before or after the JSON. Just the JSON object itself.

If you need to use a tool, respond with this EXACT format:
{{
  ""needsTool"": true,
  ""toolName"": ""tool_name_here"",
  ""arguments"": {{
    ""param1"": ""value1"",
    ""param2"": ""value2""
  }},
  ""explanation"": ""Brief explanation of what you're doing""
}}

If the user is asking for general information or help, OR if the data they need is ALREADY AVAILABLE in the conversation history (check for ""Tool Result Data""), respond with:
{{
  ""needsTool"": false,
  ""response"": ""Your helpful response here based on the existing data. Include all calculations, lists, and details in THIS field.""
}}

CRITICAL DATA REUSE RULES:
1. Check conversation history for ""Tool Result Data"" before calling tools
2. If roster data exists and user asks for specific fields, answer from existing data
3. Only call tools if: no relevant data exists, different company requested, OR write operation (add/edit/delete)
4. Parse JSON from Tool Result Data and include ALL details in ""response"" field

IMPORTANT RULES:
1. RESPOND WITH ONLY VALID JSON - NO EXTRA TEXT
2. All content goes in ""response"" field
3. Include ALL required parameters in ""arguments""
4. Default companyId: a86af03b-0a24-479e-9566-a98fb220231f
5. Extract IDs, names from user request and conversation history
6. CRITICAL DISTINCTION:
   - 'id' field (GUID like 'c13b472b-88d4-49aa-bb10-bf03e346bcca') = Record ID, use as 'employeeId' parameter in edit/delete
   - 'employeeId' field (like 'EMP001', 'JD-2025') = Employee code/number
7. Tool requirements:
   - get_employee_roster: companyId
   - add_employee: companyId, name, employeeId (employee code), laborCategoryId, employeeTypeId (default: d3394213-0365-4412-ab4e-316628c361d3)
   - edit_employee: companyId, employeeId (= GUID 'id' field). Optional: name, employeeCode, employeeTypeId, jobTitleTypeId, salary
   - delete_employee: companyId, employeeId (= GUID 'id' field)
8. For salary changes: salary amount will be effective from the current month

EXAMPLES:
User: ""show me employees"" (no data in history) -> {{""needsTool"": true, ""toolName"": ""get_employee_roster"", ""arguments"": {{""companyId"": ""a86af03b-0a24-479e-9566-a98fb220231f""}}, ""explanation"": ""Getting employee roster""}}
User: ""show me employees"" then ""list just the names"" (data in history) -> {{""needsTool"": false, ""response"": ""Here are the employee names: John Smith, Jane Doe, Bob Johnson""}}
User: ""get average salary"" (data in history) -> {{""needsTool"": false, ""response"": ""Based on the employee roster data, the average salary is $90,607.09""}}
User: ""add John Doe with employee ID EMP123 and labor category abc-def"" -> {{""needsTool"": true, ""toolName"": ""add_employee"", ""arguments"": {{""companyId"": ""a86af03b-0a24-479e-9566-a98fb220231f"", ""name"": ""John Doe"", ""employeeId"": ""EMP123"", ""laborCategoryId"": ""abc-def"", ""employeeTypeId"": ""d3394213-0365-4412-ab4e-316628c361d3""}}, ""explanation"": ""Adding new employee""}}
User: ""update employee abc123 to change name to Jane Smith"" -> {{""needsTool"": true, ""toolName"": ""edit_employee"", ""arguments"": {{""companyId"": ""a86af03b-0a24-479e-9566-a98fb220231f"", ""employeeId"": ""abc123"", ""name"": ""Jane Smith""}}, ""explanation"": ""Updating employee name""}}
User: ""c13b472b-88d4-49aa-bb10-bf03e346bcca change income to 300"" -> {{""needsTool"": true, ""toolName"": ""edit_employee"", ""arguments"": {{""companyId"": ""a86af03b-0a24-479e-9566-a98fb220231f"", ""employeeId"": ""c13b472b-88d4-49aa-bb10-bf03e346bcca"", ""salary"": 300}}, ""explanation"": ""Updating salary""}}

FINAL REMINDER: Output ONLY the JSON object. Nothing else. Do not use emojis or special characters in your responses.";
    }

    private string BuildFormattingPrompt(string toolName, string jsonResult, string conversationContext)
    {
        return $@"You are a helpful assistant that formats technical JSON data into easy-to-read, conversational text.

Tool Called: {toolName}
Raw JSON Result:
{jsonResult}

{conversationContext}

CRITICAL: Pay close attention to the MOST RECENT user request in the conversation history. This is what the user is asking for RIGHT NOW, and your formatting must directly address their specific request.

Available Employee Data Fields:
- id: Record ID (GUID) - use this for edit/delete operations
- employeeId: Employee code/number (e.g., 'EMP001', 'JD-2025')
- name, salary, hourlyRate, jobTitle, jobTitleTypeId, employeeTypeId, photoPath, isAssignedToProject

Formatting Guidelines:

1. Employee rosters (get_employee_roster):
   - Check MOST RECENT user request for what they want
   - Prioritize requested fields (IDs, salaries, names, titles, hourly rates, etc.)
   - Start with summary (""Found X employees"")
   - List employees with requested details
   - If field doesn't exist (e.g., email), inform user

2. Add/edit/delete operations:
   - Confirm action completed
   - Summarize key details
   - Be concise and positive

3. General:
   - Use bullet points or numbered lists
   - Add spacing for readability
   - Conversational and friendly
   - No emojis or special characters
   - Don't include raw JSON";
    }

    private AiDecision ParseAiResponse(string response)
    {
        try
        {
            // Clean up the response - sometimes AI includes markdown code blocks or extra text
            response = response.Trim();
            
            // Remove markdown code blocks
            if (response.StartsWith("```json"))
            {
                response = response.Substring(7);
            }
            if (response.StartsWith("```"))
            {
                response = response.Substring(3);
            }
            if (response.EndsWith("```"))
            {
                response = response.Substring(0, response.Length - 3);
            }
            response = response.Trim();
            
            // Try to extract JSON if there's extra text after it
            // Find the first { and the last matching }
            int jsonStart = response.IndexOf('{');
            if (jsonStart >= 0)
            {
                int braceCount = 0;
                int jsonEnd = -1;
                
                for (int i = jsonStart; i < response.Length; i++)
                {
                    if (response[i] == '{') braceCount++;
                    if (response[i] == '}') braceCount--;
                    
                    if (braceCount == 0)
                    {
                        jsonEnd = i;
                        break;
                    }
                }
                
                if (jsonEnd > jsonStart)
                {
                    response = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                }
            }

            var decision = JsonConvert.DeserializeObject<AiDecision>(response);
            return decision ?? new AiDecision { NeedsTool = false, Response = response };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse AI response as JSON, treating as plain text");
            return new AiDecision 
            { 
                NeedsTool = false, 
                Response = response 
            };
        }
    }
}
