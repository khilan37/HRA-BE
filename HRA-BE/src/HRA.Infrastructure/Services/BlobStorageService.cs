using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;
using HRA.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HRA.Infrastructure.Services;

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName = "hra-claim-receipts";
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(IConfiguration configuration, ILogger<BlobStorageService> logger)
    {
        _logger = logger;
        
        // Note: For local development without Azurite, fallback to a local storage mock or Azurite Emulator string
        var connectionString = configuration.GetConnectionString("AzureBlobStorage") 
            ?? "UseDevelopmentStorage=true"; // Azurite default
            
        _blobServiceClient = new BlobServiceClient(connectionString);
    }

    public async Task<string> UploadDocumentAsync(string fileName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Azure Blob Storage upload bypassed per user request.");
        return await Task.FromResult($"https://mockstorage.local/hra-claim-receipts/{Guid.NewGuid()}-{fileName}");
    }

    public Task<string> GenerateViewSasTokenAsync(string blobUrl, int expiryMinutes = 15)
    {
        return Task.FromResult(blobUrl + "?sastoken=mocked");
    }
}
