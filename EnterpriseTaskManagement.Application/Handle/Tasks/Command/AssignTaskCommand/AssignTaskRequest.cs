namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
public sealed record AssignTaskRequest(
    IReadOnlyCollection<Guid> EmployeeIds
);