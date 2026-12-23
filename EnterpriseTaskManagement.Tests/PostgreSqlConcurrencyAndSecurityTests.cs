using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Tests.TestInfrastructure;
using Xunit.Abstractions;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Bộ kiểm thử tích hợp chạy trên PostgreSQL 15 THẬT (Npgsql + đủ Migrations + EnableRetryOnFailure).
/// Mỗi bài test đều theo đúng 3 bước: Arrange (Chuẩn bị) -> Act (Thực thi) -> Assert (Kiểm tra).
/// Phần hạ tầng dựng DB tạm và seed dữ liệu nằm gọn trong TestInfrastructure/PostgreSqlTestApiFactory.cs.
/// </summary>
[Trait("Category", "PostgreSql")]
public sealed class PostgreSqlConcurrencyAndSecurityTests
{
    private const int ConcurrencyLoops = 20;
    private readonly ITestOutputHelper _output;

    public PostgreSqlConcurrencyAndSecurityTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // =========================================================================
    // TH1-400: Cập nhật công việc mà không gửi kèm version -> 400 Bad Request
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH1_UpdateTask_WithoutVersion_Returns400()
    {
        // 1. Arrange
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        // 2. Act: Gửi PUT thiếu trường version
        var resp = await client.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
        {
            title = "Tiêu đề mới không có version",
            description = "Mô tả",
            priority = 2
        });

