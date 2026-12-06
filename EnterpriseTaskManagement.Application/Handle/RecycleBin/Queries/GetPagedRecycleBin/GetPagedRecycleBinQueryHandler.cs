using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Queries.GetPagedRecycleBin;

public sealed record RecycleBinPagedResponseDto(
    int TotalDeletedProjects,
    int TotalDeletedTasks,
    PagedList<DeletedProjectDto>? ProjectsPage,
    PagedList<DeletedTaskDto>? TasksPage
);

public sealed record GetPagedRecycleBinQuery(
    string Tab = "projects",
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null
) : IRequest<Result<RecycleBinPagedResponseDto>>;

public sealed class GetPagedRecycleBinQueryHandler
    : IRequestHandler<GetPagedRecycleBinQuery, Result<RecycleBinPagedResponseDto>>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;

    public GetPagedRecycleBinQueryHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<RecycleBinPagedResponseDto>> Handle(
        GetPagedRecycleBinQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<RecycleBinPagedResponseDto>(CommonErrors.Unauthorized);

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 200);
        var tab = (request.Tab ?? "projects").Trim().ToLowerInvariant();
        var keyword = (request.Search ?? string.Empty).Trim().ToLowerInvariant();

        var summary = await _recycleBinRepository.GetDeletedItemsAsync(
            currentUserId.Value,
            _currentUser.IsAdmin,
            cancellationToken);

        var filteredProjects = string.IsNullOrWhiteSpace(keyword)
            ? summary.Projects.ToList()
            : summary.Projects
                .Where(p =>
                    p.Name.ToLowerInvariant().Contains(keyword) ||
                    p.Code.ToLowerInvariant().Contains(keyword))
                .ToList();

        var filteredTasks = string.IsNullOrWhiteSpace(keyword)
            ? summary.Tasks.ToList()
            : summary.Tasks
                .Where(t =>
                    t.Title.ToLowerInvariant().Contains(keyword) ||
                    t.ProjectName.ToLowerInvariant().Contains(keyword))
                .ToList();

        if (tab == "tasks")
        {
            var slice = filteredTasks.Skip((page - 1) * size).Take(size).ToList();
            return Result.Success(new RecycleBinPagedResponseDto(
                TotalDeletedProjects: filteredProjects.Count,
                TotalDeletedTasks: filteredTasks.Count,
                ProjectsPage: null,
                TasksPage: PagedList<DeletedTaskDto>.Create(slice, page, size, filteredTasks.Count)));
        }
        else
        {
            var slice = filteredProjects.Skip((page - 1) * size).Take(size).ToList();
            return Result.Success(new RecycleBinPagedResponseDto(
                TotalDeletedProjects: filteredProjects.Count,
                TotalDeletedTasks: filteredTasks.Count,
                ProjectsPage: PagedList<DeletedProjectDto>.Create(slice, page, size, filteredProjects.Count),
                TasksPage: null));
        }
    }
}
