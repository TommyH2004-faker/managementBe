using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;

public sealed class UpdateMyProfileCommandHandler
    : IRequestHandler<UpdateMyProfileCommand, Result<MyProfileResponse>>
{
    private static readonly Regex ValidPhoneRegex = new(
        @"^(0[35789]\d{8}|02\d{8,9}|\+84[35789]\d{8}|\+842\d{8,9})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IUserSessionRepository _userSessionRepository;

    public UpdateMyProfileCommandHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserSessionRepository userSessionRepository)
    {
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result<MyProfileResponse>> Handle(
        UpdateMyProfileCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId ||
            userId == Guid.Empty)
        {
            return Result.Failure<MyProfileResponse>(
                CommonErrors.Unauthorized);
        }

        var user = await _userRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure<MyProfileResponse>(
                CommonErrors.NotFound);
        }

        // Luôn giữ nguyên username đăng nhập hiện tại trong DB.
        var username = user.Username.Value;

        // Lấy hồ sơ nhân viên (nếu có) để đồng bộ cùng 1 transaction.
        var employee =
            await _employeeProfileRepository.GetByUserIdWithDetailsAsync(
                userId,
                cancellationToken);

        // Hỗ trợ cập nhật từng phần (chỉ sửa 1 trường cũng lưu được): trường không gửi sẽ giữ giá trị hiện tại.
        var email = request.Email is not null
            ? request.Email.Trim().ToLowerInvariant()
            : user.Email.Value.Trim().ToLowerInvariant();

        string resolvedFullName;
        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            resolvedFullName = request.FullName.Trim();
        }
        else if (request.FirstName is not null || request.LastName is not null)
        {
            var fn = request.FirstName is not null ? request.FirstName.Trim() : user.FirstName;
            var ln = request.LastName is not null ? request.LastName.Trim() : user.LastName;
            resolvedFullName = $"{fn} {ln}".Trim();
        }
        else
        {
            resolvedFullName = user.FullName.Trim();
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(resolvedFullName))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.RequiredFieldsMissing);
        }

        var validatedEmail = Email.Create(email);
        if (validatedEmail.IsFailure)
        {
            return Result.Failure<MyProfileResponse>(validatedEmail.Error);
        }
        email = validatedEmail.Value!.Value;
        var emailChanged = !string.Equals(
            user.Email.Value,
            email,
            StringComparison.OrdinalIgnoreCase);
        if (emailChanged &&
            !await _userRepository.HasVerifiedEmailAsync(
                user.Id,
                email,
                cancellationToken))
        {
            return Result.Failure<MyProfileResponse>(new Error(
                "User.EmailNotVerified",
                "Không thể đổi địa chỉ email sang địa chỉ chưa được xác minh.",
                ErrorType.Forbidden));
        }

        var nameParts = resolvedFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var firstName = nameParts[0];
        var lastName = nameParts.Length == 1
            ? string.Empty
            : string.Join(' ', nameParts.Skip(1));
        var fullName = string.IsNullOrWhiteSpace(lastName)
            ? firstName
            : $"{firstName} {lastName}";

        var gender = request.Gender ?? user.Gender;
        if (!Enum.IsDefined(gender))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.InvalidGender);
        }

        var dateOfBirth = request.ClearDateOfBirth
            ? null
            : (request.DateOfBirth ?? user.DateOfBirth);

        if (dateOfBirth is { } dob && dob.Date > DateTime.UtcNow.Date)
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.InvalidDateOfBirth);
        }

        string? phoneNumber;
        if (request.ClearPhoneNumber)
        {
            phoneNumber = null;
        }
        else if (request.PhoneNumber is not null)
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                phoneNumber = null;
            }
            else
            {
                var normalizedPhone = request.PhoneNumber
                    .Trim()
                    .Replace(" ", string.Empty)
                    .Replace("-", string.Empty)
                    .Replace(".", string.Empty);

                if (!ValidPhoneRegex.IsMatch(normalizedPhone))
                {
                    return Result.Failure<MyProfileResponse>(
                        ProfileErrors.InvalidPhoneFormat);
                }

                phoneNumber = normalizedPhone;
            }
        }
        else
        {
            phoneNumber = user.PhoneNumber;
        }

        // 1. Email phải duy nhất trong Users.
        if (await _userRepository.ExistsByEmailAsync(
                email,
                userId,
                cancellationToken))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.EmailAlreadyExists);
        }

        // 2. Email phải duy nhất trong EmployeeProfiles (loại trừ chính hồ sơ nhân viên của tài khoản này).
        var emailExistsInEmployees = employee is not null
            ? await _employeeProfileRepository.ExistsByEmailAsync(email, employee.Id, cancellationToken)
            : await _employeeProfileRepository.ExistsByEmailAsync(email, cancellationToken);

        if (emailExistsInEmployees)
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.EmployeeEmailAlreadyExists);
        }

        // 3. Kiểm tra số điện thoại nếu có nhập.
        if (!string.IsNullOrWhiteSpace(phoneNumber) &&
            await _userRepository.ExistsByPhoneNumberAsync(
                phoneNumber,
                userId,
                cancellationToken))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.PhoneAlreadyExists);
        }

        using var tx = await _unitOfWork.BeginTransactionScopeAsync(cancellationToken);
        try
        {
            // 4. Cập nhật User qua domain method (username giữ nguyên).
            var updateUserResult = user.Update(
                username,
                email,
                fullName,
                user.Status);

            if (updateUserResult.IsFailure)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result.Failure<MyProfileResponse>(
                    updateUserResult.Error);
            }

            if (emailChanged)
            {
                user.IsEmailVerified = true;
                user.EmailVerifiedAt = DateTime.UtcNow;
            }

            // 5. Cập nhật các thông tin cá nhân không liên quan đăng nhập / chức vụ phòng ban.
            var personalResult = user.UpdatePersonalDetails(
                firstName,
                lastName,
                gender,
                dateOfBirth,
                phoneNumber);

            if (personalResult.IsFailure)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result.Failure<MyProfileResponse>(
                    personalResult.Error);
            }

            // 6. Đồng bộ EmployeeProfile (Họ tên + Email) trong cùng 1 transaction.
            if (employee is not null)
            {
                var updateEmployeeResult = employee.UpdateDetails(
                    employee.EmployeeCode,
                    fullName,
                    email);

                if (updateEmployeeResult.IsFailure)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return Result.Failure<MyProfileResponse>(
                        updateEmployeeResult.Error);
                }
            }

            if (emailChanged)
            {
                await UserAccessRules.RevokeSessionsAsync(
                    _userSessionRepository,
                    user.Id,
                    "Account email changed",
                    cancellationToken);
            }

            await _userRepository.UpdateAsync(
                user,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var userDto = new UserProfileDto(
            Id: user.Id,
            Username: user.Username.Value,
            Email: user.Email.Value,
            FirstName: user.FirstName,
            LastName: user.LastName,
            FullName: user.FullName,
            AvatarUrl: user.AvatarUrl,
            PhoneNumber: user.PhoneNumber,
            Gender: (int)user.Gender,
            DateOfBirth: user.DateOfBirth);

        EmployeeProfileDto? employeeDto = employee is null
            ? null
            : new EmployeeProfileDto(
                UserId: employee.UserId,
                EmployeeCode: employee.EmployeeCode,
                FullName: employee.FullName,
                Email: employee.Email,
                DepartmentId: employee.DepartmentId,
                DepartmentName: employee.Department?.Name,
                PositionId: employee.PositionId,
                PositionName: employee.Position?.Name,
                JoinedDate: employee.JoinedDate,
                IsActive: employee.IsActive);

        return Result.Success(
            new MyProfileResponse(userDto, employeeDto));
    }
}