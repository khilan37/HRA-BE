using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using HRA.Application.DTOs;

namespace HRA.Infrastructure.Services;

public class GeminiOcrService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiOcrService> _logger;

    public GeminiOcrService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiOcrService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OcrResultDto> ProcessReceiptAsync(Stream fileStream, string fileName)
    {
        _logger.LogInformation("Starting Gemini OCR for {FileName}", fileName);
        var apiKey = _configuration["Gemini:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
            throw new Exception("Gemini API key is not configured.");

        byte[] fileBytes;
        using (var ms = new MemoryStream())
        {
            await fileStream.CopyToAsync(ms);
            fileBytes = ms.ToArray();
        }
        var base64Image = Convert.ToBase64String(fileBytes);
        var mimeType = fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? "application/pdf" : "image/jpeg";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = "Extract Provider, Date, Amount (as number), ServiceType (DoctorVisit/DentalCare/VisionCare/Prescription/MentalHealth/OtherQualified), LineItems, and confidences from this receipt. Return ONLY JSON matching {ExtractedProvider, ExtractedDate (YYYY-MM-DD), ExtractedAmount, ExtractedService, ExtractedLineItems: [{Description, Amount, Code}], OverallConfidence: 0.0-1.0, FieldConfidences: {Provider: 0.0-1.0, Date: 0.0-1.0, Amount: 0.0-1.0, Service: 0.0-1.0}}." },
                        new { inline_data = new { mime_type = mimeType, data = base64Image } }
                    }
                }
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
        var response = await _httpClient.PostAsJsonAsync(url, requestBody);
        
        response.EnsureSuccessStatusCode();
        var rawJson = await response.Content.ReadAsStringAsync();
        
        using var document = JsonDocument.Parse(rawJson);
        var candidates = document.RootElement.GetProperty("candidates");
        var textResult = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "{}";
        
        // Clean markdown backticks if Gemini includes them
        textResult = textResult.Replace("```json", "").Replace("```", "").Trim();
        
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var parsedDto = JsonSerializer.Deserialize<OcrResultDto>(textResult, options) ?? new OcrResultDto();
        
        parsedDto.EngineUsed = "Gemini";
        parsedDto.RawResponse = rawJson;
        
        // Adjust dates to UTC if parsed since Postgres requires UTC
        if (parsedDto.ExtractedDate.HasValue)
        {
            parsedDto.ExtractedDate = DateTime.SpecifyKind(parsedDto.ExtractedDate.Value, DateTimeKind.Utc);
        }
        
        return parsedDto;
    }
}
