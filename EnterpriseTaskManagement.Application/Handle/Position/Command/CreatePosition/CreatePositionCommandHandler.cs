using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
 public class CreatePositionCommandHandler : IRequestHandler<CreatePositionCommand, Result<Guid>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditTrail _audit;
        private readonly ILogger<CreatePositionCommandHandler> _logger;
        private readonly IDepartmentRepository? _departmentRepository;

        public CreatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            IAuditTrail audit,
            ILogger<CreatePositionCommandHandler> logger,
            IDepartmentRepository? departmentRepository = null)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _audit = audit;
            _departmentRepository = departmentRepository;
        }

        public async Task<Result<Guid>> Handle(CreatePositionCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Kiểm tra Code đã tồn tại
                var codeExists = await _positionRepository.CodeExistsAsync(request.Code, cancellationToken: cancellationToken);
                if (codeExists)
                {
                    _logger.LogWarning($"Position code '{request.Code}' already exists");
                    return Result.Failure<Guid>(PositionErrors.CodeAlreadyExists);
                }

                Guid? normalizedDeptId = request.DepartmentId.HasValue && request.DepartmentId.Value != Guid.Empty
                    ? request.DepartmentId.Value
                    : null;

                if (normalizedDeptId.HasValue && _departmentRepository is not null)
                {
                    var dept = await _departmentRepository.GetByIdAsync(normalizedDeptId.Value, cancellationToken);
                    if (dept is null || !dept.IsActive)
                    {
                        return Result.Failure<Guid>(DepartmentError.NotFound);
                    }
                }

                // Tạo Position aggregate
                var positionResult = Domain.Entities.Organization.Position.Create(
                    request.Code,
                    request.Name,
                    request.Description,
                    normalizedDeptId);
 
                if (positionResult.IsFailure)
                    return Result.Failure<Guid>(positionResult.Error);
 
                var position = positionResult.Value;
 
                // Lưu vào repository
                _positionRepository.Add(position);
                await _audit.RecordAsync(
                AuditModule.HRM, AuditEntityType.Position, position.Id, AuditAction.Create,
                $"Tạo chức vụ '{position.Name}' (mã: {position.Code}).",
                newValues: new { position.Id, position.Code, position.Name, position.Description },
                cancellationToken: cancellationToken);
                // Commit transaction
                await _unitOfWork.SaveChangesAsync(cancellationToken);
 
                _logger.LogInformation($"Position '{position.Name}' created successfully with ID: {position.Id}");
 
                return Result.Success(position.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error creating position: {ex.Message}");
                return Result.Failure<Guid>(CommonErrors.InternalServerError);
            }
        }
    }