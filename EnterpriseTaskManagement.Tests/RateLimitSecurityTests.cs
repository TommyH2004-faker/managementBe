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
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử middleware Rate Limiting (ASP.NET Core RateLimiter) cho AI Chat (ai-user) và Đăng nhập (auth-strict).
/// Các ca đồng thời (TH1, TH2, TH3) và SQL Injection chạy trên PostgreSQL thật trong PostgreSqlConcurrencyAndSecurityTests.
/// </summary>
public sealed class RateLimitSecurityTests
{
    private static string? ExtractErrorCode(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("errorCode", out var ec) && ec.ValueKind == JsonValueKind.String)
                return ec.GetString();
        }
        catch
        {
            // ignore
        }
        return null;
    }

    [Fact]
    public async Task Security2_AiChatRateLimit_ExceedingLimit_Returns429()
    {
        await using var factory = new RateLimitApiFactory(aiPermitLimit: 3);
        var token = await factory.SeedAdminTokenAsync();
        using var client = factory.CreateAuthenticatedClient(token);

        var createConvResp = await client.PostAsJsonAsync("/ai-chat/conversations", new { title = "Test Rate Limit" });
        Assert.Equal(HttpStatusCode.OK, createConvResp.StatusCode);

        var createConvJson = await createConvResp.Content.ReadAsStringAsync();
        Guid convId;
        using (var doc = JsonDocument.Parse(createConvJson))
        {
            convId = doc.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        for (int i = 1; i <= 3; i++)
        {
            var resp = await client.PostAsJsonAsync($"/ai-chat/conversations/{convId}/messages", new
            {
                message = $"Câu hỏi thử nghiệm {i}",
                includeSources = false
            });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, resp.StatusCode);
        }

        var throttled = await client.PostAsJsonAsync($"/ai-chat/conversations/{convId}/messages", new
        {
            message = "Câu hỏi vượt ngưỡng 4",
            includeSources = false
        });
        var throttledBody = await throttled.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.Equal("TOO_MANY_REQUESTS", ExtractErrorCode(throttledBody));
    }

    [Fact]
    public async Task Security3_AuthLoginRateLimit_ExceedingLimit_Returns429()
    {
        await using var factory = new RateLimitApiFactory(authPermitLimit: 3);
        using var client = factory.CreateClient();

        for (int i = 1; i <= 3; i++)
        {
            var resp = await client.PostAsJsonAsync("/auth/login", new
            {
                identifier = "nonexistent@company.com",
                password = "WrongPassword@123"
            });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, resp.StatusCode);
        }

        var throttled = await client.PostAsJsonAsync("/auth/login", new
        {
            identifier = "nonexistent@company.com",
            password = "WrongPassword@123"
        });
        var body = await throttled.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.Equal("TOO_MANY_REQUESTS", ExtractErrorCode(body));
    }

    private sealed class RateLimitApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"RateLimitTest_{Guid.NewGuid():N}";
        private readonly int _aiPermitLimit;
        private readonly int _authPermitLimit;

        public RateLimitApiFactory(int aiPermitLimit = 100, int authPermitLimit = 100)
        {
            _aiPermitLimit = aiPermitLimit;
            _authPermitLimit = authPermitLimit;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=inmemory_unused;Username=unused;Password=unused");
            builder.UseSetting("JwtOptions:SecretKey", "SuperSecretTestKeyForEnterpriseTaskManagement2026!@#");
            builder.UseSetting("JwtOptions:Issuer", "EnterpriseTaskManagement.Test");
            builder.UseSetting("JwtOptions:Audience", "EnterpriseTaskManagement.Test");
            builder.UseSetting("JwtOptions:AccessTokenExpirationMinutes", "60");
            builder.UseSetting("RateLimiting:AiPermitLimit", _aiPermitLimit.ToString());
            builder.UseSetting("RateLimiting:AiWindowSeconds", "60");
            builder.UseSetting("RateLimiting:AuthPermitLimit", _authPermitLimit.ToString());
            builder.UseSetting("RateLimiting:AuthWindowSeconds", "60");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
                services.RemoveAll(typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));
                services.RemoveAll(typeof(ApplicationDbContext));
                services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(_dbName));

                var hostedDescriptors = services.Where(d => d.ServiceType == typeof(IHostedService)).ToList();
                foreach (var desc in hostedDescriptors)
                    services.Remove(desc);

                services.RemoveAll(typeof(IGeminiChatService));
                services.AddScoped<IGeminiChatService, FakeGeminiChatService>();
                services.RemoveAll(typeof(IEmbeddingService));
                services.AddScoped<IEmbeddingService, FakeEmbeddingService>();
                services.RemoveAll(typeof(IVectorSearchRepository));
                services.AddScoped<IVectorSearchRepository, FakeVectorSearchRepository>();
            });
        }

        public HttpClient CreateAuthenticatedClient(string jwtToken)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
            return client;
        }

        public async Task<string> SeedAdminTokenAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var jwtProvider = scope.ServiceProvider.GetRequiredService<IJwtProvider>();

            var constantCodes = typeof(PermissionConstants)
                .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
                .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => f.GetRawConstantValue() as string)
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var permissions = new List<Permission>();
            foreach (var code in constantCodes)
            {
                var parts = code!.Split('.', 2);
                var p = Permission.Create(code, parts[0], parts.Length > 1 ? parts[1] : "ACCESS", code, code).Value!;
                permissions.Add(p);
                db.Permissions.Add(p);
            }

            var adminRole = Role.Create(RoleCode.Create("SUPER_ADMIN").Value!, "Super Admin", "Test Admin").Value!;
            foreach (var p in permissions)
                adminRole.AssignPermission(p);
            db.Roles.Add(adminRole);

            var adminUser = User.Register(
                Username.Create("rl_admin").Value!,
                Email.Create("rl_admin@test.local").Value!,
                PasswordCredential.Create("hashed_password", "BCrypt"),
                "Admin",
                "RateLimit",
                Gender.Male).Value!;
            adminUser.ActivateAsAdminCreatedAccount();
            adminUser.AssignRole(adminRole.Id);
            db.Users.Add(adminUser);

            var sessionToken = Guid.NewGuid();
            var session = UserSession.Create(
                adminUser.Id,
                sessionToken,
                "127.0.0.1",
                "xUnit-RL",
                DateTime.UtcNow.AddHours(2)).Value!;
            db.UserSessions.Add(session);

            await db.SaveChangesAsync();

            return jwtProvider.GenerateAccessToken(
                adminUser,
                new[] { adminRole },
                permissions,
                session.Id,
                sessionToken);
        }
    }

    private sealed class FakeGeminiChatService : IGeminiChatService
    {
        public Task<RouterResult> RouteAsync(string userMessage, List<GeminiMessage> history, CancellationToken cancellationToken = default)
            => Task.FromResult(new RouterResult("DIRECT", new List<ToolCall>()));
        public Task<string> GenerateAnswerAsync(string systemPrompt, string contextBlock, List<GeminiMessage> history, string userMessage, CancellationToken cancellationToken = default)
            => Task.FromResult($"[Mock AI] {userMessage}");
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

    private sealed class FakeVectorSearchRepository : IVectorSearchRepository
    {
        public Task<List<VectorSearchResult>> SearchAsync(float[] queryEmbedding, Guid[]? allowedProjectIds, int topK = 5, string? sourceType = null, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<VectorSearchResult>());
        public Task UpsertChunkAsync(AIKnowledgeChunk chunk, float[] embedding, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task DeactivateChunksAsync(string sourceType, Guid sourceId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
