using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IEmployeeProfileRepository
{
    Task<IReadOnlyList<EmployeeResponseDto>> GetAllAsync(
        string? search = null,
        Guid? departmentId = null,
        Guid? positionId = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        EmployeeProfile employee,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        EmployeeProfile employee,
        CancellationToken cancellationToken = default);

    Task<EmployeeProfile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EmployeeProfile?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EmployeeProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        Guid excludeId,
        CancellationToken cancellationToken = default);
    Task<EmployeeProfile?> GetByUserIdWithDetailsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        Guid excludeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingAccountResponseDto>> GetPendingAccountsAsync(
        CancellationToken cancellationToken = default);

    Task<string> GenerateNextEmployeeCodeAsync(
        CancellationToken cancellationToken = default);
}