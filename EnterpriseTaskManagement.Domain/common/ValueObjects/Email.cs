

using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

public sealed class Email : ValueObject
{
    private Email()
    {
    }

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; private set; } = default!;

    public static Result<Email> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure<Email>(new Error("Email.Empty", "Email không được để trống")); // Dòng này bạn đã làm đúng!

        email = email.Trim().ToLowerInvariant();

        try
        {
            var address = new System.Net.Mail.MailAddress(email);

            if (address.Address != email)
                // Sửa: Đổi Result<Email>.Failure thành Result.Failure<Email>
                return Result.Failure<Email>(new Error("Email.Invalid", "Email không hợp lệ")); 
        }
        catch
        {
            // Sửa: Đổi Result<Email>.Failure thành Result.Failure<Email>
            return Result.Failure<Email>(new Error("Email.Invalid", "Email không hợp lệ"));
        }

        // Sửa: Đổi Result<Email>.Success thành Result.Success 
        // (C# sẽ tự hiểu <Email> dựa vào tham số truyền vào)
        return Result.Success(new Email(email)); 
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
    {
        return Value;
    }

    public static implicit operator string(Email email)
        => email.Value;
}