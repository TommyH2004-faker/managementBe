# 🔍 Phân Tích Backend EnterpriseTaskManagement

## Tổng quan

Dự án sử dụng kiến trúc **Clean Architecture + DDD** với 5 layer:
- `Domain` → Entities, Value Objects, Events, Enums
- `Application` → Repository Interfaces (CQRS chưa triển khai)
- `Infrastructure` → EF Core, Repositories, Outbox, Events
- `Persistence` → (Trống, chưa sử dụng)
- `API` → Controllers (trống), Program.cs

---

## ✅ Những gì đã làm tốt

| Hạng mục | Đánh giá |
|----------|----------|
| **Entity Design (DDD)** | ⭐⭐⭐⭐⭐ Rất tốt. Private constructor, Factory Method (`Create()`), Rich Domain Model |
| **Base Abstractions** | ⭐⭐⭐⭐⭐ `BaseEntity` → `AuditableEntity` → `AggregateRoot` đúng chuẩn DDD |
| **Value Objects** | ⭐⭐⭐⭐ `Email`, `Username`, `PasswordCredential`, `PermissionCode`, `RoleCode`, `EmployeeCode` |
| **Soft Delete** | ⭐⭐⭐⭐⭐ `ISoftDelete` interface, `SoftDelete()` / `Restore()` methods |
| **Domain Events** | ⭐⭐⭐⭐ `IDomainEvent`, `DomainEvent`, `Raise()` trong AggregateRoot |
| **Outbox Pattern** | ⭐⭐⭐⭐ `OutboxMessage`, `OutboxProcessorService`, `OutboxRepository` |
| **EF Configurations** | ⭐⭐⭐⭐⭐ 48 file configuration - rất chi tiết |
| **Entity Coverage** | ⭐⭐⭐⭐⭐ 50+ entities đầy đủ theo README |
| **Enum Coverage** | ⭐⭐⭐⭐ 9 nhóm enum cho tất cả bounded contexts |
| **Result Pattern** | ⭐⭐⭐⭐ `Result`, `Result<T>`, `Error`, `CommonErrors` |
| **RowVersion** | ⭐⭐⭐⭐ Optimistic Concurrency Control |
| **Communication Module** | ⭐⭐⭐⭐⭐ Mở rộng vượt README: `MessageDraft`, `MessageMention`, `MessageReaction` |

---

## 🔴 Những gì THIẾU & CẦN CẢI THIỆN (Quan trọng → Ít quan trọng)

### 1. 🚨 Application Layer gần như TRỐNG

> [!CAUTION]
> Đây là vấn đề nghiêm trọng nhất. Application layer chỉ có **1 file** `IUserRepository.cs`.

**Thiếu hoàn toàn:**

| Thành phần | Mô tả |
|-----------|-------|
| **CQRS Commands/Queries** | Không có Command/Query nào (CreateTaskCommand, GetProjectQuery...) |
| **Command/Query Handlers** | Không có Handler nào xử lý business logic |
| **DTOs** | Không có Data Transfer Objects cho request/response |
| **Validators** | FluentValidation đã comment trong Program.cs nhưng không có validator nào |
| **Mapping Profiles** | Không có AutoMapper/Mapster profiles |
| **Repository Interfaces** | Chỉ có `IUserRepository`, thiếu ~15 repository interfaces khác |
| **Service Interfaces** | Thiếu `IEmailService`, `IFileStorageService`, `ITokenService`, `ICurrentUserService`... |
| **Specifications** | Không có Specification Pattern cho query phức tạp |
| **Unit of Work** | Thiếu `IUnitOfWork` interface |

**Cần tạo tối thiểu:**
```
Application/
├── Abstractions/
│   ├── IUnitOfWork.cs
│   ├── ICurrentUserService.cs
│   ├── IEmailService.cs
│   ├── ITokenService.cs
│   ├── IFileStorageService.cs
│   └── ICacheService.cs
├── Repositories/
│   ├── IUserRepository.cs        ✅ (đã có)
│   ├── IDepartmentRepository.cs
│   ├── IProjectRepository.cs
│   ├── ITaskItemRepository.cs
│   ├── IKanbanBoardRepository.cs
│   ├── INotificationRepository.cs
│   └── ...
├── Features/
│   ├── Auth/
│   │   ├── Commands/ (Login, Register, RefreshToken, ResetPassword...)
│   │   └── Queries/ (GetCurrentUser...)
│   ├── Departments/
│   │   ├── Commands/ (Create, Update, Deactivate...)
│   │   └── Queries/ (GetAll, GetById, GetMembers...)
│   ├── Projects/
│   ├── Tasks/
│   ├── Kanban/
│   └── ...
├── DTOs/
├── Mapping/
├── Behaviors/ (ValidationBehavior, LoggingBehavior)
└── Exceptions/
```

