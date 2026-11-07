using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Services;

/// <summary>
/// Phân giải tên dự án, tên nhân viên thành ID tương ứng trong phạm vi phân quyền của người dùng.
/// </summary>
public sealed class AIEntityResolver
{
    private readonly IProjectRepository _projectRepository;
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ILogger<AIEntityResolver> _logger;

    public AIEntityResolver(
        IProjectRepository projectRepository,
        IEmployeeProfileRepository employeeRepository,
        IProjectAccessService projectAccessService,
        ILogger<AIEntityResolver> logger)
    {
        _projectRepository = projectRepository;
        _employeeRepository = employeeRepository;
        _projectAccessService = projectAccessService;
        _logger = logger;
    }

    /// <summary>
    /// Phân giải tên dự án thành ProjectId (kiểm tra phân quyền người dùng).
    /// </summary>
    public async Task<Guid?> ResolveProjectAsync(string nameOrCode, AIQueryContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nameOrCode))
            return null;

        var term = nameOrCode.Trim();

        // Nếu chuỗi là một Guid hợp lệ
        if (Guid.TryParse(term, out var parsedId))
        {
            var canAccess = await _projectAccessService.CanAccessAsync(parsedId, ProjectAction.View, cancellationToken);
            return canAccess ? parsedId : null;
        }

        // Tạm thời fallback phân giải qua database search
        return null;
    }

    /// <summary>
    /// Phân giải tên nhân viên thành EmployeeId.
    /// </summary>
    public async Task<Guid?> ResolveEmployeeAsync(string nameOrCode, AIQueryContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nameOrCode))
            return null;

        var term = nameOrCode.Trim();
        if (Guid.TryParse(term, out var parsedId))
            return parsedId;

        var employees = await _employeeRepository.GetAllAsync(
            search: term,
            departmentId: context.IsAdmin ? null : context.DepartmentId,
            includeInactive: false,
            cancellationToken: cancellationToken);

        var matched = employees.FirstOrDefault(e =>
            e.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            e.EmployeeCode.Equals(term, StringComparison.OrdinalIgnoreCase));

        return matched?.Id;
    }
}

