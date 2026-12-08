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
        var reply = await assistant.ChatAsync(req.Message, ct);
        return Ok(reply);
    }

    [HttpGet("status")]
    public IActionResult Status()
    {
        bool geminiConfigured = !string.IsNullOrWhiteSpace(configuration["Gemini:ApiKey"]);
        bool googleOAuthConfigured = !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]);
        bool facebookOAuthConfigured = !string.IsNullOrWhiteSpace(configuration["Authentication:Facebook:AppId"]);

        return Ok(new
        {
            assistantMode = geminiConfigured ? "Gemini AI + SQL Server" : "Storyline Live DB",
            geminiConfigured,
            googleOAuthConfigured,
            facebookOAuthConfigured
        });
    }
}
