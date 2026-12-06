using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public sealed class LogoutSingleDeviceCommandHandler
    : IRequestHandler<LogoutSingleDeviceCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenFactory _tokenFactory;
    private readonly ICurrentRequestContext _currentRequestContext;

    public LogoutSingleDeviceCommandHandler(
        IUnitOfWork unitOfWork,
        IUserSessionRepository userSessionRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenFactory tokenFactory,
        ICurrentRequestContext currentRequestContext)
    {
        _unitOfWork = unitOfWork;
        _userSessionRepository = userSessionRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenFactory = tokenFactory;
        _currentRequestContext = currentRequestContext;
    }

    public async Task<Result> Handle(
        LogoutSingleDeviceCommand request,
        CancellationToken cancellationToken)
    {
        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "User initiated logout"
            : request.Reason.Trim();

        var ipAddress = string.IsNullOrWhiteSpace(_currentRequestContext.IpAddress)
            ? "unknown"
            : _currentRequestContext.IpAddress;

        UserSession? session = null;
        var hasChanges = false;

        // 1. Ưu tiên xác định phiên đăng nhập từ HttpOnly Refresh Token Cookie
        //    (hoạt động ngay cả khi Access Token đã hết hạn hoặc không còn ở trình duyệt)
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = _tokenFactory.Hash(request.RefreshToken);
            var refreshTokenEntity = await _refreshTokenRepository.GetByTokenHashAsync(
                tokenHash,
                cancellationToken);

            if (refreshTokenEntity is not null)
            {
                if (!refreshTokenEntity.IsRevoked)
                {
                    refreshTokenEntity.Revoke(ipAddress, reason);
                    _refreshTokenRepository.Update(refreshTokenEntity);
                    hasChanges = true;
                }

                session = refreshTokenEntity.UserSession
                    ?? await _userSessionRepository.GetByIdAsync(
                        refreshTokenEntity.UserSessionId,
                        cancellationToken);
            }
        }

        // 2. Fallback: nếu không có Refresh Cookie hoặc không tìm thấy bản ghi token,
        //    xác định phiên qua SessionToken + UserId trích xuất từ JWT đã xác thực chữ ký
        if (session is null &&
            request.SessionToken is Guid sessionToken &&
            sessionToken != Guid.Empty)
        {
            var jwtSession = await _userSessionRepository.GetBySessionTokenAsync(
                sessionToken,
                cancellationToken);

            if (jwtSession is not null)
            {
                if (request.UserId is Guid userId &&
                    userId != Guid.Empty &&
                    jwtSession.UserId != userId)
                {
                    return Result.Failure(
                        new Error(
                            "Session.Unauthorized",
                            "Session does not belong to this user.",
                            ErrorType.Forbidden));
                }

                session = jwtSession;
            }
        }

        // 3. Idempotent: nếu không tìm thấy session hợp lệ nào (đã xóa, cookie cũ không hợp lệ, gọi lặp),
        //    vẫn kết thúc thành công để Controller xóa sạch cookie phía trình duyệt.
        if (session is null)
        {
            if (hasChanges)
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return Result.Success();
        }

        // 4. Thu hồi UserSession hiện tại
        if (!session.IsRevoked)
        {
            var revokeResult = session.Revoke(reason);
            if (revokeResult.IsFailure)
            {
                return revokeResult;
            }

            _userSessionRepository.Update(session);
            hasChanges = true;
        }

        // 5. Thu hồi toàn bộ Refresh Token còn hiệu lực của session này để không thể tái sử dụng
        var activeTokens = await _refreshTokenRepository.GetActiveBySessionIdAsync(
            session.Id,
            cancellationToken);

        foreach (var activeToken in activeTokens)
        {
            activeToken.Revoke(ipAddress, reason);
            _refreshTokenRepository.Update(activeToken);
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
