using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.CreateRole;

public record CreateRoleCommand(string Code ,string Name, string Description ) : IRequest<Result<Guid>>;
