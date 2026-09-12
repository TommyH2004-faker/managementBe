using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
 public class CreatePositionCommandHandler : IRequestHandler<CreatePositionCommand, Result<Guid>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CreatePositionCommandHandler> _logger;
 
        public CreatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            ILogger<CreatePositionCommandHandler> logger)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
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
 
                // Tạo Position aggregate
                var positionResult = Domain.Entities.Organization.Position.Create(
                    request.Code,
                    request.Name,
                    request.Description,
                    request.IsActive ?? true);
 
                if (positionResult.IsFailure)
                    return Result.Failure<Guid>(positionResult.Error);
 
                var position = positionResult.Value;
 
                // Lưu vào repository
                _positionRepository.Add(position);
 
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