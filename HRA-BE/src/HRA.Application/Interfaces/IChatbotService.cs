using HRA.Application.DTOs;

namespace HRA.Application.Interfaces;

public interface IChatbotService
{
    Task<ChatbotResponseDto> ProcessMessageAsync(string userId, string role, Guid sessionId, string message);
    Task<List<ChatbotHistoryItemDto>> GetHistoryAsync(string userId);
    Task<ChatbotContextDto> GetContextAsync(string userId, string role);
}
