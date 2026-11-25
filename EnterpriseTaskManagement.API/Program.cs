
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using EnterpriseTaskManagement.Infrastructure.BackgroundServices;
using EnterpriseTaskManagement.Infrastructure.Email;
using EnterpriseTaskManagement.Infrastructure.Http;
using EnterpriseTaskManagement.Infrastructure.Logging;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using EnterpriseTaskManagement.Infrastructure.Services;
using EnterpriseTaskManagement.Infrastructure.AI;

using EnterpriseTaskManagement.API.Filters;

using Demo_Application.Behaviors;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Storages;
using Microsoft.Extensions.Configuration;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Infrastructure.Repositories.TaskManagement;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.API.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Common.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Kiểm tra cấu hình bắt buộc lúc khởi động để tránh lỗi ngầm khi deploy lên Server thật
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException(
        "Thiếu cấu hình Database! Vui lòng thiết lập biến môi trường 'ConnectionStrings__DefaultConnection' (hoặc trong appsettings.Development.json khi chạy local).");
}

var jwtSecretKey = builder.Configuration["JwtOptions:SecretKey"];
if (string.IsNullOrWhiteSpace(jwtSecretKey) || jwtSecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "Thiếu hoặc chuỗi 'JwtOptions__SecretKey' quá ngắn (< 32 ký tự)! Vui lòng cấu hình biến môi trường bảo mật trước khi chạy hệ thống.");
}

// Hỗ trợ Reverse Proxy (Nginx / Cloudflare / IIS) khi gắn Domain + HTTPS thật
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});


// ============================================================
// HTTP CONTEXT
// ============================================================

builder.Services.AddHttpContextAccessor();


// ============================================================
// MEDIATR + PIPELINE BEHAVIORS + FLUENT VALIDATION
// ============================================================

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(
        typeof(EnterpriseTaskManagement.Application.AssemblyReference)
            .Assembly);

    // 1. Input validation
    cfg.AddOpenBehavior(
        typeof(ValidationBehavior<,>));

    // 2. Authorization
    cfg.AddOpenBehavior(
        typeof(
            EnterpriseTaskManagement.API.Common.Authorization
                .AuthorizationBehavior<,>));

    cfg.AddOpenBehavior(
        typeof(
            EnterpriseTaskManagement.API.Common.Authorization
                .ProjectAccessBehavior<,>));

    // 3. Realtime broadcast cho Project / Kanban / Task sau khi lưu DB thành công
    cfg.AddOpenBehavior(
        typeof(
            EnterpriseTaskManagement.API.Common.Realtime
                .ProjectRealtimeBroadcastBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(EnterpriseTaskManagement.Application.AssemblyReference)
        .Assembly);


// ============================================================
// AUTHORIZATION
// ============================================================

builder.Services.AddMemoryCache();

builder.Services.AddScoped<
    IPermissionChecker,
    PermissionChecker>();
builder.Services.AddScoped<IProjectAccessService, ProjectAccessService>();
builder.Services.AddScoped<IDepartmentAccessService, DepartmentAccessService>();


// ============================================================
// JWT AUTHENTICATION
// ============================================================

var jwtOptions = builder.Configuration
    .GetSection("JwtOptions");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        Microsoft.AspNetCore.Authentication.JwtBearer
            .JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        Microsoft.AspNetCore.Authentication.JwtBearer
            .JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                context.Token = accessToken;
            return Task.CompletedTask;
        },

        // JWT là stateless: chữ ký + hạn dùng hợp lệ chưa đủ.
        // Mỗi request phải kiểm tra thêm session còn sống trong DB
        // (chưa bị revoke, chưa hết hạn). Nếu không -> 401.
        OnTokenValidated = async context =>
        {
            var sessionIdValue =
                context.Principal?.FindFirst("session_id")?.Value;

            if (!Guid.TryParse(sessionIdValue, out var sessionId))
            {
                context.Fail("Missing session.");
                return;
            }

            var sessionRepository = context.HttpContext.RequestServices
                .GetRequiredService<IUserSessionRepository>();

            var session = await sessionRepository.GetByIdAsync(
                sessionId,
                context.HttpContext.RequestAborted);

            // IsActive = !IsRevoked && !IsExpired
            if (session is null || !session.IsActive)
            {
                context.Fail("Session is no longer valid.");
            }
        }
    };

    options.TokenValidationParameters =
        new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            // Mặc định .NET cho lệch 5 phút -> token hết hạn vẫn sống thêm 5 phút.
            ClockSkew = TimeSpan.Zero,

            ValidIssuer = jwtOptions["Issuer"],
            ValidAudience = jwtOptions["Audience"],

            IssuerSigningKey =
                new Microsoft.IdentityModel.Tokens
                    .SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(
                            jwtOptions["SecretKey"]!))
        };
});

