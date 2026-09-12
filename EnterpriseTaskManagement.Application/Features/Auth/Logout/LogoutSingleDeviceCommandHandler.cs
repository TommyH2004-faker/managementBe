using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public sealed class LogoutSingleDeviceCommandHandler
    : IRequestHandler<LogoutSingleDeviceCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;

    public LogoutSingleDeviceCommandHandler(
        IUnitOfWork unitOfWork,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository)
    {
        _unitOfWork = unitOfWork;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(
        LogoutSingleDeviceCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate dữ liệu command
        if (request.UserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        if (request.SessionToken == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        // 2. Kiểm tra User
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // 3. Lấy Session bằng SessionToken từ JWT
        var session = await _userSessionRepository
            .GetBySessionTokenAsync(
                request.SessionToken,
                cancellationToken);

        if (session is null)
        {
            return Result.Failure(
                new Error(
                    "Session.NotFound",
                    "Session not found."));
        }

        // 4. Đảm bảo SessionToken này thuộc đúng User trong JWT
        if (session.UserId != request.UserId)
        {
            return Result.Failure(
                new Error(
                    "Session.Unauthorized",
                    "Session does not belong to this user."));
        }

        // 5. Nếu session đã bị revoke thì không cần revoke lại
        if (session.IsRevoked)
        {
            return Result.Success();
        }

        // 6. Xác định lý do logout
        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "User initiated logout"
            : request.Reason.Trim();

        // 7. Revoke UserSession
        var revokeResult = session.Revoke(reason);

        if (revokeResult.IsFailure)
        {
            return revokeResult;
        }

        // 8. Đánh dấu entity cần update
        _userSessionRepository.Update(session);

        // 9. Lưu tất cả thay đổi
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            return Result.Failure(
                new Error("Logout.DbError", $"Failed to save logout: {ex.InnerException?.Message ?? ex.Message}"));
        }

        return Result.Success();
    }
}