
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;
public sealed record UpdateMyProfileCommand(
    string Username,
    string Email,
    string FirstName,
    string LastName,
    Gender Gender,
    DateTime? DateOfBirth,
    string? PhoneNumber
) : IRequest<Result<MyProfileResponse>>;