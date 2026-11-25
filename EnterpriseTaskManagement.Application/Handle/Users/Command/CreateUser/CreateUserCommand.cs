using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;

[AuthorizePermission(PermissionConstants.User.Create)]
public record CreateUserCommand(
    string Username,
    string Email,
    string Password,
    string FirstName,
    string LastName,
    Gender Gender) : IRequest<Result<Guid>>;
