using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;

using EnterpriseTaskManagement.Application.Features.Permissions.GetPermissionById;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Permissions.GetPermissionById;
public sealed class GetPermissionByIdQueryHandler
    : IRequestHandler<
        GetPermissionByIdQuery,
        Result<PermissionResponse>>
{
    private readonly IPermissionRepository _permissionRepository;

    public GetPermissionByIdQueryHandler(
        IPermissionRepository permissionRepository)
    {
        _permissionRepository = permissionRepository;
    }

    public async Task<Result<PermissionResponse>> Handle(
        GetPermissionByIdQuery request,
        CancellationToken cancellationToken)
    {
        var permission =
            await _permissionRepository.GetByIdAsync(
                request.Id,
                cancellationToken);

        if (permission is null)
        {
            return Result.Failure<PermissionResponse>(
                PermissionErrors.NotFound);
        }

        var response = new PermissionResponse(
            permission.Id,
            permission.Code.Value,
            permission.Module,
            permission.Action,
            permission.DisplayName,
            permission.Description
           );

        return Result.Success(response);
    }
}