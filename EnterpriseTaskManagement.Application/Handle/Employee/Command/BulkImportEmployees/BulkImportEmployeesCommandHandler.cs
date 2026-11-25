using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.BulkImportEmployees;

[AuthorizePermission(PermissionConstants.Employee.Create)]
public sealed record BulkImportEmployeesCommand(Stream FileStream) : IRequest<Result<BulkImportResultDto>>;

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
        IAuditTrail audit)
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
    }

    public async Task<Result<BulkImportResultDto>> Handle(BulkImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(request.FileStream, Encoding.UTF8);
        var lines = new List<string>();
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(line))
                lines.Add(line.Trim());
        }

        if (lines.Count <= 1)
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
        int totalRows = lines.Count - 1;

        for (int i = 1; i < lines.Count; i++)
        {
            int rowNumber = i + 1;
            var parts = ParseCsvLine(lines[i]);
            if (parts.Count < 5)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, lines[i], "Dòng không đủ số cột yêu cầu (Mã NV, Họ tên, Email, SĐT, Mã PB, Mã Chức vụ)."));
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

            // Position
            var pos = await _positionRepository.GetByCodeAsync(posCode, cancellationToken);
            if (pos is null || !pos.IsActive)
            {
                errors.Add(new BulkImportErrorDto(rowNumber, posCode, $"Chức vụ với mã '{posCode}' không tồn tại hoặc đã ngừng hoạt động."));
                continue;
            }

            // Create User + Employee
            var existingUser = await _userRepository.GetByEmailAsync(email, cancellationToken);
            User user;
            if (existingUser is not null)
            {
                user = existingUser;
            }
            else
            {
                var username = email.Split('@')[0];
                var usernameResult = Username.Create(username);
                var emailResult = Email.Create(email);

                if (usernameResult.IsFailure || emailResult.IsFailure)
                {
                    errors.Add(new BulkImportErrorDto(rowNumber, email, "Tên đăng nhập hoặc Email không đúng định dạng."));
                    continue;
                }

                var tempPassword = _temporaryPasswordGenerator.Generate();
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

            var employee = profileResult.Value;
            employee.SetJoinedDate(DateTime.UtcNow);

            await _employeeRepository.AddAsync(employee, cancellationToken);

            var memberResult = DepartmentMember.Create(
                dept.Id,
                employee.Id,
                DepartmentMemberRole.Member);

            if (memberResult.IsSuccess)
            {
                await _departmentMemberRepository.AddAsync(memberResult.Value, cancellationToken);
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

    private static (string FirstName, string LastName) SplitFullName(string fullName)
    {
        var parts = fullName
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 1)
            return (parts[0], parts[0]);

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\"')
            {
                inQuotes = !inQuotes;
            }
            else if ((c == ',' || c == ';') && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result;
    }
}
