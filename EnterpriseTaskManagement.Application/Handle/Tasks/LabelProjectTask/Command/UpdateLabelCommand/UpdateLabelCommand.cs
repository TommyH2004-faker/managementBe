using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.UpdateLabelCommand;
public sealed record UpdateLabelCommand(
    Guid Id,
    string Name,
    string Color,
    string? Description
) : IRequest<Result>;