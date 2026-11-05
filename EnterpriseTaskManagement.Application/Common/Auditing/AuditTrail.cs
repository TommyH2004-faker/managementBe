// using System.Text.Json;
// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Abstractions.Authentication;
// using EnterpriseTaskManagement.Application.Abstractions.Http;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Entities.Audit;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

// namespace EnterpriseTaskManagement.Application.Common.Auditing;

// public sealed class AuditTrail : IAuditTrail
// {
//     // Cột UserAgent có index B-tree, cắt để tránh lỗi "index row size exceeds maximum"
//     private const int MaxUserAgentLength = 500;

//     private static readonly JsonSerializerOptions JsonOptions =
//         new(JsonSerializerDefaults.Web);

//     private readonly IAuditLogRepository _auditLogRepository;
//     private readonly ICurrentUser _currentUser;
//     private readonly ICurrentRequestContext _requestContext;

//     public AuditTrail(
//         IAuditLogRepository auditLogRepository,
//         ICurrentUser currentUser,
//         ICurrentRequestContext requestContext)
//     {
//         _auditLogRepository = auditLogRepository;
//         _currentUser = currentUser;
//         _requestContext = requestContext;
//     }

//     public async Task RecordAsync(
//         AuditModule module,
//         AuditEntityType entityType,
//         Guid entityId,
//         AuditAction action,
//         string description,
//         object? oldValues = null,
//         object? newValues = null,
//         CancellationToken cancellationToken = default)
//     {
//         var userAgent = _requestContext.UserAgent is { Length: > MaxUserAgentLength }
//             ? _requestContext.UserAgent[..MaxUserAgentLength]
//             : _requestContext.UserAgent;

//         var created = AuditLog.Create(
//             userId: _currentUser.UserId ?? Guid.Empty,   // Guid.Empty = "Hệ thống"
//             module: module,
//             entityType: entityType,
//             entityId: entityId,
//             action: action,
//             description: description,
//             oldValues: Serialize(oldValues),
//             newValues: Serialize(newValues),
//             ipAddress: _requestContext.IpAddress,
//             userAgent: userAgent);

//         // Lỗi ở đây là lỗi lập trình (description rỗng/quá dài...), cho nổ để phát hiện sớm.
//         if (created.IsFailure)
//         {
//             throw new InvalidOperationException(
//                 $"Invalid audit entry [{created.Error.Code}]: {created.Error.Description}");
//         }

//         await _auditLogRepository.AddAsync(created.Value, cancellationToken);
//     }

//     private static string? Serialize(object? value)
//     {
//         if (value is null) return null;
//         if (value is string s) return s;               // đã là JSON sẵn
//         return JsonSerializer.Serialize(value, JsonOptions);
//     }
// }
using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Common.Auditing;

public sealed class AuditTrail : IAuditTrail
{
    private const int MaxUserAgentLength = 500;

    // AuditLog.Create từ chối EntityId rỗng; dùng Id cố định cho hành động toàn hệ thống.
    private static readonly Guid SystemEntityId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentRequestContext _requestContext;

    public AuditTrail(
        IAuditLogRepository auditLogRepository,
        ICurrentUser currentUser,
        ICurrentRequestContext requestContext)
    {
        _auditLogRepository = auditLogRepository;
        _currentUser = currentUser;
        _requestContext = requestContext;
    }

    public async Task RecordAsync(
        AuditModule module,
        AuditEntityType entityType,
        Guid entityId,
        AuditAction action,
        string description,
        object? oldValues = null,
        object? newValues = null,
        Guid? affectedUserId = null,
        CancellationToken cancellationToken = default)
    {
        // Người thực hiện: user đăng nhập; request ẩn danh (quên mật khẩu...) thì lấy chính user bị tác động.
        Guid? actorId = _currentUser.UserId;
        if (actorId == Guid.Empty) actorId = null;
        actorId ??= affectedUserId;
        if (actorId == Guid.Empty) actorId = null;

        var userAgent = _requestContext.UserAgent is { Length: > MaxUserAgentLength }
            ? _requestContext.UserAgent[..MaxUserAgentLength]
            : _requestContext.UserAgent;

        var created = AuditLog.Create(
            userId: actorId,
            module: module,
            entityType: entityType,
            entityId: entityId == Guid.Empty ? SystemEntityId : entityId,
            action: action,
            description: description,
            oldValues: Serialize(oldValues),
            newValues: Serialize(newValues),
            ipAddress: _requestContext.IpAddress,
            userAgent: userAgent,
            affectedUserId: affectedUserId);

        if (created.IsFailure)
        {
            throw new InvalidOperationException(
                $"Invalid audit entry [{created.Error.Code}]: {created.Error.Description}");
        }

        await _auditLogRepository.AddAsync(created.Value, cancellationToken);
    }

    private static string? Serialize(object? value) =>
        value switch
        {
            null => null,
            string s => s,
            _ => JsonSerializer.Serialize(value, JsonOptions)
        };
}