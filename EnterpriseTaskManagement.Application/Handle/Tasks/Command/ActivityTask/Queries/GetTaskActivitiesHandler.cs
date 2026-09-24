using EnterpriseTaskManagement.Application.DTOs;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.ActivityTask.Queries.GetTaskActivities;

public sealed class GetTaskActivitiesHandler
    : IRequestHandler<
        GetTaskActivitiesQuery,
        Result<IReadOnlyList<TaskActivityResponse>>>
{
    private readonly IActivityLogRepository _repository;

    public GetTaskActivitiesHandler(
        IActivityLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<TaskActivityResponse>>> Handle(
        GetTaskActivitiesQuery request,
        CancellationToken cancellationToken)
    {
        var activities =
            await _repository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var response = activities
            .Select(x => new TaskActivityResponse(
                x.Id,
                x.EmployeeId,
                x.ActivityType,
                x.EntityId,
                x.Title,
                x.Description,
                x.CorrelationId,
                x.CreatedAt))
            .ToList();

        return Result.Success<
            IReadOnlyList<TaskActivityResponse>>(
                response);
    }
}