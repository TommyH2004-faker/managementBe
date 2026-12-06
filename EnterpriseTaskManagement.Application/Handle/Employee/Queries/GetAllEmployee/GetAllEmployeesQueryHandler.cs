using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;

public sealed class GetAllEmployeesQueryHandler
    : IRequestHandler<GetAllEmployeesQuery, Result<IReadOnlyList<EmployeeResponseDto>>>
{
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly ILogger<GetAllEmployeesQueryHandler> _logger;
    private readonly ICurrentUser? _currentUser;

    public GetAllEmployeesQueryHandler(
        IEmployeeProfileRepository employeeRepository,
        ILogger<GetAllEmployeesQueryHandler> logger,
        ICurrentUser? currentUser = null)
    {
        _employeeRepository = employeeRepository;
        _logger = logger;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<EmployeeResponseDto>>> Handle(
        GetAllEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var effectiveIncludeInactive =
                _currentUser is not null && !_currentUser.IsAdmin
                    ? false
                    : request.IncludeInactive;

            var employees = await _employeeRepository.GetAllAsync(
                request.Search,
                request.DepartmentId,
                request.PositionId,
                effectiveIncludeInactive,
                cancellationToken);

            return Result.Success(employees);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Error loading employees. Search={Search}, DepartmentId={DepartmentId}, PositionId={PositionId}, IncludeInactive={IncludeInactive}",
                request.Search,
                request.DepartmentId,
                request.PositionId,
                request.IncludeInactive);

            return Result.Failure<IReadOnlyList<EmployeeResponseDto>>(
                CommonErrors.InternalServerError);
        }
    }
}