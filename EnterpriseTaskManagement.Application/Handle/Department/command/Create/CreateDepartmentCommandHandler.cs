
using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

// Thêm using namespace thực tế chứa ICurrentUser của project bạn.

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Create
{
    public sealed class CreateDepartmentCommandHandler
        : IRequestHandler<CreateDepartmentCommand, Result<DepartmentResponse>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IAuditTrail _auditTrail;
        private readonly ICurrentUser _currentUser;
        private readonly ICurrentRequestContext _requestContext;

        public CreateDepartmentCommandHandler(
            IUnitOfWork unitOfWork,
            IDepartmentRepository departmentRepository,
            IAuditTrail auditTrail,
            ICurrentUser currentUser,
            ICurrentRequestContext requestContext)
        {
            _unitOfWork = unitOfWork;
            _departmentRepository = departmentRepository;
            _auditTrail = auditTrail;
            _currentUser = currentUser;
            _requestContext = requestContext;
        }

        public async Task<Result<DepartmentResponse>> Handle(
            CreateDepartmentCommand request,
            CancellationToken cancellationToken)
        {
            var codeExists = await _departmentRepository.ExistsByCodeAsync(
                request.Code, null, cancellationToken);

            if (codeExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("CodeAlreadyExists", "Mã phòng ban đã tồn tại"));
            }

            var nameExists = await _departmentRepository.ExistsByNameAsync(
                request.Name, null, cancellationToken);

            if (nameExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("NameAlreadyExists", "Tên phòng ban đã tồn tại"));
            }

            var result = Domain.Entities.Organization.Department.Create(
                request.Code,
                request.Name,
                request.Description,
                request.IsActive);

            if (result.IsFailure)
                return Result.Failure<DepartmentResponse>(result.Error);

            var department = result.Value;

            // 1. Thêm phòng ban vào DbContext.
            await _departmentRepository.AddAsync(
                department, cancellationToken);

            // 2. Chụp các giá trị mới để ghi lịch sử.
            var newValues = JsonSerializer.Serialize(new
            {
                department.Id,
                department.Code,
                department.Name,
                department.Description,
                department.IsActive,
                department.ManagerUserId
            });

            // 3. Tạo AuditLog.
            await _auditTrail.RecordAsync(
                AuditModule.HRM,
                AuditEntityType.Department,
                department.Id,
                AuditAction.Create,
                $"Tạo phòng ban '{department.Name}'",
                newValues: newValues,
                cancellationToken: cancellationToken);

            // 5. Commit cả Department và AuditLog trong cùng lần lưu.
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
