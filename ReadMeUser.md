                    IDENTITY / AUTH DOMAIN
                              │
        ┌─────────────────────┼─────────────────────┐
        │                     │                     │
      User                  Role              Permission
        │                     │
   ┌────┼────┐                │
   │    │    │                │
UserRole │  UserSession       │
         │      │             │
 LoginHistory  RefreshToken   │
 PasswordResetToken           │
 EmailInvitation              │
 NotificationSetting          │
                              │
                    RolePermission
# 1. Domain Entity = chứa nghiệp vụ của chính nó
User
├── Register()
├── ChangePassword()
├── ConfirmEmail()
├── Enable()
├── Disable()
├── Lock()
├── Unlock()
├── RecordSuccessfulLogin()
├── RecordFailedLogin()
├── IsLockedOut()
├── AssignRole()
└── RemoveRole()

UserRole
└── Create()

Role
├── Create()
├── AddPermission()
├── RemovePermission()
└── HasPermission()

RolePermission
└── Create()

Permission
└── Create()

UserSession
├── Create()
├── UpdateActivity()
├── Revoke()
├── End()
├── Extend()
├── IsExpired
└── IsActive

RefreshToken
├── Create()
├── Revoke()
├── IsExpired
└── IsActive

LoginHistory
└── Create()

PasswordResetToken
├── Create()
├── Use()
├── IsExpired
└── IsAvailable

EmailInvitation
├── Create()
├── Accept()
├── Revoke()
├── IsExpired
└── IsAvailable

NotificationSetting
└── Các nghiệp vụ cập nhật setting
# 2. Handler = chỉ điều phối Use Case

Ví dụ Login:
LoginCommandHandler
│
├── Lấy User
│
├── User.CanLogin()
│
├── PasswordHasher.Verify()
│
├── User.RecordSuccessfulLogin()
│
├── UserSession.Create()
│
├── RefreshToken.Create()
│
├── JWTProvider.GenerateAccessToken()
│
├── SaveChanges()
│
└── LoginResponse

# 3. Infrastructure = xử lý kỹ thuật
Infrastructure
│
├── PasswordHasher
│   ├── Hash()
│   └── Verify()
│
├── JwtProvider
│   └── GenerateAccessToken()
│
├── TokenFactory
│   ├── GenerateRefreshToken()
│   ├── GeneratePasswordResetToken()
│   └── Hash()
│
├── PermissionChecker
│   └── HasPermission()
│
└── Repository Implementations

Domain không biết BCrypt, JWT, EF Core, PostgreSQL...
# 4. Repository = lấy/lưu Aggregate

Không phải cứ có một bảng/entity là bắt buộc phải có một Repository.

Repository
→ phục vụ Aggregate / nhu cầu truy xuất dữ liệu

Có thể có:

IUserRepository
IUserSessionRepository
IRefreshTokenRepository
...

nếu chúng thực sự có nhu cầu truy vấn/quản lý độc lập.

# 5. Value Object
Value Objects
├── Email
│   └── Create()
│
├── Username
│   └── Create()
│
└── PasswordCredential
    └── Create()

Chúng chịu trách nhiệm đảm bảo giá trị hợp lệ.

Nguyên tắc quan trọng nhất

Bạn chỉ cần nhớ 4 câu:

ENTITY
→ "Nghiệp vụ của tôi là gì?"


HANDLER
→ "Use case này cần gọi những gì và theo thứ tự nào?"


REPOSITORY
→ "Lấy/lưu dữ liệu ở đâu?"


INFRASTRUCTURE
→ "Thực hiện kỹ thuật đó bằng công nghệ nào?"

Với cách bạn đang xây, không cần cố tách thêm Service chỉ để Handler ngắn hơn.

# Mục tiêu cuối cùng là:

                    Handler
                       │
             ┌─────────┼─────────┐
             ▼         ▼         ▼
           User      Session    Token
             │         │         │
             └─────────┼─────────┘
                       ▼
                  UnitOfWork
                       │
                       ▼
                    Database

