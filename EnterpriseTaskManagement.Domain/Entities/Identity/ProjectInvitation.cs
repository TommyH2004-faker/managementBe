using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Domain.Entities.ProjectManagement;

/// <summary>
/// Represents an invitation sent to an email address to join a project.
/// </summary>
public sealed class ProjectInvitation : AuditableEntity
{
    private ProjectInvitation()
    {
    }

    private ProjectInvitation(
        Guid projectId,
        Guid invitedByUserId,
        Guid roleId,
        string email,
        string token,
        DateTime expiresAt)
    {
        ProjectId = projectId;
        InvitedByUserId = invitedByUserId;
        RoleId = roleId;
        Email = email.Trim();
        Token = token.Trim();
        ExpiresAt = expiresAt;
    }

    /// <summary>
    /// Project that the user is invited to join.
    /// </summary>
    public Guid ProjectId { get; private set; }

    public Project Project { get; private set; } = default!;

    /// <summary>
    /// User who sent the invitation.
    /// </summary>
    public Guid InvitedByUserId { get; private set; }

    public User InvitedByUser { get; private set; } = default!;

    /// <summary>
    /// Role that will be assigned to the user after accepting
    /// the invitation.
    /// </summary>
    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = default!;

    /// <summary>
    /// Email address of the invited user.
    /// </summary>
    public string Email { get; private set; } = default!;

    /// <summary>
    /// Token used to accept the project invitation.
    /// </summary>
    public string Token { get; private set; } = default!;

    public DateTime ExpiresAt { get; private set; }

    public bool IsAccepted { get; private set; }

    public DateTime? AcceptedAt { get; private set; }

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public static Result<ProjectInvitation> Create(
        Guid projectId,
        Guid invitedByUserId,
        Guid roleId,
        string email,
        string token,
        DateTime expiresAt)
    {
        if (projectId == Guid.Empty)
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        if (invitedByUserId == Guid.Empty)
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        if (roleId == Guid.Empty)
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            return Result.Failure<ProjectInvitation>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new ProjectInvitation(
                projectId,
                invitedByUserId,
                roleId,
                email,
                token,
                expiresAt));
    }

    /// <summary>
    /// Accepts the project invitation.
    /// </summary>
    public Result Accept()
    {
        if (IsAccepted)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (IsExpired)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        IsAccepted = true;
        AcceptedAt = DateTime.UtcNow;

        return Result.Success();
    }
}