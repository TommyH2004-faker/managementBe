using System.Net.Http.Headers;
using System.Reflection;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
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

namespace EnterpriseTaskManagement.Tests.TestInfrastructure;

/// <summary>
/// Hạ tầng gọn nhẹ chạy trong RAM để kiểm thử middleware Rate Limiting (AI Chat & Auth Login).
/// </summary>
internal sealed class RateLimitApiFactory : WebApplicationFactory<Program>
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
            adminUser.Id, sessionToken, "127.0.0.1", "xUnit-RL", DateTime.UtcNow.AddHours(2)).Value!;
        db.UserSessions.Add(session);

        await db.SaveChangesAsync();

        return jwtProvider.GenerateAccessToken(
            adminUser, new[] { adminRole }, permissions, session.Id, sessionToken);
    }
}
