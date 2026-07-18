namespace EnterpriseTaskManagement.Domain.Common.Results;

/// <summary>
/// Represents an application error.
/// </summary>
public sealed record Error(
    string Code,
    string Description)
{
    public static readonly Error None =
        new(string.Empty, string.Empty);

    public static readonly Error NullValue =
        new(
            "General.Null",
            "Null value was provided.");
}