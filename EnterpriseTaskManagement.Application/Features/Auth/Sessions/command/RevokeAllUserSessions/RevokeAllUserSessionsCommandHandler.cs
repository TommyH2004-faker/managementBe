using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;

public sealed class RevokeAllUserSessionsCommandHandler
    : IRequestHandler<RevokeAllUserSessionsCommand, Result<int>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeAllUserSessionsCommandHandler(
        IUserSessionRepository userSessionRepository,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _unitOfWork = unitOfWork;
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
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(sessionList.Count);
    }
}