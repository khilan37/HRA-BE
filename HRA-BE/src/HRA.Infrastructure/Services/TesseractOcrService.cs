using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using HRA.Application.DTOs;
using Tesseract;

namespace HRA.Infrastructure.Services;

public class TesseractOcrService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<TesseractOcrService> _logger;

    public TesseractOcrService(IConfiguration configuration, ILogger<TesseractOcrService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OcrResultDto> ProcessReceiptAsync(Stream fileStream, string fileName)
    {
        _logger.LogInformation("Starting Tesseract OCR for {FileName}", fileName);
        
        var tessDataPath = _configuration["Tesseract:DataPath"] ?? "./tessdata";
        var language = _configuration["Tesseract:Language"] ?? "eng";

        byte[] fileBytes;
        using (var ms = new MemoryStream())
        {
            await fileStream.CopyToAsync(ms);
            fileBytes = ms.ToArray();
        }

        string extractedText = string.Empty;
        float confidence = 0f;

        try
        {
            using var engine = new TesseractEngine(tessDataPath, language, EngineMode.Default);
            using var img = Pix.LoadFromMemory(fileBytes);
            using var page = engine.Process(img);
            
            extractedText = page.GetText();
            confidence = page.GetMeanConfidence();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tesseract engine failed to process the image.");
            throw;
        }

        var dto = new OcrResultDto
        {
            EngineUsed = "Tesseract",
            RawResponse = extractedText,
            OverallConfidence = confidence >= 1.0f ? confidence / 100f : confidence, // sometimes it's 0-100 sometimes 0-1
            FieldConfidences = new System.Collections.Generic.Dictionary<string, float>()
        };

        var amountMatch = Regex.Match(extractedText, @"\$?(\d{1,3}(,\d{3})*|(\d+))(\.\d{2})", RegexOptions.Compiled);
        if (amountMatch.Success && decimal.TryParse(amountMatch.Value.Replace("$", "").Replace(",", ""), out var amt))
        {
            dto.ExtractedAmount = amt;
            dto.FieldConfidences["Amount"] = dto.OverallConfidence;
        }

        var dateMatch = Regex.Match(extractedText, @"(\d{1,2}[/-]\d{1,2}[/-]\d{2,4})", RegexOptions.Compiled);
        if (dateMatch.Success && DateTime.TryParse(dateMatch.Groups[1].Value, out var dt))
        {
            dto.ExtractedDate = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            dto.FieldConfidences["Date"] = dto.OverallConfidence;
        }
        
        var lines = extractedText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length > 0)
        {
            dto.ExtractedProvider = lines[0].Trim();
            dto.FieldConfidences["Provider"] = dto.OverallConfidence;
        }

        var text = extractedText;
        var service = "OtherQualified";
        if (text.Contains("consult", StringComparison.OrdinalIgnoreCase) || text.Contains("doctor", StringComparison.OrdinalIgnoreCase)) service = "DoctorVisit";
        else if (text.Contains("teeth", StringComparison.OrdinalIgnoreCase) || text.Contains("dental", StringComparison.OrdinalIgnoreCase)) service = "DentalCare";
        else if (text.Contains("vision", StringComparison.OrdinalIgnoreCase) || text.Contains("optical", StringComparison.OrdinalIgnoreCase)) service = "VisionCare";
        else if (text.Contains("pharmacy", StringComparison.OrdinalIgnoreCase) || text.Contains("rx", StringComparison.OrdinalIgnoreCase)) service = "Prescription";
        else if (text.Contains("therapy", StringComparison.OrdinalIgnoreCase) || text.Contains("mental", StringComparison.OrdinalIgnoreCase)) service = "MentalHealth";
        else if (text.Contains("hospital", StringComparison.OrdinalIgnoreCase) || text.Contains("medical", StringComparison.OrdinalIgnoreCase)) service = "DoctorVisit";
        
        dto.ExtractedService = service;
        
        dto.FieldConfidences["Service"] = dto.OverallConfidence;

        return dto;
    }
}
