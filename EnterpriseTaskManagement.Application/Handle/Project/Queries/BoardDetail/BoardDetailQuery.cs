using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

using BoardDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.BoardDetail;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardDetail;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record BoardDetailQuery(
    Guid ProjectId,
    Guid BoardId) : IRequest<Result<BoardDetailResponse>>;
