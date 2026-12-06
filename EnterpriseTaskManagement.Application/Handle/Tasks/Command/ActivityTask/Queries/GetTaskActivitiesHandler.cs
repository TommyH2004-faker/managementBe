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
    private readonly IEmployeeProfileRepository? _employeeRepository;
    private readonly IUserRepository? _userRepository;

    public GetTaskActivitiesHandler(
        IActivityLogRepository repository,
        IEmployeeProfileRepository? employeeRepository = null,
        IUserRepository? userRepository = null)
    {
        _repository = repository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
    }

    public async Task<Result<IReadOnlyList<TaskActivityResponse>>> Handle(
        GetTaskActivitiesQuery request,
        CancellationToken cancellationToken)
    {
        var activities =
            await _repository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var actorNames = new Dictionary<Guid, string>();
        if (_employeeRepository is not null || _userRepository is not null)
        {
            foreach (var actorUserId in activities.Select(x => x.ActorUserId).Where(id => id != Guid.Empty).Distinct())
            {
                string? name = null;
                if (_employeeRepository is not null)
                {
                    var emp = await _employeeRepository.GetByUserIdAsync(actorUserId, cancellationToken);
                    if (emp is not null && !string.IsNullOrWhiteSpace(emp.FullName))
                        name = emp.FullName;
                }

                if (string.IsNullOrWhiteSpace(name) && _userRepository is not null)
                {
                    var user = await _userRepository.GetByIdAsync(actorUserId, cancellationToken);
                    if (user is not null)
                        name = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.Username?.Value;
                }

                if (!string.IsNullOrWhiteSpace(name))
                    actorNames[actorUserId] = name;
            }
        }

        var response = activities
            .Select(x => new TaskActivityResponse(
                x.Id,
                x.EmployeeId,
                x.ActivityType,
                x.EntityId,
                x.Title,
                x.Description,
                x.CorrelationId,
                x.CreatedAt,
                actorNames.TryGetValue(x.ActorUserId, out var actorName) ? actorName : null))
            .ToList();

        return Result.Success<
            IReadOnlyList<TaskActivityResponse>>(
                response);
    }
}