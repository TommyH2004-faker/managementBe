namespace EnterpriseTaskManagement.Application.Storages;
public interface IFileStorageService
{
    Task<FileStorageResult> UploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}