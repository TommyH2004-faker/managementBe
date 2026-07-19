namespace EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;

/// <summary>
/// Vai trò của thành viên trong cuộc hội thoại.
/// </summary>
public enum ConversationMemberRole
{
    /// <summary>
    /// Chủ sở hữu cuộc hội thoại.
    /// </summary>
    Owner = 1,

    /// <summary>
    /// Quản trị viên.
    /// </summary>
    Administrator = 2,

    /// <summary>
    /// Thành viên.
    /// </summary>
    Member = 3
}