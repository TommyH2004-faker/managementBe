using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.IntegrationEvents.User;
using EnterpriseTaskManagement.Domain.Events.User;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.HandlerEvents.User.Forgotpassword;

public class ForgotpasswordIntergrationEventHandle : INotificationHandler<ForgotPasswordIntegrationEvent>
{
    private readonly IEmailService _emailService;
    public ForgotpasswordIntergrationEventHandle(IEmailService emailService)
    {
        _emailService = emailService;
    }
    public async Task Handle(ForgotPasswordIntegrationEvent notification, CancellationToken cancellationToken)
    {
        await _emailService.SendRegistrationEmailAsync
        (notification.Email, "Tài khoản của bạn đã được cấp lại mật khẩu tạm thời", 
        $"Mật khẩu tạm thời: {notification.TemporaryPassword} hãy dùng nó để dăng nhập và đổi mật khẩu mới.", cancellationToken);
    }
}
