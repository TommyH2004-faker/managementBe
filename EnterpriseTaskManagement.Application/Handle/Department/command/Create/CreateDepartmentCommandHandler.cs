using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Create
{
    public sealed class CreateDepartmentCommandHandler
        : IRequestHandler<CreateDepartmentCommand, Result<DepartmentResponse>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDepartmentRepository _departmentRepository;

        public CreateDepartmentCommandHandler(
            IUnitOfWork unitOfWork,
            IDepartmentRepository departmentRepository)
        {
            _unitOfWork = unitOfWork;
            _departmentRepository = departmentRepository;
        }

        public async Task<Result<DepartmentResponse>> Handle(
            CreateDepartmentCommand request,
            CancellationToken cancellationToken)
        {
            // ✅ FIX: Thêm null cho excludeId (vì tạo mới nên không exclude gì)
            var codeExists = await _departmentRepository.ExistsByCodeAsync(
                request.Code,
                null, // ✅ FIX: excludeId = null
                cancellationToken);

            if (codeExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("CodeAlreadyExists", "Mã phòng ban đã tồn tại"));
            }

            // ✅ FIX: Thêm null cho excludeId
            var nameExists = await _departmentRepository.ExistsByNameAsync(
                request.Name,
                null, // ✅ FIX: excludeId = null
                cancellationToken);

            if (nameExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("NameAlreadyExists", "Tên phòng ban đã tồn tại"));
            }

            // Tạo entity
            var result = Domain.Entities.Organization.Department.Create(
                request.Code,
                request.Name,
                request.Description,
                request.IsActive
                );

            if (result.IsFailure)
                return Result.Failure<DepartmentResponse>(result.Error);

            var department = result.Value;

            // ✅ FIX: Thay Add() thành AddAsync()
            await _departmentRepository.AddAsync(department, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(new DepartmentResponse(
                department.Id,
                department.Code,
                department.Name,
                department.IsActive,
                department.Description,
                department.ManagerUserId,
                department.CreatedAt,
                department.UpdatedAt));
        }
    }
}