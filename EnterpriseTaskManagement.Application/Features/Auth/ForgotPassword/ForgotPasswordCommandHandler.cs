using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITemporaryPasswordGenerator _temporaryPasswordGenerator;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        ITemporaryPasswordGenerator temporaryPasswordGenerator,
        IAuditTrail audit)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _temporaryPasswordGenerator = temporaryPasswordGenerator;
        _audit = audit;
    }

    public async Task<Result> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate Email
        var emailResult = Email.Create(request.Email);

        if (emailResult.IsFailure)
        {
            return Result.Failure(emailResult.Error);
        }

        // 2. Find user
        var user = await _userRepository.GetByEmailAsync(
            emailResult.Value.Value,
            cancellationToken);

        // Không tiết lộ email có tồn tại hay không
        if (user is null)
        {
            return Result.Success();
        }

        // 3. Generate temporary password
        var temporaryPassword =
            _temporaryPasswordGenerator.Generate();

        // 4. Hash temporary password
        var passwordHash =
            _passwordHasher.Hash(temporaryPassword);

        // 5. Create temporary PasswordCredential
        var temporaryPasswordCredential =
            PasswordCredential.Create(
                passwordHash,
                "PBKDF2-SHA256",
                mustChangePassword: true);

        // 6. Update password + Raise Domain Event
        var result = user.ForgotPassword(
            temporaryPasswordCredential,
            temporaryPassword);

        if (result.IsFailure)
        {
            return result;
        }   
        await _audit.RecordAsync(
        AuditModule.Authentication,
        AuditEntityType.User,
        user.Id,
        AuditAction.ResetPassword,
        $"Cấp mật khẩu tạm cho tài khoản '{user.Username.Value}' (quên mật khẩu).",
        affectedUserId: user.Id,
        cancellationToken: cancellationToken);
        // 7. Save aggregate changes
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}