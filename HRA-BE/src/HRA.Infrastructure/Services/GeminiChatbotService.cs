using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using HRA.Application.DTOs;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace HRA.Infrastructure.Services;

/// <summary>
/// Primary chatbot service powered by Gemini.
/// Handles topic classification, context injection, Gemini API calls, and HIPAA logging.
/// </summary>
public class GeminiChatbotService : IChatbotService
{
    private readonly HraDbContext _db;
    private readonly Kernel _kernel;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiChatbotService> _logger;
    private readonly TopicClassifierService _topicClassifier;
    private readonly ChatbotContextService _contextService;

    public GeminiChatbotService(
        HraDbContext db,
        Kernel kernel,
        IConfiguration configuration,
        ILogger<GeminiChatbotService> logger,
        TopicClassifierService topicClassifier,
        ChatbotContextService contextService)
    {
        _db = db;
        _kernel = kernel;
        _configuration = configuration;
        _logger = logger;
        _topicClassifier = topicClassifier;
        _contextService = contextService;
    }

    public async Task<ChatbotResponseDto> ProcessMessageAsync(string userId, string role, Guid sessionId, string message)
    {
        var sw = Stopwatch.StartNew();

        // Step 1: Topic classification — block before calling Gemini
        var (isBlocked, blockReason, refusalMessage) = _topicClassifier.Check(message, role);

        if (isBlocked)
        {
            sw.Stop();
            var blockedLog = new ChatbotLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                UserRole = role,
                SessionId = sessionId,
                MessageIn = message,
                MessageOut = refusalMessage ?? "Topic blocked.",
                TopicClassified = "BLOCKED",
                WasBlocked = true,
                BlockReason = blockReason,
                GeminiTokensUsed = 0,
                ResponseTimeMs = (int)sw.ElapsedMilliseconds,
                Timestamp = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            _db.ChatbotLogs.Add(blockedLog);
            await _db.SaveChangesAsync();

            return new ChatbotResponseDto
            {
                Response = refusalMessage ?? "Topic blocked.",
                SessionId = sessionId,
                TopicClassified = "BLOCKED",
                WasBlocked = true,
                ResponseTimeMs = (int)sw.ElapsedMilliseconds
            };
        }

        // Step 2: Build role-specific system prompt with real DB context
        var systemPrompt = await _contextService.BuildSystemPrompt(userId, role);

        // Step 3: Call Gemini using Semantic Kernel
        string aiResponse;
        int tokensUsed = 0;
        try
        {
            var chatCompletion = _kernel.GetRequiredService<IChatCompletionService>();
            var history = new ChatHistory(systemPrompt);
            history.AddUserMessage(message);

            var executionSettings = new PromptExecutionSettings
            {
                ExtensionData = new Dictionary<string, object>
                {
                    { "Temperature", 0.7 },
                    { "MaxTokens", 512 },
                    { "TopP", 0.9 }
                }
            };
            
            var result = await chatCompletion.GetChatMessageContentAsync(history, executionSettings, _kernel);
            aiResponse = result.Content ?? "I'm sorry, I couldn't process your request.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini chatbot call failed for user {UserId}, role {Role}", userId, role);
            aiResponse = "I'm having trouble connecting right now. Please try again in a moment.";
        }

        sw.Stop();

        // Step 4: Log to chatbot_logs (HIPAA append-only)
        var log = new ChatbotLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            UserRole = role,
            SessionId = sessionId,
            MessageIn = message,
            MessageOut = aiResponse,
            TopicClassified = "ALLOWED",
            WasBlocked = false,
            BlockReason = null,
            GeminiTokensUsed = tokensUsed,
            ResponseTimeMs = (int)sw.ElapsedMilliseconds,
            Timestamp = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatbotLogs.Add(log);
        await _db.SaveChangesAsync();

        return new ChatbotResponseDto
        {
            Response = aiResponse,
            SessionId = sessionId,
            TopicClassified = "ALLOWED",
            WasBlocked = false,
            ResponseTimeMs = (int)sw.ElapsedMilliseconds
        };
    }

    public async Task<List<ChatbotHistoryItemDto>> GetHistoryAsync(string userId)
    {
        return await _db.ChatbotLogs
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.Timestamp)
            .Take(20)
            .Select(l => new ChatbotHistoryItemDto
            {
                MessageIn = l.MessageIn,
                MessageOut = l.MessageOut,
                Timestamp = l.Timestamp,
                WasBlocked = l.WasBlocked
            })
            .ToListAsync();
    }

    public async Task<ChatbotContextDto> GetContextAsync(string userId, string role)
    {
        return await _contextService.GetContextAsync(userId, role);
    }
}
