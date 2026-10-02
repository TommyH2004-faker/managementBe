using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;

using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetAllTask;

public sealed class GetAllTasksQueryHandler
    : IRequestHandler<GetAllTasksQuery, Result<PagedList<TaskCard>>>
{
    private readonly ITaskItemRepository _taskItemRepository;

    public GetAllTasksQueryHandler(
        ITaskItemRepository taskItemRepository)
    {
        _taskItemRepository = taskItemRepository;
    }

    public async Task<Result<PagedList<TaskCard>>> Handle(
        GetAllTasksQuery request,
        CancellationToken cancellationToken)
    {
        // Validate pagination
        var page = request.Page < 1
            ? 1
            : request.Page;

        var pageSize = request.PageSize switch
        {
            < 1 => 12,
            > 100 => 100,
            _ => request.PageSize
        };

        var result = await _taskItemRepository.GetAllTasksAsync(
            page,
            pageSize,
            request.Search,
            request.Status,
            request.ProjectId,
            request.AssigneeId,
            request.SortBy,
            request.SortDirection,
            cancellationToken);

        return Result.Success(result);
    }
}