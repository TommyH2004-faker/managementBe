using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;

/// <summary>
/// Command: Tạo chức vụ mới
/// </summary>
[AuthorizePermission(PermissionConstants.Position.Create)]
public class CreatePositionCommand : IRequest<Result<Guid>>
{
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
    public Guid? DepartmentId { get; set; }
}