---

### 2. 🚨 API Layer TRỐNG - Không có Controller nào

> [!CAUTION]
> Thư mục `Controllers/` rỗng hoàn toàn. Không có endpoint API nào.

**Theo README, cần tối thiểu các Controllers:**

| Controller | Nghiệp vụ (từ README) |
|-----------|----------------------|
| `AuthController` | Login, Register, RefreshToken, Logout, ResetPassword, ChangePassword |
| `DepartmentController` | CRUD, Assign Head, Lock/Unlock |
| `UserController` | Invite, Activate, Update Profile, Change Avatar, Transfer, Lock/Unlock |
| `ProjectController` | CRUD, Close, Archive, Restore, Track Progress |
| `ProjectMemberController` | Add/Remove Member, Change Role |
| `KanbanController` | CRUD Board, CRUD Column, Reorder |
| `TaskController` | CRUD, Assign, Change Status, Move Column, Copy, Archive |
| `CommentController` | CRUD, Reply, Mention |
| `FileController` | Upload, Download, Preview, Delete |
| `ChecklistController` | CRUD Checklist, CRUD Items, Toggle |
| `LabelController` | CRUD, Assign/Unassign |
| `TagController` | CRUD, Assign/Unassign |
| `NotificationController` | Get, MarkRead, MarkAllRead, Delete |
| `DashboardController` | Statistics, Recent Activities |
| `ReportController` | Export Excel/PDF |
| `SearchController` | Global Search, Filter, Pagination |

**Cũng thiếu:**
- Middleware (Exception Handling, JWT Auth)
- API Versioning
- Rate Limiting
- CORS Configuration
- Swagger Documentation (comments, examples)

---

### 3. 🟠 Program.cs - Services chưa đăng ký

Hiện tại trong [Program.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs):

```diff
 // Đã comment - chưa kích hoạt
-// builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
-// builder.Services.AddMediatR(...)
-// builder.Services.AddValidatorsFromAssemblyContaining<...>()

 // THIẾU hoàn toàn:
+builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
+builder.Services.AddScoped<IUserRepository, UserRepository>();
+builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
+// ... other repositories
+builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
+builder.Services.AddScoped<ITokenService, JwtTokenService>();
+builder.Services.AddScoped<IEmailService, SmtpEmailService>();
+builder.Services.AddHostedService<OutboxProcessorService>();

 // Authentication/Authorization
+builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
+    .AddJwtBearer(options => { ... });
+builder.Services.AddAuthorization();

 // SignalR (thông báo realtime)
+builder.Services.AddSignalR();

 // CORS
+builder.Services.AddCors(options => { ... });

 // Exception Handling Middleware
+app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
```

---

### 4. 🟠 Domain - Thiếu Domain Events cho hầu hết Aggregate

Hiện chỉ có **1 domain event**: `UserRegisterDomainEvent`

**Thư mục `Events/Project/` rỗng!** Cần tạo:

| Domain Event | Khi nào |
|-------------|--------|
| `ProjectCreatedEvent` | Tạo dự án |
| `ProjectCompletedEvent` | Hoàn thành dự án |
| `MemberAddedToProjectEvent` | Thêm thành viên |
| `TaskCreatedEvent` | Tạo task |
| `TaskAssignedEvent` | Giao task |
| `TaskStatusChangedEvent` | Thay đổi trạng thái |
| `TaskCompletedEvent` | Hoàn thành task |
| `TaskOverdueEvent` | Task quá hạn |
| `CommentAddedEvent` | Thêm bình luận |
| `MemberMentionedEvent` | Nhắc tên thành viên |
| `PasswordResetRequestedEvent` | Yêu cầu reset password |

---

