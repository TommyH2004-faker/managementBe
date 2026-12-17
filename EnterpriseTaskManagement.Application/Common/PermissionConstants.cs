namespace EnterpriseTaskManagement.Application.Common.Authorization;

public static class PermissionConstants
{
    public static class Auth
    {
        public const string ChangePassword = "AUTH.CHANGE_PASSWORD";
        public const string ResetPassword = "AUTH.RESET_PASSWORD";
        public const string SetInitialPassword = "AUTH.SET_INITIAL_PASSWORD";
        public const string RevokeSession = "AUTH.REVOKE_SESSION";
        public const string UnlockAccount = "AUTH.UNLOCK_ACCOUNT";
        public const string ViewActiveSession = "AUTH.VIEW_ACTIVE_SESSION";
        public const string ViewLoginHistory = "AUTH.VIEW_LOGIN_HISTORY";
        public const string RevokeAllSessions = "AUTH.REVOKE_ALL_SESSIONS";
    }

    public static class User
    {
        public const string View = "USER.VIEW";
        public const string ViewDetail = "USER.VIEW_DETAIL";
        public const string Create = "USER.CREATE";
        public const string Update = "USER.UPDATE";
        public const string Delete = "USER.DELETE";
        public const string Export = "USER.EXPORT";

        public const string Lock = "USER.LOCK";
        public const string Unlock = "USER.UNLOCK";

        public const string ChangeRole = "USER.CHANGE_ROLE";
        public const string ChangeDepartment = "USER.CHANGE_DEPARTMENT";
        public const string ChangePosition = "USER.CHANGE_POSITION";
        public const string ChangeAvatar = "USER.CHANGE_AVATAR";

        public const string Impersonate = "USER.IMPERSONATE";
    }

    public static class Role
    {
        public const string View = "ROLE.VIEW";
        public const string Create = "ROLE.CREATE";
        public const string Update = "ROLE.UPDATE";
        public const string Delete = "ROLE.DELETE";

        public const string AssignPermission = "ROLE.ASSIGN_PERMISSION";
        public const string RemovePermission = "ROLE.REMOVE_PERMISSION";

        public const string AssignToUser = "ROLE.ASSIGN_TO_USER";
        public const string RemoveFromUser = "ROLE.REMOVE_FROM_USER";
    }

    public static class Permission
    {
        public const string View = "PERMISSION.VIEW";
        public const string Create = "PERMISSION.CREATE";
        public const string Update = "PERMISSION.UPDATE";
        public const string Delete = "PERMISSION.DELETE";
    }

    public static class Department
    {
        public const string View = "DEPARTMENT.VIEW";
        public const string ViewDetail = "DEPARTMENT.VIEW_DETAIL";
        public const string ViewStatistic = "DEPARTMENT.VIEW_STATISTIC";

        public const string Create = "DEPARTMENT.CREATE";
        public const string Update = "DEPARTMENT.UPDATE";
        public const string Delete = "DEPARTMENT.DELETE";

        public const string AssignManager = "DEPARTMENT.ASSIGN_MANAGER";
        public const string TransferMember = "DEPARTMENT.TRANSFER_MEMBER";
    }

    public static class Project
    {
        public const string View = "PROJECT.VIEW";
        public const string ViewDetail = "PROJECT.VIEW_DETAIL";
        public const string ViewStatistic = "PROJECT.VIEW_STATISTIC";

        public const string Create = "PROJECT.CREATE";
        public const string Update = "PROJECT.UPDATE";
        public const string Delete = "PROJECT.DELETE";

        public const string Export = "PROJECT.EXPORT";

        public const string Archive = "PROJECT.ARCHIVE";
        public const string Restore = "PROJECT.RESTORE";

        public const string Close = "PROJECT.CLOSE";
        public const string Reopen = "PROJECT.REOPEN";
    }

    public static class DepartmentMember
    {
        public const string View = "DEPARTMENT_MEMBER.VIEW";
        public const string Add = "DEPARTMENT_MEMBER.ADD";
        public const string ChangeRole = "DEPARTMENT_MEMBER.CHANGE_ROLE";
        public const string Remove = "DEPARTMENT_MEMBER.REMOVE";
    }

    public static class ProjectMember
    {
        public const string View = "PROJECT_MEMBER.VIEW";

        public const string Add = "PROJECT_MEMBER.ADD";
        public const string Remove = "PROJECT_MEMBER.REMOVE";

        public const string ChangeRole = "PROJECT_MEMBER.CHANGE_ROLE";
        public const string ChangePermission = "PROJECT_MEMBER.CHANGE_PERMISSION";
    }
    public static class Employee
    {
        public const string View = "EMPLOYEE.VIEW";
        public const string ViewDetail = "EMPLOYEE.VIEW_DETAIL";
        public const string Create = "EMPLOYEE.CREATE";
        public const string Update = "EMPLOYEE.UPDATE";
        public const string Delete = "EMPLOYEE.DELETE";
    }
    public static class Task
    {
        public const string View = "TASK.VIEW";
        public const string Create = "TASK.CREATE";
        public const string Update = "TASK.UPDATE";
        public const string Delete = "TASK.DELETE";
        public const string Move = "TASK.MOVE";
        public const string Assign = "TASK.ASSIGN";
        public const string Comment = "TASK.COMMENT";
    }
    public static class Position
    {
        public const string View = "POSITION.VIEW";
        public const string Create = "POSITION.CREATE";
        public const string Update = "POSITION.UPDATE";
        public const string Delete = "POSITION.DELETE";
    }
    public static class Report
    {
        public const string View = "REPORT.VIEW";
        public const string Export = "REPORT.EXPORT";
    }
    public static class AuditLog
    {
        public const string View = "AUDIT_LOG.VIEW";
    }
    public static class Chat
{
    public const string View = "CHAT.VIEW";
    public const string CreateGroup = "CHAT.CREATE_GROUP";
    public const string CreateDepartmentGroup = "CHAT.CREATE_DEPARTMENT_GROUP";
    public const string AddCrossDepartmentMembers =
        "CHAT.ADD_CROSS_DEPARTMENT_MEMBERS";
    public const string ManageConversations = "CHAT.MANAGE_CONVERSATIONS";
}
}
 