using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;

public sealed class VerifyEmailCommandHandler
    : IRequestHandler<VerifyEmailCommand, Result>
{
    private readonly IEmailVerificationRepository _emailVerificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyEmailCommandHandler(
        IEmailVerificationRepository emailVerificationRepository,
        IUserRepository userRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _emailVerificationRepository = emailVerificationRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result> Handle(
        VerifyEmailCommand request,
        CancellationToken cancellationToken)
    {

        var user =
            await _userRepository.GetByEmailAsync(
                request.Email,
                cancellationToken);

        if (user is null)
        {
            return Result.Failure(
                new Error(
                    "User.NotFound",
                    "Không tìm thấy tài khoản cần xác thực.",
                    ErrorType.NotFound));
        }


        if (user.IsEmailVerified)
        {
            return Result.Failure(
                UserErrors.EmailAlreadyVerified);
        }

        var emailVerification =
            await _emailVerificationRepository
                .GetByEmailAndCodeAsync(
                    request.Email,
                    request.Code,
                    cancellationToken);

        if (emailVerification is null)
        {
            return Result.Failure(
                new Error(
                    "EmailVerification.Invalid",
                    "Email hoặc mã xác thực không hợp lệ.",
                    ErrorType.Validation));
        }

        var verificationResult =
            emailVerification.Verify();

        if (verificationResult.IsFailure)
        {
            return Result.Failure(
                verificationResult.Error);
        }

        var userVerificationResult =
            user.VerifyEmail();

        if (userVerificationResult.IsFailure)
        {
            return Result.Failure(
                userVerificationResult.Error);
        }

        await _audit.RecordAsync(
    AuditModule.Security, AuditEntityType.User, user.Id, AuditAction.Update,
    $"Xác thực email của tài khoản '{user.Username.Value}'.",
    cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}