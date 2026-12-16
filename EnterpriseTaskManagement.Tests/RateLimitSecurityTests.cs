using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnterpriseTaskManagement.Tests.TestInfrastructure;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử giới hạn tần suất (Rate Limiting -> 429 Too Many Requests)
/// cho 2 endpoint nhạy cảm: gửi tin nhắn AI Chat (ai-user) và Đăng nhập (auth-strict).
/// </summary>
public sealed class RateLimitSecurityTests
{
    [Fact]
    public async Task Security2_AiChatRateLimit_ExceedingLimit_Returns429()
    {
        // 1. Arrange: Bật API với giới hạn 3 tin nhắn AI / 60 giây và tạo sẵn 1 hội thoại
        await using var factory = new RateLimitApiFactory(aiPermitLimit: 3);
        var token = await factory.SeedAdminTokenAsync();
        using var client = factory.CreateAuthenticatedClient(token);

        var createConvResp = await client.PostAsJsonAsync("/ai-chat/conversations", new { title = "Test Rate Limit" });
        Assert.Equal(HttpStatusCode.OK, createConvResp.StatusCode);

        Guid convId;
        using (var doc = JsonDocument.Parse(await createConvResp.Content.ReadAsStringAsync()))
            convId = doc.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        // 2. Act & Assert: 3 tin nhắn đầu nằm trong hạn mức (không bị 429)
        for (int i = 1; i <= 3; i++)
        {
            var resp = await client.PostAsJsonAsync($"/ai-chat/conversations/{convId}/messages", new
            {
                message = $"Câu hỏi thử nghiệm {i}",
                includeSources = false
            });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, resp.StatusCode);
        }

        // Tin nhắn thứ 4 vượt hạn mức -> phải trả 429 TOO_MANY_REQUESTS
        var throttled = await client.PostAsJsonAsync($"/ai-chat/conversations/{convId}/messages", new
        {
            message = "Câu hỏi vượt ngưỡng 4",
            includeSources = false
        });
        var body = await throttled.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.Equal("TOO_MANY_REQUESTS", TestHelpers.ExtractErrorCode(body));
    }

    [Fact]
    public async Task Security3_AuthLoginRateLimit_ExceedingLimit_Returns429()
    {
        // 1. Arrange: Bật API với giới hạn 3 lần đăng nhập / 60 giây
        await using var factory = new RateLimitApiFactory(authPermitLimit: 3);
        using var client = factory.CreateClient();
        var payload = new { identifier = "nonexistent@company.com", password = "WrongPassword@123" };

        // 2. Act & Assert: 3 lần đầu nằm trong hạn mức
        for (int i = 1; i <= 3; i++)
        {
            var resp = await client.PostAsJsonAsync("/auth/login", payload);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, resp.StatusCode);
        }

        // Lần thứ 4 vượt hạn mức -> phải trả 429 TOO_MANY_REQUESTS
        var throttled = await client.PostAsJsonAsync("/auth/login", payload);
        var body = await throttled.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.Equal("TOO_MANY_REQUESTS", TestHelpers.ExtractErrorCode(body));
    }
}
