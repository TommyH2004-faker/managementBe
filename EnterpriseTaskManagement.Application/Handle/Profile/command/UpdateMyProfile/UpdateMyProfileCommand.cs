
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;

public sealed record UpdateMyProfileCommand(
    string? Username = null,
    string? Email = null,
    string? FirstName = null,
    string? LastName = null,
    Gender? Gender = null,
    DateTime? DateOfBirth = null,
    string? PhoneNumber = null,
    string? FullName = null,
    bool ClearDateOfBirth = false,
    bool ClearPhoneNumber = false
) : IRequest<Result<MyProfileResponse>>;