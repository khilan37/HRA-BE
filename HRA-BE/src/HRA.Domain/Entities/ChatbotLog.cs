namespace HRA.Domain.Entities;

/// <summary>
/// HIPAA-compliant chatbot conversation log.
/// Append-only — never soft-deleted. 7-year retention.
/// Does NOT inherit BaseEntity (no IsDeleted / soft-delete).
/// </summary>
public class ChatbotLog
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty; // Employee, EmployerAdmin, SystemAdmin, ClinicAdmin
    public Guid SessionId { get; set; }
    public string MessageIn { get; set; } = string.Empty;
    public string MessageOut { get; set; } = string.Empty;
    public string? TopicClassified { get; set; }
    public bool WasBlocked { get; set; } = false;
    public string? BlockReason { get; set; }
    public int GeminiTokensUsed { get; set; } = 0;
    public int ResponseTimeMs { get; set; } = 0;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
