using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Domain.Services;

public enum ProjectOperation
{
    CreateOrImportTask,
    ModifyTask,
    MoveTask,
    ManageMembers,
    UpdateProject
}

/// <summary>
/// Điểm kiểm tra tập trung duy nhất cho bảng trạng thái dự án × thao tác và hạn kết thúc dự án.
/// </summary>
public static class ProjectGuard
{
    public static Result EnsureAllowed(
        Project project,
        ProjectOperation operation,
        bool isAdminOrManager = false,
        DateTime? utcNow = null)
    {
        if (project is null || project.IsDeleted)
        {
            return Result.Failure(new Error(
                "Project.NotFound",
                "Dự án không tồn tại hoặc đã bị xóa.",
                ErrorType.NotFound));
        }

        var now = utcNow ?? DateTime.UtcNow;

        switch (project.Status)
        {
            case ProjectStatus.Planning:
                if (operation == ProjectOperation.UpdateProject && !isAdminOrManager)
                {
                    return Result.Failure(new Error(
                        "Project.UpdateForbidden",
                        "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền cập nhật dự án.",
                        ErrorType.Forbidden));
                }

                if (operation == ProjectOperation.CreateOrImportTask &&
                    project.EndDate.HasValue &&
                    project.EndDate.Value.Date < now.Date)
                {
                    return Result.Failure(new Error(
                        "Project.ExpiredCreateBlocked",
                        $"Dự án đã quá hạn kết thúc vào ngày {project.EndDate.Value:dd/MM/yyyy}. Không thể tạo hoặc nhập công việc mới cho đến khi Quản lý dự án gia hạn ngày kết thúc dự án.",
                        ErrorType.Validation));
                }

                return Result.Success();

            case ProjectStatus.Active:
                if (operation == ProjectOperation.UpdateProject && !isAdminOrManager)
                {
                    return Result.Failure(new Error(
                        "Project.UpdateForbidden",
                        "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền cập nhật và gia hạn dự án.",
                        ErrorType.Forbidden));
                }

                // Phương án 1A: Dự án đã hết hạn (qua hết ngày EndDate) thì chặn tạo/import task mới cho đến khi PM/Admin gia hạn dự án.
                // Vẫn cho phép xử lý/duyệt/đóng các công việc tồn đọng (ModifyTask, MoveTask).
                if (operation == ProjectOperation.CreateOrImportTask &&
                    project.EndDate.HasValue &&
                    project.EndDate.Value.Date < now.Date)
                {
                    return Result.Failure(new Error(
                        "Project.ExpiredCreateBlocked",
                        $"Dự án đã quá hạn kết thúc vào ngày {project.EndDate.Value:dd/MM/yyyy}. Không thể tạo hoặc nhập công việc mới cho đến khi Quản lý dự án gia hạn ngày kết thúc dự án.",
                        ErrorType.Validation));
                }

                return Result.Success();

            case ProjectStatus.OnHold:
                if (operation is ProjectOperation.ManageMembers or ProjectOperation.UpdateProject)
                {
                    if (!isAdminOrManager)
                    {
                        return Result.Failure(new Error(
                            "Project.OnHoldManagerRequired",
                            "Dự án đang tạm dừng (OnHold). Chỉ Quản lý dự án hoặc Quản trị viên mới được phép thao tác quản trị.",
                            ErrorType.Forbidden));
                    }
                    return Result.Success();
                }

                return Result.Failure(new Error(
                    "Project.OnHoldBlocked",
                    "Dự án đang tạm dừng (OnHold). Không thể tạo, sửa hoặc di chuyển công việc cho đến khi dự án được tiếp tục.",
                    ErrorType.Validation));

            case ProjectStatus.Completed:
            case ProjectStatus.Cancelled:
                var statusLabel = project.Status == ProjectStatus.Completed ? "Đã hoàn thành" : "Đã hủy";
                return Result.Failure(new Error(
                    "Project.ClosedBlocked",
                    $"Dự án đang ở trạng thái {statusLabel}. Mọi thao tác công việc, thành viên và cập nhật đều bị khóa; Quản lý dự án hoặc Quản trị viên vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi.",
                    ErrorType.Validation));

            default:
                return Result.Failure(new Error(
                    "Project.InvalidStatus",
                    "Trạng thái dự án không hợp lệ.",
                    ErrorType.Validation));
        }
    }

    /// <summary>
    /// Trả về các cảnh báo nghiệp vụ không chặn thao tác (ví dụ: tạo/import công việc vào dự án Active đã quá hạn kết thúc).
    /// </summary>
    public static IReadOnlyList<string> GetWarnings(
        Project project,
        ProjectOperation operation,
        DateTime? utcNow = null)
    {
        if (project is null || project.IsDeleted)
            return Array.Empty<string>();

        var now = utcNow ?? DateTime.UtcNow;

        if ((project.Status == ProjectStatus.Active || project.Status == ProjectStatus.Planning) &&
            operation != ProjectOperation.CreateOrImportTask &&
            project.EndDate.HasValue &&
            project.EndDate.Value.Date < now.Date)
        {
            return new[]
            {
                $"Cảnh báo: Dự án đã quá hạn kết thúc vào ngày {project.EndDate.Value:dd/MM/yyyy}. Quản lý dự án vui lòng gia hạn dự án nếu cần kéo dài tiến độ."
            };
        }

        return Array.Empty<string>();
    }
}
