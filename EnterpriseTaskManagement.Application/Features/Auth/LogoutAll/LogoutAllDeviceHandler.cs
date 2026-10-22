
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;

public sealed class LogoutAllDevicesCommandHandler
    : IRequestHandler<LogoutAllDevicesCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogger _auditLogger;
    private readonly ICurrentRequestContext _currentRequestContext;

    public LogoutAllDevicesCommandHandler(
        IUnitOfWork unitOfWork,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository,
        IAuditLogger auditLogger,
        ICurrentRequestContext currentRequestContext)
    {
        _unitOfWork = unitOfWork;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
        _auditLogger = auditLogger;
        _currentRequestContext = currentRequestContext;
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

        // 2. Lấy tất cả session đang hoạt động
        var sessions = (await _userSessionRepository
            .GetAllActiveSessionsByUserIdAsync(
                request.UserId,
                cancellationToken))
            .ToList();

        // Logout phải idempotent: không còn session nào thì coi như đã xong.
        if (sessions.Count == 0)
        {
            return Result.Success();
        }

        // 3. Lý do
        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "User initiated logout all devices"
            : request.Reason.Trim();

        // 4. Thu hồi toàn bộ session
        foreach (var session in sessions)
        {
            var revokeResult = session.Revoke(reason);

            if (revokeResult.IsFailure)
            {
                return revokeResult;
            }

            _userSessionRepository.Update(session);
        }

        // 5. Lưu một lần
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 6. Ghi audit (không dùng LoginHistory: đó là lịch sử ĐĂNG NHẬP,
        //    ghi isSuccess=true ở đây sẽ làm sai báo cáo đăng nhập).
        await _auditLogger.LogAsync(
            "LOGOUT_ALL_DEVICES",
            $"User {request.UserId} revoked {sessions.Count} session(s). Reason: {reason}",
            _currentRequestContext.IpAddress,
            request.UserId);

        return Result.Success();
    }
}