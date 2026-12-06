using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;

public sealed class RevokeAllUserSessionsCommandHandler
    : IRequestHandler<RevokeAllUserSessionsCommand, Result<int>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeAllUserSessionsCommandHandler(
        IUserSessionRepository userSessionRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result<int>> Handle(
        RevokeAllUserSessionsCommand request,
        CancellationToken cancellationToken)
    {
        // Kiểm tra quyền: Người dùng chỉ được thu hồi các session của chính mình, Admin có thể thu hồi của bất kỳ user nào
        if (!_currentUser.IsAdmin && request.UserId != _currentUser.UserId)
        {
            return Result.Failure<int>(CommonErrors.Forbidden);
        }

        var sessions =
            await _userSessionRepository.GetAllActiveSessionsByUserIdAsync(
                request.UserId,
                cancellationToken);

        var sessionList = sessions.ToList();

        var revokeReason = _currentUser.IsAdmin && request.UserId != _currentUser.UserId
            ? "All sessions revoked by administrator"
            : "All sessions revoked by user";

        foreach (var session in sessionList)
        {
            session.End(revokeReason);
            _userSessionRepository.Update(session);
        }

        if (sessionList.Count > 0)
        {
            await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Session, request.UserId, AuditAction.Revoke,
        $"Thu hồi toàn bộ phiên của user {request.UserId} ({sessionList.Count} phiên).",
        newValues: new { Count = sessionList.Count },
        cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(sessionList.Count);
    }
}