### 5. 🟠 User Entity - Thiếu nhiều Domain Methods

[User.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Identity/User.cs) hiện chỉ có `Register()`. Theo README cần thêm:

```csharp
// Thiếu hoàn toàn:
public Result Login(string passwordHash) { ... }
public Result ChangePassword(PasswordCredential newPassword) { ... }
public Result ResetPassword(PasswordCredential newPassword) { ... }
public Result Lock(DateTime lockoutEnd) { ... }
public Result Unlock() { ... }
public Result Activate() { ... }
public Result Deactivate() { ... }
public Result UpdateProfile(string firstName, string lastName, ...) { ... }
public Result ChangeAvatar(string avatarUrl) { ... }
public Result ConfirmEmail() { ... }
public Result RecordLogin() { ... }         // LastLoginAt, FailedLoginCount
public Result RecordFailedLogin() { ... }   // FailedLoginCount++, auto lockout
```

---

### 6. 🟠 Project Entity - Thiếu navigation cho Members và Tasks

[Project.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs) thiếu:

```csharp
// Navigation properties thiếu:
private readonly List<ProjectMember> _members = new();
public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();

private readonly List<TaskItem> _tasks = new();
public IReadOnlyCollection<TaskItem> Tasks => _tasks.AsReadOnly();

// Domain methods thiếu:
public Result AddMember(Guid userId, ProjectMemberRole role) { ... }
public Result RemoveMember(Guid userId) { ... }
public Result ChangeMemberRole(Guid userId, ProjectMemberRole role) { ... }
public Result Archive() { ... }
public Result Restore() { ... }
```

---

### 7. 🟡 DbContext - Thiếu Audit Interceptor

[ApplicationDbContext.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs.cs) thiếu tự động fill `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`:

```csharp
// Cần thêm trong SaveChangesAsync trước base.SaveChangesAsync:
foreach (var entry in ChangeTracker.Entries<IAuditable>())
{
    switch (entry.State)
    {
        case EntityState.Added:
            entry.Entity.MarkCreated(currentUserId);
            break;
        case EntityState.Modified:
            entry.Entity.MarkUpdated(currentUserId);
            break;
    }
}

// Soft Delete global query filter:
foreach (var entity in modelBuilder.Model.GetEntityTypes())
{
    if (typeof(ISoftDelete).IsAssignableFrom(entity.ClrType))
    {
        // HasQueryFilter(e => !e.IsDeleted)
    }
}
```

---

### 8. 🟡 UserRepository - Bugs & Thiếu sót

[UserRepository.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Repositories/UserRepository.cs):

```diff
 // Bug: normalizedEmail được tạo nhưng không dùng
 public async Task<User?> GetByEmailAsync(string email, ...)
 {
     var normalizedEmail = email.Trim().ToLowerInvariant();
     return await _context.Users
-        .FirstOrDefaultAsync(u => u.Email.Value == email, ...);
+        .FirstOrDefaultAsync(u => u.Email.Value == normalizedEmail, ...);
 }

 // Thiếu SaveChanges - Repository không gọi SaveChanges
 // Cần UnitOfWork pattern
 
 // DeleteAsync dùng Remove() - vi phạm ISoftDelete
-_context.Users.Remove(user);
+user.SoftDelete(currentUserId);
```

---

### 9. 🟡 Persistence Layer TRỐNG

Project [EnterpriseTaskManagement.Persistence](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Persistence) chỉ có `Class1.cs` placeholder. Toàn bộ persistence logic nằm trong Infrastructure.

> [!NOTE]
> Nên quyết định: hoặc **xóa** project Persistence (gộp vào Infrastructure), hoặc **di chuyển** DbContext + Configurations + Migrations vào Persistence.

---

### 10. 🟡 Thiếu các thành phần Infrastructure quan trọng

| Thành phần | Mô tả |
|-----------|-------|
| **JWT Token Service** | Tạo/validate Access Token, Refresh Token |
| **Email Service** | Gửi email mời, reset password |
| **File Storage Service** | Upload/download file (local hoặc S3/Azure Blob) |
| **SignalR Hub** | Thông báo realtime |
| **Caching** | Redis/Memory Cache cho Dashboard, Session |
| **Seed Data** | Admin user, Roles, Permissions mặc định |
| **Global Query Filter** | Soft Delete filter cho tất cả entities |
| **Health Checks** | Database, Redis, External Services |

