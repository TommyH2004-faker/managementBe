namespace EnterpriseTaskManagement.Domain.Entities.Audit.Enums;

/// <summary>
/// Loại hoạt động nghiệp vụ.
/// </summary>
public enum ActivityType
{
    Project = 1,

    Task = 2,

    Comment = 3,

    Attachment = 4,

    Checklist = 5,

    Milestone = 6,

    Member = 7,

    Message = 8
}