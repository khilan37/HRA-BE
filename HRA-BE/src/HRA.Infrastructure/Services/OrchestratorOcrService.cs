using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using HRA.Application.Interfaces;
using HRA.Application.DTOs;

namespace HRA.Infrastructure.Services;

public class OrchestratorOcrService : IOcrService
{
    private readonly GeminiOcrService _geminiService;
    private readonly TesseractOcrService _tesseractService;
    private readonly ILogger<OrchestratorOcrService> _logger;

    public OrchestratorOcrService(GeminiOcrService geminiService, TesseractOcrService tesseractService, ILogger<OrchestratorOcrService> logger)
    {
        _geminiService = geminiService;
        _tesseractService = tesseractService;
        _logger = logger;
    }

    public async Task<OcrResultDto> ProcessReceiptAsync(Stream fileStream, string fileName)
    {
        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms);
        ms.Position = 0;

        try
        {
            _logger.LogInformation("Attempting Gemini OCR engine...");
            return await _geminiService.ProcessReceiptAsync(ms, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini OCR engine failed. Falling back to local Tesseract OCR engine...");
            ms.Position = 0;
            return await _tesseractService.ProcessReceiptAsync(ms, fileName);
        }
    }
}
