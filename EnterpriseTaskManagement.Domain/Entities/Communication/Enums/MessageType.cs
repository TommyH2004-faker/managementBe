namespace EnterpriseTaskManagement.Domain.Entities.Communication.Enums;

/// <summary>
/// Loại tin nhắn.
/// </summary>
public enum MessageType
{
    /// <summary>
    /// Tin nhắn văn bản.
    /// </summary>
    Text = 1,

    /// <summary>
    /// Hình ảnh.
    /// </summary>
    Image = 2,

    /// <summary>
    /// Tập tin.
    /// </summary>
    File = 3,

    /// <summary>
    /// Video.
    /// </summary>
    Video = 4,

    /// <summary>
    /// Âm thanh.
    /// </summary>
    Audio = 5,

    /// <summary>
    /// Tin nhắn hệ thống.
    /// </summary>
    System = 6
}