using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;
    public sealed record GetByIdDepartmentQueries(Guid departmentId): IRequest<Result<DepartmentResponse>>;
    