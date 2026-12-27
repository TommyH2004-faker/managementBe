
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
using Serilog;
using Serilog.Context;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

const string logOutputTemplate =
    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{TraceId}] {Message:lj}{NewLine}{Exception}";

builder.Host.UseSerilog((_, _, loggerConfiguration) =>
{
    loggerConfiguration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console(outputTemplate: logOutputTemplate)
        .WriteTo.File(
            "logs/etm-.log",
            rollingInterval: Serilog.RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: logOutputTemplate);
});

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
builder.Services.AddScoped<ITaskAssignmentGuard, TaskAssignmentGuard>();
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
builder.Services.AddSingleton<IUserPresenceTracker>(sp => sp.GetRequiredService<IChatConnectionTracker>());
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
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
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
builder.Services.AddScoped<EnterpriseTaskManagement.Application.Common.Services.IColumnConcurrencyGuard, EnterpriseTaskManagement.Infrastructure.Security.ColumnConcurrencyGuard>();
builder.Services.AddScoped<EnterpriseTaskManagement.Application.Common.Services.ITaskColumnTransitionService, EnterpriseTaskManagement.Application.Common.Services.TaskColumnTransitionService>();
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
builder.Services.AddSignalR(options =>
{
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
});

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
            .AllowCredentials()
            .SetPreflightMaxAge(TimeSpan.FromHours(1));
    });
});

