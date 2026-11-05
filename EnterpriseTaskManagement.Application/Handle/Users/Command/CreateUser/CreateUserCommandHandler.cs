using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;

public sealed class CreateUserCommandHandler
    : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailVerificationRepository _emailVerificationRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IEmailVerificationRepository emailVerificationRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _emailVerificationRepository = emailVerificationRepository;
        _roleRepository = roleRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Check duplicate username
        // ============================================================

        var existingByUsername =
            await _userRepository.GetByUsernameAsync(
                request.Username,
                cancellationToken);

        if (existingByUsername is not null)
        {
            return Result.Failure<Guid>(
                new Error(
                    "User.UsernameExists",
                    "Username is already taken."));
        }

        // ============================================================
        // 2. Check duplicate email
        // ============================================================

        var existingByEmail =
            await _userRepository.GetByEmailAsync(
                request.Email,
                cancellationToken);

        if (existingByEmail is not null)
        {
            return Result.Failure<Guid>(
                new Error(
                    "User.EmailExists",
                    "Email is already taken."));
        }

        // ============================================================
        // 3. Create Username Value Object
        // ============================================================

        var usernameResult =
            Username.Create(request.Username);

        if (usernameResult.IsFailure)
        {
            return Result.Failure<Guid>(
                usernameResult.Error);
        }

        // ============================================================
        // 4. Create Email Value Object
        // ============================================================

        var emailResult =
            Email.Create(request.Email);

        if (emailResult.IsFailure)
        {
            return Result.Failure<Guid>(
                emailResult.Error);
        }

        // ============================================================
        // 5. Hash password
        //
        // Password hashing belongs to Application/Infrastructure,
        // not Domain.
        // ============================================================

        var hashedPassword =
            _passwordHasher.Hash(request.Password);

        // ============================================================
        // 6. Create PasswordCredential Value Object
        // ============================================================

        var passwordCredential =
            PasswordCredential.Create(
                hashedPassword,
                "PBKDF2-SHA256");

        // ============================================================
        // 7. Create User Aggregate through DDD factory
        //
        // IMPORTANT:
        // User.Register() will:
        //     - create User
        //     - validate domain data
        //     - Raise UserRegisterDomainEvent
        // ============================================================

        var userResult =
            User.Register(
                usernameResult.Value!,
                emailResult.Value!,
                passwordCredential,
                request.FirstName,
                request.LastName,
                request.Gender);

        if (userResult.IsFailure)
        {
            return Result.Failure<Guid>(
                userResult.Error);
        }

        var user = userResult.Value!;
        user.RaiseRegistered();

        // ============================================================
        // 8. Create email verification
        // ============================================================

        var verificationCode =
            RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();

        var verificationResult =
            EmailVerification.Create(
                user.Id,
                emailResult.Value!.Value,
                usernameResult.Value!.Value,
                verificationCode,
                DateTime.UtcNow.AddMinutes(5));

        if (verificationResult.IsFailure)
        {
            return Result.Failure<Guid>(
                verificationResult.Error);
        }

        var emailVerification =
            verificationResult.Value!;


        const string roleCode = "EMPLOYEE";

        var roleId =
            await _roleRepository.GetIdByCodeAsync(
                roleCode,
                cancellationToken);


        if (roleId is null)
        {
            var roleCodeResult =
                RoleCode.Create(roleCode);

            if (roleCodeResult.IsFailure)
            {
                return Result.Failure<Guid>(
                    roleCodeResult.Error);
            }

            var roleResult =
                Role.Create(
                    roleCodeResult.Value!,
                    "EMPLOYEE",
                    "Default role for employees");

            if (roleResult.IsFailure)
            {
                return Result.Failure<Guid>(
                    roleResult.Error);
            }

            var role = roleResult.Value!;

            await _roleRepository.AddAsync(
                role,
                cancellationToken);
            roleId = role.Id;
        }


        var assignRoleResult =
            user.AssignRole(
                roleId.Value);

        if (assignRoleResult.IsFailure)
        {
            return Result.Failure<Guid>(
                assignRoleResult.Error);
        }

        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.User, user.Id, AuditAction.Create,
        $"Tạo tài khoản '{user.Username.Value}' ({user.Email.Value}).",
        newValues: new { user.Id, Username = user.Username.Value, Email = user.Email.Value, RoleId = roleId.Value },
        cancellationToken: cancellationToken);
        await _userRepository.AddAsync(
            user,
            cancellationToken);

 
        await _emailVerificationRepository.AddAsync(
            emailVerification,
            cancellationToken);

        // ============================================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // ============================================================
        // 15. Return User ID
        // ============================================================

        return Result.Success(user.Id);
    }
}