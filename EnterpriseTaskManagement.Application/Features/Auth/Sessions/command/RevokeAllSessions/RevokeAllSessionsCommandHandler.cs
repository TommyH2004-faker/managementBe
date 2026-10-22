
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllSessions;

public sealed class RevokeAllSessionsCommandHandler
    : IRequestHandler<RevokeAllSessionsCommand, Result<int>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeAllSessionsCommandHandler(
        IUserSessionRepository userSessionRepository,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _unitOfWork = unitOfWork;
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
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(sessionList.Count);
    }
}
