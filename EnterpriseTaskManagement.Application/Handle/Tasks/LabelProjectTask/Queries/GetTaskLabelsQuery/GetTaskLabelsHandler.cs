
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetTaskLabels;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Queries.GetTaskLabelsQuery;

public sealed class GetTaskLabelsHandler
    : IRequestHandler<
        GetTaskLabelsQuery,
        Result<IReadOnlyList<TaskLabelResponse>>>
{
    private readonly ITaskLabelRepository _taskLabelRepository;
    private readonly ILabelRepository _labelRepository;

    public GetTaskLabelsHandler(
        ITaskLabelRepository taskLabelRepository,
        ILabelRepository labelRepository)
    {
        _taskLabelRepository = taskLabelRepository;
        _labelRepository = labelRepository;
    }

    public async Task<Result<IReadOnlyList<TaskLabelResponse>>> Handle(
        GetTaskLabelsQuery request,
        CancellationToken cancellationToken)
    {
        var taskLabels =
            await _taskLabelRepository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var result = new List<TaskLabelResponse>();

        foreach (var taskLabel in taskLabels)
        {
            var label =
                await _labelRepository.GetByIdAsync(
                    taskLabel.LabelId,
                    cancellationToken);

            if (label is null || !label.IsActive)
                continue;

            result.Add(
                new TaskLabelResponse(
                    taskLabel.Id,
                    taskLabel.TaskId,
                    taskLabel.LabelId,
                    label.Name,
                    label.Color,
                    label.Description,
                    taskLabel.AssignedAt));
        }

        return Result.Success<
            IReadOnlyList<TaskLabelResponse>>(result);
    }
}