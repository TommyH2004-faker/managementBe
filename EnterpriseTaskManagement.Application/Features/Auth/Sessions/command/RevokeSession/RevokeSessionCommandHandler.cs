using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
public sealed class RevokeSessionCommandHandler
    : IRequestHandler<RevokeSessionCommand, Result>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeSessionCommandHandler(
        IUserSessionRepository userSessionRepository,
        IUnitOfWork unitOfWork)
    {
        _userSessionRepository = userSessionRepository;
        _unitOfWork = unitOfWork;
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
            return Result.Failure(CommonErrors.Validation);
        }

        if (!session.IsActive)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var revokeResult = session.End("Revoked by administrator");

        if (revokeResult.IsFailure)
        {
            return revokeResult;
        }

        _userSessionRepository.Update(session);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}