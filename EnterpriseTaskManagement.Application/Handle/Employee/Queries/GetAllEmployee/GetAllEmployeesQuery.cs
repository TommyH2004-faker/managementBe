using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;

public sealed record GetAllEmployeesQuery(
    string? Search = null,
    Guid? DepartmentId = null,
    Guid? PositionId = null,
    bool IncludeInactive = false) : IRequest<Result<IReadOnlyList<EmployeeResponseDto>>>;