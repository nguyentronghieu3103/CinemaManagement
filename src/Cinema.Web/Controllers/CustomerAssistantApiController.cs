using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/assistant")]
public sealed class CustomerAssistantApiController(
    CustomerAiAssistantService assistant,
    IConfiguration configuration) : ControllerBase
{
    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("chat")]
    public async Task<ActionResult<CustomerChatResponseDto>> Chat(
        [FromBody] CustomerChatRequest req,
        CancellationToken ct)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userAccountId = int.TryParse(userId, out int parsedId) ? parsedId : null;
        string clientKey = userAccountId is not null
            ? $"user:{userAccountId}"
            : $"ip:{HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        var reply = await assistant.ChatAsync(req.Message, req.History, clientKey, userAccountId, ct);
        return Ok(reply);
    }

    [HttpGet("status")]
    public IActionResult Status()
    {
        bool llm120BConfigured = !string.IsNullOrWhiteSpace(configuration["AiAssistant:ApiKey"]);
        string llm120BModel = configuration["AiAssistant:Model"] ?? "openai/gpt-oss-120b";
        bool geminiConfigured = !string.IsNullOrWhiteSpace(configuration["Gemini:ApiKey"]);
        bool googleOAuthConfigured = !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]);
        bool facebookOAuthConfigured = !string.IsNullOrWhiteSpace(configuration["Authentication:Facebook:AppId"]);

        string mode = llm120BConfigured
            ? $"LLM 120B ({llm120BModel}) + SQL Server"
            : geminiConfigured
                ? "Gemini AI + SQL Server"
                : "Storyline Live DB";

        return Ok(new
        {
            assistantMode = mode,
            llm120BConfigured,
            llm120BModel,
            geminiConfigured,
            guardrailsLayers = 4,
            googleOAuthConfigured,
            facebookOAuthConfigured
        });
    }
}
