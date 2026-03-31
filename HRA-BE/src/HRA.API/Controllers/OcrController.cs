using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Infrastructure.Data;

namespace HRA.API.Controllers;

[Authorize(Roles = "Employee")]
[Route("api/v1/[controller]")]
[ApiController]
public class OcrController : ControllerBase
{
    private readonly IOcrService _ocrService;
    private readonly HraDbContext _dbContext;
    private readonly ILogger<OcrController> _logger;

    public OcrController(IOcrService ocrService, HraDbContext dbContext, ILogger<OcrController> logger)
    {
        _ocrService = ocrService;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpPost("process")]
    public async Task<IActionResult> ProcessReceipt(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file provided.");

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("File size exceeds 10MB limit.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".pdf")
            return BadRequest("Only JPG, PNG, and PDF files are allowed.");

        try
        {
            using var stream = file.OpenReadStream();
            var ocrResultDto = await _ocrService.ProcessReceiptAsync(stream, file.FileName);

            var entity = new OcrResult
            {
                Id = Guid.NewGuid(),
                EngineUsed = ocrResultDto.EngineUsed,
                ExtractedProvider = ocrResultDto.ExtractedProvider,
                ExtractedDate = ocrResultDto.ExtractedDate,
                ExtractedAmount = ocrResultDto.ExtractedAmount,
                ExtractedService = ocrResultDto.ExtractedService,
                ExtractedLineItems = JsonSerializer.Serialize(ocrResultDto.ExtractedLineItems),
                OverallConfidence = ocrResultDto.OverallConfidence,
                FieldConfidences = JsonSerializer.Serialize(ocrResultDto.FieldConfidences),
                RawResponse = ocrResultDto.RawResponse,
                ProcessedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.OcrResults.Add(entity);
            await _dbContext.SaveChangesAsync();

            return Ok(new 
            {
                ocrResultId = entity.Id,
                engineUsed = entity.EngineUsed,
                extractedProvider = entity.ExtractedProvider,
                extractedDate = entity.ExtractedDate,
                extractedAmount = entity.ExtractedAmount,
                extractedService = entity.ExtractedService,
                overallConfidence = entity.OverallConfidence,
                fieldConfidences = ocrResultDto.FieldConfidences
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OCR processing failed completely.");
            return StatusCode(500, new { error = "Failed to process OCR. Please enter details manually." });
        }
    }

    [HttpGet("{claimId}")]
    public async Task<IActionResult> GetByClaimId(Guid claimId)
    {
        var result = await _dbContext.OcrResults.FirstOrDefaultAsync(o => o.ClaimId == claimId);
        if (result == null) return NotFound();
        return Ok(result);
    }
}