builder.Services.AddAuthorization();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider, EnterpriseTaskManagement.API.Common.Authorization.PermissionPolicyProvider>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, EnterpriseTaskManagement.API.Common.Authorization.PermissionAuthorizationHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, EnterpriseTaskManagement.API.Common.Authorization.CustomAuthorizationMiddlewareResultHandler>();


// ============================================================
// APPLICATION SERVICES
// ============================================================

builder.Services.AddScoped<IJwtProvider, JwtProvider>();
builder.Services.AddScoped<ITokenFactory, TokenFactory>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<ITemporaryPasswordGenerator,TemporaryPasswordGenerator>();
builder.Services.AddScoped<IAuditLogger, AuditLogger>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddSingleton<IChatConnectionTracker, ChatConnectionTracker>();
builder.Services.AddScoped<IChatNotifier, ChatNotifier>();
builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, ChatUserIdProvider>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();
builder.Services.AddScoped<ILoginHistoryRepository, LoginHistoryRepository>();
builder.Services.AddScoped<IKanbanBoardRepository, KanbanBoardRepository>();
builder.Services.AddScoped<IKanbanColumnRepository, KanbanColumnRepository>();
builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();
builder.Services.AddScoped<ICurrentRequestContext,CurrentRequestContext>();
builder.Services.AddScoped<ITaskAssignmentRepository,TaskAssignmentRepository>();
builder.Services.AddScoped<IChecklistRepository, ChecklistRepository>();
builder.Services.AddScoped<IChecklistItemRepository, ChecklistItemRepository>();
builder.Services.AddScoped<ITaskCommentRepository, TaskCommentRepository>();
// ============================================================
// REPOSITORIES
// ============================================================

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddScoped<IEmailVerificationRepository, EmailVerificationRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IDepartmentMemberRepository, DepartmentMemberRepository>();
builder.Services.AddScoped<IPositionRepository, PositionRepository>();
builder.Services.AddScoped<IEmployeeProfileRepository, EmployeeProfileRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<ILabelRepository, LabelRepository>();
builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();
builder.Services.AddScoped<ITaskAssignmentRepository, TaskAssignmentRepository>();
builder.Services.AddScoped<IChecklistRepository, ChecklistRepository>();
builder.Services.AddScoped<IChecklistItemRepository, ChecklistItemRepository>();
builder.Services.AddScoped<ITaskCommentRepository, TaskCommentRepository>();
builder.Services.AddScoped<ITaskAttachmentRepository, TaskAttachmentRepository>();
builder.Services.AddScoped<ITaskLabelRepository, TaskLabelRepository>();
builder.Services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IChatRealtimeNotifier, SignalRChatRealtimeNotifier>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationNotifier, NotificationNotifier>();
builder.Services.AddScoped<IProjectRealtimeNotifier, SignalRProjectRealtimeNotifier>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ITaskNotificationRecipientResolver, TaskNotificationRecipientResolver>();
builder.Services.AddScoped<IProjectNotificationRecipientResolver, ProjectNotificationRecipientResolver>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IWorkLogRepository, WorkLogRepository>();
builder.Services.AddScoped<ITaskDependencyRepository, TaskDependencyRepository>();
builder.Services.AddScoped<ITaskWatcherRepository, TaskWatcherRepository>();
builder.Services.AddScoped<ICalendarRepository, CalendarRepository>();
builder.Services.AddScoped<IRecycleBinRepository, RecycleBinRepository>();
builder.Services.AddScoped<IAuditTrail, AuditTrail>();
builder.Services.AddScoped<IActivityTrail, ActivityTrail>();
builder.Services.AddScoped<EnterpriseTaskManagement.Application.Common.Services.ITaskScheduleValidator, EnterpriseTaskManagement.Application.Common.Services.TaskScheduleValidator>();
builder.Services.AddScoped<EnterpriseTaskManagement.Application.Common.Services.IWipLimitChecker, EnterpriseTaskManagement.Application.Common.Services.WipLimitChecker>();
builder.Services.Configure<TaskRulesOptions>(builder.Configuration.GetSection(TaskRulesOptions.SectionName));
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection(NotificationOptions.SectionName));
builder.Services.Configure<WebPushOptions>(builder.Configuration.GetSection(WebPushOptions.SectionName));
builder.Services.AddSingleton<IWebPushTransport, WebPushClientTransport>();
builder.Services.AddScoped<IWebPushService, WebPushService>();
// ============================================================
// OUTBOX
// ============================================================
builder.Services.AddHttpClient();
//==================
//Cloundinary
//==================
builder.Services.Configure<CloudinarySettings>(
    builder.Configuration.GetSection("Cloudinary"));

