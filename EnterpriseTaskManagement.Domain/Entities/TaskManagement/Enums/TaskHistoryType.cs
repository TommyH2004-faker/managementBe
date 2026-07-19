namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

/// <summary>
/// Loại thay đổi của Task.
/// </summary>
public enum TaskHistoryType
{
    Created = 1,

    Updated = 2,

    StatusChanged = 3,

    PriorityChanged = 4,

    Assigned = 5,

    Unassigned = 6,

    DueDateChanged = 7,

    MilestoneChanged = 8,

    LabelAdded = 9,

    LabelRemoved = 10,

    TagAdded = 11,

    TagRemoved = 12,

    AttachmentAdded = 13,

    AttachmentRemoved = 14,

    Archived = 15,

    Restored = 16,

    Deleted = 17
}