Handler điều phối — Entity thực hiện nghiệp vụ — Infrastructure thực hiện kỹ thuật.

Đó là cấu trúc bạn nên giữ xuyên suốt project.




Solution/
├── Domain/
│   ├── Entities/Organization/
│   │   └── Department.cs (đã có)
│   │
│   └── Events/
│       ├── DepartmentCreatedEvent.cs
│       ├── DepartmentUpdatedEvent.cs
│       ├── ManagerAssignedEvent.cs
│       ├── DepartmentActivatedEvent.cs
│       └── DepartmentDeactivatedEvent.cs
│
├── Application/
│   ├── Commands/
│   │   └── Department/
│   │       ├── CreateDepartment/
│   │       │   ├── CreateDepartmentCommand.cs
│   │       │   └── CreateDepartmentCommandHandler.cs
│   │       ├── UpdateDepartment/
│   │       │   ├── UpdateDepartmentCommand.cs
│   │       │   └── UpdateDepartmentCommandHandler.cs
│   │       ├── AssignManager/
│   │       │   ├── AssignManagerToDepartmentCommand.cs
│   │       │   └── AssignManagerToDepartmentCommandHandler.cs
│   │       ├── ActivateDepartment/
│   │       │   ├── ActivateDepartmentCommand.cs
│   │       │   └── ActivateDepartmentCommandHandler.cs
│   │       └── DeactivateDepartment/
│   │           ├── DeactivateDepartmentCommand.cs
│   │           └── DeactivateDepartmentCommandHandler.cs
│   │
│   ├── Queries/
│   │   └── Department/
│   │       ├── GetDepartmentById/
│   │       │   ├── GetDepartmentByIdQuery.cs
│   │       │   └── GetDepartmentByIdQueryHandler.cs
│   │       ├── GetAllDepartments/
│   │       │   ├── GetAllDepartmentsQuery.cs
│   │       │   └── GetAllDepartmentsQueryHandler.cs
│   │       ├── GetActiveDepartments/
│   │       │   ├── GetActiveDepartmentsQuery.cs
│   │       │   └── GetActiveDepartmentsQueryHandler.cs
│   │       └── GetDepartmentWithManager/
│   │           ├── GetDepartmentWithManagerQuery.cs
│   │           └── GetDepartmentWithManagerQueryHandler.cs
│   │
│   └── DTOs/
│       └── Department/
│           ├── CreateDepartmentRequest.cs
│           ├── UpdateDepartmentRequest.cs
│           ├── DepartmentResponse.cs
│           └── DepartmentListDto.cs
│
└── Presentation/
    └── Controllers/
        └── DepartmentController.cs





        Quan trọng nhất (gần như chắc chắn lỗi nằm ở đây)

Code tạo thông báo khi đổi cột task. Đây là handler/service có message “Trạng thái công việc đã thay đổi”, thường là MoveTaskCommandHandler, UpdateTaskStatusCommandHandler hoặc một domain event handler kiểu TaskStatusChangedEventHandler. Mình cần xem nó lấy danh sách người nhận như thế nào (assignee, reporter, member project, loại trừ người thao tác...).
Service/dispatcher gửi thông báo, tức class mà handler trên gọi để lưu notification và đẩy realtime (SignalR). Tên có thể là NotificationService, INotificationDispatcher hoặc NotificationPublisher.

Phía đọc dữ liệu
3. GetNotificationsQueryHandler cùng GetNotificationsQuery. Mình cần xem điều kiện lọc theo user và theo kind.
4. Entity Notification và file EF configuration (tên cột người nhận, ví dụ RecipientId hay UserId).

Phụ (gửi nếu có)
5. Service lấy user hiện tại (ICurrentUser hoặc tương tự), để chắc chắn id đọc ra từ JWT khớp với id lưu trong DB.