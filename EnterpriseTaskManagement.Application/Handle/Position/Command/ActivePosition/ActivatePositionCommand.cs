using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;
 public class ActivatePositionCommand : IRequest<Result>
    {
        public Guid Id { get; set; }
    }