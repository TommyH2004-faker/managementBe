using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly ITokenFactory _tokenFactory;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(
        ITokenFactory tokenFactory,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork)
    {
        _tokenFactory = tokenFactory;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RawRefreshToken))
            return Result.Failure(new Error("Auth.InvalidToken", "Refresh token missing"));

        var tokenHash = _tokenFactory.Hash(request.RawRefreshToken);
        var stored = await _refreshTokenRepository.GetByTokenAsync(tokenHash, cancellationToken);
        if (stored is null)
            return Result.Failure(new Error("Auth.InvalidToken", "Refresh token invalid"));

        stored.Revoke(request.IpAddress, "user_logout");
        await _refreshTokenRepository.UpdateAsync(stored, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
