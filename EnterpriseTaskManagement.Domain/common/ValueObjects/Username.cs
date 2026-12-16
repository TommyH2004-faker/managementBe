using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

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
                    "Tên đăng nhập không được để trống.",
                    ErrorType.Validation));

        username = username.Trim().ToLowerInvariant();

        if (username.Length < 3 || username.Length > 30)
            return Result.Failure<Username>(
                new Error(
                    "Username.Invalid",
                    "Tên đăng nhập phải có độ dài từ 3 đến 30 ký tự.",
                    ErrorType.Validation));

        return Result.Success(new Username(username));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
        => Value;
}