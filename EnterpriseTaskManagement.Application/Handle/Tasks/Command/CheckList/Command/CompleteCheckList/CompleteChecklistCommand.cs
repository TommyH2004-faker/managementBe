using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;

public sealed record CompleteChecklistCommand(
    Guid Id
) : IRequest<Result>;