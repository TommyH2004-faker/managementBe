using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeletePosition;
public class DeletePositionHandle : IRequestHandler<DeletePositionCommand, Result>
{
    private readonly IPositionRepository _positionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DeletePositionHandle> _logger;

    public DeletePositionHandle(
        IPositionRepository positionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        ILogger<DeletePositionHandle> logger)
    {
        _positionRepository = positionRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _audit = audit;
    }



    public async Task<Result> Handle(DeletePositionCommand request, CancellationToken cancellationToken)
    {
       var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (position == null)
        {
            _logger.LogWarning($"Position with ID '{request.Id}' not found");
            return Result.Failure(PositionErrors.NotFound);
        }

        var employeeCount = await _positionRepository.GetEmployeeCountAsync(request.Id, cancellationToken);
        if (employeeCount > 0)
        {
            _logger.LogWarning($"Cannot delete position '{position.Name}' because it has {employeeCount} associated employees");
            return Result.Failure(PositionErrors.HasAssociatedEmployees);
        }

        await _audit.RecordAsync(
        AuditModule.HRM, AuditEntityType.Position, position.Id, AuditAction.Delete,
        $"Xoá chức vụ '{position.Name}' (mã: {position.Code}).",
        oldValues: new { position.Id, position.Code, position.Name },
        cancellationToken: cancellationToken);
        _positionRepository.Delete(position);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation($"Position '{position.Name}' deleted successfully");

        return Result.Success();
          
    }
}