using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
 public class UpdatePositionCommandHandler : IRequestHandler<UpdatePositionCommand, Result>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditTrail _audit;
        private readonly ILogger<UpdatePositionCommandHandler> _logger;
        private readonly IDepartmentRepository? _departmentRepository;

        public UpdatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            IAuditTrail audit,
            ILogger<UpdatePositionCommandHandler> logger,
            IDepartmentRepository? departmentRepository = null)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _audit = audit;
            _departmentRepository = departmentRepository;
        }
 
        public async Task<Result> Handle(UpdatePositionCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Lấy Position từ repository
                var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
                if (position == null)
                {
                    _logger.LogWarning($"Position with ID '{request.Id}' not found");
                    return Result.Failure(PositionErrors.NotFound);
                }
                if (!string.Equals(position.Name.Trim(), (request.Name ?? string.Empty).Trim(), StringComparison.Ordinal))
                {
                    _logger.LogWarning("Attempted to rename locked Position '{PositionId}' from '{OldName}' to '{NewName}'",
                        position.Id, position.Name, request.Name);
                    return Result.Failure(new Error(
                        "Position.NameLocked",
                        "Tên chức vụ được khóa cứng, không thể chỉnh sửa vì gắn với nghiệp vụ phân quyền và quản lý phòng ban.",
                        ErrorType.Validation));
                }

                Guid? normalizedDeptId = request.DepartmentId.HasValue && request.DepartmentId.Value != Guid.Empty
                    ? request.DepartmentId.Value
                    : null;

                if (normalizedDeptId.HasValue && _departmentRepository is not null)
                {
                    var dept = await _departmentRepository.GetByIdAsync(normalizedDeptId.Value, cancellationToken);
                    if (dept is null || !dept.IsActive)
                    {
                        return Result.Failure(DepartmentError.NotFound);
                    }
                }

                var oldValues = new { position.Code, position.Name, position.Description, position.DepartmentId, position.IsActive };
                // Cập nhật Position aggregate (giữ nguyên tên chức vụ)
                var updateResult = position.Update(
                    position.Name,
                    request.Code,
                    request.Description,
                    request.IsActive,
                    normalizedDeptId);
 
                if (updateResult.IsFailure)
                    return updateResult;
                await _audit.RecordAsync(
                AuditModule.HRM, AuditEntityType.Position, position.Id, AuditAction.Update,
                $"Cập nhật chức vụ '{position.Name}'.",
                oldValues,
                new { position.Code, position.Name, position.Description, position.IsActive },
                cancellationToken: cancellationToken);
                // Lưu thay đổi
                _positionRepository.Update(position);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
 
                _logger.LogInformation($"Position '{position.Name}' updated successfully");
 
                return Result.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error updating position: {ex.Message}");
                return Result.Failure(CommonErrors.InternalServerError);
            }
        }
    }