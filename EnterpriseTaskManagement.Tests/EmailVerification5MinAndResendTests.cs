using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Features.Auth.ResendVerification;
using EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Events.User;
using EnterpriseTaskManagement.Domain.Events.User.Active;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace EnterpriseTaskManagement.Tests;

public sealed class EmailVerification5MinAndResendTests
{
    [Fact]
    public async Task ResendVerification_InvalidatesOldLinks_AndCreates5MinuteUrlSafeToken()
    {
        var user = User.Register(
            Username.Create("resenduser01").Value!,
            Email.Create("resenduser01@gmail.com").Value!,
            PasswordCredential.Create("hash-val", "BCrypt"),
            "Nguyen",
            "Test",
            Gender.Male).Value!;

        var userRepo = new Mock<IUserRepository>();
        userRepo
            .Setup(x => x.GetByEmailAsync("resenduser01@gmail.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        EmailVerification? savedVerification = null;
        var verifRepo = new Mock<IEmailVerificationRepository>();
        verifRepo
            .Setup(x => x.InvalidatePendingByUserIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Verifiable();
        verifRepo
            .Setup(x => x.GetByCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmailVerification?)null);
        verifRepo
            .Setup(x => x.AddAsync(It.IsAny<EmailVerification>(), It.IsAny<CancellationToken>()))
            .Callback<EmailVerification, CancellationToken>((v, _) => savedVerification = v)
            .Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new ResendVerificationCommandHandler(userRepo.Object, verifRepo.Object, uow.Object);
        var before = DateTime.UtcNow;
        var result = await handler.Handle(new ResendVerificationCommand("resenduser01@gmail.com"), CancellationToken.None);
        var after = DateTime.UtcNow;

        Assert.True(result.IsSuccess);
        verifRepo.Verify(x => x.InvalidatePendingByUserIdAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(savedVerification);
        Assert.True(savedVerification!.ExpiresAt >= before.AddMinutes(4.9) && savedVerification.ExpiresAt <= after.AddMinutes(5.1));
        Assert.True(savedVerification.Code.Length >= 32);
        Assert.DoesNotContain("+", savedVerification.Code);
        Assert.DoesNotContain("/", savedVerification.Code);
        Assert.DoesNotContain("=", savedVerification.Code);
    }

    [Fact]
    public void ExpireNow_ImmediatelyInvalidatesUnverifiedToken()
    {
        var token = EmailVerification.Create(
            Guid.NewGuid(),
            "oldlink@gmail.com",
            "oldlink",
            "urlSafeToken1234567890",
            DateTime.UtcNow.AddMinutes(EmailVerification.DefaultExpiryMinutes)).Value!;

        Assert.False(token.IsExpired);

        token.ExpireNow();

        Assert.True(token.IsExpired);
        var verifyResult = token.Verify();
        Assert.True(verifyResult.IsFailure);
        Assert.Equal(UserErrors.EmailVerificationExpired, verifyResult.Error);
    }

    [Fact]
    public void VerifyEmailValidator_AcceptsUrlSafeTokensAndLegacy6DigitCodes()
    {
        var validator = new VerifyEmailCommandValidator();

        Assert.True(validator.Validate(new VerifyEmailCommand("a@gmail.com", "123456")).IsValid);
        Assert.True(validator.Validate(new VerifyEmailCommand("a@gmail.com", "AbCdEf0123456789_-xyzABCDEF0123456789abcdef")).IsValid);
        Assert.False(validator.Validate(new VerifyEmailCommand("a@gmail.com", "123")).IsValid);
        Assert.False(validator.Validate(new VerifyEmailCommand("a@gmail.com", "bad code!")).IsValid);
    }

    [Fact]
    public async Task ActivationEmailTemplate_HasLinkAnd5Minutes_WithoutStandaloneCodeBox()
    {
        string? capturedBody = null;
        var emailService = new Mock<IEmailService>();
        emailService
            .Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, _, body, _) => capturedBody = body)
            .Returns(Task.CompletedTask);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppUrls:FrontendBaseUrl"] = "https://www.minhhiep2534.id.vn"
            })
            .Build();

        var handler = new EmailRegistedIntergrationHandle(emailService.Object, config);
        await handler.Handle(
            new EmailRegistedIntergrationEvent(Guid.NewGuid(), "nv01@gmail.com", "nv01", "secretUrlToken_1234567890"),
            CancellationToken.None);

        Assert.NotNull(capturedBody);
        Assert.Contains("https://www.minhhiep2534.id.vn/verify-email?email=nv01%40gmail.com&amp;code=secretUrlToken_1234567890", capturedBody!);
        Assert.Contains("5 phút", capturedBody!);
        Assert.DoesNotContain("30 phút", capturedBody!);
        Assert.DoesNotContain("letter-spacing:7px", capturedBody!);
    }
}
