using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.ActivityTask.Queries.GetTaskActivities;

public sealed record GetTaskActivitiesQuery(
    Guid TaskId
) : IRequest<Result<IReadOnlyList<TaskActivityResponse>>>;