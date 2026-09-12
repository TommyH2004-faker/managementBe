using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;

public class GetByIdDepartmentQueriesHandler
    : IRequestHandler<GetByIdDepartmentQueries, Result<DepartmentResponse>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GetByIdDepartmentQueriesHandler(
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<DepartmentResponse>> Handle(
        GetByIdDepartmentQueries request,
        CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(
            request.departmentId,
            cancellationToken);

        if (department is null)
        {
            return Result.Failure<DepartmentResponse>(
                new Error("NotFound", "Không tìm thấy phòng ban"));
        }

        var response = new DepartmentResponse(
            department.Id,
            department.Code,
            department.Name,
            department.IsActive,
            department.Description,
            department.ManagerUserId,
            department.CreatedAt,
            department.UpdatedAt
        );

        return Result.Success(response);
    }
}