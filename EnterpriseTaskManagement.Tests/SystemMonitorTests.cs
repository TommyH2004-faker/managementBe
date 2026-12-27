using System.Text.Json;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.API.Hubs;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.Outbox;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class SystemMonitorTests
{
    private sealed record EmailRegistedIntergrationEvent(Guid Id) : IIntegrationEvent;

    private static ApplicationDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_sysmon_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    [Fact]
    public void SystemMonitorController_IsStrictlyRestrictedToSuperAdmin()
    {
        var attrs = typeof(SystemMonitorController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .OfType<AuthorizeAttribute>()
            .ToList();

        Assert.Contains(attrs, a => string.Equals(a.Roles, "SUPER_ADMIN", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetHealthSummary_ReturnsLocalizedOutbox_Resources_Alerts_AndNeverLeaksSecrets()
    {
        await using var db = CreateDb();

        var pendingMsg = new OutboxMessage(Guid.NewGuid(), new EmailRegistedIntergrationEvent(Guid.NewGuid()), "{}");
        var completedMsg = new OutboxMessage(Guid.NewGuid(), new EmailRegistedIntergrationEvent(Guid.NewGuid()), "{}");
        completedMsg.MarkProcessed();
        var deadLetterMsg = new OutboxMessage(Guid.NewGuid(), new EmailRegistedIntergrationEvent(Guid.NewGuid()), "{}");
        deadLetterMsg.MarkFailed("SMTP BadCredentials password=secret123", maxRetry: 1);

        db.OutboxMessages.AddRange(pendingMsg, completedMsg, deadLetterMsg);
        await db.SaveChangesAsync();

        var tracker = new Mock<IChatConnectionTracker>();
        tracker.Setup(t => t.GetOnlineUsers()).Returns(new[] { Guid.NewGuid(), Guid.NewGuid() });

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["APP_VERSION"] = "sha-test1234",
                ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "https://otlp-gateway.grafana.net/otlp",
                ["OTEL_EXPORTER_OTLP_HEADERS"] = "Authorization=Basic SUPER_SECRET_SHOULD_NOT_LEAK",
                ["WebPush:Enabled"] = "true"
            })
            .Build();

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");
        env.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());

        var controller = new SystemMonitorController(db, tracker.Object, config, env.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var actionResult = await controller.GetHealthSummary(CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var json = JsonSerializer.Serialize(ok.Value);

        // Không bao giờ rò rỉ token/header OTLP hoặc password trong lỗi ra response
        Assert.DoesNotContain("SUPER_SECRET_SHOULD_NOT_LEAK", json);
        Assert.DoesNotContain("secret123", json);

        using var doc = JsonDocument.Parse(json);
        var data = doc.RootElement.GetProperty("data");

        Assert.Equal("Degraded", data.GetProperty("overallStatus").GetString());
        Assert.Contains("cần kiểm tra", data.GetProperty("statusTitle").GetString());
        Assert.True(data.GetProperty("alerts").GetArrayLength() >= 1);

        Assert.Equal("sha-test1234", data.GetProperty("runtime").GetProperty("appVersion").GetString());
        Assert.True(data.GetProperty("runtime").GetProperty("totalMemoryMb").GetDouble() > 0);
        Assert.True(data.GetProperty("disk").GetProperty("totalGb").GetDouble() > 0);
        Assert.True(data.GetProperty("database").GetProperty("healthy").GetBoolean());
        Assert.Equal(2, data.GetProperty("realtime").GetProperty("onlineUsersCount").GetInt32());

        var outbox = data.GetProperty("outbox");
        Assert.Equal(1, outbox.GetProperty("pending").GetInt32());
        Assert.Equal(1, outbox.GetProperty("completed").GetInt32());
        Assert.Equal(1, outbox.GetProperty("deadLetter").GetInt32());
        var firstIssue = outbox.GetProperty("recentIssues")[0];
        Assert.Equal("Gửi email kích hoạt tài khoản", firstIssue.GetProperty("displayName").GetString());

        var integrations = data.GetProperty("integrations");
        Assert.True(integrations.GetProperty("openTelemetryEnabled").GetBoolean());
        Assert.True(integrations.GetProperty("webPushEnabled").GetBoolean());
        Assert.False(integrations.GetProperty("geminiAiConfigured").GetBoolean());
    }
}
