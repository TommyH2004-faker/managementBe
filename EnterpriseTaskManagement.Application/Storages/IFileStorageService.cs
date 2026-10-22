namespace EnterpriseTaskManagement.Application.Storages;
public interface IFileStorageService
{
    Task<FileStorageResult> UploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(
        string publicId, CancellationToken cancellationToken = default);
    Task<string> UploadImageAsync(
    Stream stream,
    string publicId,
    CancellationToken cancellationToken = default);
    Task DeleteAsync(
        string publicId, CancellationToken cancellationToken = default);
}