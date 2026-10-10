using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record SearchEmployeesQuery(string? Search, Guid? DepartmentId)
    : IRequest<Result<IReadOnlyList<EmployeeSearchItem>>>;
