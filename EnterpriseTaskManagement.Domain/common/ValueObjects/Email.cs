using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

public sealed class Email : ValueObject
{
    private static readonly Regex StrictEmailRegex = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9-]+(\.[a-zA-Z0-9-]+)*\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> CommonGmailTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        "gmai.com",
        "gmial.com",
        "gamil.com",
        "gnail.com",
        "gmail.con",
        "gmail.co",
        "gmail.cm",
        "gmail.vn"
    };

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
        {
            return Result.Failure<Email>(
                new Error("Email.Empty", "Email không được để trống.", ErrorType.Validation));
        }

        email = email.Trim().ToLowerInvariant();

        if (email.Contains("..", StringComparison.Ordinal) || !StrictEmailRegex.IsMatch(email))
        {
            return Result.Failure<Email>(
                new Error("Email.Invalid", "Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com).", ErrorType.Validation));
        }

        var parts = email.Split('@');
        if (parts.Length != 2 ||
            parts[0].StartsWith('.') ||
            parts[0].EndsWith('.'))
        {
            return Result.Failure<Email>(
                new Error("Email.Invalid", "Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com).", ErrorType.Validation));
        }

        var domain = parts[1];
        if (CommonGmailTypos.Contains(domain) ||
            (domain.StartsWith("gmail.", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(domain, "gmail.com", StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure<Email>(
                new Error("Email.InvalidGmail", "Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com).", ErrorType.Validation));
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email);
            if (!string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<Email>(
                    new Error("Email.Invalid", "Địa chỉ Email không hợp lệ.", ErrorType.Validation));
            }
        }
        catch
        {
            return Result.Failure<Email>(
                new Error("Email.Invalid", "Địa chỉ Email không hợp lệ.", ErrorType.Validation));
        }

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
}
