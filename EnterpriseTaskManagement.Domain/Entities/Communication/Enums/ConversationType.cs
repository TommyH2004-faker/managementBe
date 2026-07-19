namespace EnterpriseTaskManagement.Domain.Entities.Communication.Enums;

/// <summary>
/// Loại cuộc hội thoại.
/// </summary>
public enum ConversationType
{
    /// <summary>
    /// Chat giữa hai người.
    /// </summary>
    Direct = 1,

    /// <summary>
    /// Chat nhóm.
    /// </summary>
    Group = 2,

    /// <summary>
    /// Chat theo Project.
    /// </summary>
    Project = 3,

    /// <summary>
    /// Chat theo Department.
    /// </summary>
    Department = 4
}