// Rate Limiting chống Brute-Force mật khẩu & bảo vệ hạn mức gửi Gmail
var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
var authWindowSeconds = builder.Configuration.GetValue("RateLimiting:AuthWindowSeconds", 60);
var refreshPermitLimit = builder.Configuration.GetValue("RateLimiting:RefreshPermitLimit", 60);
var refreshWindowSeconds = builder.Configuration.GetValue("RateLimiting:RefreshWindowSeconds", 60);
var emailPermitLimit = builder.Configuration.GetValue("RateLimiting:EmailPermitLimit", 3);
var emailWindowSeconds = builder.Configuration.GetValue("RateLimiting:EmailWindowSeconds", 300);
var globalPermitLimit = builder.Configuration.GetValue("RateLimiting:GlobalPermitLimit", 180);
var globalWindowSeconds = builder.Configuration.GetValue("RateLimiting:GlobalWindowSeconds", 60);
var aiPermitLimit = builder.Configuration.GetValue("RateLimiting:AiPermitLimit", 15);
var aiWindowSeconds = builder.Configuration.GetValue("RateLimiting:AiWindowSeconds", 60);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, token) =>
    {
        var httpContext = context.HttpContext;
        var response = httpContext.Response;
        var isAiRequest =
            httpContext.Request.Path.StartsWithSegments("/api/v1/ai") ||
            httpContext.Request.Path.StartsWithSegments("/api/v1/ai-chat") ||
            httpContext.Request.Path.StartsWithSegments("/ai-chat");
        var retryAfterSeconds = context.Lease.TryGetMetadata(
            MetadataName.RetryAfter,
            out TimeSpan retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : isAiRequest ? aiWindowSeconds : (int?)null;

        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.ContentType = "application/json; charset=utf-8";
        if (retryAfterSeconds.HasValue)
        {
            response.Headers["Retry-After"] = retryAfterSeconds.Value.ToString(
                System.Globalization.CultureInfo.InvariantCulture);
        }

        var message = isAiRequest
            ? $"Bạn đã gửi quá nhiều yêu cầu tới Trợ lý AI. Vui lòng chờ {retryAfterSeconds ?? aiWindowSeconds} giây rồi thử lại."
            : "Bạn đã gửi quá nhiều yêu cầu trong thời gian ngắn. Vui lòng đợi ít phút rồi thử lại.";

        await response.WriteAsJsonAsync(new
        {
            status = StatusCodes.Status429TooManyRequests,
            errorCode = "TOO_MANY_REQUESTS",
            message,
            traceId = httpContext.TraceIdentifier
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

    options.AddPolicy("auth-refresh", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"refresh:{ip}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = refreshPermitLimit,
                Window = TimeSpan.FromSeconds(refreshWindowSeconds),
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

    options.AddPolicy("ai-user", httpContext =>
    {
        var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? httpContext.User.FindFirst("sub")?.Value;
        var partitionKey = !string.IsNullOrWhiteSpace(userId)
            ? $"ai:user:{userId}"
            : $"ai:ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: partitionKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = aiPermitLimit,
                Window = TimeSpan.FromSeconds(aiWindowSeconds),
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
builder.Services.AddHealthChecks()
    .AddCheck<EnterpriseTaskManagement.API.Common.Health.DatabaseHealthCheck>("postgresql");

// ============================================================
// OPENTELEMETRY (METRICS + TRACES + LOGS -> GRAFANA CLOUD OTLP)
// Chỉ kích hoạt khi cấu hình biến môi trường OTEL_EXPORTER_OTLP_ENDPOINT
// ============================================================
var otelEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
if (!string.IsNullOrWhiteSpace(otelEndpoint))
{
    var otelServiceName = builder.Configuration["OTEL_SERVICE_NAME"] ?? "mh-work-backend";
    var otelServiceVersion = builder.Configuration["APP_VERSION"] ?? "1.0.0";

    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource
            .AddService(
                serviceName: otelServiceName,
                serviceVersion: otelServiceVersion)
            .AddAttributes(new Dictionary<string, object>
            {
                ["deployment.environment"] = builder.Environment.EnvironmentName
            }))
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation(options =>
            {
                options.RecordException = true;
                options.Filter = httpContext =>
                    !httpContext.Request.Path.StartsWithSegments("/health");
            })
            .AddHttpClientInstrumentation()
            .AddSource("Npgsql")
            .AddOtlpExporter())
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddMeter("Npgsql")
            .AddOtlpExporter())
        .WithLogging(logging => logging
            .AddOtlpExporter());
}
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

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        diagnosticContext.Set("TraceId", httpContext.TraceIdentifier);
});

app.Use(async (context, next) =>
{
    using (LogContext.PushProperty("TraceId", context.TraceIdentifier))
    {
        await next();
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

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
app.MapHealthChecks("/health").AllowAnonymous();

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

        if (!db.Database.IsRelational())
        {
            logger.LogInformation("Đang dùng CSDL không quan hệ (InMemory) — bỏ qua Migration & Seeding khởi động.");
        }
        else
        {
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

            var passwordHasher = services.GetRequiredService<EnterpriseTaskManagement.Application.Abstractions.Authentication.IPasswordHasher>();
            FreshDatabaseSeeder.SeedIfNeeded(db, passwordHasher, builder.Configuration, logger);

        // Đồng bộ tính nhất quán dữ liệu Phòng ban <-> Chức vụ Nhân viên trong 1 Transaction lúc khởi động
        using (var tx = db.Database.BeginTransaction())
        {
            var allPositions = db.Positions.Where(p => p.IsActive).ToList();
            var managerPosition = allPositions
                .OrderByDescending(p => p.Code == "MANAGER")
                .FirstOrDefault(p =>
                    EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(p.Code, p.Name));

            if (managerPosition is null)
            {
                var createdMgr = EnterpriseTaskManagement.Domain.Entities.Organization.Position.Create(
                    "MANAGER",
                    "Quản lý",
                    "Quản lý / Trưởng phòng ban");
                if (createdMgr.IsSuccess && createdMgr.Value is not null)
                {
                    managerPosition = createdMgr.Value;
                    db.Positions.Add(managerPosition);
                    allPositions.Add(managerPosition);
                }
            }

            var fallbackStaffPosition = allPositions
                .Where(p =>
                    !EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(p.Code, p.Name) &&
                    !EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsDeputyManagerPosition(p.Code, p.Name))
                .OrderBy(p => p.Code.Contains("INTERN") || p.Name.ToLower().Contains("thực tập") ? 1 : 0)
                .FirstOrDefault();

            var activeDepartments = db.Departments.Where(d => d.IsActive).ToList();
            var trackedEmployees = db.EmployeeProfiles.Include(e => e.Position).ToList();
            var trackedMembers = db.DepartmentMembers.ToList();

            foreach (var dept in activeDepartments)
            {
                var deptMembers = trackedMembers.Where(m => m.DepartmentId == dept.Id && m.IsActive).ToList();
                Guid? authMgrUserId = dept.ManagerUserId;

                if (!authMgrUserId.HasValue || authMgrUserId.Value == Guid.Empty)
                {
                    authMgrUserId = deptMembers
                        .FirstOrDefault(m => m.Role == EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head)
                        ?.UserId;
                }

                if (!authMgrUserId.HasValue || authMgrUserId.Value == Guid.Empty)
                {
                    authMgrUserId = trackedEmployees
                        .FirstOrDefault(e =>
                            e.IsActive &&
                            e.DepartmentId == dept.Id &&
                            EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(
                                e.Position?.Code,
                                e.Position?.Name))
                        ?.UserId;
                }

                if (authMgrUserId.HasValue && authMgrUserId.Value != Guid.Empty)
                {
                    if (dept.ManagerUserId != authMgrUserId.Value)
                    {
                        dept.SetManager(authMgrUserId.Value);
                    }

                    var mgrProfile = trackedEmployees.FirstOrDefault(e => e.UserId == authMgrUserId.Value && e.IsActive);
                    if (mgrProfile is not null && managerPosition is not null)
                    {
                        if (mgrProfile.DepartmentId != dept.Id)
                        {
                            mgrProfile.ChangeDepartment(dept.Id);
                        }
                        if (mgrProfile.PositionId != managerPosition.Id &&
                            !EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(
                                mgrProfile.Position?.Code,
                                mgrProfile.Position?.Name))
                        {
                            mgrProfile.ChangePosition(managerPosition.Id);
                        }
                    }

                    var mgrMember = trackedMembers.FirstOrDefault(m => m.DepartmentId == dept.Id && m.UserId == authMgrUserId.Value);
                    if (mgrMember is null)
                    {
                        var createdMem = EnterpriseTaskManagement.Domain.Entities.Organization.DepartmentMember.Create(
                            dept.Id,
                            authMgrUserId.Value,
                            EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head);
                        if (createdMem.IsSuccess && createdMem.Value is not null)
                        {
                            db.DepartmentMembers.Add(createdMem.Value);
                            trackedMembers.Add(createdMem.Value);
                        }
                    }
                    else if (!mgrMember.IsActive)
                    {
                        mgrMember.Restore(EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head);
                    }
                    else if (mgrMember.Role != EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head)
                    {
                        mgrMember.ChangeRole(EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head);
                    }

                    // Các nhân viên khác trong cùng phòng không phải Trưởng phòng nhưng đang lệch vai trò Head / Position Manager -> chuẩn hóa về Member
                    foreach (var otherMem in deptMembers.Where(m =>
                                 m.UserId != authMgrUserId.Value &&
                                 m.Role == EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head))
                    {
                        otherMem.ChangeRole(EnterpriseTaskManagement.Domain.Enums.OrganizationEnum.DepartmentMemberRole.Member);
                    }

                    if (fallbackStaffPosition is not null)
                    {
                        foreach (var otherEmp in trackedEmployees.Where(e =>
                                     e.DepartmentId == dept.Id &&
                                     e.UserId != authMgrUserId.Value &&
                                     EnterpriseTaskManagement.Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(
                                         e.Position?.Code,
                                         e.Position?.Name)))
                        {
                            otherEmp.ChangePosition(fallbackStaffPosition.Id);
                        }
                    }
                }
            }

            // 4. Dọn sạch các TaskAssignment đang IsActive = true nhưng người được giao đã bị gỡ khỏi dự án (không còn là ProjectMember active và không phải Project.ManagerId)
            var activeProjects = db.Projects
                .AsNoTracking()
                .Where(p => !p.IsDeleted)
                .Select(p => new { p.Id, p.ManagerId })
                .ToList();
            if (activeProjects.Count > 0)
            {
                var activeProjectMembers = db.ProjectMembers
                    .AsNoTracking()
                    .Where(pm => pm.IsActive)
                    .Select(pm => new { pm.ProjectId, pm.EmployeeId })
                    .ToList();

                var profilePairs = trackedEmployees
                    .Select(e => new { e.Id, e.UserId })
                    .ToList();

                var validParticipantIdsByProject = new Dictionary<Guid, HashSet<Guid>>();
                foreach (var proj in activeProjects)
                {
                    var allowed = new HashSet<Guid>();
                    if (proj.ManagerId != Guid.Empty)
                    {
                        allowed.Add(proj.ManagerId);
                        foreach (var pair in profilePairs.Where(p => p.Id == proj.ManagerId || p.UserId == proj.ManagerId))
                        {
                            allowed.Add(pair.Id);
                            allowed.Add(pair.UserId);
                        }
                    }

                    foreach (var pm in activeProjectMembers.Where(m => m.ProjectId == proj.Id))
                    {
                        allowed.Add(pm.EmployeeId);
                        foreach (var pair in profilePairs.Where(p => p.Id == pm.EmployeeId || p.UserId == pm.EmployeeId))
                        {
                            allowed.Add(pair.Id);
                            allowed.Add(pair.UserId);
                        }
                    }

                    allowed.Remove(Guid.Empty);
                    validParticipantIdsByProject[proj.Id] = allowed;
                }

                var orphanAssignments = (
                    from a in db.TaskAssignments
                    join t in db.TaskItems.AsNoTracking() on a.TaskId equals t.Id
                    where a.IsActive &&
                          !t.IsDeleted &&
                          t.Status != EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus.Done
                    select new { Assignment = a, t.ProjectId }
                ).ToList();

                foreach (var row in orphanAssignments)
                {
                    if (validParticipantIdsByProject.TryGetValue(row.ProjectId, out var allowedSet) &&
                        !allowedSet.Contains(row.Assignment.EmployeeId))
                    {
                        row.Assignment.Remove();
                    }
                }
            }

            // 5. Đồng bộ Email giữa Users và EmployeeProfiles nếu từng bị lệch do cập nhật trước đây
            var usedEmpEmails = trackedEmployees
                .Select(e => e.Email.Trim().ToLowerInvariant())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var mismatchedEmpUsers = (
                from ep in trackedEmployees
                join u in db.Users.AsNoTracking() on ep.UserId equals u.Id
                where !string.Equals(ep.Email, u.Email.Value, StringComparison.OrdinalIgnoreCase)
                select new { Profile = ep, TargetEmail = u.Email.Value })
                .ToList();

            foreach (var item in mismatchedEmpUsers)
            {
                var targetLower = item.TargetEmail.Trim().ToLowerInvariant();
                var oldLower = item.Profile.Email.Trim().ToLowerInvariant();
                if (!usedEmpEmails.Contains(targetLower) &&
                    item.Profile.UpdateDetails(item.Profile.EmployeeCode, item.Profile.FullName, targetLower).IsSuccess)
                {
                    usedEmpEmails.Remove(oldLower);
                    usedEmpEmails.Add(targetLower);
                }
            }

            db.SaveChanges();
            tx.Commit();
        }
        }

        logger.LogInformation("Cơ sở dữ liệu đã sẵn sàng!");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Đã xảy ra lỗi khi tự động cập nhật Migration CSDL.");
    }
}

app.Run();

public partial class Program { }