builder.Services.AddScoped<IFileStorageService,
    CloudinaryFileStorageService>();
builder.Services.Configure<OutboxOptions>(
    builder.Configuration.GetSection("Outbox"));
builder.Services.Configure<DeadlineNotificationOptions>(
    builder.Configuration.GetSection("DeadlineNotifications"));

builder.Services.AddHostedService<OutboxProcessorService>();
builder.Services.AddHostedService<DeadlineNotificationService>();

// ============================================================
// AI CHATBOT (GEMINI HYBRID RAG)
// ============================================================
builder.Services.AddAIServices(builder.Configuration);


// ============================================================
// EMAIL
// ============================================================

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));


// ============================================================
// DATABASE
// ============================================================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.UseVector()));


// ============================================================
// MVC + GLOBAL EXCEPTION FILTER + CORS + RATE LIMITING
// ============================================================

builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
});
builder.Services.AddSignalR();

var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

var frontendBaseUrl = builder.Configuration["AppUrls:FrontendBaseUrl"];
var allowedOrigins = configuredOrigins
    .Concat(string.IsNullOrWhiteSpace(frontendBaseUrl) ? Array.Empty<string>() : new[] { frontendBaseUrl })
    .Concat(builder.Environment.IsDevelopment()
        ? new[] { "http://localhost:5173", "http://localhost:3000" }
        : Array.Empty<string>())
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Rate Limiting chống Brute-Force mật khẩu & bảo vệ hạn mức gửi Gmail
var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
var authWindowSeconds = builder.Configuration.GetValue("RateLimiting:AuthWindowSeconds", 60);
var emailPermitLimit = builder.Configuration.GetValue("RateLimiting:EmailPermitLimit", 3);
var emailWindowSeconds = builder.Configuration.GetValue("RateLimiting:EmailWindowSeconds", 300);
var globalPermitLimit = builder.Configuration.GetValue("RateLimiting:GlobalPermitLimit", 180);
var globalWindowSeconds = builder.Configuration.GetValue("RateLimiting:GlobalWindowSeconds", 60);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            status = StatusCodes.Status429TooManyRequests,
            errorCode = "TOO_MANY_REQUESTS",
            message = "Bạn đã gửi quá nhiều yêu cầu trong thời gian ngắn. Vui lòng đợi ít phút rồi thử lại.",
            traceId = context.HttpContext.TraceIdentifier
        }, cancellationToken: token);
    };

    options.AddPolicy("auth-strict", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"auth:{ip}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromSeconds(authWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("auth-email", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"email:{ip}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = emailPermitLimit,
                Window = TimeSpan.FromSeconds(emailWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
{
    if (httpContext.Request.Path.StartsWithSegments("/hubs"))
        return RateLimitPartition.GetNoLimiter("signalr-hubs");

    // Bỏ qua khi dev để không bị chặn lúc debug / StrictMode
    if (httpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
        return RateLimitPartition.GetNoLimiter("dev");

    var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
              ?? httpContext.User.FindFirst("sub")?.Value;

    var key = userId is not null
        ? $"user:{userId}"
        : $"ip:{httpContext.Connection.RemoteIpAddress}";

    return RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
    {
        TokenLimit = 100,                                  // burst tối đa
        TokensPerPeriod = 5,                               // 5 token mỗi giây ≈ 300/phút
        ReplenishmentPeriod = TimeSpan.FromSeconds(1),
        QueueLimit = 20,                                   // xếp hàng ngắn thay vì từ chối ngay
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        AutoReplenishment = true
    });
});
   
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Tự động chuyển tất cả Enum thành chuỗi String khi trả về API
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.CustomSchemaIds(type => type.FullName?.Replace("+", ".") ?? type.Name);
});


