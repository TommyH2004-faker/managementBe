using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.InviteUser;

[AuthorizePermission(PermissionConstants.User.Create)]
public class InviteUserCommand : IRequest<Result<Guid>>
    {
        public string Email { get; set; } = default!;
        public string FirstName { get; set; } = default!;
        public string LastName { get; set; } = default!;
        public string EmployeeCode { get; set; } = default!;
        public Guid DepartmentId { get; set; }
        public Guid PositionId { get; set; }
        public DateTime? JoinedDate { get; set; }
    }
