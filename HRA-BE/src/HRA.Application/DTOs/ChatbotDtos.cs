namespace HRA.Application.DTOs;

public class ChatbotMessageRequest
{
    public string Message { get; set; } = string.Empty;
    public Guid? SessionId { get; set; }
}

public class ChatbotResponseDto
{
    public string Response { get; set; } = string.Empty;
    public Guid SessionId { get; set; }
    public string? TopicClassified { get; set; }
    public bool WasBlocked { get; set; }
    public int ResponseTimeMs { get; set; }
}

public class ChatbotHistoryItemDto
{
    public string MessageIn { get; set; } = string.Empty;
    public string MessageOut { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool WasBlocked { get; set; }
}

public class ChatbotContextDto
{
    public string Role { get; set; } = string.Empty;
    public string PanelTitle { get; set; } = string.Empty;
    public string PanelSubtitle { get; set; } = string.Empty;
    public Dictionary<string, object?> Data { get; set; } = new();
}
