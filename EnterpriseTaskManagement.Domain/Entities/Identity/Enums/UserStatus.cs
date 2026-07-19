namespace EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

/// <summary>
/// Represents the current status of a user.
/// </summary>
public enum UserStatus
{
    PendingActivation = 1, // chờ kích hoạt

    Active = 2, // đang hoạt động
 
    Inactive = 3, // không hoạt động 

    Locked = 4, // bị khóa

    Deleted = 5 // đã xóa
}