using EnterpriseTaskManagement.Domain.Common.ValueObjects;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

/// <summary>
/// Represents a user's password credential.
/// </summary>
public sealed class PasswordCredential : ValueObject
{
    private PasswordCredential()
    {
    }

    private PasswordCredential(
        string hash,
        string algorithm,
        DateTime changedAt,
        bool mustChangePassword)
    {
        Hash = hash;
        Algorithm = algorithm;
        ChangedAt = changedAt;
        MustChangePassword = mustChangePassword;
    }

    /// <summary>
    /// Password hash.
    /// </summary>
    public string Hash { get; private set; } = default!;

    /// <summary>
    /// BCrypt / Argon2 / PBKDF2...
    /// </summary>
    public string Algorithm { get; private set; } = default!;

    public DateTime ChangedAt { get; private set; }

    public bool MustChangePassword { get; private set; }

    public static PasswordCredential Create(
        string hash,
        string algorithm,
        bool mustChangePassword = false)
    {
        return new PasswordCredential(
            hash,
            algorithm,
            DateTime.UtcNow,
            mustChangePassword);
    }

    public PasswordCredential Change(
        string newHash,
        string algorithm)
    {
        return new PasswordCredential(
            newHash,
            algorithm,
            DateTime.UtcNow,
            false);
    }

    public PasswordCredential ForceChange()
    {
        return new PasswordCredential(
            Hash,
            Algorithm,
            ChangedAt,
            true);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Hash;
        yield return Algorithm;
        yield return MustChangePassword;
    }
}