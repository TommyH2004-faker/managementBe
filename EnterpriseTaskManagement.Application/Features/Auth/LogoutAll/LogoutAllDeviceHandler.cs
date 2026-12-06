using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;

public sealed class LogoutAllDevicesCommandHandler
    : IRequestHandler<LogoutAllDevicesCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditTrail _auditTrail;
    private readonly IRefreshTokenRepository? _refreshTokenRepository;
    private readonly ICurrentRequestContext? _currentRequestContext;

    public LogoutAllDevicesCommandHandler(
        IUnitOfWork unitOfWork,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository,
        IAuditTrail auditTrail,
        IRefreshTokenRepository? refreshTokenRepository = null,
        ICurrentRequestContext? currentRequestContext = null)
    {
        _unitOfWork = unitOfWork;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
        _auditTrail = auditTrail;
        _refreshTokenRepository = refreshTokenRepository;
        _currentRequestContext = currentRequestContext;
    }

    public async Task<Result> Handle(
        LogoutAllDevicesCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        var sessions = (await _userSessionRepository
                .GetAllActiveSessionsByUserIdAsync(
                    request.UserId,
                    cancellationToken))
            .ToList();

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "User initiated logout all devices"
            : request.Reason.Trim();

        var ipAddress = string.IsNullOrWhiteSpace(_currentRequestContext?.IpAddress)
            ? "unknown"
            : _currentRequestContext.IpAddress;

        foreach (var session in sessions)
        {
            var revokeResult = session.Revoke(reason);

            if (revokeResult.IsFailure)
            {
                return revokeResult;
            }

            _userSessionRepository.Update(session);

            if (_refreshTokenRepository is not null)
            {
                var activeTokens = await _refreshTokenRepository.GetActiveBySessionIdAsync(
                    session.Id,
                    cancellationToken);

                foreach (var token in activeTokens)
                {
                    token.Revoke(ipAddress, reason);
                    _refreshTokenRepository.Update(token);
                }
            }
        }

        await _auditTrail.RecordAsync(
            module: AuditModule.Security,
            entityType: AuditEntityType.User,
            entityId: request.UserId,
            action: AuditAction.Revoke,
            description:
                $"Logout all devices for user {request.UserId}. " +
                $"Revoked {sessions.Count} session(s). Reason: {reason}",
            oldValues: new
            {
                UserId = request.UserId,
                ActiveSessionCount = sessions.Count
            },
            newValues: new
            {
                UserId = request.UserId,
                RevokedSessionCount = sessions.Count,
                Reason = reason
            },
            affectedUserId: request.UserId,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}