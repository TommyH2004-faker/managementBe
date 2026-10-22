using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using EnterpriseTaskManagement.Application.Storages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.Storages;

public sealed class CloudinaryFileStorageService : IFileStorageService
{
    // Phải nằm TRỰC TIẾP trong class, không nằm trong method
    private const string AuthenticatedType = "authenticated";
    private readonly ILogger<CloudinaryFileStorageService> _logger;
    private readonly Cloudinary _cloudinary;
    private readonly IHttpClientFactory _httpClientFactory;

    public CloudinaryFileStorageService(
        IOptions<CloudinarySettings> settings,
        ILogger<CloudinaryFileStorageService> logger,
        IHttpClientFactory httpClientFactory)
    {
        var account = new Account(
            settings.Value.CloudName,
            settings.Value.ApiKey,
            settings.Value.ApiSecret);

        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;

        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<FileStorageResult> UploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        // Với resource_type raw, public_id phải kèm đuôi file
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var publicId = $"task-attachments/{Guid.NewGuid():N}{extension}";

        var uploadParams = new RawUploadParams
        {
            File = new FileDescription(fileName, stream),
            PublicId = publicId,
            Type = AuthenticatedType,
            Overwrite = false
        };

        var result = await _cloudinary.UploadAsync(uploadParams);

        if (result.Error is not null)
            throw new InvalidOperationException(result.Error.Message);

        return new FileStorageResult(
            result.PublicId,
            result.SecureUrl.ToString());
    }

        public async Task<Stream?> OpenReadAsync(
        string publicId,
        CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient();

        // File mới: authenticated. File cũ: upload (tạm thời, đến khi migrate xong)
        foreach (var type in new[] { AuthenticatedType, "upload" })
        {
            var isAuthenticated = type == AuthenticatedType;

            var url = _cloudinary.Api.Url
                .ResourceType("raw")
                .Type(type)
                .Signed(isAuthenticated)
                .BuildUrl(publicId);

            var response = await client.GetAsync(
                url,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadAsStreamAsync(cancellationToken);

            _logger.LogWarning(
                "Cloudinary {Type} returned {Status} for {PublicId}. x-cld-error: {Reason}",
                type,
                (int)response.StatusCode,
                publicId,
                response.Headers.TryGetValues("x-cld-error", out var v)
                    ? string.Join(",", v)
                    : "n/a");

            response.Dispose();
        }

        return null;
    }
    // Thêm vào class CloudinaryFileStorageService (Infrastructure/Storages).
// KHÔNG dùng lại UploadAsync cho avatar: UploadAsync upload dạng raw + authenticated,
// URL đó không hiển thị được trong thẻ <img>. Avatar cần ảnh public.

public async Task<string> UploadImageAsync(
    Stream stream,
    string publicId,
    CancellationToken cancellationToken = default)
{
    var uploadParams = new ImageUploadParams
    {
        File = new FileDescription("avatar", stream),
        PublicId = publicId,          // vd: avatars/{userId} -> mỗi user chỉ có 1 ảnh, upload lại là ghi đè
        Overwrite = true,
        Invalidate = true,            // xóa cache CDN của ảnh cũ
        // Thu nhỏ khi upload: 512x512, cắt quanh khuôn mặt, tự chọn chất lượng
        Transformation = new Transformation()
            .Width(512).Height(512).Crop("fill").Gravity("face")
            .Quality("auto")
    };

    var result = await _cloudinary.UploadAsync(uploadParams);

    if (result.Error is not null)
        throw new InvalidOperationException(result.Error.Message);

    return result.SecureUrl.ToString(); // có kèm /v<version>/ nên mỗi lần upload là URL mới
}
    public async Task DeleteAsync(
        string publicId,
        CancellationToken cancellationToken = default)
    {
        var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId)
        {
            ResourceType = ResourceType.Raw,
            Type = AuthenticatedType
        });

        if (result.Error is not null)
            throw new InvalidOperationException(result.Error.Message);
    }
}