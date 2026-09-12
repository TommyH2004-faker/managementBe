using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using System.Linq.Expressions;

using DepartmentEntity =
    EnterpriseTaskManagement.Domain.Entities.Organization.Department;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment
{
    public sealed class GetAllDepartmentQueriesHandler
        : IRequestHandler<
            GetAllDepartmentQueries,
            Result<PagedList<DepartmentResponse>>>
    {
        private readonly IDepartmentRepository _departmentRepository;

        public GetAllDepartmentQueriesHandler(
            IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        public async Task<Result<PagedList<DepartmentResponse>>> Handle(
            GetAllDepartmentQueries request,
            CancellationToken cancellationToken)
        {
            if (request.PageNumber < 1)
            {
                return Result.Failure<PagedList<DepartmentResponse>>(
                    new Error(
                        "InvalidPageNumber",
                        "Số trang phải lớn hơn 0"));
            }

            if (request.PageSize < 1 || request.PageSize > 100)
            {
                return Result.Failure<PagedList<DepartmentResponse>>(
                    new Error(
                        "InvalidPageSize",
                        "Kích thước trang phải từ 1 đến 100"));
            }

            var skip = (request.PageNumber - 1) * request.PageSize;
            var take = request.PageSize;

            // =========================
            // FILTER
            // =========================

            var predicate = BuildPredicate(request);

            // =========================
            // COUNT
            // =========================

            var totalCount = await _departmentRepository.CountAsync(
                predicate,
                cancellationToken);

            if (totalCount == 0)
            {
                var emptyList = PagedList<DepartmentResponse>.Create(
                    new List<DepartmentResponse>(),
                    request.PageNumber,
                    request.PageSize,
                    0);

                return Result.Success(emptyList);
            }

            // =========================
            // SORT
            // =========================

            var orderBy = BuildOrderBy(request.SortBy);

            var ascending = !request.SortDescending;

            // =========================
            // PAGINATION
            // =========================

            var departments = await _departmentRepository.GetPagedAsync(
                predicate,
                skip,
                take,
                orderBy,
                ascending,
                cancellationToken);

            // =========================
            // DTO
            // =========================

            var dtos = departments
                .Select(d => new DepartmentResponse(
                    d.Id,
                    d.Code,
                    d.Name,
                    d.IsActive,
                    d.Description,
                    d.ManagerUserId,
                    d.CreatedAt,
                    d.UpdatedAt))
                .ToList();

            var result = PagedList<DepartmentResponse>.Create(
                dtos,
                request.PageNumber,
                request.PageSize,
                totalCount);

            return Result.Success(result);
        }

        // =========================================================
        // FILTER
        // =========================================================

        private static Expression<Func<DepartmentEntity, bool>> BuildPredicate(
            GetAllDepartmentQueries request)
        {
            var code = request.Code?.Trim().ToLower();
            var name = request.Name?.Trim().ToLower();
            var description = request.Description?.Trim().ToLower();

            return d =>
                (
                    string.IsNullOrWhiteSpace(code) ||
                    d.Code.ToLower().Contains(code)
                )

                &&

                (
                    string.IsNullOrWhiteSpace(name) ||
                    d.Name.ToLower().Contains(name)
                )

                &&

                (
                    string.IsNullOrWhiteSpace(description) ||
                    d.Description.ToLower().Contains(description)
                )

                &&

                (
                    !request.ManagerId.HasValue ||
                    d.ManagerUserId == request.ManagerId
                )

                &&

                (
                    !request.IsActive.HasValue ||
                    d.IsActive == request.IsActive.Value
                )

                &&

                (
                    !request.CreatedAt.HasValue ||
                    d.CreatedAt.Date >= request.CreatedAt.Value.Date
                )

                &&

                (
                    !request.UpdatedAt.HasValue ||
                    (
                        d.UpdatedAt.HasValue &&
                        d.UpdatedAt.Value.Date >= request.UpdatedAt.Value.Date
                    )
                );
        }

        // =========================================================
        // SORT
        // =========================================================

        private static Expression<Func<DepartmentEntity, object>> BuildOrderBy(
            string? sortBy)
        {
            return sortBy?.Trim().ToLower() switch
            {
                // Tên phòng ban
                "name" =>
                    d => d.Name,

                // Mã phòng ban
                "code" =>
                    d => d.Code,

                // Ngày tạo
                "createdat" =>
                    d => d.CreatedAt,

                // Ngày cập nhật
                "updatedat" =>
                    d => d.UpdatedAt ?? DateTime.MinValue,

                // Trạng thái
                // false = chưa hoạt động
                // true = đang hoạt động
                "status" =>
                    d => d.IsActive,

                // Mặc định
                _ =>
                    d => d.Name
            };
        }
    }
}