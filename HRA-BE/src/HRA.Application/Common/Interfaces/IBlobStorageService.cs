namespace HRA.Application.Common.Interfaces;

public interface IBlobStorageService
{
    /// <summary>
    /// Uploads a document to Azure Blob Storage and returns the definitive Blob URL.
    /// </summary>
    Task<string> UploadDocumentAsync(string fileName, Stream content, string contentType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a time-limited SAS (Shared Access Signature) token URL for secure viewing.
    /// Default expiration is 15 minutes as per security constraints.
    /// </summary>
    Task<string> GenerateViewSasTokenAsync(string blobUrl, int expiryMinutes = 15);
}
