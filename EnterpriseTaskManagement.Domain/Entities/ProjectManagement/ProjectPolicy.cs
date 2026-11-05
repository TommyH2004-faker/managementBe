using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

public static class ProjectPolicy
{
    public static IReadOnlyList<string> GetAllowedActions(
        ProjectStatus status,
        bool isAdmin)
    {
        var actions = new List<string>
        {
            "view",
            "view_kanban"
        };

        if (status is ProjectStatus.Planning or ProjectStatus.Active)
        {
            actions.AddRange(
            [
                "edit",
                "settings",
                "add_member",
                "create_board",
                "create_task"
            ]);
        }

        if (status is ProjectStatus.Planning or ProjectStatus.Cancelled)
            actions.Add("delete");

        switch (status)
        {
            case ProjectStatus.Planning:
                actions.Add("start");
                break;
            case ProjectStatus.Active:
                actions.AddRange(["hold", "complete", "cancel"]);
                break;
            case ProjectStatus.OnHold:
                if (isAdmin)
                    actions.Add("resume");
                break;
            case ProjectStatus.Completed:
            case ProjectStatus.Cancelled:
                if (isAdmin)
                    actions.Add("reopen");
                break;
        }

        return actions;
    }
}
