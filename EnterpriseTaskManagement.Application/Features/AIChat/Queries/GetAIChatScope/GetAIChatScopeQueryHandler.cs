using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetAIChatScope;

public sealed record AIChatScopeDto(
    string ScopeLevel,
    string RoleLabel,
    string ScopeSummary,
    int AllowedProjectsCount,
    int ManagedProjectsCount,
    int ManagedDepartmentsCount);

public sealed record GetAIChatScopeQuery : IRequest<Result<AIChatScopeDto>>;

public sealed class GetAIChatScopeQueryHandler
    : IRequestHandler<GetAIChatScopeQuery, Result<AIChatScopeDto>>
{
    private readonly IAIDataScopeResolver _dataScopeResolver;
    private readonly ICurrentUser _currentUser;

    public GetAIChatScopeQueryHandler(
        IAIDataScopeResolver dataScopeResolver,
        ICurrentUser currentUser)
    {
        _dataScopeResolver = dataScopeResolver;
        _currentUser = currentUser;
    }

    public async Task<Result<AIChatScopeDto>> Handle(
        GetAIChatScopeQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            return Result.Failure<AIChatScopeDto>(CommonErrors.Unauthorized);
        }

        var scope = await _dataScopeResolver.ResolveAsync(cancellationToken);
        var roles = _currentUser.Roles ?? Array.Empty<string>();
        var isSuperAdmin = roles.Any(r => string.Equals(r, "SUPER_ADMIN", StringComparison.OrdinalIgnoreCase));

        string scopeLevel;
        string roleLabel;
        string scopeSummary;

        if (scope.IsAdmin)
        {
            scopeLevel = "admin";
            roleLabel = isSuperAdmin ? "Quản trị viên cấp cao" : "Quản trị viên doanh nghiệp";
            scopeSummary = "Toàn quyền tra cứu tiến độ tất cả dự án, thống kê phòng ban, tải công việc nhân sự và hướng dẫn vận hành hệ thống.";
        }
        else if (scope.IsDepartmentManager)
        {
            scopeLevel = "department_manager";
            roleLabel = "Trưởng phòng";
            scopeSummary = $"Tra cứu các dự án và nhân sự thuộc {scope.ManagedDepartmentIds.Count} phòng ban bạn quản lý ({scope.AllowedProjectIds.Count} dự án) cùng công việc cá nhân.";
        }
        else if (scope.IsProjectManager)
        {
            scopeLevel = "project_manager";
            roleLabel = "Quản lý dự án";
            scopeSummary = $"Tra cứu tiến độ, rủi ro và phân bổ thành viên trong {scope.ManagedProjectIds.Count} dự án bạn quản lý (tổng {scope.AllowedProjectIds.Count} dự án tham gia) cùng công việc cá nhân.";
        }
        else
        {
            scopeLevel = "employee";
            roleLabel = "Nhân viên";
            scopeSummary = scope.AllowedProjectIds.Count > 0
                ? $"Tra cứu các công việc được giao cho bạn, tiến độ trong {scope.AllowedProjectIds.Count} dự án bạn tham gia và hướng dẫn sử dụng hệ thống."
                : "Tra cứu công việc cá nhân được giao cho bạn và hướng dẫn sử dụng các chức năng trên hệ thống.";
        }

        return Result.Success(new AIChatScopeDto(
            ScopeLevel: scopeLevel,
            RoleLabel: roleLabel,
            ScopeSummary: scopeSummary,
            AllowedProjectsCount: scope.AllowedProjectIds.Count,
            ManagedProjectsCount: scope.ManagedProjectIds.Count,
            ManagedDepartmentsCount: scope.ManagedDepartmentIds.Count));
    }
}
