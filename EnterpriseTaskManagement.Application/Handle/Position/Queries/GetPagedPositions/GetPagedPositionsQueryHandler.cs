using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPagedPositions;

[AuthorizePermission(PermissionConstants.Position.View)]
public sealed record GetPagedPositionsQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    bool? IsActive = null,
    bool IncludeInactive = true
) : IRequest<Result<PagedList<PositionResponseDto>>>;

public sealed class GetPagedPositionsQueryHandler
    : IRequestHandler<GetPagedPositionsQuery, Result<PagedList<PositionResponseDto>>>
{
    private readonly IPositionRepository _positionRepository;
    private readonly ILogger<GetPagedPositionsQueryHandler> _logger;

    public GetPagedPositionsQueryHandler(
        IPositionRepository positionRepository,
        ILogger<GetPagedPositionsQueryHandler> logger)
    {
        _positionRepository = positionRepository;
        _logger = logger;
    }

    public async Task<Result<PagedList<PositionResponseDto>>> Handle(
        GetPagedPositionsQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var page = Math.Max(1, request.PageNumber);
            var size = Math.Clamp(request.PageSize, 1, 200);

            var positions = await _positionRepository.GetAllAsync(
                request.IncludeInactive,
                cancellationToken);

            IEnumerable<Domain.Entities.Organization.Position> filtered = positions;

            if (request.IsActive.HasValue)
            {
                filtered = filtered.Where(p => p.IsActive == request.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var q = request.Search.Trim().ToLowerInvariant();
                filtered = filtered.Where(p =>
                    (p.Name != null && p.Name.ToLowerInvariant().Contains(q)) ||
                    (p.Code != null && p.Code.ToLowerInvariant().Contains(q)) ||
                    (p.Description != null && p.Description.ToLowerInvariant().Contains(q)));
            }

            var ordered = filtered.OrderBy(p => p.Name).ToList();
            var totalCount = ordered.Count;
            var pageSlice = ordered
                .Skip((page - 1) * size)
                .Take(size)
                .ToList();

            var dtos = new List<PositionResponseDto>(pageSlice.Count);
            foreach (var p in pageSlice)
            {
                var empCount = await _positionRepository.GetEmployeeCountAsync(p.Id, cancellationToken);
                dtos.Add(new PositionResponseDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    Description = p.Description,
                    DepartmentId = p.DepartmentId,
                    DepartmentName = p.Department?.Name,
                    IsActive = p.IsActive,
                    CreatedDate = p.CreatedAt,
                    EmployeeCount = empCount
                });
            }

            return Result.Success(PagedList<PositionResponseDto>.Create(
                dtos,
                page,
                size,
                totalCount));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading paged positions.");
            return Result.Failure<PagedList<PositionResponseDto>>(CommonErrors.InternalServerError);
        }
    }
}
