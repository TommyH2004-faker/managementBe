using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPagedEmployees;

[AuthorizePermission(PermissionConstants.Employee.View)]
public sealed record GetPagedEmployeesQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    Guid? DepartmentId = null,
    Guid? PositionId = null,
    bool IncludeInactive = false
) : IRequest<Result<PagedList<EmployeeResponseDto>>>;

public sealed class GetPagedEmployeesQueryHandler
    : IRequestHandler<GetPagedEmployeesQuery, Result<PagedList<EmployeeResponseDto>>>
{
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly ILogger<GetPagedEmployeesQueryHandler> _logger;
    private readonly ICurrentUser? _currentUser;

    public GetPagedEmployeesQueryHandler(
        IEmployeeProfileRepository employeeRepository,
        ILogger<GetPagedEmployeesQueryHandler> logger,
        ICurrentUser? currentUser = null)
    {
        _employeeRepository = employeeRepository;
        _logger = logger;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<EmployeeResponseDto>>> Handle(
        GetPagedEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var page = Math.Max(1, request.PageNumber);
            var size = Math.Clamp(request.PageSize, 1, 200);

            var effectiveDepartmentId = request.DepartmentId;
            var effectiveIncludeInactive = request.IncludeInactive;

            // Phân quyền theo phòng ban: Role Employee (không phải Admin) chỉ được xem danh sách nhân viên active thuộc đúng phòng ban của mình
            if (_currentUser is not null && !_currentUser.IsAdmin)
            {
                if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
                {
                    return Result.Failure<PagedList<EmployeeResponseDto>>(CommonErrors.Unauthorized);
                }

                var viewerProfile = await _employeeRepository.GetByUserIdAsync(
                    _currentUser.UserId.Value,
                    cancellationToken);

                if (viewerProfile is null || !viewerProfile.IsActive || viewerProfile.DepartmentId == Guid.Empty)
                {
                    return Result.Success(PagedList<EmployeeResponseDto>.Create(
                        new List<EmployeeResponseDto>(),
                        page,
                        size,
                        0));
                }

                effectiveDepartmentId = viewerProfile.DepartmentId;
                effectiveIncludeInactive = false;
            }

            var allFiltered = await _employeeRepository.GetAllAsync(
                request.Search,
                effectiveDepartmentId,
                request.PositionId,
                effectiveIncludeInactive,
                cancellationToken);

            var totalCount = allFiltered.Count;
            var items = allFiltered
                .Skip((page - 1) * size)
                .Take(size)
                .ToList();

            return Result.Success(PagedList<EmployeeResponseDto>.Create(
                items,
                page,
                size,
                totalCount));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading paged employees.");
            return Result.Failure<PagedList<EmployeeResponseDto>>(CommonErrors.InternalServerError);
        }
    }
}