        // 3. Assert
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal("Task.VersionRequired", TestHelpers.ExtractErrorCode(body));
    }

    // =========================================================================
    // TH1: 2 người cùng sửa 1 công việc với cùng phiên bản xmin (lặp 20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH1_ConcurrentUpdateSameVersion_20Loops_OneSucceedsOneGets409()
    {
        // 1. Arrange
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            using var clientA = factory.CreateAuthenticatedClient(ctx.AdminToken);
            using var clientB = factory.CreateAuthenticatedClient(ctx.AdminToken);

            // Lấy phiên bản xmin hiện tại của công việc
            uint currentVersion;
            using (var doc = JsonDocument.Parse(await clientA.GetStringAsync($"/api/v1/tasks/{ctx.TodoTaskId}")))
                currentVersion = doc.RootElement.GetProperty("data").GetProperty("version").GetUInt32();
            Assert.True(currentVersion > 0);

            // 2. Act: Cả 2 người cùng bấm Lưu với cùng currentVersion tại 1 thời điểm
            var responses = await TestHelpers.RunConcurrentlyAsync(new Func<Task<HttpResponseMessage>>[]
            {
                () => clientA.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
                {
                    title = $"PG Loop {loop} - User A",
                    description = $"Desc A {loop}",
                    priority = 2,
                    version = currentVersion
                }),
                () => clientB.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
                {
                    title = $"PG Loop {loop} - User B",
                    description = $"Desc B {loop}",
                    priority = 3,
                    version = currentVersion
                })
            });

            // 3. Assert: Đúng 1 người lưu thành công (200), người kia bị chặn (409)
            var okCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
            var conflictCount = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.True(okCount == 1 && conflictCount == 1,
                $"Vòng {loop}: Kỳ vọng 1 OK và 1 Conflict (409), thực tế: [{responses[0].StatusCode}, {responses[1].StatusCode}]");
        }

        // Xác minh EF Core thực sự gửi câu UPDATE có kiểm tra xmin xuống PostgreSQL
        var xminUpdateSql = factory.SqlCapture.Commands.FirstOrDefault(s =>
            s.Contains("UPDATE", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("TaskItems", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("xmin", StringComparison.OrdinalIgnoreCase));

        _output.WriteLine($"[SQL XMIN SAMPLE] {xminUpdateSql}");
        Assert.NotNull(xminUpdateSql);
    }

    // =========================================================================
    // TH2-Create: 10 người cùng tạo việc vào cột WIP=5 đang có 4 việc (lặp 20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_CreateTask_ConcurrentIntoWipColumn_20Loops_NeverExceedsWipLimit()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            // 1. Arrange: Cột giới hạn 5 việc, đã có sẵn 4 việc (chỉ còn đúng 1 chỗ trống)
            var wipColId = await factory.CreateColumnWithTasksAsync(
                ctx.ProjectId, ctx.BoardId, ctx.AdminUserId,
                columnName: $"PG-Todo-WIP-{loop}",
                columnType: ColumnType.Todo,
                wipLimit: 5,
                existingTaskCount: 4);

            // 2. Act: Bắn đồng thời 10 request POST tạo công việc vào cùng cột này
            var actions = Enumerable.Range(1, 10).Select(idx => (Func<Task<(HttpStatusCode StatusCode, string? ErrorCode)>>)(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                var resp = await client.PostAsJsonAsync($"/api/v1/projects/{ctx.ProjectId}/tasks", new
                {
                    projectId = ctx.ProjectId,
                    boardId = ctx.BoardId,
                    columnId = wipColId,
                    title = $"PG Concurrent Create L{loop}-#{idx}",
                    description = "Test WIP race on PostgreSQL",
                    taskType = 1,
                    priority = 2,
                    assigneeIds = Array.Empty<Guid>(),
                    labelIds = Array.Empty<Guid>()
                });
                var body = await resp.Content.ReadAsStringAsync();
                return (resp.StatusCode, TestHelpers.ExtractErrorCode(body));
            }));

            var results = await TestHelpers.RunConcurrentlyAsync(actions);

            // 3. Assert: Đúng 1 thành công, 9 bị chặn 409 Task.WipLimitExceeded, DB đúng 5 việc
            var succeeded = results.Count(r => r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created);
            var wipConflicts = results.Count(r => r.StatusCode == HttpStatusCode.Conflict && r.ErrorCode == "Task.WipLimitExceeded");

            Assert.True(succeeded == 1 && wipConflicts == 9,
                $"Vòng {loop}: Kỳ vọng 1 thành công & 9 409 (Task.WipLimitExceeded). Thực tế: ok={succeeded}, wip409={wipConflicts}.");
            Assert.Equal(5, await factory.CountActiveTasksInColumnAsync(wipColId));
        }

        // Xác minh câu SQL khóa dòng FOR UPDATE thật đã chạy xuống PostgreSQL
        var forUpdateSql = factory.SqlCapture.Commands.FirstOrDefault(s =>
            s.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("KanbanColumns", StringComparison.OrdinalIgnoreCase));

        _output.WriteLine($"[SQL FOR UPDATE SAMPLE] {forUpdateSql}");
        Assert.NotNull(forUpdateSql);
    }

    // =========================================================================
    // TH2-Move: 10 việc từ 10 cột nguồn cùng kéo vào cột WIP=5 đang có 4 việc (lặp 20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_MoveTask_ConcurrentIntoWipColumn_20Loops_NeverExceedsWipLimit()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            // 1. Arrange: Cột đích InProgress WIP=5 có sẵn 4 việc + 10 task nguồn nằm ở 10 cột riêng biệt
            var targetColId = await factory.CreateColumnWithTasksAsync(
                ctx.ProjectId, ctx.BoardId, ctx.AdminUserId,
                columnName: $"PG-InProg-WIP-{loop}",
                columnType: ColumnType.InProgress,
                wipLimit: 5,
                existingTaskCount: 4);

            var sourceTasks = new List<(Guid TaskId, uint Version)>();
            for (int i = 0; i < 10; i++)
            {
                var srcColId = await factory.CreateColumnWithTasksAsync(
                    ctx.ProjectId, ctx.BoardId, ctx.AdminUserId,
                    $"PG-SrcTodo-L{loop}-{i}", ColumnType.Todo, wipLimit: 0, existingTaskCount: 0);
                sourceTasks.Add(await factory.AddTaskToColumnAsync(
                    ctx.ProjectId, ctx.BoardId, srcColId, ctx.AdminUserId, $"PG MoveSrc L{loop}-{i}", TaskStatusEnum.Todo));
            }

            // 2. Act: Kéo đồng thời cả 10 task vào cột đích
            var actions = sourceTasks.Select(src => (Func<Task<(HttpStatusCode StatusCode, string? ErrorCode)>>)(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                var resp = await client.PutAsJsonAsync($"/api/v1/tasks/{src.TaskId}/move", new
                {
                    columnId = targetColId,
                    position = 0,
                    version = src.Version
                });
                var body = await resp.Content.ReadAsStringAsync();
                return (resp.StatusCode, TestHelpers.ExtractErrorCode(body));
            }));

            var results = await TestHelpers.RunConcurrentlyAsync(actions);

            // 3. Assert: Đúng 1 OK, 9 nhận 409 Task.WipLimitExceeded, DB đúng 5 việc
            var succeeded = results.Count(r => r.StatusCode == HttpStatusCode.OK);
            var wipConflicts = results.Count(r => r.StatusCode == HttpStatusCode.Conflict && r.ErrorCode == "Task.WipLimitExceeded");

            Assert.True(succeeded == 1 && wipConflicts == 9,
                $"Vòng {loop}: Kỳ vọng 1 OK & 9 409 (Task.WipLimitExceeded). Thực tế: ok={succeeded}, wip409={wipConflicts}.");
            Assert.Equal(5, await factory.CountActiveTasksInColumnAsync(targetColId));
        }
    }

    // =========================================================================
    // TH2-Restore & TH2-Review: Khôi phục / Duyệt / Từ chối vào cột đã đầy WIP -> 409
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_RestoreAndReview_IntoFullWipColumn_Returns409WipLimitExceeded()
    {
        // 1. Arrange
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);

        // Ca 1: Khôi phục task từ Thùng rác vào cột đã đầy WIP (2/2)
        var fullTodoCol = await factory.CreateColumnWithTasksAsync(
            ctx.ProjectId, ctx.BoardId, ctx.AdminUserId, "PG-Restore-WIP-Col", ColumnType.Todo, wipLimit: 2, existingTaskCount: 2);
        var deletedTask = await factory.AddTaskToColumnAsync(
            ctx.ProjectId, ctx.BoardId, fullTodoCol, ctx.AdminUserId, "PG Deleted Task", TaskStatusEnum.Todo, softDeleted: true);

        var restoreResp = await client.PostAsync($"/api/v1/recycle-bin/tasks/{deletedTask.TaskId}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, restoreResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", TestHelpers.ExtractErrorCode(await restoreResp.Content.ReadAsStringAsync()));

        // Ca 2: Phê duyệt (vào Done đã đầy) & Từ chối (về InProgress đã đầy)
        await factory.SetColumnWipAndFillAsync(ctx.DoneColumnId, ctx.ProjectId, ctx.BoardId, ctx.AdminUserId, wipLimit: 1, status: TaskStatusEnum.Done);
        await factory.SetColumnWipAndFillAsync(ctx.InProgressColumnId, ctx.ProjectId, ctx.BoardId, ctx.AdminUserId, wipLimit: 1, status: TaskStatusEnum.InProgress);
        var reviewTask = await factory.AddTaskToColumnAsync(
            ctx.ProjectId, ctx.BoardId, ctx.ReviewColumnId, ctx.AdminUserId, "PG Task Chờ Duyệt WIP Full", TaskStatusEnum.Review);

        var approveResp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/approve", new { version = reviewTask.Version });
        Assert.Equal(HttpStatusCode.Conflict, approveResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", TestHelpers.ExtractErrorCode(await approveResp.Content.ReadAsStringAsync()));

        var rejectResp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/reject", new
        {
            reason = "Cần chỉnh sửa bổ sung trước khi hoàn thành",
            version = reviewTask.Version
        });
        Assert.Equal(HttpStatusCode.Conflict, rejectResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", TestHelpers.ExtractErrorCode(await rejectResp.Content.ReadAsStringAsync()));
    }

    // =========================================================================
    // TH3: Một người Phê duyệt, một người Từ chối cùng lúc (lặp 20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH3_ConcurrentApproveAndReject_20Loops_ExactlyOneWinsAndHistoryMatches()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            // 1. Arrange: 1 công việc đang ở cột Chờ duyệt (Review)
            var reviewTask = await factory.AddTaskToColumnAsync(
                ctx.ProjectId, ctx.BoardId, ctx.ReviewColumnId, ctx.AdminUserId,
                $"PG Review Race Task #{loop}", TaskStatusEnum.Review);

            // 2. Act: Bắn đồng thời 1 lệnh Approve và 1 lệnh Reject với cùng version
            var results = await TestHelpers.RunConcurrentlyAsync(new Func<Task<(string Action, HttpStatusCode StatusCode)>>[]
            {
                async () =>
                {
                    using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                    var resp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/approve", new { version = reviewTask.Version });
                    return ("Approve", resp.StatusCode);
                },
                async () =>
                {
                    using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                    var resp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/reject", new
                    {
                        reason = $"Lý do từ chối hợp lệ vòng {loop}",
                        version = reviewTask.Version
                    });
                    return ("Reject", resp.StatusCode);
                }
            });

            // 3. Assert: Đúng 1 người thắng (200), người kia nhận 409, và chỉ có đúng 1 ActivityLog khớp trạng thái cuối
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var (finalStatus, decisionActivities) = await factory.GetTaskStatusAndReviewActivitiesAsync(reviewTask.TaskId);
            Assert.Single(decisionActivities);

            if (results[0].StatusCode == HttpStatusCode.OK)
            {
                Assert.Equal(TaskStatusEnum.Done, finalStatus);
                Assert.Equal(ActivityType.TaskApproved, decisionActivities[0]);
            }
            else
            {
                Assert.Equal(TaskStatusEnum.InProgress, finalStatus);
                Assert.Equal(ActivityType.TaskRejected, decisionActivities[0]);
            }
        }
    }

    // =========================================================================
    // TH3B: Một người Rút khỏi Review (MoveTask), một người Phê duyệt (Approve) cùng lúc (lặp 20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH3B_ConcurrentWithdrawAndApprove_20Loops_ExactlyOneWinsNoOverwrite()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            var reviewTask = await factory.AddTaskToColumnAsync(
                ctx.ProjectId, ctx.BoardId, ctx.ReviewColumnId, ctx.AdminUserId,
                $"PG Withdraw vs Approve #{loop}", TaskStatusEnum.Review);

            var results = await TestHelpers.RunConcurrentlyAsync(new Func<Task<(string Action, HttpStatusCode StatusCode)>>[]
            {
                async () =>
                {
                    using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                    var resp = await client.PutAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/move", new
                    {
                        columnId = ctx.InProgressColumnId,
                        position = 0,
                        version = reviewTask.Version
                    });
                    return ("Withdraw", resp.StatusCode);
                },
                async () =>
                {
                    using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                    var resp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/approve", new
                    {
                        version = reviewTask.Version
                    });
                    return ("Approve", resp.StatusCode);
                }
            });

            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var (finalStatus, decisionActivities) = await factory.GetTaskStatusAndReviewActivitiesAsync(reviewTask.TaskId);
            if (results[0].StatusCode == HttpStatusCode.OK)
            {
                Assert.Equal(TaskStatusEnum.InProgress, finalStatus);
                Assert.Empty(decisionActivities);
            }
            else
            {
                Assert.Equal(TaskStatusEnum.Done, finalStatus);
                Assert.Single(decisionActivities);
                Assert.Equal(ActivityType.TaskApproved, decisionActivities[0]);
            }
        }
    }

    // =========================================================================
    // Bảo mật 1: Gửi chuỗi SQL Injection vào API tìm kiếm -> trả 200, không 500, không lộ dữ liệu
    // =========================================================================
    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("'; DROP TABLE \"TaskItems\"; --")]
    [InlineData("\" UNION SELECT * FROM \"Users\" --")]
    public async Task PostgreSql_Security1_SqlInjectionPayloadsInSearchApis_Return200Without500OrDataLeak(string payload)
    {
        // 1. Arrange
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        // 2. Act
        var resp = await client.GetAsync($"/api/v1/getalltasks?page=1&pageSize=10&search={Uri.EscapeDataString(payload)}");
        var body = await resp.Content.ReadAsStringAsync();

        // 3. Assert: Trả 200 rỗng và dữ liệu gốc trong bảng TaskItems vẫn còn nguyên
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal(0, doc.RootElement.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(1, await factory.CountActiveTasksInColumnAsync(ctx.TodoColumnId));
    }

    // =========================================================================
    // Chống lỗi 500 khi nhiều request cùng tạo nhãn trùng tên (PostgreSQL 23505 -> 409 Conflict)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_UniqueViolation23505_ConcurrentCreateDuplicateLabel_NeverReturns500()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", factory.GetProviderName());

        for (int loop = 1; loop <= 10; loop++)
        {
            var labelName = $"RaceLabel-{loop}";

            // 2. Act: Bắn đồng thời 5 request tạo cùng 1 tên nhãn
            var actions = Enumerable.Range(1, 5).Select(_ => (Func<Task<(HttpStatusCode StatusCode, string? ErrorCode)>>)(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                var resp = await client.PostAsJsonAsync($"/api/v1/projects/{ctx.ProjectId}/labels", new
                {
                    name = labelName,
                    color = "#0d6efd",
                    description = "Concurrent duplicate test"
                });
                var body = await resp.Content.ReadAsStringAsync();
                return (resp.StatusCode, TestHelpers.ExtractErrorCode(body));
            }));

            var results = await TestHelpers.RunConcurrentlyAsync(actions);

            // 3. Assert: Không có lỗi 500; đúng 1 thành công và 4 bị chặn (409 DUPLICATE_RECORD hoặc 400 Label.DuplicateName)
            Assert.DoesNotContain(results, r => r.StatusCode == HttpStatusCode.InternalServerError);

            var okCount = results.Count(r => r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created);
            var rejectedCount = results.Count(r =>
                (r.StatusCode == HttpStatusCode.Conflict && r.ErrorCode == "DUPLICATE_RECORD") ||
                (r.StatusCode == HttpStatusCode.BadRequest && r.ErrorCode == "Label.DuplicateName"));

            Assert.True(okCount == 1 && rejectedCount == 4,
                $"Vòng {loop}: Kỳ vọng 1 thành công & 4 bị chặn, thực tế: {string.Join(" | ", results.Select(r => $"{r.StatusCode}:{r.ErrorCode}"))}");
        }
    }
}
