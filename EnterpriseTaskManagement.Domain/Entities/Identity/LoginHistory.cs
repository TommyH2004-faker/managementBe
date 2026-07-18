using EnterpriseTaskManagement.Domain.Common.Entities;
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
        string ipAddress,
        string? device,
        string? browser,
        string? operatingSystem,
        bool isSuccess,
        string? failureReason)
    {
        UserId = userId;

        IpAddress = ipAddress.Trim();

        Device = device?.Trim();

        Browser = browser?.Trim();

        OperatingSystem = operatingSystem?.Trim();

        IsSuccess = isSuccess;

        FailureReason = failureReason?.Trim();

        LoggedAt = DateTime.UtcNow;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public string IpAddress { get; private set; } = default!;

    public string? Device { get; private set; }

    public string? Browser { get; private set; }

    public string? OperatingSystem { get; private set; }

    public bool IsSuccess { get; private set; }

    public string? FailureReason { get; private set; }

    public DateTime LoggedAt { get; private set; }

    public static Result<LoginHistory> Create(
        Guid userId,
        string ipAddress,
        string? device,
        string? browser,
        string? operatingSystem,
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
                ipAddress,
                device,
                browser,
                operatingSystem,
                isSuccess,
                failureReason));
    }
}