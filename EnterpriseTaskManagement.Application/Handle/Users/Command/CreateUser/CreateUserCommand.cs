using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;

public record CreateUserCommand(
    string Username,
    string Email,
    string Password,
    string FirstName,
    string LastName,
    Gender Gender) : IRequest<Result<Guid>>;
