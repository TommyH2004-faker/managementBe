using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
/// <summary>
/// Command: Vô hiệu hóa chức vụ
/// </summary>
public class DeactivatePositionCommand : IRequest<Result>
    {
        public Guid Id { get; set; }
    }