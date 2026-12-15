using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit.Abstractions;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Bộ test tích hợp chạy trên PostgreSQL THẬT (provider Npgsql, áp dụng đủ Migrations, bật EnableRetryOnFailure).
/// Mỗi lần chạy tự tạo database test tạm (etm_pg_test_&lt;guid&gt;) và DROP sau khi xong — tuyệt đối không chạm DB chính.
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

    private static string? ExtractErrorCode(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("errorCode", out var ec) && ec.ValueKind == JsonValueKind.String)
                return ec.GetString();
            if (root.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                return c.GetString();
            if (root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.Object)
            {
                if (err.TryGetProperty("code", out var nested) && nested.ValueKind == JsonValueKind.String)
                    return nested.GetString();
            }
        }
        catch
        {
            // ignore non-json
        }
        return null;
    }

    // =========================================================================
    // TH1-400: PUT /api/v1/tasks/{id} thiếu version -> 400 Bad Request
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH1_UpdateTask_WithoutVersion_Returns400()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        var missingVersionResp = await client.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
        {
            title = "Tiêu đề mới không có version",
            description = "Mô tả",
            priority = 2
        });

        var body = await missingVersionResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, missingVersionResp.StatusCode);
        Assert.Equal("Task.VersionRequired", ExtractErrorCode(body));
    }

    // =========================================================================
    // TH1: 2 request sửa cùng phiên bản xmin thật trên PostgreSQL (20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH1_ConcurrentUpdateSameVersion_20Loops_OneSucceedsOneGets409()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            using var clientA = factory.CreateAuthenticatedClient(ctx.AdminToken);
            using var clientB = factory.CreateAuthenticatedClient(ctx.AdminToken);

            var detailJson = await clientA.GetStringAsync($"/api/v1/tasks/{ctx.TodoTaskId}");
            uint currentVersion;
            using (var doc = JsonDocument.Parse(detailJson))
            {
                currentVersion = doc.RootElement.GetProperty("data").GetProperty("version").GetUInt32();
            }
            Assert.True(currentVersion > 0, $"Kỳ vọng xmin > 0 từ PostgreSQL, nhận được {currentVersion}");

            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var reqA = Task.Run(async () =>
            {
                await startGate.Task;
                return await clientA.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
                {
                    title = $"PG Loop {loop} - User A",
                    description = $"Desc A {loop}",
                    priority = 2,
                    version = currentVersion
                });
            });

            var reqB = Task.Run(async () =>
            {
                await startGate.Task;
                return await clientB.PutAsJsonAsync($"/api/v1/tasks/{ctx.TodoTaskId}", new
                {
                    title = $"PG Loop {loop} - User B",
                    description = $"Desc B {loop}",
                    priority = 3,
                    version = currentVersion
                });
            });

            startGate.SetResult();
            var responses = await Task.WhenAll(reqA, reqB);

            var okCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
            var conflictCount = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

            Assert.True(okCount == 1 && conflictCount == 1,
                $"Vòng {loop}: Kỳ vọng 1 OK và 1 Conflict (409), thực tế: [{responses[0].StatusCode}, {responses[1].StatusCode}]");
        }

        var xminUpdateSql = factory.SqlCapture.Commands.FirstOrDefault(s =>
            s.Contains("UPDATE", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("TaskItems", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("xmin", StringComparison.OrdinalIgnoreCase));

        _output.WriteLine($"[SQL XMIN SAMPLE] {xminUpdateSql}");
        Assert.NotNull(xminUpdateSql);
    }

    // =========================================================================
    // TH2-Create: 10 request tạo task song song vào cột WIP=5 còn 1 chỗ (20 vòng)
    // + Xác minh provider Npgsql và câu SQL SELECT ... FOR UPDATE thật
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_CreateTask_ConcurrentIntoWipColumn_20Loops_NeverExceedsWipLimit()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            var wipColId = await factory.CreateColumnWithTasksAsync(
                ctx.ProjectId, ctx.BoardId, ctx.AdminUserId,
                columnName: $"PG-Todo-WIP-{loop}",
                columnType: ColumnType.Todo,
                wipLimit: 5,
                existingTaskCount: 4);

            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var tasks = Enumerable.Range(1, 10).Select(idx => Task.Run(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                await startGate.Task;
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
                return (resp.StatusCode, ErrorCode: ExtractErrorCode(body), Body: body);
            })).ToArray();

            startGate.SetResult();
            var results = await Task.WhenAll(tasks);

            var succeeded = results.Count(r => r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created);
            var wipConflicts = results.Count(r =>
                r.StatusCode == HttpStatusCode.Conflict &&
                string.Equals(r.ErrorCode, "Task.WipLimitExceeded", StringComparison.Ordinal));

            Assert.True(succeeded == 1 && wipConflicts == 9,
                $"Vòng {loop}: Kỳ vọng 1 thành công & 9 409 (Task.WipLimitExceeded). Thực tế: ok={succeeded}, wip409={wipConflicts}. Chi tiết: {string.Join(" | ", results.Select(r => $"{r.StatusCode}:{r.ErrorCode}"))}");

            var countInDb = await factory.CountActiveTasksInColumnAsync(wipColId);
            Assert.Equal(5, countInDb);
        }

        var forUpdateSql = factory.SqlCapture.Commands.FirstOrDefault(s =>
            s.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase) &&
            s.Contains("KanbanColumns", StringComparison.OrdinalIgnoreCase));

        _output.WriteLine($"[SQL FOR UPDATE SAMPLE] {forUpdateSql}");
        Assert.NotNull(forUpdateSql);
    }

    // =========================================================================
    // TH2-Move: 10 task từ 10 cột nguồn riêng biệt cùng kéo vào cột InProgress WIP=5 còn 1 chỗ (20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_MoveTask_ConcurrentIntoWipColumn_20Loops_NeverExceedsWipLimit()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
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
                    columnName: $"PG-SrcTodo-L{loop}-{i}",
                    columnType: ColumnType.Todo,
                    wipLimit: 0,
                    existingTaskCount: 0);
                var taskInfo = await factory.AddTaskToColumnAsync(
                    ctx.ProjectId, ctx.BoardId, srcColId, ctx.AdminUserId,
                    $"PG MoveSrc L{loop}-{i}", TaskStatusEnum.Todo);
                sourceTasks.Add(taskInfo);
            }

            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var moveTasks = sourceTasks.Select(src => Task.Run(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                await startGate.Task;
                var resp = await client.PutAsJsonAsync($"/api/v1/tasks/{src.TaskId}/move", new
                {
                    columnId = targetColId,
                    position = 0,
                    version = src.Version
                });
                var body = await resp.Content.ReadAsStringAsync();
                return (resp.StatusCode, ErrorCode: ExtractErrorCode(body), Body: body);
            })).ToArray();

            startGate.SetResult();
            var results = await Task.WhenAll(moveTasks);

            var succeeded = results.Count(r => r.StatusCode == HttpStatusCode.OK);
            var wipConflicts = results.Count(r =>
                r.StatusCode == HttpStatusCode.Conflict &&
                string.Equals(r.ErrorCode, "Task.WipLimitExceeded", StringComparison.Ordinal));

            Assert.True(succeeded == 1 && wipConflicts == 9,
                $"Vòng {loop}: Kỳ vọng 1 OK & 9 409 (Task.WipLimitExceeded). Thực tế: ok={succeeded}, wip409={wipConflicts}. Chi tiết: {string.Join(" | ", results.Select(r => $"{r.StatusCode}:{r.ErrorCode}"))}");

            var countInDb = await factory.CountActiveTasksInColumnAsync(targetColId);
            Assert.Equal(5, countInDb);
        }
    }

    // =========================================================================
    // TH2-Restore & TH2-Review vào cột đã đầy WIP trên PostgreSQL
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH2_RestoreAndReview_IntoFullWipColumn_Returns409WipLimitExceeded()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);

        // 1. Restore vào cột đầy WIP
        var colId = await factory.CreateColumnWithTasksAsync(
            ctx.ProjectId, ctx.BoardId, ctx.AdminUserId,
            columnName: "PG-Restore-WIP-Col",
            columnType: ColumnType.Todo,
            wipLimit: 2,
            existingTaskCount: 2);

        var deletedTask = await factory.AddTaskToColumnAsync(
            ctx.ProjectId, ctx.BoardId, colId, ctx.AdminUserId,
            "PG Deleted Task", TaskStatusEnum.Todo, softDeleted: true);

        var restoreResp = await client.PostAsync($"/api/v1/recycle-bin/tasks/{deletedTask.TaskId}/restore", null);
        var restoreBody = await restoreResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Conflict, restoreResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", ExtractErrorCode(restoreBody));

        // 2. Approve & Reject vào cột đầy WIP
        await factory.SetColumnWipAndFillAsync(ctx.DoneColumnId, ctx.ProjectId, ctx.BoardId, ctx.AdminUserId, wipLimit: 1, status: TaskStatusEnum.Done);
        await factory.SetColumnWipAndFillAsync(ctx.InProgressColumnId, ctx.ProjectId, ctx.BoardId, ctx.AdminUserId, wipLimit: 1, status: TaskStatusEnum.InProgress);

        var reviewTask = await factory.AddTaskToColumnAsync(
            ctx.ProjectId, ctx.BoardId, ctx.ReviewColumnId, ctx.AdminUserId,
            "PG Task Chờ Duyệt WIP Full", TaskStatusEnum.Review);

        var approveResp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/approve", new { version = reviewTask.Version });
        var approveBody = await approveResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Conflict, approveResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", ExtractErrorCode(approveBody));

        var rejectResp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/reject", new
        {
            reason = "Cần chỉnh sửa bổ sung trước khi hoàn thành",
            version = reviewTask.Version
        });
        var rejectBody = await rejectResp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Conflict, rejectResp.StatusCode);
        Assert.Equal("Task.WipLimitExceeded", ExtractErrorCode(rejectBody));
    }

    // =========================================================================
    // TH3: Duyệt và từ chối cùng lúc trên PostgreSQL thật (20 vòng)
    // =========================================================================
    [Fact]
    public async Task PostgreSql_TH3_ConcurrentApproveAndReject_20Loops_ExactlyOneWinsAndHistoryMatches()
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        for (int loop = 1; loop <= ConcurrencyLoops; loop++)
        {
            var reviewTask = await factory.AddTaskToColumnAsync(
                ctx.ProjectId, ctx.BoardId, ctx.ReviewColumnId, ctx.AdminUserId,
                $"PG Review Race Task #{loop}", TaskStatusEnum.Review);

            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var approveCall = Task.Run(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                await startGate.Task;
                var resp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/approve", new
                {
                    version = reviewTask.Version
                });
                return (Action: "Approve", resp.StatusCode);
            });

            var rejectCall = Task.Run(async () =>
            {
                using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);
                await startGate.Task;
                var resp = await client.PostAsJsonAsync($"/api/v1/tasks/{reviewTask.TaskId}/review/reject", new
                {
                    reason = $"Lý do từ chối hợp lệ vòng {loop}",
                    version = reviewTask.Version
                });
                return (Action: "Reject", resp.StatusCode);
            });

            startGate.SetResult();
            var results = await Task.WhenAll(approveCall, rejectCall);

            var okCount = results.Count(r => r.StatusCode == HttpStatusCode.OK);
            var conflictCount = results.Count(r => r.StatusCode == HttpStatusCode.Conflict);

            Assert.True(okCount == 1 && conflictCount == 1,
                $"Vòng {loop}: Kỳ vọng 1 OK và 1 Conflict (409). Thực tế: {results[0].Action}={results[0].StatusCode}, {results[1].Action}={results[1].StatusCode}");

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
    // Bảo mật 1: SQL Injection thật trên PostgreSQL (thực thi SQL thật, kiểm tra bảng không bị DROP và không lộ dòng)
    // =========================================================================
    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("'; DROP TABLE \"TaskItems\"; --")]
    [InlineData("\" UNION SELECT * FROM \"Users\" --")]
    public async Task PostgreSql_Security1_SqlInjectionPayloadsInSearchApis_Return200Without500OrDataLeak(string payload)
    {
        await using var factory = new PostgreSqlTestApiFactory();
        await factory.InitializeDatabaseAsync();
        var ctx = await factory.SeedWorkspaceAsync();
        using var client = factory.CreateAuthenticatedClient(ctx.AdminToken);

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", await factory.GetProviderNameAsync());

        var encoded = Uri.EscapeDataString(payload);
        var resp = await client.GetAsync($"/api/v1/getalltasks?page=1&pageSize=10&search={encoded}");
        var body = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var doc = JsonDocument.Parse(body);
        var items = doc.RootElement.GetProperty("data").GetProperty("items");
        Assert.Equal(0, items.GetArrayLength());

        // Đảm bảo dữ liệu gốc vẫn còn nguyên sau payload DROP TABLE
        var countAfter = await factory.CountActiveTasksInColumnAsync(ctx.TodoColumnId);
        Assert.Equal(1, countAfter);
    }

    // =========================================================================
    // TEST INFRASTRUCTURE: PostgreSQL thật với DB tạm cô lập + SqlCaptureInterceptor
    // =========================================================================
    private sealed class SqlCaptureInterceptor : DbCommandInterceptor
    {
        public ConcurrentQueue<string> Commands { get; } = new();

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Commands.Enqueue(command.CommandText);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Enqueue(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            Commands.Enqueue(command.CommandText);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Commands.Enqueue(command.CommandText);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed record SeededWorkspace(
        Guid AdminUserId,
        string AdminToken,
        Guid ProjectId,
        Guid BoardId,
        Guid TodoColumnId,
        Guid InProgressColumnId,
        Guid ReviewColumnId,
        Guid DoneColumnId,
        Guid TodoTaskId);

    private sealed class PostgreSqlTestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _testDbName = $"etm_pg_test_{Guid.NewGuid():N}";
        private readonly string _adminConnStr;
        private readonly string _testConnStr;

        public SqlCaptureInterceptor SqlCapture { get; } = new();

        public PostgreSqlTestApiFactory()
        {
            var baseConnStr = ResolveBaseConnectionString();

            var adminBuilder = new NpgsqlConnectionStringBuilder(baseConnStr)
            {
                Database = "postgres",
                Pooling = false
            };
            _adminConnStr = adminBuilder.ConnectionString;

            var testBuilder = new NpgsqlConnectionStringBuilder(baseConnStr)
            {
                Database = _testDbName,
                MaxPoolSize = 50
            };
            _testConnStr = testBuilder.ConnectionString;

            if (!_testDbName.StartsWith("etm_pg_test_", StringComparison.Ordinal))
                throw new InvalidOperationException("Safety guard: Test DB name must start with etm_pg_test_");
        }

        private static string ResolveBaseConnectionString()
        {
            var envConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
            if (!string.IsNullOrWhiteSpace(envConn))
                return envConn;

            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "EnterpriseTaskManagement.API", "appsettings.Development.json");
                if (File.Exists(candidate))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(candidate));
                    if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                        cs.TryGetProperty("DefaultConnection", out var dc) &&
                        !string.IsNullOrWhiteSpace(dc.GetString()))
                    {
                        return dc.GetString()!;
                    }
                }
                dir = dir.Parent;
            }

            throw new InvalidOperationException(
                "Không tìm thấy chuỗi kết nối PostgreSQL cục bộ. Hãy đặt biến môi trường TEST_POSTGRES_CONNECTION hoặc appsettings.Development.json.");
        }

        public async Task InitializeDatabaseAsync()
        {
            // Tạo database test tạm trên PostgreSQL thật
            await using (var conn = new NpgsqlConnection(_adminConnStr))
            {
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"""CREATE DATABASE "{_testDbName}";""";
                await cmd.ExecuteNonQueryAsync();
            }

            // Khởi động Host & áp dụng toàn bộ Migrations thật (Program.cs tự gọi Migrate() + SeedIfNeeded() khi IsRelational() == true)
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pending = await db.Database.GetPendingMigrationsAsync();
            if (pending.Any())
            {
                await db.Database.MigrateAsync();
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _testConnStr);
            builder.UseSetting("JwtOptions:SecretKey", "SuperSecretTestKeyForEnterpriseTaskManagement2026!@#");
            builder.UseSetting("JwtOptions:Issuer", "EnterpriseTaskManagement.Test");
            builder.UseSetting("JwtOptions:Audience", "EnterpriseTaskManagement.Test");
            builder.UseSetting("JwtOptions:AccessTokenExpirationMinutes", "60");

            builder.ConfigureServices(services =>
            {
                // Đăng ký lại Npgsql với EnableRetryOnFailure(3) + SqlCaptureInterceptor để xác minh cả retry và câu SQL FOR UPDATE thật
                services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
                services.RemoveAll(typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));
                services.RemoveAll(typeof(ApplicationDbContext));
                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseNpgsql(_testConnStr, npgsql =>
                    {
                        npgsql.EnableRetryOnFailure(3);
                    });
                    options.AddInterceptors(SqlCapture);
                });

                // Gỡ background hosted services để không gây nhiễu log/DB trong test
                var hostedDescriptors = services
                    .Where(d => d.ServiceType == typeof(IHostedService))
                    .ToList();
                foreach (var desc in hostedDescriptors)
                {
                    services.Remove(desc);
                }

                // Giả lập Gemini để không gọi mạng ngoài
                services.RemoveAll(typeof(IGeminiChatService));
                services.AddScoped<IGeminiChatService, FakeGeminiChatService>();
                services.RemoveAll(typeof(IEmbeddingService));
                services.AddScoped<IEmbeddingService, FakeEmbeddingService>();
            });
        }

        public async Task<string?> GetProviderNameAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Task.CompletedTask;
            return db.Database.ProviderName;
        }

        public HttpClient CreateAuthenticatedClient(string jwtToken)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
            return client;
        }

        public async Task<SeededWorkspace> SeedWorkspaceAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var jwtProvider = scope.ServiceProvider.GetRequiredService<IJwtProvider>();

            var adminRole = await db.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Code.Value == "SUPER_ADMIN");

            var permissions = await db.Permissions.ToListAsync();
            if (adminRole is null)
            {
                adminRole = Role.Create(RoleCode.Create("SUPER_ADMIN").Value!, "Super Admin", "Test Admin").Value!;
                foreach (var p in permissions)
                    adminRole.AssignPermission(p);
                db.Roles.Add(adminRole);
                await db.SaveChangesAsync();
            }

            var suffix = Guid.NewGuid().ToString("N")[..8];
            var adminUser = User.Register(
                Username.Create($"pgadmin_{suffix}").Value!,
                Email.Create($"pgadmin_{suffix}@test.local").Value!,
                PasswordCredential.Create("hashed_password", "BCrypt"),
                "Admin",
                "Postgres",
                Gender.Male).Value!;
            adminUser.ActivateAsAdminCreatedAccount();
            adminUser.AssignRole(adminRole.Id);
            db.Users.Add(adminUser);

            var dept = Department.Create($"DEPT-{suffix}", $"Phòng kiểm thử {suffix}", "Test", true).Value!;
            db.Departments.Add(dept);

            var sessionToken = Guid.NewGuid();
            var session = UserSession.Create(
                adminUser.Id,
                sessionToken,
                "127.0.0.1",
                "xUnit-PG",
                DateTime.UtcNow.AddHours(2)).Value!;
            db.UserSessions.Add(session);

            var project = Project.Create(
                $"PG-{suffix}",
                $"Dự án kiểm thử PG {suffix}",
                "Dự án chạy trên PostgreSQL thật",
                dept.Id,
                adminUser.Id,
                DateTime.UtcNow.Date.AddDays(-1),
                DateTime.UtcNow.Date.AddDays(30),
                ProjectPriority.High).Value!;
            project.Start(adminUser.Id);
            project.AddMember(adminUser.Id, ProjectMemberRole.ProjectManager);
            db.Projects.Add(project);

            var board = KanbanBoard.Create(project.Id, "Bảng chính PG", "Kanban PG").Value!;
            board.CreateDefaultColumns();
            db.KanbanBoards.Add(board);

            var todoCol = board.Columns.Single(c => c.ColumnType == ColumnType.Todo);
            var inProgCol = board.Columns.Single(c => c.ColumnType == ColumnType.InProgress);
            var reviewCol = board.Columns.Single(c => c.ColumnType == ColumnType.Review);
            var doneCol = board.Columns.Single(c => c.ColumnType == ColumnType.Done);

            var todoTask = TaskItem.Create(
                project.Id, board.Id, todoCol.Id,
                "Công việc khởi tạo PG", "Mô tả ban đầu",
                TaskType.Task, TaskPriority.Medium, adminUser.Id, null, null).Value!;
            todoTask.ChangeStatus(TaskStatusEnum.Todo);
            todoTask.SetPosition(0);
            db.TaskItems.Add(todoTask);

            await db.SaveChangesAsync();

            var token = jwtProvider.GenerateAccessToken(
                adminUser,
                new[] { adminRole },
                permissions,
                session.Id,
                sessionToken);

            return new SeededWorkspace(
                adminUser.Id,
                token,
                project.Id,
                board.Id,
                todoCol.Id,
                inProgCol.Id,
                reviewCol.Id,
                doneCol.Id,
                todoTask.Id);
        }

        public async Task<Guid> CreateColumnWithTasksAsync(
            Guid projectId,
            Guid boardId,
            Guid reporterId,
            string columnName,
            ColumnType columnType,
            int wipLimit,
            int existingTaskCount)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var col = KanbanColumn.Create(boardId, columnName, columnType, 10).Value!;
            if (wipLimit > 0)
                col.SetWipLimit(wipLimit);
            db.KanbanColumns.Add(col);

            var status = columnType switch
            {
                ColumnType.InProgress => TaskStatusEnum.InProgress,
                ColumnType.Review => TaskStatusEnum.Review,
                ColumnType.Done => TaskStatusEnum.Done,
                _ => TaskStatusEnum.Todo
            };

            for (int i = 0; i < existingTaskCount; i++)
            {
                var task = TaskItem.Create(
                    projectId, boardId, col.Id,
                    $"Existing {columnName} #{i + 1}", "Seed",
                    TaskType.Task, TaskPriority.Medium, reporterId, null, null).Value!;
                task.ChangeStatus(status);
                task.SetPosition(i);
                db.TaskItems.Add(task);
            }

            await db.SaveChangesAsync();
            return col.Id;
        }

        public async Task<(Guid TaskId, uint Version)> AddTaskToColumnAsync(
            Guid projectId,
            Guid boardId,
            Guid columnId,
            Guid reporterId,
            string title,
            TaskStatusEnum status,
            bool softDeleted = false)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var task = TaskItem.Create(
                projectId, boardId, columnId,
                title, "Seed task",
                TaskType.Task, TaskPriority.Medium, reporterId, null, null).Value!;
            task.ChangeStatus(status);
            task.SetPosition(0);
            if (softDeleted)
                task.SoftDelete(reporterId);

            db.TaskItems.Add(task);
            await db.SaveChangesAsync();
            return (task.Id, db.Entry(task).Property<uint>("xmin").CurrentValue);
        }

        public async Task SetColumnWipAndFillAsync(
            Guid columnId,
            Guid projectId,
            Guid boardId,
            Guid reporterId,
            int wipLimit,
            TaskStatusEnum status)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var col = await db.KanbanColumns.SingleAsync(c => c.Id == columnId);
            col.SetWipLimit(wipLimit);

            var currentCount = await db.TaskItems.CountAsync(t => t.ColumnId == columnId && !t.IsDeleted);
            for (int i = currentCount; i < wipLimit; i++)
            {
                var task = TaskItem.Create(
                    projectId, boardId, columnId,
                    $"Filler {status} #{i + 1}", "Seed filler",
                    TaskType.Task, TaskPriority.Low, reporterId, null, null).Value!;
                task.ChangeStatus(status);
                task.SetPosition(i);
                db.TaskItems.Add(task);
            }

            await db.SaveChangesAsync();
        }

        public async Task<int> CountActiveTasksInColumnAsync(Guid columnId)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.TaskItems.CountAsync(t => t.ColumnId == columnId && !t.IsDeleted);
        }

        public async Task<(TaskStatusEnum Status, List<ActivityType> ReviewActivities)> GetTaskStatusAndReviewActivitiesAsync(Guid taskId)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var task = await db.TaskItems.AsNoTracking().SingleAsync(t => t.Id == taskId);
            var acts = await db.ActivityLogs.AsNoTracking()
                .Where(a => a.EntityId == taskId && (a.ActivityType == ActivityType.TaskApproved || a.ActivityType == ActivityType.TaskRejected))
                .Select(a => a.ActivityType)
                .ToListAsync();
            return (task.Status, acts);
        }

        public override async ValueTask DisposeAsync()
        {
            try
            {
                await base.DisposeAsync();
            }
            catch (NullReferenceException)
            {
                // .NET 10 WebApplicationFactory.DisposeAsync có thể ném NRE nếu host đã tự đóng trước đó
            }
            NpgsqlConnection.ClearAllPools();

            try
            {
                await using var conn = new NpgsqlConnection(_adminConnStr);
                await conn.OpenAsync();

                await using (var killCmd = conn.CreateCommand())
                {
                    killCmd.CommandText = $"""
                        SELECT pg_terminate_backend(pid)
                        FROM pg_stat_activity
                        WHERE datname = '{_testDbName}' AND pid <> pg_backend_pid();
                        """;
                    await killCmd.ExecuteNonQueryAsync();
                }

                await using (var dropCmd = conn.CreateCommand())
                {
                    dropCmd.CommandText = $"""DROP DATABASE IF EXISTS "{_testDbName}";""";
                    await dropCmd.ExecuteNonQueryAsync();
                }
            }
            catch
            {
                // best effort cleanup
            }
        }
    }

    private sealed class FakeGeminiChatService : IGeminiChatService
    {
        public Task<RouterResult> RouteAsync(string userMessage, List<GeminiMessage> history, CancellationToken cancellationToken = default)
            => Task.FromResult(new RouterResult("DIRECT", new List<ToolCall>()));
        public Task<string> GenerateAnswerAsync(string systemPrompt, string contextBlock, List<GeminiMessage> history, string userMessage, CancellationToken cancellationToken = default)
            => Task.FromResult("[Mock AI]");
        public Task<AIQueryPlan?> GenerateQueryPlanAsync(string userMessage, string schemaJson, List<GeminiMessage> history, CancellationToken cancellationToken = default)
            => Task.FromResult<AIQueryPlan?>(null);
    }

    private sealed class FakeEmbeddingService : IEmbeddingService
    {
        public int Dimensions => 768;
        public string ModelName => "mock-embedding";
        public Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default)
            => Task.FromResult(new float[Dimensions]);
        public Task<float[]> EmbedDocumentAsync(string text, CancellationToken cancellationToken = default)
            => Task.FromResult(new float[Dimensions]);
    }
}
