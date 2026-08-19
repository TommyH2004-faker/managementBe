using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;


    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        // Check username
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

        // Check email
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

        // Hash password
        var hashedPassword =
            _passwordHasher.Hash(request.Password);

        // Username Value Object
        var usernameResult =
            Username.Create(request.Username);

        if (usernameResult.IsFailure)
        {
            return Result.Failure<Guid>(
                usernameResult.Error);
        }

        // Email Value Object
        var emailResult =
            Email.Create(request.Email);

        if (emailResult.IsFailure)
        {
            return Result.Failure<Guid>(
                emailResult.Error);
        }

        // Password Value Object
        var passwordCredential =
            PasswordCredential.Create(
                hashedPassword,
                "PBKDF2-SHA256");

        // Create User Aggregate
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

        // Assign default role by code (EMPLOYEE)
        var roleCode = "EMPLOYEE";
        var roleId = await _roleRepository.GetIdByCodeAsync(roleCode, cancellationToken);

        if (roleId is null)
        {
            // Create default EMPLOYEE role if missing
            var roleCodeResult = EnterpriseTaskManagement.Domain.Common.ValueObjects.RoleCode.Create(roleCode);
            if (roleCodeResult.IsSuccess)
            {
                var createRoleResult = Domain.Entities.Identity.Role.Create(
                    roleCodeResult.Value,
                    "Employee",
                    "Default employee role",
                    EnterpriseTaskManagement.Domain.Enums.IdentityEnum.RoleType.Employee,
                    0,
                    isSystem: false);

                if (createRoleResult.IsSuccess)
                {
                    var newRole = createRoleResult.Value!;
                    await _roleRepository.AddAsync(newRole, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    roleId = newRole.Id;
                }
            }
        }

        if (roleId is not null)
        {
            user.AssignRole(roleId.Value, isPrimary: true);
        }

        // Save
        await _userRepository.AddAsync(
            user,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(user.Id);
    }
}