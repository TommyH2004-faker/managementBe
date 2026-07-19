namespace EnterpriseTaskManagement.Domain.Entities.Audit.Enums;

/// <summary>
/// Loại đối tượng được tác động.
/// </summary>
public enum AuditEntityType
{
    User = 1,

    Employee = 2,

    Department = 3,

    Position = 4,

    Project = 5,

    Milestone = 6,

    Task = 7,

    Comment = 8,

    Attachment = 9,

    Conversation = 10,

    Message = 11,

    Notification = 12,

    Role = 13
}