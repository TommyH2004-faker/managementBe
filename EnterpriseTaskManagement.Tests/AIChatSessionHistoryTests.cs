using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.Commands.RenameConversation;
using EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetConversations;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class AIChatSessionHistoryTests
{
    private static ApplicationDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_aichat_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    private static ICurrentUser MockUser(Guid userId)
    {
        var mock = new Mock<ICurrentUser>();
        mock.SetupGet(u => u.UserId).Returns(userId);
        return mock.Object;
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsLatestMessages_InChronologicalOrder()
    {
        await using var db = CreateDb();
        var repo = new AIConversationRepository(db);
        var userId = Guid.NewGuid();
        var conv = AIConversation.Create(userId, "Phiên test thứ tự").Value!;
        await repo.AddAsync(conv);

        for (var i = 1; i <= 15; i++)
        {
            var msg = AIChatMessage.Create(conv.Id, i % 2 == 1 ? "user" : "assistant", $"Tin nhắn số {i}").Value!;
            typeof(AIChatMessage)
                .GetProperty(nameof(AIChatMessage.CreatedAt))!
                .SetValue(msg, DateTime.UtcNow.AddMinutes(i));
            await repo.AddMessageAsync(msg);
        }

        await repo.SaveChangesAsync();

        var latestFive = await repo.GetMessagesAsync(conv.Id, limit: 5);

        Assert.Equal(5, latestFive.Count);
        Assert.Equal(
            new[] { "Tin nhắn số 11", "Tin nhắn số 12", "Tin nhắn số 13", "Tin nhắn số 14", "Tin nhắn số 15" },
            latestFive.Select(m => m.Content).ToArray());
    }

    [Fact]
    public async Task GetConversations_ReturnsMessageCount_Preview_AndFiltersBySearchAndOwner()
    {
        await using var db = CreateDb();
        var repo = new AIConversationRepository(db);
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        var convA1 = AIConversation.Create(userA, "Tiến độ dự án ERP").Value!;
        var convA2 = AIConversation.Create(userA, "Quy trình duyệt Kanban").Value!;
        var convB1 = AIConversation.Create(userB, "Phiên riêng của người B").Value!;

        await repo.AddAsync(convA1);
        await repo.AddAsync(convA2);
        await repo.AddAsync(convB1);

        var m1 = AIChatMessage.Create(convA1.Id, "user", "Dự án ERP đạt bao nhiêu phần trăm?").Value!;
        var m2 = AIChatMessage.Create(convA1.Id, "assistant", "**Dự án ERP** hiện đạt 78% với 2 việc quá hạn.").Value!;
        typeof(AIChatMessage).GetProperty(nameof(AIChatMessage.CreatedAt))!.SetValue(m1, DateTime.UtcNow.AddMinutes(-5));
        typeof(AIChatMessage).GetProperty(nameof(AIChatMessage.CreatedAt))!.SetValue(m2, DateTime.UtcNow.AddMinutes(-4));
        await repo.AddMessageAsync(m1);
        await repo.AddMessageAsync(m2);
        convA1.UpdateLastMessage();

        var m3 = AIChatMessage.Create(convA2.Id, "user", "Khi nào cần từ chối duyệt thẻ?").Value!;
        await repo.AddMessageAsync(m3);

        await repo.SaveChangesAsync();

        var handler = new GetConversationsQueryHandler(repo, MockUser(userA));

        var allRes = await handler.Handle(new GetConversationsQuery(), CancellationToken.None);
        Assert.True(allRes.IsSuccess);
        Assert.Equal(2, allRes.Value!.Count);
        Assert.DoesNotContain(allRes.Value!, c => c.Id == convB1.Id);

        var erp = allRes.Value!.Single(c => c.Id == convA1.Id);
        Assert.Equal(2, erp.MessageCount);
        Assert.Equal("assistant", erp.LastMessageRole);
        Assert.Contains("Dự án ERP hiện đạt 78%", erp.LastMessagePreview);

        // Tìm theo nội dung tin nhắn bên trong session
        var searchRes = await handler.Handle(new GetConversationsQuery("78%"), CancellationToken.None);
        Assert.True(searchRes.IsSuccess);
        Assert.Single(searchRes.Value!);
        Assert.Equal(convA1.Id, searchRes.Value![0].Id);
    }

    [Fact]
    public async Task RenameConversation_UpdatesForOwner_AndBlocksOtherUsers()
    {
        await using var db = CreateDb();
        var repo = new AIConversationRepository(db);
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        var conv = AIConversation.Create(ownerId, "Cuộc trò chuyện mới").Value!;
        await repo.AddAsync(conv);
        await repo.SaveChangesAsync();

        // Người khác không được đổi tên (403 Forbidden)
        var forbiddenHandler = new RenameConversationCommandHandler(repo, MockUser(otherId));
        var forbiddenResult = await forbiddenHandler.Handle(
            new RenameConversationCommand(conv.Id, "Hack title"),
            CancellationToken.None);

        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, forbiddenResult.Error.Type);

        // Tiêu đề rỗng bị chặn (400 Validation)
        var ownerHandler = new RenameConversationCommandHandler(repo, MockUser(ownerId));
        var invalidResult = await ownerHandler.Handle(
            new RenameConversationCommand(conv.Id, "   "),
            CancellationToken.None);
        Assert.True(invalidResult.IsFailure);
        Assert.Equal(ErrorType.Validation, invalidResult.Error.Type);

        // Chủ sở hữu đổi tên thành công và lưu DB
        var okResult = await ownerHandler.Handle(
            new RenameConversationCommand(conv.Id, "Báo cáo tiến độ quý 4"),
            CancellationToken.None);

        Assert.True(okResult.IsSuccess);
        Assert.Equal("Báo cáo tiến độ quý 4", okResult.Value!.Title);

        var reloaded = await repo.GetByIdAsync(conv.Id);
        Assert.Equal("Báo cáo tiến độ quý 4", reloaded!.Title);
    }
}
