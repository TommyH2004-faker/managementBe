using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectBoards;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record ProjectBoardsQuery(Guid ProjectId) : IRequest<Result<IReadOnlyList<BoardSummary>>>;
