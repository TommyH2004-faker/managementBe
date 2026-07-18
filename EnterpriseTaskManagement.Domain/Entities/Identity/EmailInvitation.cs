using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

/// <summary>
/// Represents an invitation sent to a user's email.
/// </summary>
public sealed class EmailInvitation : AuditableEntity
{
    private EmailInvitation()
    {
    }

    private EmailInvitation(
        Guid userId,
        string email,
        string token,
        DateTime expiresAt)
    {
        UserId = userId;
        Email = email.Trim();
        Token = token.Trim();
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public string Email { get; private set; } = default!;

    public string Token { get; private set; } = default!;

    public DateTime ExpiresAt { get; private set; }

    public bool IsAccepted { get; private set; }

    public DateTime? AcceptedAt { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public static Result<EmailInvitation> Create(
        Guid userId,
        string email,
        string token,
        DateTime expiresAt)
    {
        if (userId == Guid.Empty)
            return Result.Failure<EmailInvitation>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure<EmailInvitation>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(token))
            return Result.Failure<EmailInvitation>(
                CommonErrors.Validation);

        return Result.Success(
            new EmailInvitation(
                userId,
                email,
                token,
                expiresAt));
    }

    public Result Accept()
    {
        if (IsAccepted)
            return Result.Failure(
                CommonErrors.Validation);

        if (IsExpired)
            return Result.Failure(
                CommonErrors.Validation);

        IsAccepted = true;
        AcceptedAt = DateTime.UtcNow;

        return Result.Success();
    }
}