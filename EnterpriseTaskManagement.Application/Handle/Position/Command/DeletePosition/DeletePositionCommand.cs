using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeletePosition;
public record DeletePositionCommand(Guid Id) : IRequest<Result>;