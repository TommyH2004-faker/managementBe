using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.Queries.GetMyProfile;
public sealed class GetMyProfileQueryHandler
    : IRequestHandler<GetMyProfileQuery, Result<MyProfileResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly ICurrentUser _currentUser;

    public GetMyProfileQueryHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        ICurrentUser currentUser)
    {
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<MyProfileResponse>> Handle(
        GetMyProfileQuery request,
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

        var employee =
            await _employeeProfileRepository.GetByUserIdWithDetailsAsync(
                userId,
                cancellationToken);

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