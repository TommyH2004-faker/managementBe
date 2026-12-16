using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.CheckAvailability;

public sealed record CheckRegistrationAvailabilityQuery(
    string? Username,
    string? Email)
    : IRequest<Result<CheckRegistrationAvailabilityResponse>>;

public sealed record CheckRegistrationAvailabilityResponse(
    bool UsernameAvailable,
    string? UsernameMessage,
    bool EmailAvailable,
    string? EmailMessage);

public sealed class CheckRegistrationAvailabilityQueryHandler
    : IRequestHandler<CheckRegistrationAvailabilityQuery, Result<CheckRegistrationAvailabilityResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository? _employeeRepository;

    public CheckRegistrationAvailabilityQueryHandler(
        IUserRepository userRepository,
        IEmployeeProfileRepository? employeeRepository = null)
    {
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<Result<CheckRegistrationAvailabilityResponse>> Handle(
        CheckRegistrationAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        var usernameAvailable = true;
        string? usernameMessage = null;

        if (!string.IsNullOrWhiteSpace(request.Username))
        {
            var usernameResult = Username.Create(request.Username);
            if (usernameResult.IsFailure)
            {
                usernameAvailable = false;
                usernameMessage = usernameResult.Error.Description;
            }
            else if (await _userRepository.ExistsByUsernameAsync(
                         usernameResult.Value.Value,
                         cancellationToken: cancellationToken))
            {
                usernameAvailable = false;
                usernameMessage = "Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác.";
            }
        }

        var emailAvailable = true;
        string? emailMessage = null;

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var emailResult = Email.Create(request.Email);
            if (emailResult.IsFailure)
            {
                emailAvailable = false;
                emailMessage = emailResult.Error.Description;
            }
            else if (await _userRepository.ExistsByEmailAsync(
                         emailResult.Value.Value,
                         cancellationToken: cancellationToken)
                     || (_employeeRepository is not null &&
                         await _employeeRepository.ExistsByEmailAsync(
                             emailResult.Value.Value,
                             cancellationToken)))
            {
                emailAvailable = false;
                emailMessage = "Địa chỉ email này đã được đăng ký trong hệ thống. Vui lòng dùng email khác hoặc đăng nhập.";
            }
        }

        return Result.Success(new CheckRegistrationAvailabilityResponse(
            usernameAvailable,
            usernameMessage,
            emailAvailable,
            emailMessage));
    }
}
