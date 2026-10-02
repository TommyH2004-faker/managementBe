using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;
public record DeleteTaskCommand(
    Guid TaskId
) : IRequest<Result>;