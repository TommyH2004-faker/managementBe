using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;
namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
public class DeactivatePositionCommandHandler : IRequestHandler<DeactivatePositionCommand, Result>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditTrail _audit;
        private readonly ILogger<DeactivatePositionCommandHandler> _logger;
 
        public DeactivatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            IAuditTrail audit,
            ILogger<DeactivatePositionCommandHandler> logger)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _audit = audit;
        }
 
        public async Task<Result> Handle(DeactivatePositionCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
                if (position == null)
                {
                    _logger.LogWarning($"Position with ID '{request.Id}' not found");
                    return Result.Failure(
                        PositionErrors.NotFound);
                }
 
                // Kiểm tra có nhân viên nào còn dùng chức vụ này không
                var employeeCount = await _positionRepository.GetEmployeeCountAsync(request.Id, cancellationToken);
                if (employeeCount > 0)
                {
                    _logger.LogWarning($"Cannot deactivate position with {employeeCount} employees");
                    return Result.Failure(
                        PositionErrors.HasEmployees);
                }
 
                var deactivateResult = position.Deactivate();
                if (deactivateResult.IsFailure)
                    return deactivateResult;
                await _audit.RecordAsync(
                AuditModule.HRM, AuditEntityType.Position, position.Id, AuditAction.ChangeStatus,
                $"Vô hiệu hoá chức vụ '{position.Name}'.",
                new { IsActive = true }, new { IsActive = false },
                cancellationToken: cancellationToken);
                _positionRepository.Update(position);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
 
                _logger.LogInformation($"Position '{position.Name}' deactivated successfully");
 
                return Result.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error deactivating position: {ex.Message}");
                return Result.Failure(CommonErrors.InternalServerError);
            }
        }
    }