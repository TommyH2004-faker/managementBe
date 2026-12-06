using System.Linq.Expressions;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using DepartmentEntity = EnterpriseTaskManagement.Domain.Entities.Organization.Department;
using DepartmentMemberEntity = EnterpriseTaskManagement.Domain.Entities.Organization.DepartmentMember;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;

public sealed class GetAllDepartmentQueriesHandler
    : IRequestHandler<GetAllDepartmentQueries, Result<PagedList<DepartmentResponse>>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly ICurrentUser? _currentUser;

    public GetAllDepartmentQueriesHandler(
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        ICurrentUser? currentUser = null)
    {
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<DepartmentResponse>>> Handle(
        GetAllDepartmentQueries request,
        CancellationToken cancellationToken)
    {
        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error(
                    "Department.Forbidden",
                    "Tài khoản Nhân viên không có quyền truy cập danh mục quản lý Phòng ban.",
                    ErrorType.Forbidden));
        }
        if (request.PageNumber < 1)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error("InvalidPageNumber", "Số trang phải lớn hơn 0"));
        }

        if (request.PageSize < 1 || request.PageSize > 200)
        {
            return Result.Failure<PagedList<DepartmentResponse>>(
                new Error("InvalidPageSize", "Kích thước trang phải từ 1 đến 200"));
        }

        var skip = (request.PageNumber - 1) * request.PageSize;
        var take = request.PageSize;
        var predicate = BuildPredicate(request);

        var totalCount = await _departmentRepository.CountAsync(predicate, cancellationToken);
        if (totalCount == 0)
        {
            return Result.Success(PagedList<DepartmentResponse>.Create(
                new List<DepartmentResponse>(),
                request.PageNumber,
                request.PageSize,
                0));
        }

        var orderBy = BuildOrderBy(request.SortBy);
        var ascending = !request.SortDescending;

        var departments = await _departmentRepository.GetPagedAsync(
            predicate,
            skip,
            take,
            orderBy,
            ascending,
            cancellationToken);

        IReadOnlyList<EmployeeResponseDto> allEmployees = Array.Empty<EmployeeResponseDto>();
        Dictionary<Guid, EmployeeResponseDto> employeesByUserId = new();
        if (_employeeProfileRepository is not null)
        {
            allEmployees = await _employeeProfileRepository.GetAllAsync(
                includeInactive: true,
                cancellationToken: cancellationToken) ?? Array.Empty<EmployeeResponseDto>();

            foreach (var emp in allEmployees)
            {
                if (emp.UserId != Guid.Empty && !employeesByUserId.ContainsKey(emp.UserId))
                {
                    employeesByUserId[emp.UserId] = emp;
                }
            }
        }

        var dtos = new List<DepartmentResponse>(departments.Count);
        foreach (var d in departments)
        {
            List<DepartmentMemberEntity>? activeMembers = null;
            var distinctMemberIds = new HashSet<Guid>();

            foreach (var emp in allEmployees.Where(e => e.IsActive && e.DepartmentId == d.Id && e.UserId != Guid.Empty))
            {
                distinctMemberIds.Add(emp.UserId);
            }

            if (_departmentMemberRepository is not null)
            {
                var members = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                    d.Id,
                    cancellationToken) ?? new List<DepartmentMemberEntity>();
                activeMembers = members.Where(m => m.IsActive).ToList();
                foreach (var m in activeMembers.Where(m => m.UserId != Guid.Empty))
                {
                    distinctMemberIds.Add(m.UserId);
                }
            }

            var (effectiveManagerUserId, managerName, managerEmail) =
                DepartmentManagerSyncHelper.ResolveEffectiveManagerFromLoaded(
                    d,
                    activeMembers,
                    allEmployees,
                    employeesByUserId);

            if (effectiveManagerUserId.HasValue && effectiveManagerUserId.Value != Guid.Empty)
            {
                distinctMemberIds.Add(effectiveManagerUserId.Value);
            }

            dtos.Add(new DepartmentResponse(
                d.Id,
                d.Code,
                d.Name,
                d.IsActive,
                d.Description,
                effectiveManagerUserId,
                d.CreatedAt,
                d.UpdatedAt,
                managerName,
                managerEmail,
                distinctMemberIds.Count));
        }

        return Result.Success(PagedList<DepartmentResponse>.Create(
            dtos,
            request.PageNumber,
            request.PageSize,
            totalCount));
    }

    private static Expression<Func<DepartmentEntity, bool>> BuildPredicate(GetAllDepartmentQueries request)
    {
        var code = request.Code?.Trim().ToLower();
        var name = request.Name?.Trim().ToLower();
        var description = request.Description?.Trim().ToLower();

        return d =>
            (string.IsNullOrWhiteSpace(code) || d.Code.ToLower().Contains(code)) &&
            (string.IsNullOrWhiteSpace(name) || d.Name.ToLower().Contains(name)) &&
            (string.IsNullOrWhiteSpace(description) || d.Description.ToLower().Contains(description)) &&
            (!request.ManagerId.HasValue || d.ManagerUserId == request.ManagerId) &&
            (!request.IsActive.HasValue || d.IsActive == request.IsActive.Value) &&
            (!request.CreatedAt.HasValue || d.CreatedAt.Date >= request.CreatedAt.Value.Date) &&
            (!request.UpdatedAt.HasValue || (d.UpdatedAt.HasValue && d.UpdatedAt.Value.Date >= request.UpdatedAt.Value.Date));
    }

    private static Expression<Func<DepartmentEntity, object>> BuildOrderBy(string? sortBy)
    {
        return sortBy?.Trim().ToLower() switch
        {
            "name" => d => d.Name,
            "code" => d => d.Code,
            "createdat" => d => d.CreatedAt,
            "updatedat" => d => d.UpdatedAt ?? DateTime.MinValue,
            "status" => d => d.IsActive,
            _ => d => d.Name
        };
    }
}
