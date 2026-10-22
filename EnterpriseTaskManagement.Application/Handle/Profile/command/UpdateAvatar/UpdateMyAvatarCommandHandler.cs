using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyAvatar;

public sealed class UpdateMyAvatarCommandHandler
    : IRequestHandler<UpdateMyAvatarCommand, Result<AvatarResponse>>
{
    private const long MaxAvatarSize = 5 * 1024 * 1024; // 5 MB

    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IFileStorageService _fileStorage;

    public UpdateMyAvatarCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IFileStorageService fileStorage)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
    }

    public async Task<Result<AvatarResponse>> Handle(
        UpdateMyAvatarCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
        {
            return Result.Failure<AvatarResponse>(CommonErrors.Unauthorized);
        }

        if (request.Length <= 0 || request.Length > MaxAvatarSize)
        {
            return Result.Failure<AvatarResponse>(CommonErrors.Validation);
        }

        // Kiểm tra định dạng bằng nội dung thật của file, không tin tên file / Content-Type từ client.
        if (!await IsSupportedImageAsync(request.Content, cancellationToken))
        {
            return Result.Failure<AvatarResponse>(CommonErrors.Validation);
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<AvatarResponse>(CommonErrors.NotFound);
        }

        // Mỗi user một public_id cố định -> upload lại sẽ ghi đè, không để lại ảnh cũ trên Cloudinary.
        var avatarUrl = await _fileStorage.UploadImageAsync(
            request.Content,
            $"avatars/{userId:N}",
            cancellationToken);

        var updateResult = user.UpdateAvatar(avatarUrl);

        if (updateResult.IsFailure)
        {
            return Result.Failure<AvatarResponse>(updateResult.Error);
        }

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new AvatarResponse(avatarUrl));
    }

    // Chấp nhận JPEG, PNG, WebP dựa trên magic bytes.
    private static async Task<bool> IsSupportedImageAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        if (!stream.CanSeek)
        {
            return false;
        }

        var header = new byte[12];
        stream.Position = 0;
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        stream.Position = 0; // để Cloudinary đọc lại từ đầu

        if (read < 12)
        {
            return false;
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                    header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

        var isWebP = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                     header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        return isJpeg || isPng || isWebP;
    }
}