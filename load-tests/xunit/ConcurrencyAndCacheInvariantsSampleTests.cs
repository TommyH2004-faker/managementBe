// ============================================================================
// Mẫu kiểm thử Đồng thời & Bất biến Nghiệp vụ bằng xUnit + Testcontainers
// Yêu cầu gói NuGet khi tích hợp vào project test chuyên biệt:
//   dotnet add package Testcontainers.PostgreSql
//   dotnet add package Microsoft.AspNetCore.Mvc.Testing
// ============================================================================

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace EnterpriseTaskManagement.LoadTests.Samples;

public sealed class ConcurrencyAndCacheInvariantsSampleTests
{
    /// <summary>
    /// Kịch bản CC-01: 100 request đồng thời cập nhật cùng 1 TaskItem.
    /// Kỳ vọng: Nhờ cột hệ thống PostgreSQL xmin (IsRowVersion), chỉ các request tuần tự hợp lệ thành công,
    /// các request đụng độ phiên bản đồng thời phải trả 409 Conflict, tuyệt đối không ghi đè câm (lost update) và không 500.
    /// </summary>
    [Fact(Skip = "Chạy trên môi trường Testcontainers / Staging khi đo kiểm đồng thời")]
    public async Task Concurrent100Updates_OnSameTask_EnforcesXminOptimisticConcurrency_409()
    {
        using var http = CreateAuthenticatedClient(out var taskId);

        var tasks = Enumerable.Range(1, 100).Select(i =>
            http.PutAsJsonAsync($"/api/v1/tasks/{taskId}", new
            {
                title = $"Tiêu đề cập nhật đồng thời #{i}",
                description = $"Mô tả lần {i}",
                priority = 2,
                startDate = (string?)null,
                dueDate = (string?)null
            }));

        var responses = await Task.WhenAll(tasks);

        Assert.DoesNotContain(responses, r => (int)r.StatusCode >= 500);
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.Conflict);
    }

    /// <summary>
    /// Kịch bản CC-02: 50 request đồng thời kéo 50 Task khác nhau vào cùng 1 cột có WIP Limit = 5.
    /// Kỳ vọng: Tổng số task thực tế nằm trong cột đích sau khi hoàn tất KHÔNG ĐƯỢC vượt quá 5.
    /// (Dùng để phát hiện lỗi TOCTOU write-skew trên WipLimitChecker hiện tại và nghiệm thu sau khi khóa hàng KanbanColumn).
    /// </summary>
    [Fact(Skip = "Chạy trên môi trường Testcontainers / Staging khi đo kiểm WIP race condition")]
    public async Task Concurrent50Moves_IntoWip5Column_MustNeverExceedWipLimit()
    {
        using var http = CreateAuthenticatedClient(out _);
        var targetWip5ColumnId = Guid.Parse("00000000-0000-0000-0000-000000000031");
        Guid[] sourceTaskIds = GetSeeded50TodoTaskIds();

        var moveCalls = sourceTaskIds.Select((id, idx) =>
            http.PutAsJsonAsync($"/api/v1/tasks/{id}/move", new
            {
                columnId = targetWip5ColumnId,
                position = idx
            }));

        var results = await Task.WhenAll(moveCalls);
        Assert.DoesNotContain(results, r => (int)r.StatusCode >= 500);

        var successCount = results.Count(r => r.StatusCode == HttpStatusCode.OK);
        Assert.True(successCount <= 5, $"Vi phạm WIP Limit! Có {successCount} task lọt vào cột WIP=5.");
    }

    /// <summary>
    /// Kịch bản INV-01: Kiểm chứng bất biến nghiệp vụ khi bật Redis Cache cho UserSessions.
    /// Thu hồi phiên (RevokeSession) phải làm AccessToken của phiên đó nhận 401 NGAY LẬP TỨC (< 50ms),
    /// không được sống sót hết thời gian TTL của cache.
    /// </summary>
    [Fact(Skip = "Chạy khi nghiệm thu Redis Session Cache Invalidation")]
    public async Task RevokeSession_WithRedisCacheEnabled_Returns401Immediately()
    {
        using var userClient = LoginNewSessionClient(out var sessionId);
        using var adminClient = CreateAdminClient();

        var beforeRevoke = await userClient.GetAsync("/api/v1/dashboard/summary");
        Assert.Equal(HttpStatusCode.OK, beforeRevoke.StatusCode);

        var revokeRes = await adminClient.DeleteAsync($"/api/v1/sessions/{sessionId}");
        Assert.True(revokeRes.IsSuccessStatusCode);

        // Ngay lập tức gọi lại bằng chính JWT còn hạn chữ ký: bắt buộc phải bị chặn 401
        var afterRevoke = await userClient.GetAsync("/api/v1/dashboard/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, afterRevoke.StatusCode);
    }

    private static HttpClient CreateAuthenticatedClient(out Guid sampleTaskId)
    {
        sampleTaskId = Guid.Empty;
        var client = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "REPLACE_TOKEN");
        return client;
    }

    private static HttpClient LoginNewSessionClient(out Guid sessionId)
    {
        sessionId = Guid.Empty;
        return new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
    }

    private static HttpClient CreateAdminClient()
        => new() { BaseAddress = new Uri("http://localhost:5000") };

    private static Guid[] GetSeeded50TodoTaskIds()
        => Enumerable.Range(1, 50).Select(_ => Guid.NewGuid()).ToArray();
}
