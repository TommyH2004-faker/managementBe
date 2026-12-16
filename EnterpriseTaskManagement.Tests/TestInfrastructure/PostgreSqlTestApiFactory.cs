using System.Net.Http.Headers;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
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
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests.TestInfrastructure;

internal sealed record SeededWorkspace(
    Guid AdminUserId,
    string AdminToken,
    Guid ProjectId,
    Guid BoardId,
    Guid TodoColumnId,
    Guid InProgressColumnId,
    Guid ReviewColumnId,
    Guid DoneColumnId,
    Guid TodoTaskId);

/// <summary>
/// Hạ tầng bật Backend API chạy trong RAM kết nối tới một database PostgreSQL 15 TẠM riêng biệt.
/// - Tự động CREATE DATABASE tạm -> áp dụng đủ EF Core Migrations -> chạy test -> DROP DATABASE sạch khi xong.
/// - Bật sẵn EnableRetryOnFailure(3) và SqlCaptureInterceptor để kiểm chứng retry + câu SQL FOR UPDATE thật.
/// </summary>
internal sealed class PostgreSqlTestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _testDbName = $"etm_pg_test_{Guid.NewGuid():N}";
    private readonly string _adminConnStr;
    private readonly string _testConnStr;

    public SqlCaptureInterceptor SqlCapture { get; } = new();

    public PostgreSqlTestApiFactory()
    {
        var baseConnStr = ResolveBaseConnectionString();

        _adminConnStr = new NpgsqlConnectionStringBuilder(baseConnStr)
        {
            Database = "postgres",
            Pooling = false
        }.ConnectionString;

        _testConnStr = new NpgsqlConnectionStringBuilder(baseConnStr)
        {
            Database = _testDbName,
            MaxPoolSize = 50
        }.ConnectionString;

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
        await using (var conn = new NpgsqlConnection(_adminConnStr))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""CREATE DATABASE "{_testDbName}";""";
            await cmd.ExecuteNonQueryAsync();
        }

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
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));
            services.RemoveAll(typeof(ApplicationDbContext));
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseNpgsql(_testConnStr, npgsql => npgsql.EnableRetryOnFailure(3));
                options.AddInterceptors(SqlCapture);
            });

            // Tắt background worker để log gọn và không gây nhiễu test
            var hostedDescriptors = services.Where(d => d.ServiceType == typeof(IHostedService)).ToList();
            foreach (var desc in hostedDescriptors)
                services.Remove(desc);

            // Giả lập Gemini để không gọi mạng ngoài
            services.RemoveAll(typeof(IGeminiChatService));
            services.AddScoped<IGeminiChatService, FakeGeminiChatService>();
            services.RemoveAll(typeof(IEmbeddingService));
            services.AddScoped<IEmbeddingService, FakeEmbeddingService>();
        });
    }

    public string? GetProviderName()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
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
            adminUser.Id, sessionToken, "127.0.0.1", "xUnit-PG", DateTime.UtcNow.AddHours(2)).Value!;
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
            adminUser, new[] { adminRole }, permissions, session.Id, sessionToken);

        return new SeededWorkspace(
            adminUser.Id, token, project.Id, board.Id,
            todoCol.Id, inProgCol.Id, reviewCol.Id, doneCol.Id, todoTask.Id);
    }

    public async Task<Guid> CreateColumnWithTasksAsync(
        Guid projectId, Guid boardId, Guid reporterId,
        string columnName, ColumnType columnType, int wipLimit, int existingTaskCount)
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
        Guid projectId, Guid boardId, Guid columnId, Guid reporterId,
        string title, TaskStatusEnum status, bool softDeleted = false)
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
        Guid columnId, Guid projectId, Guid boardId, Guid reporterId,
        int wipLimit, TaskStatusEnum status)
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
