using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

public static class ProjectPolicy
{
    public static IReadOnlyList<string> GetAllowedActions(
        ProjectStatus status,
        bool isAdmin,
        bool isManager = false,
        bool isDepartmentHead = false,
        bool isDepartmentDeputy = false)
    {
        var actions = new List<string>
        {
            "view",
            "view_kanban"
        };

        if (status is ProjectStatus.Planning or ProjectStatus.Active)
        {
            actions.Add("create_task");

            // Chỉ Admin hoặc Quản lý dự án mới có quyền chỉnh sửa, cấu hình, thêm thành viên, tạo bảng
            if (isAdmin || isManager)
            {
                actions.AddRange(
                [
                    "edit",
                    "settings",
                    "add_member",
                    "create_board"
                ]);
            }
        }
        else if (status == ProjectStatus.OnHold && (isAdmin || isManager))
        {
            // Trên trạng thái OnHold: Admin/PM vẫn được quản lý thành viên và cập nhật thông tin dự án
            actions.AddRange(
            [
                "edit",
                "settings",
                "add_member"
            ]);
        }

        // Chỉ Admin hoặc Trưởng phòng chủ quản mới được chuyển giao Quản lý dự án (PM thường không tự chuyển)
        if (status is ProjectStatus.Planning or ProjectStatus.Active or ProjectStatus.OnHold &&
            (isAdmin || isDepartmentHead))
        {
            actions.Add("change_manager");
        }

        if (isAdmin || isManager)
        {
            if (status != ProjectStatus.Completed && (isAdmin || !isDepartmentDeputy))
                actions.Add("delete");

            switch (status)
            {
                case ProjectStatus.Planning:
                    actions.AddRange(["start", "cancel"]);
                    break;
                case ProjectStatus.Active:
                    actions.AddRange(["hold", "complete", "cancel"]);
                    break;
                case ProjectStatus.OnHold:
                    actions.AddRange(["resume", "cancel"]);
                    break;
                case ProjectStatus.Completed:
                    actions.Add("reopen");
                    break;
                case ProjectStatus.Cancelled:
                    if (isAdmin)
                        actions.Add("reopen");
                    break;
            }
        }

        return actions;
    }
}
