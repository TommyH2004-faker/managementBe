using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;
namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;
public class GetPositionByIdQueryHandler : IRequestHandler<GetPositionByIdQuery, Result<PositionResponseDto>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly ILogger<GetPositionByIdQueryHandler> _logger;
 
        public GetPositionByIdQueryHandler(
            IPositionRepository positionRepository,
            ILogger<GetPositionByIdQueryHandler> logger)
        {
            _positionRepository = positionRepository;
            _logger = logger;
        }
 
        public async Task<Result<PositionResponseDto>> Handle(
            GetPositionByIdQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
                if (position == null)
                {
                    _logger.LogWarning($"Position with ID '{request.Id}' not found");
                    return Result.Failure<PositionResponseDto>(
                        PositionErrors.NotFound);
                }
 
                var employeeCount = await _positionRepository.GetEmployeeCountAsync(request.Id, cancellationToken);
 
                var dto = new PositionResponseDto
                {
                    Id = position.Id,
                    Code = position.Code,
                    Name = position.Name,
                    Description = position.Description,
                    DepartmentId = position.DepartmentId,
                    DepartmentName = position.Department?.Name,
                    IsActive = position.IsActive,
                    EmployeeCount = employeeCount,
                    CreatedDate = position.CreatedAt
                };
 
                _logger.LogInformation($"Retrieved position '{position.Name}'");
 
                return Result.Success(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving position: {ex.Message}");
                return Result.Failure<PositionResponseDto>(CommonErrors.InternalServerError);
            }
        }
    }