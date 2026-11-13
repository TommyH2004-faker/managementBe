using EnterpriseTaskManagement.Domain.Entities.Organization;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IDepartmentMemberRepository
{
    Task<DepartmentMember?> GetMemberAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<DepartmentMember>> GetMembersByDepartmentIdAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task<bool> IsMemberAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> IsDepartmentHeadAsync(
        Guid departmentId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<int> CountActiveHeadsAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        DepartmentMember member,
        CancellationToken cancellationToken = default);

    void Update(DepartmentMember member);

    void Delete(DepartmentMember member);
}

