using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
 public class UpdatePositionCommand : IRequest<Result>
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }