using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.BulkImportEmployees;

[AuthorizePermission(PermissionConstants.Employee.Create)]
public sealed record BulkImportEmployeesCommand(Stream FileStream, string? FileName = null) : IRequest<Result<BulkImportResultDto>>;

public sealed class BulkImportEmployeesCommandHandler : IRequestHandler<BulkImportEmployeesCommand, Result<BulkImportResultDto>>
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

    public BulkImportEmployeesCommandHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IPositionRepository positionRepository,
        IPasswordHasher passwordHasher,
        ITemporaryPasswordGenerator temporaryPasswordGenerator,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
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

    public async Task<Result<BulkImportResultDto>> Handle(BulkImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
            _currentUser,
            _userRepository,
            _departmentRepository,
            _departmentMemberRepository,
            _employeeRepository,
            cancellationToken,
            allowUpdatePermissionAsFullAccess: false);

        if (!scope.CanManageAnyDepartment)
        {
            return Result.Failure<BulkImportResultDto>(new Error(
                "Employee.ImportForbidden",
                "Bạn không có quyền nhập danh sách nhân sự.",
                ErrorType.Forbidden));
        }
        var readResult = await TabularImportReader.ReadRowsAsync(
            request.FileStream,
            request.FileName,
            cancellationToken);

        if (!readResult.IsSuccess)
        {
            return Result.Failure<BulkImportResultDto>(new Error(
                readResult.ErrorCode ?? "BulkImport.ReadFailed",
                readResult.ErrorMessage ?? "Không thể đọc tệp dữ liệu tải lên.",
                ErrorType.Validation));
        }

        var rows = readResult.Rows;
        if (rows.Count <= 1)
        {
            return Result.Success(new BulkImportResultDto(0, 0, 0, new List<BulkImportErrorDto>
            {
                new(1, "FILE_EMPTY", "Tệp rỗng hoặc không chứa dữ liệu nhân viên sau dòng tiêu đề.")
            }));
        }

        var employeeRole = await _roleRepository.GetByNameAsync("EMPLOYEE", cancellationToken);
        if (employeeRole is null)
            return Result.Failure<BulkImportResultDto>(new Error("Role.EmployeeNotFound", "Không tìm thấy vai trò EMPLOYEE trong hệ thống."));

        var errors = new List<BulkImportErrorDto>();
        int successCount = 0;
        int totalRows = rows.Count - 1;
        var seenEmpCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var reservedUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < rows.Count; i++)
        {
            int rowNumber = i + 1;
            var parts = rows[i];
            if (parts.Count < 6)
            {
                var rawRow = string.Join(", ", parts);
                errors.Add(new BulkImportErrorDto(rowNumber, rawRow, "Dòng không đủ 6 cột yêu cầu (Mã NV, Họ tên, Email, SĐT, Mã PB, Mã Chức vụ)."));
                continue;
            }

            var empCode = parts[0].Trim().ToUpperInvariant();
            var fullName = parts[1].Trim();
            var email = parts[2].Trim().ToLowerInvariant();
            var phone = parts.Count > 3 ? parts[3].Trim() : string.Empty;
            var deptCode = parts.Count > 4 ? parts[4].Trim().ToUpperInvariant() : string.Empty;
            var posCode = parts.Count > 5 ? parts[5].Trim().ToUpperInvariant() : string.Empty;

            if (string.IsNullOrWhiteSpace(empCode) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, empCode, "Mã nhân viên, Họ tên và Email không được để trống."));
                continue;
            }

            if (!seenEmpCodes.Add(empCode))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, empCode, $"Mã nhân viên '{empCode}' bị trùng lặp ngay trong tệp tải lên."));
                continue;
            }

            if (!seenEmails.Add(email))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, email, $"Email '{email}' bị trùng lặp ngay trong tệp tải lên."));
                continue;
            }

            // Check duplicate in DB
            if (await _employeeRepository.ExistsByEmployeeCodeAsync(empCode, cancellationToken))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, empCode, $"Mã nhân viên '{empCode}' đã tồn tại trong hệ thống."));
                continue;
            }

            if (await _employeeRepository.ExistsByEmailAsync(email, cancellationToken))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, email, $"Email '{email}' đã tồn tại trong hệ thống."));
                continue;
            }

            // Department
            var dept = await _departmentRepository.GetByCodeAsync(deptCode, cancellationToken);
            if (dept is null || !dept.IsActive)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, deptCode, $"Phòng ban với mã '{deptCode}' không tồn tại hoặc đã ngừng hoạt động."));
                continue;
            }

            if (!scope.CanManageDepartment(dept.Id))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, deptCode, $"Bạn chỉ được nhập nhân sự vào phòng ban do mình phụ trách (không có quyền nhập vào '{dept.Name}')."));
                continue;
            }

            // Position
            var pos = await _positionRepository.GetByCodeAsync(posCode, cancellationToken);
            if (pos is null || !pos.IsActive)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, posCode, $"Chức vụ với mã '{posCode}' không tồn tại hoặc đã ngừng hoạt động."));
                continue;
            }

            if (!scope.HasFullAccess && DepartmentManagerSyncHelper.IsManagerPosition(pos.Code, pos.Name))
            {
                errors.Add(new BulkImportErrorDto(rowNumber, posCode, "Chỉ Quản trị viên hoặc Nhân sự mới có quyền bổ nhiệm chức danh Trưởng phòng."));
                continue;
            }

            // Create User + Employee
            var existingUser = await _userRepository.GetByEmailAsync(email, cancellationToken);
            User user;
            string? tempPassword = null;
            bool isNewlyCreatedAccount = false;

            if (existingUser is not null)
            {
                var existingProfile = await _employeeRepository.GetByUserIdAsync(existingUser.Id, cancellationToken);
                if (existingProfile is not null)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, $"Email '{email}' đã gắn với một hồ sơ nhân viên khác."));
                    continue;
                }

                if (existingUser.Status == UserStatus.Locked)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, $"Tài khoản '{email}' đang bị khóa."));
                    continue;
                }

                user = existingUser;
                if (!user.IsEmailVerified || user.Status == UserStatus.PendingActivation)
                {
                    user.ActivateAsAdminCreatedAccount();
                }

                user.AssignRole(employeeRole.Id);
            }
            else
            {
                var emailResult = Email.Create(email);
                if (emailResult.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, emailResult.Error.Description));
                    continue;
                }

                var generatedUsername = await GenerateUniqueUsernameAsync(
                    empCode,
                    email,
                    reservedUsernames,
                    cancellationToken);
                var usernameResult = Username.Create(generatedUsername);

                if (usernameResult.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, usernameResult.Error.Description));
                    continue;
                }

                tempPassword = _temporaryPasswordGenerator.Generate();
                var passwordHash = _passwordHasher.Hash(tempPassword);
                var passwordCredential = PasswordCredential.Create(
                    passwordHash,
                    "PBKDF2-SHA256",
                    mustChangePassword: true);

                var nameParts = SplitFullName(fullName);
                var userResult = User.Register(
                    usernameResult.Value!,
                    emailResult.Value!,
                    passwordCredential,
                    nameParts.FirstName,
                    nameParts.LastName,
                    Gender.Unknown);

                if (userResult.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, userResult.Error.Description));
                    continue;
                }

                user = userResult.Value!;
                user.ActivateAsAdminCreatedAccount();
                user.AssignRole(employeeRole.Id);
                await _userRepository.AddAsync(user, cancellationToken);
                reservedUsernames.Add(generatedUsername);
                isNewlyCreatedAccount = true;
            }

            var profileResult = EmployeeProfile.Create(
                user.Id,
                empCode,
                fullName,
                email,
                dept.Id,
                pos.Id);

            if (profileResult.IsFailure)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, empCode, profileResult.Error.Description));
                continue;
            }

            var employee = profileResult.Value!;
            employee.SetJoinedDate(DateTime.UtcNow);

            await _employeeRepository.AddAsync(employee, cancellationToken);

            var targetDeptRole = DepartmentManagerSyncHelper.MapPositionToDepartmentRole(
                pos.Code,
                pos.Name);

            var memberResult = DepartmentMember.Create(
                dept.Id,
                user.Id,
                targetDeptRole);

            if (memberResult.IsSuccess)
            {
                await _departmentMemberRepository.AddAsync(memberResult.Value!, cancellationToken);
            }

            if (isNewlyCreatedAccount && tempPassword is not null)
            {
                user.RaiseEmployeeCreated(
                    employee.Id,
                    empCode,
                    fullName,
                    tempPassword,
                    dept.Name,
                    pos.Name);
            }

            successCount++;
        }

        if (successCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _audit.RecordAsync(
                AuditModule.HRM,
                AuditEntityType.Employee,
                Guid.Empty,
                AuditAction.Create,
                $"Import hàng loạt nhân sự: Thành công {successCount}/{totalRows} bản ghi.",
                cancellationToken: cancellationToken);
        }

        return Result.Success(new BulkImportResultDto(
            totalRows,
            successCount,
            errors.Count,
            errors
        ));
    }

    private async Task<string> GenerateUniqueUsernameAsync(
        string employeeCode,
        string email,
        HashSet<string> reservedUsernames,
        CancellationToken cancellationToken)
    {
        var baseUsername = employeeCode.Trim().ToLowerInvariant();
        if (baseUsername.Length < 3)
        {
            baseUsername = email.Split('@')[0].Trim().ToLowerInvariant();
        }
        if (baseUsername.Length < 3)
        {
            baseUsername = baseUsername.PadRight(3, '0');
        }
        if (baseUsername.Length > 26)
        {
            baseUsername = baseUsername[..26];
        }

        var candidate = baseUsername;
        var suffix = 1;

        while (reservedUsernames.Contains(candidate) ||
               await _userRepository.ExistsByUsernameAsync(candidate, cancellationToken: cancellationToken))
        {
            candidate = $"{baseUsername}{suffix}";
            suffix++;
        }

        return candidate;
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
