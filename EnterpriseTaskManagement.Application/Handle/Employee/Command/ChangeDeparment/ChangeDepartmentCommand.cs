using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.ChangeDeparment;
public class ChangeDepartmentCommand : IRequest<Result>
    {
        public Guid UserId { get; set; }
        public Guid DepartmentId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }