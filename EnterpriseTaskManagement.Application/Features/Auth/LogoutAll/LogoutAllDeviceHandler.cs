using EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;

public sealed class LogoutAllDevicesCommandHandler
    : IRequestHandler<LogoutAllDevicesCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILoginHistoryRepository _loginHistoryRepository;

    public LogoutAllDevicesCommandHandler(
        IUnitOfWork unitOfWork,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository,
        ILoginHistoryRepository loginHistoryRepository)
    {
        _unitOfWork = unitOfWork;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
        _loginHistoryRepository = loginHistoryRepository;
    }

    public async Task<Result> Handle(
        LogoutAllDevicesCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra User
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // 2. Lấy tất cả active sessions
        var sessions = await _userSessionRepository
            .GetAllActiveSessionsByUserIdAsync(
                request.UserId,
                cancellationToken);

        if (!sessions.Any())
        {
            return Result.Failure(
                new Error(
                    "Session.None",
                    "No active sessions found."));
        }

        // 3. Xử lý Reason
        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "User initiated logout all devices"
            : request.Reason.Trim();

        // 4. Revoke tất cả sessions
        foreach (var session in sessions)
        {
            var revokeResult = session.Revoke(reason);

            if (revokeResult.IsFailure)
            {
                return revokeResult;
            }

            _userSessionRepository.Update(session);

            // 5. Tạo LoginHistory cho từng session
            var loginHistoryResult = LoginHistory.Create(
                userId: request.UserId,
                sessionId: session.Id,
                ipAddress: session.IpAddress,
                userAgent: session.UserAgent,
                isSuccess: true,
                failureReason: null);

            if (loginHistoryResult.IsFailure)
            {
                return Result.Failure(loginHistoryResult.Error);
            }

            await _loginHistoryRepository.AddAsync(
                loginHistoryResult.Value,
                cancellationToken);
        }

        // 6. Lưu toàn bộ thay đổi
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}