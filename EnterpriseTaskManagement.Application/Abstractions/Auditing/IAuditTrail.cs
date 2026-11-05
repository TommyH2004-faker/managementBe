// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

// namespace EnterpriseTaskManagement.Application.Abstractions.Auditing;

// public interface IAuditTrail
// {
//     /// <summary>
//     /// Chỉ Add AuditLog vào DbContext, KHÔNG gọi SaveChanges.
//     /// Handler phải gọi _unitOfWork.SaveChangesAsync() sau đó để cùng transaction với nghiệp vụ.
//     /// </summary>
//     Task RecordAsync(
//         AuditModule module,
//         AuditEntityType entityType,
//         Guid entityId,
//         AuditAction action,
//         string description,
//         object? oldValues = null,
//         object? newValues = null,
//         CancellationToken cancellationToken = default);
// }
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Abstractions.Auditing;

public interface IAuditTrail
{
    /// Chỉ Add AuditLog vào DbContext, KHÔNG gọi SaveChanges.
    /// affectedUserId: người bị tác động (vd admin đổi role cho user X).
    Task RecordAsync(
        AuditModule module,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        object? oldValues = null,
        object? newValues = null,
        Guid? affectedUserId = null,
        CancellationToken cancellationToken = default);
}