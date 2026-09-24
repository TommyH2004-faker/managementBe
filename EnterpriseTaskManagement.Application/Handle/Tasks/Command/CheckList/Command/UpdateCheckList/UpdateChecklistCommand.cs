using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;

public sealed record UpdateChecklistCommand(
    Guid Id,
    string Title
) : IRequest<Result>;