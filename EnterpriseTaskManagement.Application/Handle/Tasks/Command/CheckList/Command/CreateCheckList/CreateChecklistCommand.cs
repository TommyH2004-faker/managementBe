using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
public sealed record CreateChecklistCommand(
    Guid TaskId,
    string Title
) : IRequest<Result<Guid>>;