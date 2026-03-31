using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRA.Application.DTOs;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[Authorize]
[Route("api/v1/[controller]")]
[ApiController]
public class ChatbotController : ControllerBase
{
    private readonly IChatbotService _chatbotService;

    public ChatbotController(IChatbotService chatbotService)
    {
        _chatbotService = chatbotService;
    }

    /// <summary>
    /// Process a chatbot message. Role is read from JWT.
    /// </summary>
    [HttpPost("message")]
    public async Task<IActionResult> SendMessage([FromBody] ChatbotMessageRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Employee";
        var sessionId = request.SessionId ?? Guid.NewGuid();

        var result = await _chatbotService.ProcessMessageAsync(userId, role, sessionId, request.Message);
        return Ok(result);
    }

    /// <summary>
    /// Get chat history for the current user (last 20 messages).
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var history = await _chatbotService.GetHistoryAsync(userId);
        return Ok(history);
    }

    /// <summary>
    /// Clear current UI session. Logs are never deleted (HIPAA).
    /// </summary>
    [HttpDelete("session")]
    public IActionResult ClearSession()
    {
        // UI-only session clear. HIPAA logs are permanent and never deleted.
        return Ok(new { cleared = true });
    }

    /// <summary>
    /// Get role-specific context data for the current user.
    /// </summary>
    [HttpGet("context")]
    public async Task<IActionResult> GetContext()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Employee";
        var context = await _chatbotService.GetContextAsync(userId, role);
        return Ok(context);
    }
}
