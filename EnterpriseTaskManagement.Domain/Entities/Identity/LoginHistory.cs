using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents a user login history.
/// Immutable entity.
/// </summary>
public sealed class LoginHistory : AuditableEntity
{
    private LoginHistory()
    {
    }

    private LoginHistory(
        Guid userId,
        Guid? sessionId,
        string ipAddress,
        string ? userAgent,
        bool isSuccess,
        string? failureReason)
    {
        UserId = userId;
        SessionId = sessionId;
        IpAddress = ipAddress.Trim();
        UserAgent = userAgent?.Trim();
        IsSuccess = isSuccess;
        FailureReason = failureReason?.Trim();
    }

    public Guid UserId { get; private set; }


    public Guid? SessionId { get; private set; }
    public string? UserAgent { get; private set; } = default!;
    public string IpAddress { get; private set; } = default!;


    public bool IsSuccess { get; private set; }

    public string? FailureReason { get; private set; }


    public static Result<LoginHistory> Create(
        Guid userId,
        Guid? sessionId,
        string ipAddress,
        string? userAgent,
        bool isSuccess,
        string? failureReason = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<LoginHistory>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(ipAddress))
            return Result.Failure<LoginHistory>(
                CommonErrors.Validation);

        return Result.Success(
            new LoginHistory(
                userId,
                sessionId,
                ipAddress,
                userAgent,
                isSuccess,
                failureReason));
    }
}