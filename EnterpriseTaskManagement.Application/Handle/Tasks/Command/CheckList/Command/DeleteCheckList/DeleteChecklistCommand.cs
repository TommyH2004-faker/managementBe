using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;
public sealed record DeleteChecklistCommand(
    Guid Id
) : IRequest<Result>;