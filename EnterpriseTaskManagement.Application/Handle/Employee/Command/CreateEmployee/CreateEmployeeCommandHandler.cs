using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;

public sealed class CreateEmployeeCommandHandler
    : IRequestHandler<CreateEmployeeCommand, Result<CreateEmployeeResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITemporaryPasswordGenerator _temporaryPasswordGenerator;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly ICurrentUser? _currentUser;

    public CreateEmployeeCommandHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeRepository,
        IAuditTrail audit,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IPositionRepository positionRepository,
        IPasswordHasher passwordHasher,
        ITemporaryPasswordGenerator temporaryPasswordGenerator,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser? currentUser = null)
    {
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _positionRepository = positionRepository;
        _passwordHasher = passwordHasher;
        _temporaryPasswordGenerator = temporaryPasswordGenerator;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _currentUser = currentUser;
    }

    public async Task<Result<CreateEmployeeResponse>> Handle(
        CreateEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        var employeeCode = request.EmployeeCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(employeeCode))
        {
            if (request.PendingUserId.HasValue && request.PendingUserId.Value != Guid.Empty)
            {
                employeeCode = await _employeeRepository.GenerateNextEmployeeCodeAsync(cancellationToken);
            }
            else
            {
                return Failure(EmployeeErrors.EmployeeCodeRequired);
            }
        }

        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Failure(emailResult.Error);

        var email = emailResult.Value!.Value;

        var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
            _currentUser,
            _userRepository,
            _departmentRepository,
            _departmentMemberRepository,
            _employeeRepository,
            cancellationToken,
            allowUpdatePermissionAsFullAccess: false);

        if (!scope.CanManageDepartment(request.DepartmentId))
        {
            return Failure(new Error(
                "Employee.DepartmentForbidden",
                "Trưởng/Phó phòng chỉ được duyệt hoặc thêm nhân viên vào phòng ban do mình phụ trách.",
                ErrorType.Forbidden));
        }

        if (await _employeeRepository.ExistsByEmployeeCodeAsync(employeeCode, cancellationToken))
            return Failure(EmployeeErrors.EmployeeCodeAlreadyExists);

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
            return Failure(EmployeeErrors.DepartmentNotFound);

        if (!department.IsActive)
            return Failure(EmployeeErrors.DepartmentInactive);

        var position = await _positionRepository.GetByIdAsync(
            request.PositionId,
            cancellationToken);

        if (position is null)
            return Failure(EmployeeErrors.PositionNotFound);

        if (!position.IsActive)
            return Failure(EmployeeErrors.PositionInactive);

        var isManagerPosition = DepartmentManagerSyncHelper.IsManagerPosition(position.Code, position.Name);
        if (isManagerPosition && !scope.HasFullAccess)
        {
            return Failure(new Error(
                "Employee.AssignManagerForbidden",
                "Chỉ Quản trị viên hoặc Nhân sự mới có quyền bổ nhiệm chức danh Trưởng phòng.",
                ErrorType.Forbidden));
        }

        if (isManagerPosition)
        {
            var (existingMgrId, existingMgrName) =
                await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
                    department,
                    _departmentMemberRepository,
                    _employeeRepository,
                    cancellationToken);

            if (existingMgrId.HasValue && existingMgrId.Value != Guid.Empty)
            {
                var mgrDisplay = string.IsNullOrWhiteSpace(existingMgrName) ? "nhân sự hiện tại" : existingMgrName;
                return Failure(new Error(
                    "Department.ManagerAlreadyExists",
                    $"Phòng ban '{department.Name}' đã có Quản lý ({mgrDisplay}). Mỗi phòng ban chỉ được có 1 Quản lý duy nhất.",
                    ErrorType.Validation));
            }
        }

        var roleId = await GetEmployeeRoleIdAsync(cancellationToken);
        if (roleId.IsFailure)
            return Failure(roleId.Error);

        User user;
        string username;
        string? temporaryPassword = null;
        bool linkedExistingAccount = false;

        if (request.PendingUserId.HasValue && request.PendingUserId.Value != Guid.Empty)
        {
            var pendingUser = await _userRepository.GetByIdAsync(
                request.PendingUserId.Value,
                cancellationToken);

            if (pendingUser is null)
                return Failure(UserErrors.NotFound);

            var existingProfileForPending = await _employeeRepository.GetByUserIdAsync(
                pendingUser.Id,
                cancellationToken);

            if (existingProfileForPending is not null)
                return Failure(EmployeeErrors.UserAlreadyOnboarded);

            if (pendingUser.Status == UserStatus.Locked)
                return Failure(EmployeeErrors.AccountLocked);

            if (!scope.HasFullAccess &&
                pendingUser.RequestedDepartmentId.HasValue &&
                !scope.ManagedDepartmentIds.Contains(pendingUser.RequestedDepartmentId.Value))
            {
                return Failure(new Error(
                    "Employee.PendingAccountDepartmentForbidden",
                    "Tài khoản này đăng ký vào phòng ban khác, chỉ Quản trị viên hoặc Trưởng/Phó phòng của phòng ban đó mới được duyệt.",
                    ErrorType.Forbidden));
            }

            // Nếu người duyệt giữ nguyên hoặc đổi email, đảm bảo không trùng với tài khoản/nhân viên khác
            var effectiveEmail = pendingUser.Email.Value;
            if (!string.Equals(effectiveEmail, email, StringComparison.OrdinalIgnoreCase))
            {
                if (await _userRepository.ExistsByEmailAsync(email, excludeUserId: pendingUser.Id, cancellationToken: cancellationToken) ||
                    await _employeeRepository.ExistsByEmailAsync(email, cancellationToken))
                {
                    return Failure(EmployeeErrors.EmailAlreadyExists);
                }

                effectiveEmail = email;
                var syncContact = pendingUser.UpdateContactDetails(
                    emailResult.Value!,
                    string.IsNullOrWhiteSpace(request.FullName) ? pendingUser.FullName : request.FullName);
                if (syncContact.IsFailure)
                    return Failure(syncContact.Error);
            }
            else if (await _employeeRepository.ExistsByEmailAsync(effectiveEmail, cancellationToken))
            {
                return Failure(EmployeeErrors.EmailAlreadyExists);
            }

            email = effectiveEmail;
            user = pendingUser;
            username = user.Username.Value;
            linkedExistingAccount = true;

            if (!user.IsEmailVerified || user.Status == UserStatus.PendingActivation)
            {
                user.ActivateAsAdminCreatedAccount();
            }

            var assignRoleResult = user.AssignRole(roleId.Value);
            if (assignRoleResult.IsFailure && assignRoleResult.Error.Code != "User.RoleAlreadyAssigned")
            {
                return Failure(assignRoleResult.Error);
            }

            await _userRepository.UpdateAsync(user, cancellationToken);
        }
        else
        {
            var existingUserByEmail = await _userRepository.GetByEmailAsync(
                email,
                cancellationToken);

            if (existingUserByEmail is not null)
            {
                // Kiểm tra xem tài khoản User này đã có hồ sơ nhân sự chưa
                var existingProfileByUserId = await _employeeRepository.GetByUserIdAsync(
                    existingUserByEmail.Id,
                    cancellationToken);

                if (existingProfileByUserId is not null)
                    return Failure(EmployeeErrors.EmailAlreadyExists);

                if (await _employeeRepository.ExistsByEmailAsync(email, cancellationToken))
                    return Failure(EmployeeErrors.EmailAlreadyExists);

                if (existingUserByEmail.Status == UserStatus.Locked)
                    return Failure(EmployeeErrors.AccountLocked);

                // Tài khoản tự đăng ký (Self-Registered) đang chờ onboard -> Gắn hồ sơ vào User có sẵn
                user = existingUserByEmail;
                username = user.Username.Value;
                linkedExistingAccount = true;

                if (!user.IsEmailVerified || user.Status == UserStatus.PendingActivation)
                {
                    user.ActivateAsAdminCreatedAccount();
                }

                var assignRoleResult = user.AssignRole(roleId.Value);
                if (assignRoleResult.IsFailure && assignRoleResult.Error.Code != "User.RoleAlreadyAssigned")
                {
                    return Failure(assignRoleResult.Error);
                }

                await _userRepository.UpdateAsync(user, cancellationToken);
            }
            else
            {
                if (await _employeeRepository.ExistsByEmailAsync(email, cancellationToken))
                    return Failure(EmployeeErrors.EmailAlreadyExists);

                // Luồng tạo mới hoàn toàn: Sinh tài khoản User + Mật khẩu tạm
                username = await GenerateUsernameAsync(
                    employeeCode,
                    cancellationToken);

                var usernameResult = Username.Create(username);
                if (usernameResult.IsFailure)
                    return Failure(usernameResult.Error);

                temporaryPassword = _temporaryPasswordGenerator.Generate();
                var passwordHash = _passwordHasher.Hash(temporaryPassword);
                var passwordCredential = PasswordCredential.Create(
                    passwordHash,
                    "PBKDF2-SHA256",
                    mustChangePassword: true);

                var nameParts = SplitFullName(request.FullName);
                var userResult = User.Register(
                    usernameResult.Value!,
                    emailResult.Value!,
                    passwordCredential,
                    nameParts.FirstName,
                    nameParts.LastName,
                    Gender.Unknown);

                if (userResult.IsFailure)
                    return Failure(userResult.Error);

                user = userResult.Value!;
                user.ActivateAsAdminCreatedAccount();

                var assignRoleResult = user.AssignRole(roleId.Value);
                if (assignRoleResult.IsFailure)
                    return Failure(assignRoleResult.Error);

                await _userRepository.AddAsync(user, cancellationToken);
            }
        }

        var employeeResult = EmployeeProfile.Create(
            user.Id,
            employeeCode,
            request.FullName,
            email,
            request.DepartmentId,
            request.PositionId);

        if (employeeResult.IsFailure)
            return Failure(employeeResult.Error);

        var employee = employeeResult.Value!;
        var joinedDateResult = employee.SetJoinedDate(
            request.JoinedDate ?? DateTime.UtcNow);

        if (joinedDateResult.IsFailure)
            return Failure(joinedDateResult.Error);

        var auditMessage = linkedExistingAccount
            ? $"Liên kết tài khoản có sẵn '{username}' thành nhân viên '{request.FullName.Trim()}' (mã: {employeeCode})."
            : $"Tạo nhân viên '{request.FullName.Trim()}' (mã: {employeeCode}).";

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.Employee,
            employee.Id,
            AuditAction.Create,
            auditMessage,
            newValues: new
            {
                employee.Id,
                UserId = user.Id,
                employeeCode,
                email,
                request.DepartmentId,
                request.PositionId,
                Department = department.Name,
                Position = position.Name,
                LinkedExistingAccount = linkedExistingAccount
            },
            cancellationToken: cancellationToken);

        await _employeeRepository.AddAsync(employee, cancellationToken);

        var targetDeptRole = DepartmentManagerSyncHelper.MapPositionToDepartmentRole(
            position.Code,
            position.Name);

        if (isManagerPosition)
        {
            department.SetManager(user.Id);
        }

        var existingDeptMember = await _departmentMemberRepository.GetMemberAsync(
            request.DepartmentId,
            user.Id,
            cancellationToken);

        if (existingDeptMember is null)
        {
            var deptMemberResult = DepartmentMember.Create(
                request.DepartmentId,
                user.Id,
                targetDeptRole,
                request.JoinedDate ?? DateTime.UtcNow);

            if (deptMemberResult.IsSuccess)
            {
                await _departmentMemberRepository.AddAsync(deptMemberResult.Value!, cancellationToken);
            }
        }
        else if (!existingDeptMember.IsActive)
        {
            existingDeptMember.Restore(targetDeptRole);
            _departmentMemberRepository.Update(existingDeptMember);
        }
        else if (existingDeptMember.Role != targetDeptRole)
        {
            existingDeptMember.ChangeRole(targetDeptRole);
            _departmentMemberRepository.Update(existingDeptMember);
        }

        if (!linkedExistingAccount && temporaryPassword is not null)
        {
            user.RaiseEmployeeCreated(
                employee.Id,
                employeeCode,
                request.FullName.Trim(),
                temporaryPassword,
                department.Name,
                position.Name);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new CreateEmployeeResponse(
            employee.Id,
            user.Id,
            employeeCode,
            username,
            linkedExistingAccount));
    }

    private Result<CreateEmployeeResponse> Failure(Error error)
    {
        return Result.Failure<CreateEmployeeResponse>(error);
    }

    private async Task<string> GenerateUsernameAsync(
        string employeeCode,
        CancellationToken cancellationToken)
    {
        var baseUsername = employeeCode.ToLowerInvariant();
        if (baseUsername.Length < 3)
        {
            baseUsername = baseUsername.PadRight(3, '0');
        }
        var username = baseUsername;
        var suffix = 1;

        while (await _userRepository.ExistsByUsernameAsync(username, cancellationToken: cancellationToken))
        {
            username = $"{baseUsername}{suffix}";
            suffix++;
        }

        return username;
    }

    private async Task<Result<Guid>> GetEmployeeRoleIdAsync(
        CancellationToken cancellationToken)
    {
        var roleId = await _roleRepository.GetIdByCodeAsync(
            "EMPLOYEE",
            cancellationToken);

        if (roleId.HasValue)
            return Result.Success(roleId.Value);

        var roleCodeResult = RoleCode.Create("EMPLOYEE");
        if (roleCodeResult.IsFailure)
            return Result.Failure<Guid>(roleCodeResult.Error);

        var roleResult = Role.Create(
            roleCodeResult.Value!,
            "EMPLOYEE",
            "Default employee role");

        if (roleResult.IsFailure)
            return Result.Failure<Guid>(roleResult.Error);

        if (roleResult.IsFailure)
            return Result.Failure<Guid>(roleResult.Error);

        await _roleRepository.AddAsync(roleResult.Value!, cancellationToken);
        return Result.Success(roleResult.Value!.Id);
    }

    private static (string FirstName, string LastName) SplitFullName(string fullName)
    {
        var parts = fullName
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 1)
            return (parts[0], parts[0]);

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }
}