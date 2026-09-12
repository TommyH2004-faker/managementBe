using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.ChangePosition;
 public class ChangePositionCommand : IRequest<Result>
    {
        public Guid UserId { get; set; }
        public Guid PositionId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }