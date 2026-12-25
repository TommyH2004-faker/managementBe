using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums;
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
    private readonly IEmployeeProfileRepository? _employeeRepository;
    private readonly IDepartmentRepository? _departmentRepository;

    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IEmailVerificationRepository emailVerificationRepository,
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        IEmployeeProfileRepository? employeeRepository = null,
        IDepartmentRepository? departmentRepository = null)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _emailVerificationRepository = emailVerificationRepository;
        _roleRepository = roleRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<Result<Guid>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Create & Validate Username + Email Value Objects
        // ============================================================

        var usernameResult =
            Username.Create(request.Username);

        if (usernameResult.IsFailure)
        {
            return Result.Failure<Guid>(
                usernameResult.Error);
        }

        var emailResult =
            Email.Create(request.Email);

        if (emailResult.IsFailure)
        {
            return Result.Failure<Guid>(
                emailResult.Error);
        }

        // ============================================================
        // 2. Check duplicate username & email (including soft-deleted rows)
        // ============================================================

        var usernameExists =
            await _userRepository.ExistsByUsernameAsync(
                usernameResult.Value!.Value,
                cancellationToken: cancellationToken);

        if (usernameExists)
        {
            return Result.Failure<Guid>(
                new Error(
                    "User.UsernameExists",
                    "Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên đăng nhập khác.",
                    ErrorType.Conflict));
        }

        var emailExists =
            await _userRepository.ExistsByEmailAsync(
                emailResult.Value!.Value,
                cancellationToken: cancellationToken)
            || (_employeeRepository is not null &&
                await _employeeRepository.ExistsByEmailAsync(
                    emailResult.Value!.Value,
                    cancellationToken));

        if (emailExists)
        {
            return Result.Failure<Guid>(
                new Error(
                    "User.EmailExists",
                    "Địa chỉ email này đã được đăng ký trong hệ thống. Vui lòng dùng email khác hoặc đăng nhập.",
                    ErrorType.Conflict));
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

        Guid? validatedDepartmentId = null;
        if (request.RequestedDepartmentId.HasValue &&
            request.RequestedDepartmentId.Value != Guid.Empty &&
            _departmentRepository is not null)
        {
            var dept = await _departmentRepository.GetByIdAsync(
                request.RequestedDepartmentId.Value,
                cancellationToken);

            if (dept is null || !dept.IsActive)
            {
                return Result.Failure<Guid>(new Error(
                    "Department.NotFound",
                    "Phòng ban bạn chọn không tồn tại hoặc đã ngừng hoạt động.",
                    ErrorType.Validation));
            }

            validatedDepartmentId = dept.Id;
        }
        else if (request.RequestedDepartmentId.HasValue && request.RequestedDepartmentId.Value != Guid.Empty)
        {
            validatedDepartmentId = request.RequestedDepartmentId.Value;
        }

        var userResult =
            User.Register(
                usernameResult.Value!,
                emailResult.Value!,
                passwordCredential,
                request.FirstName,
                request.LastName,
                request.Gender,
                validatedDepartmentId);

        if (userResult.IsFailure)
        {
            return Result.Failure<Guid>(
                userResult.Error);
        }

        var user = userResult.Value!;
        user.RaiseRegistered();

        // ============================================================
        // 8. Create email verification (URL-safe token, 5-minute expiry)
        // ============================================================

        var verificationCode = await GenerateUniqueVerificationCodeAsync(cancellationToken);

        var verificationResult =
            EmailVerification.Create(
                user.Id,
                emailResult.Value!.Value,
                usernameResult.Value!.Value,
                verificationCode,
                DateTime.UtcNow.AddMinutes(EmailVerification.DefaultExpiryMinutes));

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

    private async Task<string> GenerateUniqueVerificationCodeAsync(
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

            var existing = await _emailVerificationRepository.GetByCodeAsync(
                candidate,
                cancellationToken);

            if (existing is null)
            {
                return candidate;
            }
        }

        return Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    }
}