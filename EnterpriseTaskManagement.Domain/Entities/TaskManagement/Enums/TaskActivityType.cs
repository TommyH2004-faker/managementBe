namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

/// <summary>
/// Loại hoạt động của Task.
/// </summary>
public enum TaskActivityType
{
    Created = 1,

    Updated = 2,

    Commented = 3,

    Assigned = 4,

    Unassigned = 5,

    StatusChanged = 6,

    PriorityChanged = 7,

    DueDateChanged = 8,

    AttachmentUploaded = 9,

    AttachmentRemoved = 10,

    ChecklistCreated = 11,

    ChecklistCompleted = 12,

    LabelAdded = 13,

    LabelRemoved = 14,

    TagAdded = 15,

    TagRemoved = 16,

    Mentioned = 17,

    Archived = 18,

    Restored = 19,

    Deleted = 20
}