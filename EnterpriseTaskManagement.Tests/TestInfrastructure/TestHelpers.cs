using System.Text.Json;

namespace EnterpriseTaskManagement.Tests.TestInfrastructure;

/// <summary>
/// Các hàm hỗ trợ dùng chung giúp bài test đọc ngắn gọn, rõ ý định.
/// </summary>
internal static class TestHelpers
{
    /// <summary>
    /// Đọc mã lỗi (errorCode / code / error.code) từ JSON phản hồi của API.
    /// </summary>
    public static string? ExtractErrorCode(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            if (root.TryGetProperty("errorCode", out var ec) && ec.ValueKind == JsonValueKind.String)
                return ec.GetString();

            if (root.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                return c.GetString();

            if (root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.Object &&
                err.TryGetProperty("code", out var nested) && nested.ValueKind == JsonValueKind.String)
                return nested.GetString();
        }
        catch
        {
            // Bỏ qua nếu response không phải JSON
        }

        return null;
    }

    /// <summary>
    /// Chạy nhiều tác vụ SONG SONG tại cùng đúng 1 thời điểm (dùng vạch xuất phát TaskCompletionSource)
    /// để ép xảy ra tranh chấp thật giống như nhiều người bấm nút cùng lúc.
    /// </summary>
    public static async Task<T[]> RunConcurrentlyAsync<T>(IEnumerable<Func<Task<T>>> actions)
    {
        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var runningTasks = actions.Select(action => Task.Run(async () =>
        {
            await startGate.Task; // Tất cả đứng chờ ở vạch xuất phát
            return await action();
        })).ToArray();

        startGate.SetResult(); // Bấm cò xuất phát cùng lúc
        return await Task.WhenAll(runningTasks);
    }
}
