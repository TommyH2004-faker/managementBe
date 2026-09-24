
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using EnterpriseTaskManagement.Application.Storages;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.Storages;
public sealed class CloudinaryFileStorageService
    : IFileStorageService
{
    private readonly Cloudinary _cloudinary;

    public CloudinaryFileStorageService(
        IOptions<CloudinarySettings> settings)
    {
        var account = new Account(
            settings.Value.CloudName,
            settings.Value.ApiKey,
            settings.Value.ApiSecret);

        _cloudinary = new Cloudinary(account);
    }

    public async Task<FileStorageResult> UploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName);

        var publicId =
            $"task-attachments/{Guid.NewGuid():N}";

        var uploadParams = new RawUploadParams
        {
            File = new FileDescription(
                fileName,
                stream),

            PublicId = publicId
        };

        var result =
            await _cloudinary.UploadAsync(uploadParams);

        if (result.Error is not null)
        {
            throw new InvalidOperationException(
                result.Error.Message);
        }

        return new FileStorageResult(
            result.PublicId,
            result.SecureUrl.ToString());
    }
}