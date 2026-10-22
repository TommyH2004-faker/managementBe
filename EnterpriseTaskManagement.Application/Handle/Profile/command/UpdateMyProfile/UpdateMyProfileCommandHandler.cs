using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;

public sealed class UpdateMyProfileCommandHandler
    : IRequestHandler<UpdateMyProfileCommand, Result<MyProfileResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public UpdateMyProfileCommandHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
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

        // Username là tên đăng nhập nên KHÔNG cho đổi qua API này.
        // Giá trị request.Username (nếu client gửi lên) bị bỏ qua.
        var email = request.Email?.Trim() ?? string.Empty;
        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var lastName = request.LastName?.Trim() ?? string.Empty;
        var phoneNumber = request.PhoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.RequiredFieldsMissing);
        }

        if (!Enum.IsDefined(request.Gender))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.InvalidGender);
        }

        if (request.DateOfBirth is { } dateOfBirth &&
            dateOfBirth.Date > DateTime.UtcNow.Date)
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.InvalidDateOfBirth);
        }

        var user = await _userRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure<MyProfileResponse>(
                CommonErrors.NotFound);
        }

        // Luôn dùng username hiện tại trong DB.
        var username = user.Username.Value;

        // Lấy hồ sơ trước để có đúng EmployeeProfile.Id
        // khi kiểm tra email trùng.
        var employee =
            await _employeeProfileRepository.GetByUserIdWithDetailsAsync(
                userId,
                cancellationToken);

        // 1. Email phải duy nhất trong Users.
        if (await _userRepository.ExistsByEmailAsync(
                email,
                userId,
                cancellationToken))
        {
            return Result.Failure<MyProfileResponse>(
                ProfileErrors.EmailAlreadyExists);
        }

        // 2. Nếu có hồ sơ nhân viên, loại trừ chính hồ sơ đó
        // khi kiểm tra email trùng.
        if (employee is not null &&
            await _employeeProfileRepository.ExistsByEmailAsync(
                email,
                employee.Id,
                cancellationToken))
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

        var fullName = $"{firstName} {lastName}";

        // 4. Cập nhật User qua domain method (username giữ nguyên).
        var updateUserResult = user.Update(
            username,
            email,
            fullName,
            user.Status);

        if (updateUserResult.IsFailure)
        {
            return Result.Failure<MyProfileResponse>(
                updateUserResult.Error);
        }

        // 5. Cập nhật các thông tin cá nhân.
        var personalResult = user.UpdatePersonalDetails(
            firstName,
            lastName,
            request.Gender,
            request.DateOfBirth,
            phoneNumber);

        if (personalResult.IsFailure)
        {
            return Result.Failure<MyProfileResponse>(
                personalResult.Error);
        }

        // 6. Đồng bộ EmployeeProfile nếu tài khoản có hồ sơ.
        // EmployeeProfile đang được EF Core tracking.
        if (employee is not null)
        {
            var updateEmployeeResult = employee.UpdateDetails(
                employee.EmployeeCode,
                fullName,
                email);

            if (updateEmployeeResult.IsFailure)
            {
                return Result.Failure<MyProfileResponse>(
                    updateEmployeeResult.Error);
            }
        }

        // UserRepository có UpdateAsync để xử lý tracking
        // các value object của User.
        await _userRepository.UpdateAsync(
            user,
            cancellationToken);

        // Lưu cả User và EmployeeProfile trong cùng UnitOfWork.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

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