using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
 public class UpdatePositionCommandHandler : IRequestHandler<UpdatePositionCommand, Result>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UpdatePositionCommandHandler> _logger;
 
        public UpdatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            ILogger<UpdatePositionCommandHandler> logger)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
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
 
                // Cập nhật Position aggregate
                var updateResult = position.Update(
                    request.Name,
                    request.Code,
                    request.Description,
                    request.IsActive);
 
                if (updateResult.IsFailure)
                    return updateResult;
 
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