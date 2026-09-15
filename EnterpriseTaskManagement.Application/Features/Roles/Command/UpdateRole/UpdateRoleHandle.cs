using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;

public class UpdateRoleHandle
    : IRequestHandler<UpdateRoleCommand, Result>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRoleHandle(
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateRoleCommand request,
        CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (role is null)
        {
            return Result.Failure(RoleErrors.NotFound);
        }

        // Convert string -> RoleCode
        var roleCodeResult = RoleCode.Create(request.Code);

        if (roleCodeResult.IsFailure)
        {
            return Result.Failure(roleCodeResult.Error);
        }

        var updateResult = role.Update(
            roleCodeResult.Value,
            request.DisplayName,
            request.Description
            
        );

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        await _roleRepository.UpdateAsync(
            role,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}