// ============================================================
// BUILD
// ============================================================

var app = builder.Build();


// ============================================================
// HTTP PIPELINE
// ============================================================

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

// Chuẩn hóa phản hồi JSON cho các mã lỗi HTTP chưa có nội dung (ví dụ 404 endpoint không tồn tại, 405 sai phương thức, 403/500 rỗng)
app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    var response = httpContext.Response;

    if (response.HasStarted || !string.IsNullOrEmpty(response.ContentType) || (response.ContentLength ?? 0) > 0)
        return;

    var statusCode = response.StatusCode;
    var path = httpContext.Request.Path.Value ?? "/";
    var method = httpContext.Request.Method;

    var (code, message, detail) = statusCode switch
    {
        StatusCodes.Status400BadRequest => (
            "Http.BadRequest",
            "Yêu cầu gửi lên không hợp lệ.",
            $"Hệ thống không thể xử lý yêu cầu {method} {path} do dữ liệu đầu vào chưa đúng định dạng."),
        StatusCodes.Status401Unauthorized => (
            "Auth.Unauthorized",
            "Phiên đăng nhập chưa được xác thực hoặc đã hết hạn. Vui lòng đăng nhập lại.",
            "Bạn cần đăng nhập bằng tài khoản hợp lệ để truy cập tài nguyên này."),
        StatusCodes.Status403Forbidden => (
            "Auth.Forbidden",
            "Bạn không có quyền truy cập tài nguyên hoặc thực hiện thao tác này.",
            $"Tài khoản hiện tại không đủ quyền thực hiện {method} {path}."),
        StatusCodes.Status404NotFound => (
            "Http.NotFound",
            $"Không tìm thấy tài nguyên hoặc đường dẫn API '{path}'.",
            $"Đường dẫn {method} {path} không tồn tại trên hệ thống hoặc tài nguyên đã bị xóa."),
        StatusCodes.Status405MethodNotAllowed => (
            "Http.MethodNotAllowed",
            $"Phương thức '{method}' không được hỗ trợ cho đường dẫn '{path}'.",
            "Vui lòng kiểm tra lại phương thức HTTP hoặc liên hệ bộ phận kỹ thuật."),
        StatusCodes.Status500InternalServerError => (
            "Http.InternalServerError",
            "Hệ thống đang gặp sự cố nội bộ trong quá trình xử lý yêu cầu.",
            "Vui lòng thử lại sau ít phút hoặc liên hệ quản trị viên kèm mã tra cứu."),
        _ => (
            $"Http.Error{statusCode}",
            $"Yêu cầu không thành công (mã lỗi HTTP {statusCode}).",
            $"Máy chủ phản hồi mã trạng thái {statusCode} cho yêu cầu {method} {path}.")
    };

    response.ContentType = "application/json; charset=utf-8";
    await response.WriteAsJsonAsync(new
    {
        isSuccess = false,
        statusCode,
        code,
        message,
        detail,
        path,
        traceId = httpContext.TraceIdentifier
    });
});

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

// ============================================================
// TỰ ĐỘNG TẠO EXTENSION VECTƠ & CHẠY DATABASE MIGRATIONS
// ============================================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = services.GetRequiredService<ApplicationDbContext>();

        // pgvector là tùy chọn: thiếu thì chỉ cảnh báo, KHÔNG chặn migration
        try
        {
            db.Database.ExecuteSqlRaw("CREATE EXTENSION IF NOT EXISTS vector;");
        }
        catch (Exception ex)
        {
            logger.LogWarning("pgvector chưa được cài trên PostgreSQL, bỏ qua. {Message}", ex.Message);
        }

        logger.LogInformation("Đang áp dụng Database Migrations...");
        db.Database.Migrate();
        logger.LogInformation("Cơ sở dữ liệu đã sẵn sàng!");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Đã xảy ra lỗi khi tự động cập nhật Migration CSDL.");
    }
}

app.Run();