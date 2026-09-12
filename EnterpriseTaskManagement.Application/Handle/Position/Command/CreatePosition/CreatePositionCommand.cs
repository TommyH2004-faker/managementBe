namespace EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
    using MediatR;
    using EnterpriseTaskManagement.Domain.Common.Results;
 
    /// <summary>
    /// Command: Tạo chức vụ mới
    /// </summary>
    public class CreatePositionCommand : IRequest<Result<Guid>>
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string Description { get; set; } = string.Empty;
        public bool ? IsActive { get; set; } = true;
    
    }