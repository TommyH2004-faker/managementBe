using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

public sealed class Username : ValueObject
{
    private Username()
    {
    }

    private Username(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Username> Create(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return Result.Failure<Username>(
                new Error(
                    "Username.Required",
                    "Username is required."));

        username = username.Trim().ToLowerInvariant();

        if (username.Length < 4)
            return Result.Failure<Username>(
                new Error(
                    "Username.Invalid",
                    "Username must contain at least 4 characters."));

        return Result.Success(new Username(username));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
        => Value;
}