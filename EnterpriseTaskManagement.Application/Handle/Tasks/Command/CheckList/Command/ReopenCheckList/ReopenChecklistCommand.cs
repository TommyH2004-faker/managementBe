using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.ReopenCheckList;

public sealed record ReopenChecklistCommand(
    Guid Id
) : IRequest<Result>;