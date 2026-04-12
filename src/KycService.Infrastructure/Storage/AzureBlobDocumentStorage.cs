using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using KycService.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KycService.Infrastructure.Storage;

public sealed class BlobStorageOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = "kyc-documents";
}

public sealed class AzureBlobDocumentStorage(
    BlobServiceClient blobServiceClient,
    IOptions<BlobStorageOptions> options,
    ILogger<AzureBlobDocumentStorage> logger)
    : IDocumentStorageService
{
    private readonly string _containerName = options.Value.ContainerName;

    public async Task<string> UploadAsync(
        string userId,
        string fileName,
        Stream fileStream,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);

        // Namespaced blob path: {userId}/{timestamp}/{fileName}
        var blobName = $"{userId}/{DateTimeOffset.UtcNow:yyyyMMddHHmmss}/{fileName}";
        var blobClient = containerClient.GetBlobClient(blobName);

        fileStream.Position = 0;

        await blobClient.UploadAsync(fileStream, new BlobHttpHeaders { ContentType = contentType }, cancellationToken: cancellationToken);

        logger.LogInformation("Document uploaded | BlobName: {BlobName}", blobName);

        return blobName;
    }

    public async Task<string> GetSasUrlAsync(
        string fileRef,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(fileRef);

        var sasUri = blobClient.GenerateSasUri(
            Azure.Storage.Sas.BlobSasPermissions.Read,
            DateTimeOffset.UtcNow.Add(expiry));

        return await Task.FromResult(sasUri.ToString());
    }

    public async Task DeleteAsync(string fileRef, CancellationToken cancellationToken = default)
    {
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(fileRef);

        await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);

        logger.LogInformation("Document deleted | BlobName: {BlobName}", fileRef);
    }
}
