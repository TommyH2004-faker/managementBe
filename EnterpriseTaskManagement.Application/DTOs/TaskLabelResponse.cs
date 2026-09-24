namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetTaskLabels;

public sealed record TaskLabelResponse(
    Guid Id,
    Guid TaskId,
    Guid LabelId,
    string Name,
    string Color,
    string Description,
    DateTime AssignedAt
);