using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class AuthSelfRegistrationTests
{
    [Fact]
    public async Task Register_WhenSelfRegistrationIsDisabled_ReturnsForbiddenWithoutCreatingUser()
    {
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        var controller = CreateController(mediator.Object, allowSelfRegistration: false);

        var result = await controller.Register(
            new CreateUserCommand(
                "new.user",
                "new.user@example.com",
                "Password@123",
                "New",
                "User",
                Gender.Other),
            CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, response.StatusCode);
        Assert.Equal(
            "Auth.SelfRegistrationDisabled",
            response.Value?.GetType().GetProperty("code")?.GetValue(response.Value));
        mediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void PublicConfig_ReportsConfiguredRegistrationState(
        bool? configuredValue,
        bool expectedValue)
    {
        var controller = CreateController(
            new Mock<IMediator>().Object,
            configuredValue);

        var response = Assert.IsType<OkObjectResult>(controller.GetPublicConfig());
        var actualValue = response.Value?.GetType()
            .GetProperty("allowSelfRegistration")
            ?.GetValue(response.Value);

        Assert.Equal(expectedValue, actualValue);
    }

    private static AuthController CreateController(
        IMediator mediator,
        bool? allowSelfRegistration)
    {
        var values = new Dictionary<string, string?>();
        if (allowSelfRegistration.HasValue)
        {
            values["Security:AllowSelfRegistration"] = allowSelfRegistration.Value.ToString();
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        return new AuthController(
            mediator,
            configuration,
            new Mock<ICurrentUser>().Object,
            new Mock<IJwtProvider>().Object,
            new Mock<IWebHostEnvironment>().Object);
    }
}
