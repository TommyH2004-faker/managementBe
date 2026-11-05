
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllSessions;

public sealed class RevokeAllSessionsCommandHandler
    : IRequestHandler<RevokeAllSessionsCommand, Result<int>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeAllSessionsCommandHandler(
        IUserSessionRepository userSessionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result<int>> Handle(
        RevokeAllSessionsCommand request,
        CancellationToken cancellationToken)
    {
        var sessions =
            await _userSessionRepository.GetAllActiveSessionsAsync(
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
            AuditModule.Security, AuditEntityType.Session, Guid.Empty, AuditAction.Revoke,
            $"Thu hồi TOÀN BỘ phiên đăng nhập ({sessionList.Count} phiên).",
            newValues: new { Count = sessionList.Count },
            cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(sessionList.Count);
    }
}
