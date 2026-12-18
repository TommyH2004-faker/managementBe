using EnterpriseTaskManagement.Domain.Entities.Organization;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public enum DepartmentAction
{
    View,
    Manage,
    AddMember,
    UpdateMemberRole,
    RemoveMember
}

public interface IDepartmentAccessService
{
    /// <summary>
    /// Kiểm tra người dùng hiện tại có quyền quản lý phòng ban cụ thể (Trưởng phòng/Phó phòng hoặc Admin).
    /// </summary>
    Task<bool> CanManageDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kiểm tra người dùng hiện tại có quyền đổi vai trò thành viên phòng ban (chỉ Trưởng phòng hoặc Admin, không bao gồm Phó phòng).
    /// </summary>
    Task<bool> CanManageDepartmentRolesAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
        => CanManageDepartmentAsync(departmentId, cancellationToken);

    /// <summary>
    /// Kiểm tra người dùng hiện tại có quyền xem phòng ban cụ thể.
    /// </summary>
    Task<bool> CanViewDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lọc danh sách phòng ban mà người dùng có quyền tiếp cận.
    /// Admin thấy tất cả; Nhân viên thường chỉ thấy các phòng ban mà họ là thành viên.
    /// </summary>
    IQueryable<Department> ApplyScope(IQueryable<Department> query);
}

