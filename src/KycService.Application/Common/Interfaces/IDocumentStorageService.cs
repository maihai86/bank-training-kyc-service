namespace KycService.Application.Common.Interfaces;

public interface IDocumentStorageService
{
    Task<string> UploadAsync(
        string userId,
        string fileName,
        Stream fileStream,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<string> GetSasUrlAsync(string fileRef, TimeSpan expiry, CancellationToken cancellationToken = default);

    Task DeleteAsync(string fileRef, CancellationToken cancellationToken = default);
}
