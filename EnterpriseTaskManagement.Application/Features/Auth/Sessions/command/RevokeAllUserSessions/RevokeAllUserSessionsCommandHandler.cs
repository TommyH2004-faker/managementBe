using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;

public sealed class RevokeAllUserSessionsCommandHandler
    : IRequestHandler<RevokeAllUserSessionsCommand, Result<int>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeAllUserSessionsCommandHandler(
        IUserSessionRepository userSessionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result<int>> Handle(
        RevokeAllUserSessionsCommand request,
        CancellationToken cancellationToken)
    {
        var sessions =
            await _userSessionRepository.GetAllActiveSessionsByUserIdAsync(
                request.UserId,
                cancellationToken);

        var sessionList = sessions.ToList();

        foreach (var session in sessionList)
        {
            session.End("All sessions revoked by administrator");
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