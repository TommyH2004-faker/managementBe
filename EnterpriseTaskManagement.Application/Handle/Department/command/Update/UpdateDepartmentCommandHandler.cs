using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Update
{
    public class UpdateDepartmentCommandHandler 
        : IRequestHandler<UpdateDepartmentCommand, Result<DepartmentResponse>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDepartmentRepository _departmentRepository;


        public UpdateDepartmentCommandHandler(
            IUnitOfWork unitOfWork,
            IDepartmentRepository departmentRepository)
        {
            _unitOfWork = unitOfWork;
            _departmentRepository = departmentRepository;
        }

        public async Task<Result<DepartmentResponse>> Handle(
            UpdateDepartmentCommand request, 
            CancellationToken cancellationToken)
        {
            var department = await _departmentRepository.GetByIdAsync(
                request.Id, 
                cancellationToken);

            if (department == null)
            {
                return Result.Failure<DepartmentResponse>(
                    CommonErrors.NotFound);
            }

            if (!string.IsNullOrWhiteSpace(request.Code) && 
                department.Code != request.Code)
            {
                var codeExists = await _departmentRepository.ExistsByCodeAsync(
                    request.Code,
                    request.Id,
                    cancellationToken);
                
                if (codeExists)
                {
                    return Result.Failure<DepartmentResponse>(
                        new Error("CodeAlreadyExists", "Mã phòng ban đã tồn tại"));
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Name) && 
                department.Name != request.Name)
            {
                var nameExists = await _departmentRepository.ExistsByNameAsync(
                    request.Name,
                    request.Id,
                    cancellationToken);
                
                if (nameExists)
                {
                    return Result.Failure<DepartmentResponse>(
                        new Error("NameAlreadyExists", "Tên phòng ban đã tồn tại"));
                }
            }

            var updateResult = department.Update(
                request.Code,
                request.IsActive,
                request.Name,
                request.Description ?? string.Empty);

            if (updateResult.IsFailure)
                return Result.Failure<DepartmentResponse>(updateResult.Error);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var departmentResponse = new DepartmentResponse(
                department.Id,
                department.Code,
                department.Name,
                department.IsActive,
                department.Description,
                department.ManagerUserId,
                department.CreatedAt,
                department.UpdatedAt);

            return Result.Success(departmentResponse);
        }
    }
}