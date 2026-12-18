using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;
namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;
public class GetPositionByCodeQueryHandler : IRequestHandler<GetPositionByCodeQuery, Result<PositionResponseDto>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly ILogger<GetPositionByCodeQueryHandler> _logger;
 
        public GetPositionByCodeQueryHandler(
            IPositionRepository positionRepository,
            ILogger<GetPositionByCodeQueryHandler> logger)
        {
            _positionRepository = positionRepository;
            _logger = logger;
        }
 
        public async Task<Result<PositionResponseDto>> Handle(
            GetPositionByCodeQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var position = await _positionRepository.GetByCodeAsync(request.Code, cancellationToken);
                if (position == null)
                {
                    _logger.LogWarning($"Position with code '{request.Code}' not found");
                    return Result.Failure<PositionResponseDto>(
                        PositionErrors.NotFound);
                }
 
                var employeeCount = await _positionRepository.GetEmployeeCountAsync(position.Id, cancellationToken);
 
                var dto = new PositionResponseDto
                {
                    Id = position.Id,
                    Code = position.Code,
                    Name = position.Name,
                    Description = position.Description,
        
                    IsActive = position.IsActive,
                    DepartmentId = position.DepartmentId,
                    DepartmentName = position.Department?.Name,
                    EmployeeCount = employeeCount,
                    CreatedDate = position.CreatedAt
                };
 
                return Result.Success(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving position by code: {ex.Message}");
                return Result.Failure<PositionResponseDto>(CommonErrors.InternalServerError);
            }
        }
    }