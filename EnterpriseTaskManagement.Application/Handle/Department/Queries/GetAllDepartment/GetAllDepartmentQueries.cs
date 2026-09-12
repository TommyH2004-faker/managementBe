using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment
{
    public sealed record GetAllDepartmentQueries(
        string? Code,
        string? Name,
        string? Description,
        Guid? ManagerId,
        bool? IsActive,
        DateTime? CreatedAt,
        DateTime? UpdatedAt,

        // Sort
        string SortBy = "name",
        bool SortDescending = false,

        // Pagination
        int PageNumber = 1,
        int PageSize = 10)
        : IRequest<Result<PagedList<DepartmentResponse>>>;
}