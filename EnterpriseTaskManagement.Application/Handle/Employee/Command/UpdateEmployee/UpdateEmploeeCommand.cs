using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using System.Text.Json.Serialization;
using EnterpriseTaskManagement.Application.Common.Authorization;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
[AuthorizePermission(PermissionConstants.Employee.Update)]
public sealed class UpdateEmployeeCommand : IRequest<Result>
{
    [JsonIgnore]
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public Guid PositionId { get; set; }
    public DateTime? JoinedDate { get; set; }
    public bool? IsActive { get; set; }
}