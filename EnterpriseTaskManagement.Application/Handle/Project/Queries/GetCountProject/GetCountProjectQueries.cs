using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetCountProject;

[AuthorizePermission(PermissionConstants.Project.View)]
public sealed record GetProjectCountQuery
    : IRequest<Result<int>>;