---

### 11. 🟡 Tên file sai

- [ApplicationDbContext.cs.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs.cs) → nên là `ApplicationDbContext.cs` (thừa `.cs`)
- `FileManagement/FileObject.cs` trong README nhưng thực tế là `StoredFile.cs` + `FileAttachment.cs` → không khớp

---

### 12. 🟡 Security - appsettings.json

> [!WARNING]
> [appsettings.json](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.json) chứa **mật khẩu database** dạng plaintext (`Password=`). Cần dùng **User Secrets** hoặc **Environment Variables**.

Thiếu cấu hình:
```json
{
  "JwtSettings": {
    "SecretKey": "...",
    "Issuer": "...",
    "Audience": "...",
    "AccessTokenExpirationMinutes": 30,
    "RefreshTokenExpirationDays": 7
  },
  "EmailSettings": { ... },
  "FileStorageSettings": { ... },
  "CorsSettings": { ... }
}
```

---

## 📊 Tổng kết mức độ hoàn thành theo Nghiệp vụ README

| # | Nghiệp vụ | Entity | Configuration | Repository | Commands/Queries | Controller | Tổng |
|---|-----------|--------|--------------|------------|-----------------|------------|------|
| 1 | Xác thực & Tài khoản | ✅ | ✅ | 🟡 1/3 | ❌ | ❌ | **30%** |
| 2 | Quản lý Phòng ban | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 3 | Quản lý Người dùng | ✅ | ✅ | 🟡 1/3 | ❌ | ❌ | **30%** |
| 4 | Quản lý Dự án | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 5 | Thành viên Dự án | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 6 | Kanban Board | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 7 | Quản lý Công việc | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 8 | Bình luận | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 9 | Tệp đính kèm | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 10 | Checklist | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 11 | Label | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 12 | Tag | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 13 | Thông báo | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 14 | Nhật ký hoạt động | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 15 | Audit Log | ✅ | ✅ | ❌ | ❌ | ❌ | **25%** |
| 16 | Dashboard | ❌ | ❌ | ❌ | ❌ | ❌ | **0%** |
| 17 | Báo cáo | ❌ | ❌ | ❌ | ❌ | ❌ | **0%** |
| 18 | Tìm kiếm & Lọc | ❌ | ❌ | ❌ | ❌ | ❌ | **0%** |

### **Tổng mức hoàn thành ước tính: ~25%**

> [!IMPORTANT]
> Dự án đã hoàn thành rất tốt phần **nền tảng** (Domain Layer, Entity Design, EF Configurations). Tuy nhiên, toàn bộ phần **Application Logic** (CQRS, Handlers) và **API Layer** (Controllers, Authentication, Middleware) chưa được triển khai. Đây là phần chiếm ~60-70% khối lượng công việc còn lại.

---

## 🎯 Lộ trình đề xuất (Ưu tiên)

### Phase 1: Foundation (Ưu tiên cao nhất)
1. Sửa bugs hiện tại (tên file, UserRepository bug)
2. Tạo `IUnitOfWork` + implement
3. Hoàn thiện Repository Interfaces (tất cả Aggregate Roots)
4. Cài đặt MediatR + FluentValidation (uncomment + config)
5. Tạo `ICurrentUserService`
6. Global Exception Handler Middleware
7. Soft Delete Global Query Filter
8. Audit Interceptor (auto fill CreatedAt/UpdatedAt)

### Phase 2: Authentication & User Management
1. JWT Token Service
2. Auth Commands (Login, Register, RefreshToken, ResetPassword)
3. AuthController
4. User management Commands/Queries
5. UserController
6. Email Service (invitation, password reset)

### Phase 3: Core Business
1. Department Commands/Queries + Controller
2. Project Commands/Queries + Controller
3. ProjectMember management
4. Kanban Board/Column Commands + Controller
5. Task Commands/Queries + Controller

### Phase 4: Supporting Features
1. Comment, Checklist, Label, Tag
2. File Upload/Download
3. Notification + SignalR
4. Activity Log auto-recording

### Phase 5: Analytics & Reports
1. Dashboard Statistics
2. Report Generation (Excel/PDF)
3. Global Search & Filter
4. Pagination helper
