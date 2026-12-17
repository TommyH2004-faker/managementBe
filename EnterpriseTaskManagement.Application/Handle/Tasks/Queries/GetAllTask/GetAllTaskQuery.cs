using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetAllTask;

[AuthorizePermission(PermissionConstants.Task.View)]
public record GetAllTasksQuery(
    int Page = 1,
    int PageSize = 12,
    string? Search = null,
    string? Status = null,
    Guid? ProjectId = null,
    Guid? AssigneeId = null,
    string SortBy = "createdAt",
    string SortDirection = "desc"
) : IRequest<Result<PagedList<TaskCard>>>;