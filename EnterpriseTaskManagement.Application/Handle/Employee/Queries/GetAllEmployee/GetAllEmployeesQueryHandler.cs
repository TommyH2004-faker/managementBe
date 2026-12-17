using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Department;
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
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;

    public GetAllEmployeesQueryHandler(
        IEmployeeProfileRepository employeeRepository,
        ILogger<GetAllEmployeesQueryHandler> logger,
        ICurrentUser currentUser,
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository)
    {
        _employeeRepository = employeeRepository;
        _logger = logger;
        _currentUser = currentUser;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
    }

    public async Task<Result<IReadOnlyList<EmployeeResponseDto>>> Handle(
        GetAllEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
                _currentUser,
                _userRepository,
                _departmentRepository,
                _departmentMemberRepository,
                _employeeRepository,
                cancellationToken,
                allowUpdatePermissionAsFullAccess: false);

            IReadOnlyList<EmployeeResponseDto> employees;
            if (scope.HasFullAccess)
            {
                employees = await _employeeRepository.GetAllAsync(
                    request.Search,
                    request.DepartmentId,
                    request.PositionId,
                    request.IncludeInactive,
                    cancellationToken);
            }
            else
            {
                var allowedDepartmentIds = scope.ManagedDepartmentIds.ToHashSet();
                if (allowedDepartmentIds.Count == 0 &&
                    _currentUser.UserId is Guid userId &&
                    userId != Guid.Empty)
                {
                    var callerProfile = await _employeeRepository.GetByUserIdAsync(
                        userId,
                        cancellationToken);
                    if (callerProfile is { IsActive: true })
                        allowedDepartmentIds.Add(callerProfile.DepartmentId);
                }

                if (request.DepartmentId.HasValue)
                {
                    if (!allowedDepartmentIds.Contains(request.DepartmentId.Value))
                    {
                        employees = Array.Empty<EmployeeResponseDto>();
                    }
                    else
                    {
                        employees = await _employeeRepository.GetAllAsync(
                            request.Search,
                            request.DepartmentId,
                            request.PositionId,
                            false,
                            cancellationToken);
                    }
                }
                else
                {
                    var departmentResults = await Task.WhenAll(
                        allowedDepartmentIds.Select(departmentId =>
                            _employeeRepository.GetAllAsync(
                                request.Search,
                                departmentId,
                                request.PositionId,
                                false,
                                cancellationToken)));

                    employees = departmentResults
                        .SelectMany(result => result)
                        .DistinctBy(employee => employee.Id)
                        .OrderBy(employee => employee.FullName)
                        .ToArray();
                }
            }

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