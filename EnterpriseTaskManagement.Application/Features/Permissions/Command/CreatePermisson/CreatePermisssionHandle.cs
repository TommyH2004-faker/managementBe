
using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.CreatePermisson;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

public sealed class CreatePermissionHandle
    : IRequestHandler<CreatePermissionCommand, Result<PermissionResponse>>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreatePermissionHandle(
        IPermissionRepository permissionRepository,
        IUnitOfWork unitOfWork)
    {
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PermissionResponse>> Handle(
        CreatePermissionCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Check Code đã tồn tại chưa
        var codeExist = await _permissionRepository
            .IsCodeExist(request.Code);

        if (codeExist)
        {
            return Result.Failure<PermissionResponse>(
                PermissionErrors.CodeAlreadyExists);
        }

        // 2. Tạo Permission từ Domain
        var permissionResult = Permission.Create(
            request.Code,
            request.module,
            request.action,
            request.displayName,
            request.description);

        if (permissionResult.IsFailure)
        {
            return Result.Failure<PermissionResponse>(
                permissionResult.Error);
        }

        var permission = permissionResult.Value!;

        // 3. Add vào repository
        await _permissionRepository.AddAsync(
            permission,
            cancellationToken);

        // 4. Save database
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // 5. Trả response
        var response = new PermissionResponse(
            permission.Id,
            permission.Code.Value,
            permission.Module,
            permission.Action,
            permission.DisplayName,
            permission.Description);

        return Result.Success(response);
    }
}

