using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HRA.Domain.Common;

namespace HRA.Domain.Entities;

public class OcrResult : BaseEntity
{
    public Guid? ClaimId { get; set; }
    
    public string EngineUsed { get; set; } = string.Empty;

    public string? ExtractedProvider { get; set; }
    
    public DateTime? ExtractedDate { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal? ExtractedAmount { get; set; }
    
    public string? ExtractedService { get; set; }
    
    [Column(TypeName = "jsonb")]
    public string? ExtractedLineItems { get; set; }
    
    public float OverallConfidence { get; set; }
    
    [Column(TypeName = "jsonb")]
    public string? FieldConfidences { get; set; }
    
    public string RawResponse { get; set; } = string.Empty;
    
    public DateTime ProcessedAt { get; set; }
}
