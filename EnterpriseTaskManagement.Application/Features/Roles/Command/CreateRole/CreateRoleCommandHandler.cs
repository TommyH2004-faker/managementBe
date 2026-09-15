using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.CreateRole;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, Result<Guid>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var existingRole = await _roleRepository.GetByNameAsync(request.Name, cancellationToken);
        if (existingRole != null)
        {
            return Result.Failure<Guid>(RoleErrors.NameAlreadyExists);
        }
        var existingRoleCode = await _roleRepository.GetByCodeAsync(request.Code, cancellationToken);
        if (existingRoleCode != null)
        {
            return Result.Failure<Guid>(RoleErrors.CodeAlreadyExists);
        }
        var roleCodeResult = EnterpriseTaskManagement.Domain.Common.ValueObjects.RoleCode.Create(request.Name.ToUpper());
        if (roleCodeResult.IsFailure) return Result.Failure<Guid>(roleCodeResult.Error);

        var roleResult = Role.Create(
            roleCodeResult.Value,
            request.Name,
            request.Description
        );
        
        if (roleResult.IsFailure)
        {
            return Result.Failure<Guid>(roleResult.Error);
        }

        await _roleRepository.AddAsync(roleResult.Value, cancellationToken);
        
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(roleResult.Value.Id);
    }
}
