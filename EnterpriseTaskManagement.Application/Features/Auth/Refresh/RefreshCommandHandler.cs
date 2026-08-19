using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using Microsoft.Extensions.Configuration;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;
using System.Linq;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public class RefreshCommandHandler : IRequestHandler<RefreshCommand, Result<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>>
{
    private readonly ITokenFactory _tokenFactory;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IJwtProvider _jwtProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;

    public RefreshCommandHandler(
        ITokenFactory tokenFactory,
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IJwtProvider jwtProvider,
        IUnitOfWork unitOfWork,
        IConfiguration configuration)
    {
        _tokenFactory = tokenFactory;
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _jwtProvider = jwtProvider;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
    }

    public async Task<Result<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
