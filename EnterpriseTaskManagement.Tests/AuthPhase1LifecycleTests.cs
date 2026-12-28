using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Handle.Users.Command.DeleteUser;
using EnterpriseTaskManagement.Application.Features.Auth.ChangePassword;
using EnterpriseTaskManagement.Application.Features.Auth.Login;
using EnterpriseTaskManagement.Application.Features.Auth.Logout;
using EnterpriseTaskManagement.Application.Features.Auth.Refresh;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Infrastructure.AI.DataQuery;
using EnterpriseTaskManagement.Infrastructure.AI.Knowledge;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class AuthPhase1LifecycleTests
{
    private const string TestIssuer = "EpmTestIssuer";
    private const string TestAudience = "EpmTestAudience";
    private const string DefaultPassword = "TestPassword@123";

    private sealed class AuthTestRig : IAsyncDisposable
    {
        public string DbName { get; }
        public IConfiguration Configuration { get; }
        public string RuntimeJwtKey { get; }
        public ApplicationDbContext Db { get; }
        public IPasswordHasher PasswordHasher { get; }
        public IJwtProvider JwtProvider { get; }
        public ITokenFactory TokenFactory { get; }
        public IUserRepository UserRepository { get; }
        public IUserSessionRepository SessionRepository { get; }
        public IRefreshTokenRepository RefreshTokenRepository { get; }
        public ILoginHistoryRepository LoginHistoryRepository { get; }
        public IUnitOfWork UnitOfWork { get; }
        public Mock<ICurrentRequestContext> RequestContextMock { get; }
        public Mock<IAuditLogger> AuditLoggerMock { get; }

        public AuthTestRig(
            int maxFailedAttempts = 5,
            int lockoutMinutes = 1,
            int refreshExpDays = 7,
            int graceSeconds = 10,
            int maxSessionsPerUser = 5)
        {
            DbName = $"etm_auth_phase1_{Guid.NewGuid():N}";
            RuntimeJwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

            Configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["JwtOptions:Issuer"] = TestIssuer,
                    ["JwtOptions:Audience"] = TestAudience,
                    ["JwtOptions:SecretKey"] = RuntimeJwtKey,
                    ["JwtOptions:ExpirationInMinutes"] = "15",
                    ["JwtOptions:RefreshTokenExpirationInDays"] = refreshExpDays.ToString(),
                    ["Security:MaxSessionsPerUser"] = maxSessionsPerUser.ToString(),
                    ["Security:MaxFailedLoginAttempts"] = maxFailedAttempts.ToString(),
                    ["Security:LockoutDurationMinutes"] = lockoutMinutes.ToString(),
                    ["Security:RefreshReuseGraceSeconds"] = graceSeconds.ToString(),
                    ["AppUrls:FrontendBaseUrl"] = "http://localhost:5173",
                    ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
                })
                .Build();

            Db = CreateDbContext(DbName);
            PasswordHasher = new PasswordHasher();
            JwtProvider = new JwtProvider(Configuration);
            TokenFactory = new TokenFactory(Configuration);
            UserRepository = new UserRepository(Db, new Mock<ILogger<UserRepository>>().Object);
            SessionRepository = new UserSessionRepository(Db);
            RefreshTokenRepository = new RefreshTokenRepository(Db);
            LoginHistoryRepository = new LoginHistoryRepository(Db);
            UnitOfWork = new UnitOfWork(Db);

            RequestContextMock = new Mock<ICurrentRequestContext>();
            RequestContextMock.SetupGet(x => x.IpAddress).Returns("127.0.0.1");
            RequestContextMock.SetupGet(x => x.UserAgent).Returns("xUnit-Test-Agent/1.0");

            AuditLoggerMock = new Mock<IAuditLogger>();
        }

        public static ApplicationDbContext CreateDbContext(string dbName)
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;

            return new ApplicationDbContext(
                opts,
                new Mock<IMediator>().Object,
                new Mock<ILogger<ApplicationDbContext>>().Object,
                new Mock<ICurrentUser>().Object);
        }

        public LoginCommandHandler CreateLoginHandler() =>
            new(
                UserRepository,
                PasswordHasher,
                JwtProvider,
                TokenFactory,
                UnitOfWork,
                Configuration,
                RequestContextMock.Object,
                LoginHistoryRepository,
                AuditLoggerMock.Object,
                SessionRepository);

        public RefreshCommandHandler CreateRefreshHandler(ApplicationDbContext? customDb = null)
        {
            if (customDb is null)
            {
                return new RefreshCommandHandler(
                    JwtProvider,
                    TokenFactory,
                    RefreshTokenRepository,
                    SessionRepository,
                    UserRepository,
                    UnitOfWork,
                    RequestContextMock.Object,
                    Configuration,
                    AuditLoggerMock.Object);
            }

            return new RefreshCommandHandler(
                JwtProvider,
                TokenFactory,
                new RefreshTokenRepository(customDb),
                new UserSessionRepository(customDb),
                new UserRepository(customDb, new Mock<ILogger<UserRepository>>().Object),
                new UnitOfWork(customDb),
                RequestContextMock.Object,
                Configuration,
                AuditLoggerMock.Object);
        }

        public LogoutSingleDeviceCommandHandler CreateLogoutHandler() =>
            new(
                UnitOfWork,
                SessionRepository,
                RefreshTokenRepository,
                TokenFactory,
                RequestContextMock.Object);

        public AuthController CreateController(
            HttpContext httpContext,
            ICurrentUser? currentUser = null,
            string envName = "Development")
        {
            var mediatorMock = new Mock<IMediator>();
            mediatorMock
                .Setup(m => m.Send(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
                .Returns<LoginCommand, CancellationToken>((cmd, ct) => CreateLoginHandler().Handle(cmd, ct));
            mediatorMock
                .Setup(m => m.Send(It.IsAny<RefreshTokenCommand>(), It.IsAny<CancellationToken>()))
                .Returns<RefreshTokenCommand, CancellationToken>((cmd, ct) => CreateRefreshHandler().Handle(cmd, ct));
            mediatorMock
                .Setup(m => m.Send(It.IsAny<LogoutSingleDeviceCommand>(), It.IsAny<CancellationToken>()))
                .Returns<LogoutSingleDeviceCommand, CancellationToken>((cmd, ct) => CreateLogoutHandler().Handle(cmd, ct));
            mediatorMock
                .Setup(m => m.Send(It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
                .Returns<ChangePasswordCommand, CancellationToken>((cmd, ct) =>
                {
                    var handler = new ChangePasswordCommandHandler(
                        UserRepository,
                        UnitOfWork,
                        PasswordHasher,
                        new Mock<IAuditTrail>().Object,
                        currentUser ?? new CurrentUser(new HttpContextAccessor { HttpContext = httpContext }),
                        SessionRepository);
                    return handler.Handle(cmd, ct);
                });

            var envMock = new Mock<IWebHostEnvironment>();
            envMock.SetupGet(e => e.EnvironmentName).Returns(envName);

            var accessor = new HttpContextAccessor { HttpContext = httpContext };
            var controller = new AuthController(
                mediatorMock.Object,
                Configuration,
                currentUser ?? new CurrentUser(accessor),
                JwtProvider,
                envMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };

            return controller;
        }

        public async Task<(User User, EmployeeProfile? Profile)> SeedUserAsync(
            string username = "emp.user",
            string email = "emp.user@epm.local",
            UserStatus status = UserStatus.Active,
            bool withEmployeeProfile = true,
            bool isDeleted = false,
            string roleCode = "EMPLOYEE")
        {
            var uname = Username.Create(username).Value!;
            var mail = Email.Create(email).Value!;
            var pwd = PasswordCredential.Create(PasswordHasher.Hash(DefaultPassword), "PBKDF2-SHA256", false);

            var user = User.Register(uname, mail, pwd, "Nguyễn", "Văn A", Gender.Male).Value!;
            user.ActivateAsAdminCreatedAccount();
            user.Status = status;

            if (isDeleted)
            {
                typeof(User).GetProperty("IsDeleted")!.SetValue(user, true);
            }

            var role = Role.Create(RoleCode.Create(roleCode).Value!, roleCode, "Test Role").Value!;
            Db.Roles.Add(role);
            user.AssignRole(role.Id);
            Db.Users.Add(user);

            EmployeeProfile? profile = null;
            if (withEmployeeProfile)
            {
                var deptId = Guid.NewGuid();
                var posId = Guid.NewGuid();
                profile = EmployeeProfile.Create(
                    user.Id,
                    $"EMP-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                    "Nguyễn Văn A",
                    email,
                    deptId,
                    posId).Value!;

                // Đảm bảo Users.Id và EmployeeProfiles.Id hoàn toàn khác nhau
                Assert.NotEqual(user.Id, profile.Id);
                Db.EmployeeProfiles.Add(profile);
            }

            await Db.SaveChangesAsync();
            return (user, profile);
        }

        public string CreateExpiredAccessToken(User user, Guid sessionId, Guid sessionToken)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.UniqueName, user.Username.Value),
                new(JwtRegisteredClaimNames.Email, user.Email.Value),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new("session_id", sessionId.ToString()),
                new("session_token", sessionToken.ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(RuntimeJwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: TestIssuer,
                audience: TestAudience,
                claims: claims,
                notBefore: DateTime.UtcNow.AddHours(-2),
                expires: DateTime.UtcNow.AddHours(-1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static DefaultHttpContext NewHttpContext(
        string? refreshCookie = null,
        string? bearerToken = null,
        ClaimsPrincipal? authenticatedPrincipal = null,
        string? origin = "http://localhost:5173")
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "https";
        ctx.Request.Host = new HostString("localhost", 5000);

        if (!string.IsNullOrWhiteSpace(origin))
        {
            ctx.Request.Headers.Origin = origin;
        }

        if (refreshCookie is not null)
        {
            ctx.Request.Headers.Cookie = $"refresh_token={Uri.EscapeDataString(refreshCookie)}";
        }

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            ctx.Request.Headers.Authorization = $"Bearer {bearerToken}";
        }

        if (authenticatedPrincipal is not null)
        {
            ctx.User = authenticatedPrincipal;
        }

        return ctx;
    }

    private static ClaimsPrincipal AuthenticateJwtPrincipal(string jwt, string signingKey)
    {
        var handler = new JwtSecurityTokenHandler();
        return handler.ValidateToken(
            jwt,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.Zero,
                ValidIssuer = TestIssuer,
                ValidAudience = TestAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey))
            },
            out _);
    }

    // =========================================================================
    // 1. AUTHENTICATION & HTTP STATUS CODES
    // =========================================================================

    [Fact]
    public async Task Login_ValidCredentials_Returns200_SetsHttpOnlyCookie_AndNeverExposesRefreshTokenInBody()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        var ctx = NewHttpContext();
        var controller = rig.CreateController(ctx);

        var actionResult = await controller.Login(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode ?? StatusCodes.Status200OK);

        var json = JsonSerializer.Serialize(ok.Value);
        Assert.Contains("AccessToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RawRefreshToken", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refresh_token", json, StringComparison.OrdinalIgnoreCase);

        var setCookies = ctx.Response.Headers.SetCookie.ToString();
        Assert.Contains("refresh_token=", setCookies);
        Assert.Contains("httponly", setCookies, StringComparison.OrdinalIgnoreCase);

        var session = await rig.Db.UserSessions.SingleAsync();
        Assert.Equal(user.Id, session.UserId);
        Assert.True(session.IsActive);
    }

    [Fact]
    public async Task Login_WrongUsername_And_WrongPassword_Return401_Never500()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        // 1. Sai Username -> 401
        var ctxWrongUser = NewHttpContext();
        var controller1 = rig.CreateController(ctxWrongUser);
        var resWrongUser = await controller1.Login(new LoginCommand("nonexistent.user", DefaultPassword), CancellationToken.None);
        var unauth1 = Assert.IsType<UnauthorizedObjectResult>(resWrongUser);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauth1.StatusCode);

        // 2. Sai Password -> 401 (không trả 500)
        var ctxWrongPwd = NewHttpContext();
        var controller2 = rig.CreateController(ctxWrongPwd);
        var resWrongPwd = await controller2.Login(new LoginCommand(user.Username.Value, "WrongPassword!999"), CancellationToken.None);
        var unauth2 = Assert.IsType<UnauthorizedObjectResult>(resWrongPwd);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauth2.StatusCode);

        var reloadedUser = await rig.Db.Users.SingleAsync(u => u.Id == user.Id);
        Assert.Equal(1, reloadedUser.FailedLoginCount);
        Assert.Equal(UserStatus.Active, reloadedUser.Status);
    }

    [Fact]
    public async Task Login_Locked_Inactive_Deleted_And_WrongCurrentPassword_ReturnProper4xx_Never500()
    {
        await using var rig = new AuthTestRig();
        var (lockedUser, _) = await rig.SeedUserAsync("locked.u", "locked@epm.local", status: UserStatus.Locked);
        var (inactiveUser, _) = await rig.SeedUserAsync("inactive.u", "inactive@epm.local", status: UserStatus.Inactive);
        var (deletedStatusUser, _) = await rig.SeedUserAsync("deleted.u", "deleted@epm.local", status: UserStatus.Deleted);
        var (activeUser, _) = await rig.SeedUserAsync("active.u", "active@epm.local", status: UserStatus.Active);

        // User Locked -> 403 Forbidden (không 500)
        var lockedRes = await rig.CreateController(NewHttpContext())
            .Login(new LoginCommand(lockedUser.Username.Value, DefaultPassword), CancellationToken.None);
        var lockedObj = Assert.IsType<ObjectResult>(lockedRes);
        Assert.Equal(StatusCodes.Status403Forbidden, lockedObj.StatusCode);

        // User Inactive -> 403 Forbidden (không 500)
        var inactiveRes = await rig.CreateController(NewHttpContext())
            .Login(new LoginCommand(inactiveUser.Username.Value, DefaultPassword), CancellationToken.None);
        var inactiveObj = Assert.IsType<ObjectResult>(inactiveRes);
        Assert.Equal(StatusCodes.Status403Forbidden, inactiveObj.StatusCode);

        // User Deleted -> 403 Forbidden với thông báo đúng trạng thái đã bị xóa
        var deletedRes = await rig.CreateController(NewHttpContext())
            .Login(new LoginCommand(deletedStatusUser.Username.Value, DefaultPassword), CancellationToken.None);
        var deletedObj = Assert.IsType<ObjectResult>(deletedRes);
        Assert.Equal(StatusCodes.Status403Forbidden, deletedObj.StatusCode);

        // ChangePassword nhập sai mật khẩu hiện tại -> 400 BadRequest (không trả 500)
        var loginRes = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(activeUser.Username.Value, DefaultPassword), CancellationToken.None);
        var principal = AuthenticateJwtPrincipal(loginRes.Value!.AccessToken, rig.RuntimeJwtKey);
        var cpCtx = NewHttpContext(bearerToken: loginRes.Value.AccessToken, authenticatedPrincipal: principal);

        var cpRes = await rig.CreateController(cpCtx)
            .ChangePassword(new ChangePasswordCommand("WrongOldPassword!1", "NewValidPass@1234"), CancellationToken.None);
        var badReq = Assert.IsType<BadRequestObjectResult>(cpRes);
        Assert.Equal(StatusCodes.Status400BadRequest, badReq.StatusCode);
    }

    // =========================================================================
    // 2. REFRESH TOKEN FLOW, ROTATION, CONCURRENCY & REUSE DETECTION
    // =========================================================================

    [Fact]
    public async Task Refresh_ValidCookieWithEmptyBody_Succeeds_RotatesToken_AndPreservesClaims()
    {
        await using var rig = new AuthTestRig();
        var (user, profile) = await rig.SeedUserAsync();

        var loginResult = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(loginResult.IsSuccess);
        var rawRefresh1 = loginResult.Value!.RawRefreshToken!;

        // Gửi POST /auth/refresh với body rỗng (request = null / AccessToken = null)
        var refreshCtx = NewHttpContext(refreshCookie: rawRefresh1);
        var controller = rig.CreateController(refreshCtx);
        var actionRes = await controller.RefreshToken(new RefreshTokenRequest(null), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionRes);
        var bodyJson = JsonSerializer.Serialize(ok.Value);
        Assert.Contains("accessToken", bodyJson);
        Assert.DoesNotContain("RawRefreshToken", bodyJson, StringComparison.OrdinalIgnoreCase);

        // Token cũ phải bị đánh dấu IsRevoked = true và ghi ReplacedByTokenHash
        var oldHash = rig.TokenFactory.Hash(rawRefresh1);
        var oldEntity = await rig.Db.RefreshTokens.SingleAsync(t => t.TokenHash == oldHash);
        Assert.True(oldEntity.IsRevoked);
        Assert.False(string.IsNullOrWhiteSpace(oldEntity.ReplacedByTokenHash));

        // Token mới được lưu an toàn và hoạt động
        var newEntity = await rig.Db.RefreshTokens.SingleAsync(t => t.TokenHash == oldEntity.ReplacedByTokenHash);
        Assert.True(newEntity.IsActive);

        // Kiểm tra Access Token mới vẫn mang đúng Users.Id và EmployeeProfiles.Id
        using var doc = JsonDocument.Parse(bodyJson);
        var newJwt = doc.RootElement.GetProperty("accessToken").GetString()!;
        var jwtPrincipal = AuthenticateJwtPrincipal(newJwt, rig.RuntimeJwtKey);
        Assert.Equal(user.Id.ToString(), jwtPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? jwtPrincipal.FindFirst("sub")?.Value);
        Assert.Equal(profile!.Id.ToString(), jwtPrincipal.FindFirst("employee_id")?.Value);
    }

    [Fact]
    public async Task Refresh_Expired_Revoked_MissingSession_Or_LockedUser_AllFailWith401()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        // Case A: Refresh Token hết hạn
        var loginA = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var hashA = rig.TokenFactory.Hash(loginA.RawRefreshToken!);
        var tokenA = await rig.Db.RefreshTokens.SingleAsync(t => t.TokenHash == hashA);
        typeof(RefreshToken).GetProperty("ExpiresAt")!.SetValue(tokenA, DateTime.UtcNow.AddMinutes(-5));
        await rig.Db.SaveChangesAsync();

        var expiredRes = await rig.CreateRefreshHandler()
            .Handle(new RefreshTokenCommand(loginA.RawRefreshToken!), CancellationToken.None);
        Assert.True(expiredRes.IsFailure);
        Assert.Equal("Auth.RefreshTokenExpired", expiredRes.Error.Code);

        // Case B: UserSession không còn tồn tại / đã bị thu hồi
        var loginB = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var hashB = rig.TokenFactory.Hash(loginB.RawRefreshToken!);
        var tokenB = await rig.Db.RefreshTokens.Include(t => t.UserSession).SingleAsync(t => t.TokenHash == hashB);
        tokenB.UserSession.Revoke("Admin revoked");
        await rig.Db.SaveChangesAsync();

        var revokedSessionRes = await rig.CreateRefreshHandler()
            .Handle(new RefreshTokenCommand(loginB.RawRefreshToken!), CancellationToken.None);
        Assert.True(revokedSessionRes.IsFailure);
        Assert.Equal("Auth.SessionInactive", revokedSessionRes.Error.Code);

        // Case C: User bị Admin khóa sau khi đã login -> không refresh được và session bị hủy
        var loginC = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        user.Status = UserStatus.Locked;
        await rig.Db.SaveChangesAsync();

        var lockedRefreshRes = await rig.CreateRefreshHandler()
            .Handle(new RefreshTokenCommand(loginC.RawRefreshToken!), CancellationToken.None);
        Assert.True(lockedRefreshRes.IsFailure);
        Assert.Equal("User.AccountLocked", lockedRefreshRes.Error.Code);
    }

    [Fact]
    public async Task Refresh_GraceWindow_WithinGraceSucceeds_OutsideGraceOrWhenReplacementUsedRevokesSession()
    {
        // (a) Reuse TRONG grace window (<= 10s) và token thay thế chưa dùng -> thành công, session còn sống
        await using (var rigGrace = new AuthTestRig(graceSeconds: 10))
        {
            var (user, _) = await rigGrace.SeedUserAsync();
            var login = (await rigGrace.CreateLoginHandler()
                .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
            var tokenGen1 = login.RawRefreshToken!;

            var refresh1 = await rigGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen1), CancellationToken.None);
            Assert.True(refresh1.IsSuccess);
            var tokenGen2 = refresh1.Value!.RawRefreshToken;

            // Gửi lại tokenGen1 ngay trong grace window -> rotate tiếp từ tokenGen2 sang tokenGen3 thành công
            var withinGrace = await rigGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen1), CancellationToken.None);
            Assert.True(withinGrace.IsSuccess);
            var tokenGen3 = withinGrace.Value!.RawRefreshToken;
            Assert.NotEqual(tokenGen2, tokenGen3);

            var session = await rigGrace.Db.UserSessions.SingleAsync();
            Assert.True(session.IsActive);
            Assert.False(session.IsRevoked);

            // Nếu gửi lại tokenGen1 lần nữa (lúc này tokenGen2 đã bị revoke để tạo tokenGen3) -> coi là reuse và revoke cả session!
            var reuseAfterReplacementConsumed = await rigGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen1), CancellationToken.None);
            Assert.True(reuseAfterReplacementConsumed.IsFailure);
            Assert.Equal("Auth.RefreshTokenReuse", reuseAfterReplacementConsumed.Error.Code);
            Assert.True((await rigGrace.Db.UserSessions.SingleAsync()).IsRevoked);
        }

        // (b) Reuse NGOÀI grace window -> session bị revoke ngay lập tức
        await using (var rigExpiredGrace = new AuthTestRig(graceSeconds: 10))
        {
            var (user, _) = await rigExpiredGrace.SeedUserAsync();
            var login = (await rigExpiredGrace.CreateLoginHandler()
                .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
            var tokenGen1 = login.RawRefreshToken!;

            var refresh1 = await rigExpiredGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen1), CancellationToken.None);
            Assert.True(refresh1.IsSuccess);
            var tokenGen2 = refresh1.Value!.RawRefreshToken;

            // Lùi RevokedAt của tokenGen1 về quá khứ 15 giây (> 10s grace)
            var gen1Hash = rigExpiredGrace.TokenFactory.Hash(tokenGen1);
            var gen1Entity = await rigExpiredGrace.Db.RefreshTokens.SingleAsync(t => t.TokenHash == gen1Hash);
            typeof(RefreshToken).GetProperty("RevokedAt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
                .SetValue(gen1Entity, DateTime.UtcNow.AddSeconds(-15));
            await rigExpiredGrace.Db.SaveChangesAsync();

            var replayOutsideGrace = await rigExpiredGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen1), CancellationToken.None);
            Assert.True(replayOutsideGrace.IsFailure);
            Assert.Equal("Auth.RefreshTokenReuse", replayOutsideGrace.Error.Code);

            var session = await rigExpiredGrace.Db.UserSessions.SingleAsync();
            Assert.True(session.IsRevoked);

            // TokenGen2 cũng bị vô hiệu hóa
            var nextAttemptWithGen2 = await rigExpiredGrace.CreateRefreshHandler()
                .Handle(new RefreshTokenCommand(tokenGen2), CancellationToken.None);
            Assert.True(nextAttemptWithGen2.IsFailure);
        }
    }

    [Fact]
    public async Task Refresh_ConcurrentRequestsWithSameToken_SerializesSafely_WhenGraceDisabledOnlyOneSucceeds()
    {
        await using var rig = new AuthTestRig(graceSeconds: 0);
        var (user, _) = await rig.SeedUserAsync();

        var login = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var sharedRefreshToken = login.RawRefreshToken!;

        await using var db1 = AuthTestRig.CreateDbContext(rig.DbName);
        await using var db2 = AuthTestRig.CreateDbContext(rig.DbName);

        var handler1 = rig.CreateRefreshHandler(db1);
        var handler2 = rig.CreateRefreshHandler(db2);

        var results = await Task.WhenAll(
            handler1.Handle(new RefreshTokenCommand(sharedRefreshToken), CancellationToken.None),
            handler2.Handle(new RefreshTokenCommand(sharedRefreshToken), CancellationToken.None));

        var successCount = results.Count(r => r.IsSuccess);
        var failureCount = results.Count(r => r.IsFailure);

        Assert.Equal(1, successCount);
        Assert.Equal(1, failureCount);
    }

    // =========================================================================
    // 3. LOGOUT & SESSION REVOCATION
    // =========================================================================

    [Fact]
    public async Task Logout_WorksWithValidJwt_ExpiredJwt_NoJwt_InvalidCookie_MultipleCalls_AndBlocksFutureRefresh()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        // Scenario 1: Logout chỉ với Refresh Cookie (KHÔNG gửi Access Token)
        var login1 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var ctxNoJwt = NewHttpContext(refreshCookie: login1.RawRefreshToken);
        var resNoJwt = await rig.CreateController(ctxNoJwt).Logout(new LogoutRequest("No JWT logout"), CancellationToken.None);
        Assert.IsType<OkObjectResult>(resNoJwt);
        Assert.Contains("refresh_token=", ctxNoJwt.Response.Headers.SetCookie.ToString());

        // Sau khi logout, Refresh Token cũ không thể tiếp tục sử dụng
        var refreshAfterLogout = await rig.CreateRefreshHandler()
            .Handle(new RefreshTokenCommand(login1.RawRefreshToken!), CancellationToken.None);
        Assert.True(refreshAfterLogout.IsFailure);

        // Scenario 2: Logout khi Access Token ĐÃ HẾT HẠN + Refresh Cookie (hoặc chỉ Access Token hết hạn)
        var login2 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var hash2 = rig.TokenFactory.Hash(login2.RawRefreshToken!);
        var rt2 = await rig.Db.RefreshTokens.Include(x => x.UserSession).SingleAsync(x => x.TokenHash == hash2);
        var expiredJwt = rig.CreateExpiredAccessToken(user, rt2.UserSessionId, rt2.UserSession.SessionToken);

        var ctxExpiredJwt = NewHttpContext(refreshCookie: null, bearerToken: expiredJwt);
        var resExpiredJwt = await rig.CreateController(ctxExpiredJwt).Logout(new LogoutRequest("Expired JWT logout"), CancellationToken.None);
        Assert.IsType<OkObjectResult>(resExpiredJwt);

        var revokedSession2 = await rig.Db.UserSessions.SingleAsync(s => s.Id == rt2.UserSessionId);
        Assert.True(revokedSession2.IsRevoked);

        // Scenario 3: Logout khi Access Token hợp lệ + gọi lặp nhiều lần (idempotent) + Cookie không hợp lệ
        var login3 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var principal3 = AuthenticateJwtPrincipal(login3.AccessToken, rig.RuntimeJwtKey);
        var ctxValid = NewHttpContext(refreshCookie: login3.RawRefreshToken, bearerToken: login3.AccessToken, authenticatedPrincipal: principal3);
        var ctrlValid = rig.CreateController(ctxValid);

        Assert.IsType<OkObjectResult>(await ctrlValid.Logout(new LogoutRequest("First call"), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await ctrlValid.Logout(new LogoutRequest("Second idempotent call"), CancellationToken.None));

        var ctxInvalidCookie = NewHttpContext(refreshCookie: "invalid-tampered-cookie-value");
        Assert.IsType<OkObjectResult>(await rig.CreateController(ctxInvalidCookie).Logout(null, CancellationToken.None));

        // Scenario 4: Chống CSRF bằng kiểm tra Origin trên Logout
        var login4 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var csrfCtx = NewHttpContext(refreshCookie: login4.RawRefreshToken, origin: "https://evil-attacker.example");
        var csrfRes = await rig.CreateController(csrfCtx).Logout(null, CancellationToken.None);
        var csrfObj = Assert.IsType<ObjectResult>(csrfRes);
        Assert.Equal(StatusCodes.Status403Forbidden, csrfObj.StatusCode);
    }

    // =========================================================================
    // 4. TEMPORARY LOCKOUT VS ADMINISTRATIVE ACCOUNT STATUS
    // =========================================================================

    [Fact]
    public async Task TemporaryLockout_SeparatesFromAdministrativeStatus_NeverUnlocksAdminLockedOrInactiveAccounts()
    {
        await using var rig = new AuthTestRig(maxFailedAttempts: 3, lockoutMinutes: 5);
        var (user, _) = await rig.SeedUserAsync();
        var loginHandler = rig.CreateLoginHandler();

        // 1. Nhập sai mật khẩu đủ 3 lần -> bị khóa tạm thời, nhưng Status quản trị VẪN LÀ Active
        for (int i = 0; i < 3; i++)
        {
            var fail = await loginHandler.Handle(new LoginCommand(user.Username.Value, "WrongPass!"), CancellationToken.None);
            Assert.True(fail.IsFailure);
        }

        var trackedUser = await rig.Db.Users.SingleAsync(u => u.Id == user.Id);
        Assert.Equal(UserStatus.Active, trackedUser.Status);
        Assert.NotNull(trackedUser.LockoutEnd);
        Assert.True(trackedUser.IsLockedOut());

        // 2. Trong thời gian khóa tạm: kể cả nhập ĐÚNG mật khẩu vẫn bị từ chối
        var duringLockout = await loginHandler.Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(duringLockout.IsFailure);
        Assert.Equal("User.AccountLocked", duringLockout.Error.Code);

        // 3. Tua hết thời gian khóa tạm -> tài khoản Active đăng nhập lại bình thường, FailedLoginCount về 0
        typeof(User).GetProperty("LockoutEnd", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(trackedUser, DateTime.UtcNow.AddSeconds(-5));
        trackedUser.LockedUntil = DateTime.UtcNow.AddSeconds(-5);
        await rig.Db.SaveChangesAsync();

        var afterExpiry = await loginHandler.Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(afterExpiry.IsSuccess);
        Assert.Equal(0, trackedUser.FailedLoginCount);
        Assert.Null(trackedUser.LockoutEnd);

        // 4. Tài khoản do Admin đặt Status = Locked kèm khóa tạm đã hết hạn -> VẪN BỊ KHÓA, KHÔNG tự thành Active!
        trackedUser.RecordFailedLogin(maxFailedAttempts: 1, lockoutMinutes: 1);
        typeof(User).GetProperty("LockoutEnd", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(trackedUser, DateTime.UtcNow.AddMinutes(-10));
        trackedUser.LockedUntil = DateTime.UtcNow.AddMinutes(-10);
        trackedUser.Status = UserStatus.Locked;
        await rig.Db.SaveChangesAsync();

        var adminLockedAttempt = await loginHandler.Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(adminLockedAttempt.IsFailure);
        Assert.Equal("User.AccountLocked", adminLockedAttempt.Error.Code);
        Assert.Equal(UserStatus.Locked, trackedUser.Status);

        // 5. Tài khoản Inactive / Deleted không thể đăng nhập kể cả sau khi hết lockout
        trackedUser.Status = UserStatus.Inactive;
        await rig.Db.SaveChangesAsync();
        var inactiveAttempt = await loginHandler.Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(inactiveAttempt.IsFailure);
        Assert.Equal("User.Inactive", inactiveAttempt.Error.Code);
        Assert.Equal(UserStatus.Inactive, trackedUser.Status);
    }

    // =========================================================================
    // 5. USERID VS EMPLOYEEID SEPARATION IN AUTHENTICATION & CLAIMS
    // =========================================================================

    [Fact]
    public async Task UserIdAndEmployeeId_NeverConfused_HandlesBothWithAndWithoutEmployeeProfile()
    {
        await using var rig = new AuthTestRig();

        // Case 1: User CÓ EmployeeProfile (Users.Id != EmployeeProfiles.Id)
        var (empUser, empProfile) = await rig.SeedUserAsync("staff.one", "staff.one@epm.local", withEmployeeProfile: true);
        Assert.NotNull(empProfile);
        Assert.NotEqual(empUser.Id, empProfile!.Id);
        Assert.Equal(empUser.Id, empProfile.UserId);

        var empLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(empUser.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(empLogin.IsSuccess);

        var empJwt = new JwtSecurityTokenHandler().ReadJwtToken(empLogin.Value!.AccessToken);
        Assert.Equal(empUser.Id.ToString(), empJwt.Subject);
        Assert.Equal(empProfile.Id.ToString(), empJwt.Claims.Single(c => c.Type == "employee_id").Value);
        Assert.NotEqual(empJwt.Subject, empJwt.Claims.Single(c => c.Type == "employee_id").Value);

        var empPrincipal = AuthenticateJwtPrincipal(empLogin.Value.AccessToken, rig.RuntimeJwtKey);
        var empCurrentUser = new CurrentUser(new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = empPrincipal }
        });
        Assert.Equal(empUser.Id, empCurrentUser.UserId);
        Assert.Equal(empProfile.Id, empCurrentUser.EmployeeId);
        Assert.NotEqual(empCurrentUser.UserId, empCurrentUser.EmployeeId);

        var empSession = await rig.Db.UserSessions.SingleAsync(s => s.UserId == empUser.Id);
        Assert.Equal(empUser.Id, empSession.UserId);

        // Case 2: Tài khoản hệ thống CHƯA CÓ EmployeeProfile -> không gán EmployeeId giả, CurrentUser.EmployeeId == null
        var (sysAdmin, sysProfile) = await rig.SeedUserAsync(
            "sys.root",
            "sys.root@epm.local",
            withEmployeeProfile: false,
            roleCode: "SUPER_ADMIN");
        Assert.Null(sysProfile);

        var sysLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(sysAdmin.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(sysLogin.IsSuccess);

        var sysJwt = new JwtSecurityTokenHandler().ReadJwtToken(sysLogin.Value!.AccessToken);
        Assert.Equal(sysAdmin.Id.ToString(), sysJwt.Subject);
        Assert.DoesNotContain(sysJwt.Claims, c => c.Type == "employee_id");

        var sysPrincipal = AuthenticateJwtPrincipal(sysLogin.Value.AccessToken, rig.RuntimeJwtKey);
        var sysCurrentUser = new CurrentUser(new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = sysPrincipal }
        });
        Assert.Equal(sysAdmin.Id, sysCurrentUser.UserId);
        Assert.Null(sysCurrentUser.EmployeeId);

        var sysSession = await rig.Db.UserSessions.SingleAsync(s => s.UserId == sysAdmin.Id);
        Assert.Equal(sysAdmin.Id, sysSession.UserId);
    }

    // =========================================================================
    // 6. PHASE 2 HARDENING: FLAT CONTRACT, CSRF, CHANGE PASSWORD REVOKE, SQLi, MAX SESSIONS
    // =========================================================================

    [Fact]
    public async Task RefreshContract_ReturnsFlatJson_401DoesNotDeleteCookies_AndMissingOriginRequiresSecFetchSite()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        var login = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;

        // 1. Thiếu Origin và thiếu Sec-Fetch-Site -> 403 Forbidden
        var noOriginNoFetchSiteCtx = NewHttpContext(refreshCookie: login.RawRefreshToken, origin: null);
        var resForbidden = await rig.CreateController(noOriginNoFetchSiteCtx).RefreshToken(null, CancellationToken.None);
        var forbiddenObj = Assert.IsType<ObjectResult>(resForbidden);
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenObj.StatusCode);

        // 2. Thiếu Origin nhưng Sec-Fetch-Site: same-origin -> cho phép và trả JSON phẳng
        var sameOriginCtx = NewHttpContext(refreshCookie: login.RawRefreshToken, origin: null);
        sameOriginCtx.Request.Headers["Sec-Fetch-Site"] = "same-origin";
        var resOk = Assert.IsType<OkObjectResult>(
            await rig.CreateController(sameOriginCtx).RefreshToken(null, CancellationToken.None));

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(resOk.Value));
        Assert.True(doc.RootElement.TryGetProperty("accessToken", out _));
        Assert.True(doc.RootElement.TryGetProperty("accessTokenExpiresAt", out _));
        Assert.True(doc.RootElement.TryGetProperty("roles", out _));
        Assert.True(doc.RootElement.TryGetProperty("permissions", out _));
        Assert.True(doc.RootElement.TryGetProperty("mustChangePassword", out _));
        Assert.False(doc.RootElement.TryGetProperty("data", out _));
        Assert.False(doc.RootElement.TryGetProperty("RawRefreshToken", out _));

        // 3. Refresh trả 401 KHÔNG xóa cookie
        var badRefreshCtx = NewHttpContext(refreshCookie: "invalid-token-401");
        var res401 = Assert.IsType<UnauthorizedObjectResult>(
            await rig.CreateController(badRefreshCtx).RefreshToken(null, CancellationToken.None));
        Assert.Equal(StatusCodes.Status401Unauthorized, res401.StatusCode);
        Assert.True(string.IsNullOrEmpty(badRefreshCtx.Response.Headers.SetCookie.ToString()));
    }

    [Fact]
    public async Task ChangePassword_RevokesAllOtherActiveSessions_WhileKeepingCurrentSessionAlive()
    {
        await using var rig = new AuthTestRig();
        var (user, _) = await rig.SeedUserAsync();

        var loginDevice1 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var loginDevice2 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;
        var loginDevice3 = (await rig.CreateLoginHandler()
            .Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None)).Value!;

        var principalDevice2 = AuthenticateJwtPrincipal(loginDevice2.AccessToken, rig.RuntimeJwtKey);
        var currentSessionToken = Guid.Parse(principalDevice2.FindFirst("session_token")!.Value);

        var cpCtx = NewHttpContext(
            bearerToken: loginDevice2.AccessToken,
            authenticatedPrincipal: principalDevice2);

        var res = await rig.CreateController(cpCtx)
            .ChangePassword(new ChangePasswordCommand(DefaultPassword, "BrandNewPass@2026"), CancellationToken.None);
        Assert.IsType<OkObjectResult>(res);

        var allSessions = await rig.Db.UserSessions.Where(s => s.UserId == user.Id).ToListAsync();
        Assert.Equal(3, allSessions.Count);

        var currentSession = allSessions.Single(s => s.SessionToken == currentSessionToken);
        Assert.True(currentSession.IsActive);
        Assert.False(currentSession.IsRevoked);

        var otherSessions = allSessions.Where(s => s.SessionToken != currentSessionToken).ToList();
        Assert.Equal(2, otherSessions.Count);
        Assert.All(otherSessions, s =>
        {
            Assert.True(s.IsRevoked);
            Assert.Equal("Password changed", s.RevokedReason);
        });

        _ = loginDevice1;
        _ = loginDevice3;
    }

    [Fact]
    public async Task MaxSessionsPerUser_RevokesOldestActiveSessionInsteadOfDeleting_WhenExceedingLimit()
    {
        await using var rig = new AuthTestRig(maxSessionsPerUser: 5);
        var (user, _) = await rig.SeedUserAsync();
        var loginHandler = rig.CreateLoginHandler();

        for (int i = 0; i < 6; i++)
        {
            var res = await loginHandler.Handle(new LoginCommand(user.Username.Value, DefaultPassword), CancellationToken.None);
            Assert.True(res.IsSuccess);
            await Task.Delay(5);
        }

        var allSessions = await rig.Db.UserSessions
            .Where(s => s.UserId == user.Id)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync();

        // Không bị xóa mất bản ghi (tổng 6 bản ghi), phiên cũ nhất bị Revoke, đúng 5 phiên đang Active
        Assert.Equal(6, allSessions.Count);
        Assert.True(allSessions[0].IsRevoked);
        Assert.Equal("Maximum concurrent sessions reached", allSessions[0].RevokedReason);
        Assert.Equal(5, allSessions.Count(s => s.IsActive));
    }

    [Theory]
    [InlineData("COUNT(*) --", "id", "m1")]
    [InlineData("SUM; DROP TABLE Users", "id", "m1")]
    [InlineData("MAX' OR '1'='1", "id", "m1")]
    [InlineData("COUNT DISTINCT", "id", "m1")]
    [InlineData("COUNT", "id' OR 1=1", "m1")]
    [InlineData("COUNT", "id; SELECT 1", "m1")]
    [InlineData("COUNT", "id --", "m1")]
    [InlineData("COUNT", "id", "alias; DROP TABLE Projects")]
    [InlineData("COUNT", "id", "alias --")]
    [InlineData("COUNT", "id", "bad alias")]
    [InlineData("COUNT", "id", "bad'alias")]
    public void AIDynamicSqlGenerator_RejectsSqlInjectionInMetricFunctionFieldOrAlias(
        string metricFunction,
        string fieldName,
        string aliasName)
    {
        var generator = new AIDynamicSqlGenerator(new AISchemaProvider());
        var scope = new AIDataScope
        {
            UserId = Guid.NewGuid(),
            IsAdmin = true,
            CanAccessAllProjects = true,
            CanAccessAllDepartments = true
        };

        var plan = new AIQueryPlan
        {
            Route = "sql",
            Entity = "Project",
            Metrics =
            [
                new AIQueryMetric
                {
                    Function = metricFunction,
                    Field = fieldName,
                    Alias = aliasName
                }
            ]
        };

        Assert.Throws<InvalidOperationException>(() => generator.Generate(plan, scope));
    }

    [Fact]
    public async Task SoftDeleteUser_MarksStatusDeleted_RevokesSessions_AndLoginReportsExactStatusMessages()
    {
        await using var rig = new AuthTestRig();
        var (adminUser, _) = await rig.SeedUserAsync(
            "admin.softdel",
            "admin.softdel@epm.local",
            status: UserStatus.Active,
            roleCode: "SUPER_ADMIN");

        var deletePerm = Permission.Create(
            PermissionCode.Create("USER.DELETE").Value!,
            "USER",
            "DELETE",
            "Xóa người dùng",
            "Xóa mềm tài khoản người dùng").Value!;
        rig.Db.Permissions.Add(deletePerm);
        var adminRoleId = adminUser.UserRoles.First().RoleId;
        var adminRole = await rig.Db.Roles.FirstAsync(r => r.Id == adminRoleId);
        adminRole.AssignPermission(deletePerm);
        await rig.Db.SaveChangesAsync();

        var (targetUser, _) = await rig.SeedUserAsync(
            "target.softdel",
            "target.softdel@epm.local",
            status: UserStatus.Active,
            roleCode: "EMPLOYEE");

        var (inactiveUser, _) = await rig.SeedUserAsync(
            "target.inactive",
            "target.inactive@epm.local",
            status: UserStatus.Inactive);

        var (pendingUser, _) = await rig.SeedUserAsync(
            "target.pending",
            "target.pending@epm.local",
            status: UserStatus.PendingActivation);

        // 1. Target đăng nhập trước để có phiên hoạt động
        var initialLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(targetUser.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(initialLogin.IsSuccess);
        Assert.Equal(1, await rig.Db.UserSessions.CountAsync(s => s.UserId == targetUser.Id && !s.IsRevoked));

        // 2. Admin xóa mềm target
        var currentUser = new Mock<EnterpriseTaskManagement.Application.Abstractions.Authentication.ICurrentUser>();
        currentUser.Setup(c => c.UserId).Returns(adminUser.Id);
        var audit = new Mock<EnterpriseTaskManagement.Application.Abstractions.Auditing.IAuditTrail>();

        var deleteHandler = new SoftDeleteUserCommandHandler(
            rig.UserRepository,
            rig.SessionRepository,
            audit.Object,
            rig.UnitOfWork,
            currentUser.Object);

        // Không được tự xóa chính mình
        var selfDel = await deleteHandler.Handle(new SoftDeleteUserCommand(adminUser.Id), CancellationToken.None);
        Assert.True(selfDel.IsFailure);
        Assert.Equal("User.CannotDeleteSelf", selfDel.Error.Code);

        // Xóa mềm target thành công
        var delRes = await deleteHandler.Handle(new SoftDeleteUserCommand(targetUser.Id), CancellationToken.None);
        Assert.True(delRes.IsSuccess);

        var reloaded = await rig.Db.Users.FirstOrDefaultAsync(u => u.Id == targetUser.Id);
        Assert.NotNull(reloaded);
        Assert.False(reloaded!.IsDeleted);
        Assert.Equal(UserStatus.Deleted, reloaded.Status);
        Assert.Equal(0, await rig.Db.UserSessions.CountAsync(s => s.UserId == targetUser.Id && !s.IsRevoked));

        // 3. Kiểm tra thông báo đăng nhập đúng từng trạng thái tài khoản
        var deletedLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(targetUser.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(deletedLogin.IsFailure);
        Assert.Equal("User.Deleted", deletedLogin.Error.Code);
        Assert.Contains("đã bị xóa", deletedLogin.Error.Description);
        Assert.Contains("quản trị viên", deletedLogin.Error.Description);

        var inactiveLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(inactiveUser.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(inactiveLogin.IsFailure);
        Assert.Equal("User.Inactive", inactiveLogin.Error.Code);
        Assert.Contains("vô hiệu hóa", inactiveLogin.Error.Description);
        Assert.Contains("quản trị viên", inactiveLogin.Error.Description);

        var pendingLogin = await rig.CreateLoginHandler()
            .Handle(new LoginCommand(pendingUser.Username.Value, DefaultPassword), CancellationToken.None);
        Assert.True(pendingLogin.IsFailure);
        Assert.Equal("User.Email.Unverified", pendingLogin.Error.Code);
    }
}
