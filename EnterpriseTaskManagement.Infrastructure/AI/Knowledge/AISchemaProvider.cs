
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

namespace EnterpriseTaskManagement.Infrastructure.AI.Knowledge;

/// <summary>
/// Schema whitelist cho Dynamic SQL.
/// Chỉ những bảng và cột khai báo tại đây mới được phép truy vấn.
/// </summary>
public sealed class AISchemaProvider : IAISchemaProvider
{
    private static readonly string[] StringOperators =
    [
        "equals",
        "not_equals",
        "contains",
        "starts_with",
        "is_null",
        "is_not_null"
    ];

    private static readonly string[] ComparableOperators =
    [
        "equals",
        "not_equals",
        "greater_than",
        "less_than",
        "greater_than_or_equal",
        "less_than_or_equal",
        "is_null",
        "is_not_null"
    ];

    private static readonly string[] GuidOperators =
    [
        "equals",
        "not_equals",
        "in",
        "is_null",
        "is_not_null"
    ];

    private static readonly AIQuerySchema Schema = new()
    {
        Entities =
        [
            // ==========================================
            // PROJECT
            // PostgreSQL table: Projects
            // ==========================================
            new AIQueryEntity
            {
                Name = "Project",
                TableName = "Projects",
                Description = "Thông tin dự án trong doanh nghiệp.",

                Fields =
                [
                    Field(
                        "id", "Id", "guid",
                        "ID duy nhất của dự án.",
                        GuidOperators),

                    Field(
                        "code", "Code", "string",
                        "Mã dự án.",
                        StringOperators),

                    Field(
                        "name", "Name", "string",
                        "Tên dự án.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "description", "Description", "string",
                        "Mô tả dự án.",
                        StringOperators),

                    Field(
                        "departmentId", "DepartmentId", "guid",
                        "ID phòng ban quản lý dự án.",
                        GuidOperators,
                        groupable: true),

                    Field(
                        "status", "Status", "string",
                        "Trạng thái dự án.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "priority", "Priority", "string",
                        "Mức độ ưu tiên của dự án.",
                        StringOperators,
                        groupable: true)
                ]
            },

            // ==========================================
            // TASK
            // PostgreSQL table: TaskItems
            // ==========================================
            new AIQueryEntity
            {
                Name = "Task",
                TableName = "TaskItems",
                Description = "Thông tin công việc trong các dự án.",

                Fields =
                [
                    Field(
                        "id", "Id", "guid",
                        "ID công việc.",
                        GuidOperators),

                    Field(
                        "title", "Title", "string",
                        "Tiêu đề công việc.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "description", "Description", "string",
                        "Mô tả công việc.",
                        StringOperators),

                    Field(
                        "projectId", "ProjectId", "guid",
                        "ID dự án chứa công việc.",
                        GuidOperators,
                        groupable: true),

                    Field(
                        "status", "Status", "string",
                        "Trạng thái công việc.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "priority", "Priority", "string",
                        "Mức độ ưu tiên công việc.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "startDate", "StartDate", "date",
                        "Ngày bắt đầu công việc.",
                        ComparableOperators),

                    Field(
                        "dueDate", "DueDate", "date",
                        "Hạn hoàn thành công việc.",
                        ComparableOperators),

                    Field(
                        "progress", "Progress", "number",
                        "Phần trăm hoàn thành công việc.",
                        ComparableOperators,
                        groupable: true),

                    Field(
                        "storyPoint", "StoryPoint", "number",
                        "Điểm ước lượng công việc.",
                        ComparableOperators),

                    Field(
                        "estimateHour", "EstimateHour", "number",
                        "Số giờ ước lượng công việc.",
                        ComparableOperators)
                ]
            },

            // ==========================================
            // EMPLOYEE
            // PostgreSQL table: EmployeeProfiles
            // ==========================================
            new AIQueryEntity
            {
                Name = "Employee",
                TableName = "EmployeeProfiles",
                Description = "Thông tin hồ sơ nhân viên.",

                Fields =
                [
                    Field(
                        "id", "Id", "guid",
                        "ID hồ sơ nhân viên.",
                        GuidOperators),

                    Field(
                        "userId", "UserId", "guid",
                        "ID tài khoản đăng nhập.",
                        GuidOperators),

                    Field(
                        "employeeCode", "EmployeeCode", "string",
                        "Mã nhân viên.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "fullName", "FullName", "string",
                        "Họ tên nhân viên.",
                        StringOperators,
                        groupable: true),

                    Field(
                        "departmentId", "DepartmentId", "guid",
                        "ID phòng ban nhân viên.",
                        GuidOperators,
                        groupable: true),

                    Field(
                        "positionId", "PositionId", "guid",
                        "ID chức vụ.",
                        GuidOperators,
                        groupable: true),

                    Field(
                        "isActive", "IsActive", "boolean",
                        "Trạng thái hoạt động của nhân viên.",
                        ComparableOperators,
                        groupable: true)
                ]
            },

            // ==========================================
            // DEPARTMENT
            // PostgreSQL table: Departments
            // ==========================================
            new AIQueryEntity
            {
                Name = "Department",
                TableName = "Departments",
                Description = "Thông tin phòng ban trong doanh nghiệp.",

                Fields =
                [
                    Field(
                        "id", "Id", "guid",
                        "ID phòng ban.",
                        GuidOperators),

                    Field(
                        "name", "Name", "string",
                        "Tên phòng ban.",
                        StringOperators,
                        groupable: true)
                ]
            }
        ]
    };

    public AIQuerySchema GetSchema()
    {
        return Schema;
    }

    private static AIQueryField Field(
        string name,
        string columnName,
        string dataType,
        string description,
        IReadOnlyList<string> operators,
        bool groupable = false)
    {
        return new AIQueryField
        {
            Name = name,
            ColumnName = columnName,
            DataType = dataType,
            Description = description,
            AllowedOperators = operators,
            IsGroupable = groupable,
            IsSortable = true,
            IsSensitive = false
        };
    }
}
