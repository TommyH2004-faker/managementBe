using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.RemoveMember;

public sealed class RemoveDepartmentMemberCommandHandler
    : IRequestHandler<RemoveDepartmentMemberCommand, Result>
{
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;

    public RemoveDepartmentMemberCommandHandler(
        IDepartmentMemberRepository departmentMemberRepository,
        IDepartmentAccessService departmentAccessService,
        IUnitOfWork unitOfWork,
        IAuditTrail audit)
    {
        _departmentMemberRepository = departmentMemberRepository;
        _departmentAccessService = departmentAccessService;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result> Handle(
        RemoveDepartmentMemberCommand request,
        CancellationToken cancellationToken)
    {
        // 0. Kiểm tra quyền quản lý phòng ban cụ thể (Admin hoặc Trưởng/Phó phòng của phòng này)
        var canManage = await _departmentAccessService.CanManageDepartmentAsync(
            request.DepartmentId,
            cancellationToken);

        if (!canManage)
        {
            return Result.Failure(DepartmentMemberErrors.NotAuthorized);
        }

        var member = await _departmentMemberRepository.GetMemberAsync(
            request.DepartmentId,
            request.UserId,
            cancellationToken);

        if (member is null || !member.IsActive)
        {
            return Result.Failure(DepartmentMemberErrors.MemberNotFound);
        }

        // Nếu là Head -> kiểm tra xem có phải là Head duy nhất không
        if (member.Role == DepartmentMemberRole.Head)
        {
            var headCount = await _departmentMemberRepository.CountActiveHeadsAsync(
                request.DepartmentId,
                cancellationToken);

            if (headCount <= 1)
            {
                return Result.Failure(DepartmentMemberErrors.CannotRemoveLastHead);
            }
        }

        var removeResult = member.Remove();
        if (removeResult.IsFailure)
        {
            return Result.Failure(removeResult.Error);
        }

        _departmentMemberRepository.Update(member);

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.DepartmentMember,
            request.DepartmentId,
            AuditAction.RemoveMember,
            $"Xóa thành viên '{member.UserId}' khỏi phòng ban.",
            oldValues: new
            {
                DepartmentId = request.DepartmentId,
                UserId = request.UserId,
                Role = member.Role.ToString()
            },
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
