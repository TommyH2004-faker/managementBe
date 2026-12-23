using System;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;

public sealed class CreateEmployeeCommandValidator
    : AbstractValidator<CreateEmployeeCommand>
{
    private const string StrictEmailRegex = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9-]+(\.[a-zA-Z0-9-]+)*\.[a-zA-Z]{2,}$";

    private static readonly HashSet<string> CommonGmailTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        "gmai.com", "gmial.com", "gamil.com", "gnail.com", "gmail.con", "gmail.co", "gmail.cm", "gmail.vn"
    };

    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeCode)
            .NotEmpty()
            .When(x => !x.PendingUserId.HasValue || x.PendingUserId.Value == Guid.Empty)
            .WithMessage("Vui lòng nhập mã nhân viên.");

        RuleFor(x => x.EmployeeCode)
            .MinimumLength(4)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.EmployeeCode));

        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessage("Vui lòng nhập họ và tên nhân viên.")
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Vui lòng nhập email.")
            .MaximumLength(255);

        RuleFor(x => x.Email)
            .Matches(StrictEmailRegex)
            .When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com).");

        RuleFor(x => x.Email)
            .Must(email => !IsGmailTypo(email))
            .When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com).");

        RuleFor(x => x.DepartmentId)
            .NotEmpty()
            .WithMessage("Vui lòng chọn phòng ban.");

        RuleFor(x => x.PositionId)
            .NotEmpty()
            .WithMessage("Vui lòng chọn chức vụ.");
    }

    private static bool IsGmailTypo(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var parts = email.Trim().Split('@');
        if (parts.Length != 2)
            return false;

        var domain = parts[1].ToLowerInvariant();
        if (CommonGmailTypos.Contains(domain))
            return true;

        return domain.StartsWith("gmail.", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(domain, "gmail.com", StringComparison.OrdinalIgnoreCase);
    }
}
