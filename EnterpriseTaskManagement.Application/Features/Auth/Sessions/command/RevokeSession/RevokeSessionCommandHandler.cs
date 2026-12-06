using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
public sealed class RevokeSessionCommandHandler
    : IRequestHandler<RevokeSessionCommand, Result>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;

    public RevokeSessionCommandHandler(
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

    public async Task<Result> Handle(
        RevokeSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await _userSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        // Kiểm tra quyền: Người dùng thông thường chỉ có thể thu hồi session của chính mình
        if (!_currentUser.IsAdmin && session.UserId != _currentUser.UserId)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        if (!session.IsActive)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var revokedReason = _currentUser.IsAdmin && session.UserId != _currentUser.UserId
            ? "Revoked by administrator"
            : "Revoked by user";

        var revokeResult = session.End(revokedReason);

        if (revokeResult.IsFailure)
        {
            return revokeResult;
        }

        _userSessionRepository.Update(session);
        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Session, session.Id, AuditAction.Revoke,
        $"Thu hồi phiên đăng nhập của user {session.UserId}.",
        cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}