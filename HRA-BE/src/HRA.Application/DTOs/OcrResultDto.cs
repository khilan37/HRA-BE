namespace HRA.Application.DTOs;

public class LineItemDto
{
    public string? Description { get; set; }
    public decimal? Amount { get; set; }
    public string? Code { get; set; }
}

public class OcrResultDto
{
    public string EngineUsed { get; set; } = string.Empty; // Gemini or Tesseract
    public string? ExtractedProvider { get; set; }
    public DateTime? ExtractedDate { get; set; }
    public decimal? ExtractedAmount { get; set; }
    public string? ExtractedService { get; set; }
    public List<LineItemDto>? ExtractedLineItems { get; set; }
    public float OverallConfidence { get; set; }
    public Dictionary<string, float>? FieldConfidences { get; set; }
    public string RawResponse { get; set; } = string.Empty;
}
