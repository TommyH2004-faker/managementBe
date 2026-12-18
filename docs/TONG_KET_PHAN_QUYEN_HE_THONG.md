# Tổng kết Phân quyền Hệ thống MH Work (Role, Permission, Controller & Page)

Tài liệu này tổng hợp đầy đủ cơ chế phân quyền hiện tại của hệ thống dựa trực tiếp trên mã nguồn Backend (`FreshDatabaseSeeder.cs`, `PermissionConstants.cs`, `PermissionChecker.cs`, các Controller) và Frontend (`_nav.tsx`, `routes.ts`, `rbacMetadata.ts`).

---

## 1. Các Role hệ thống & Permission được cấp mặc định

Hệ thống khởi tạo và đồng bộ 3 vai trò chuẩn khi chạy (`FreshDatabaseSeeder.cs`):

### 1.1. `SUPER_ADMIN` — Quản trị viên cấp cao
- **Cơ chế:** Được cấp **toàn bộ** permission trong `PermissionConstants` (và được `PermissionChecker` bypass trực tiếp).
- **Quyền đặc quyền chỉ `SUPER_ADMIN` có:**
  - Quản lý vai trò (`ROLE.*`: xem, tạo, sửa, xóa, thiết lập quyền, gán/gỡ vai trò cho người dùng).
  - Quản lý danh mục quyền (`PERMISSION.*`: xem, thêm, sửa, xóa).
  - Truy cập dưới quyền tài khoản khác (`USER.IMPERSONATE`).
  - Gán/gỡ `SUPER_ADMIN` hoặc chỉnh sửa/khóa/xóa tài khoản `SUPER_ADMIN` khác (nhưng vẫn bị chặn khóa/gỡ `SUPER_ADMIN` cuối cùng).

### 1.2. `ORG_ADMIN` — Quản trị viên doanh nghiệp
- **Cơ chế:** Được cấp toàn bộ permission vận hành doanh nghiệp **NGOẠI TRỪ**:
  - Nhóm `ROLE.*` (`ROLE.VIEW`, `ROLE.CREATE`, `ROLE.UPDATE`, `ROLE.DELETE`, `ROLE.ASSIGN_PERMISSION`, `ROLE.REMOVE_PERMISSION`, `ROLE.ASSIGN_TO_USER`, `ROLE.REMOVE_FROM_USER`)
  - Nhóm `PERMISSION.*` (`PERMISSION.VIEW`, `PERMISSION.CREATE`, `PERMISSION.UPDATE`, `PERMISSION.DELETE`)
  - `USER.IMPERSONATE`
- **Lưu ý bảo mật đã áp dụng:**
  - Không thể tự nâng quyền hoặc gán vai trò cho người dùng vì thiếu `ROLE.ASSIGN_TO_USER`.
  - Không thể sửa, khóa, đổi email chưa xác minh hoặc xóa tài khoản `SUPER_ADMIN`.

### 1.3. `EMPLOYEE` — Nhân viên (và quyền ngữ cảnh tự động)
- **Permission mặc định trong DB (`FreshDatabaseSeeder.cs`):**
  - **Xác thực:** `AUTH.CHANGE_PASSWORD`, `AUTH.REVOKE_SESSION`, `AUTH.VIEW_ACTIVE_SESSION`
  - **Tài khoản cá nhân:** `USER.VIEW_DETAIL`, `USER.CHANGE_AVATAR`
  - **Phòng ban:** `DEPARTMENT.VIEW`, `DEPARTMENT.VIEW_DETAIL`, `DEPARTMENT_MEMBER.VIEW`
  - **Nhân viên:** `EMPLOYEE.VIEW`, `EMPLOYEE.VIEW_DETAIL`
  - **Dự án:** `PROJECT.VIEW`, `PROJECT.VIEW_DETAIL`, `PROJECT.VIEW_STATISTIC`, `PROJECT_MEMBER.VIEW`
  - **Công việc:** `TASK.VIEW`, `TASK.CREATE`, `TASK.UPDATE`, `TASK.MOVE`, `TASK.ASSIGN`, `TASK.COMMENT`
  - **Trao đổi:** `CHAT.VIEW`, `CHAT.CREATE_GROUP`
- **Permission mở rộng theo ngữ cảnh (`PermissionChecker.cs`):**
  - **Trưởng phòng / Phó phòng (`Head` / `DeputyHead`):** tự động được cấp thêm `DEPARTMENT_MEMBER.ADD`, `DEPARTMENT_MEMBER.CHANGE_ROLE`, `DEPARTMENT_MEMBER.REMOVE`, `EMPLOYEE.CREATE`, `EMPLOYEE.UPDATE`, `POSITION.VIEW`, `PROJECT.CREATE`, cùng các quyền quản trị dự án thuộc phòng mình (`PROJECT.UPDATE`, `PROJECT.CLOSE`, `PROJECT.REOPEN`, `PROJECT.ARCHIVE`, `PROJECT.RESTORE`, `PROJECT.DELETE`, `PROJECT_MEMBER.ADD`, `PROJECT_MEMBER.REMOVE`, `TASK.DELETE`).
  - **Quản lý dự án (`ProjectManager`):** tự động được cấp các quyền quản lý dự án/thành viên/xóa công việc trong đúng dự án mình phụ trách (`PROJECT.UPDATE`, `PROJECT.CLOSE`, `PROJECT.REOPEN`, `PROJECT.ARCHIVE`, `PROJECT.RESTORE`, `PROJECT.DELETE`, `PROJECT_MEMBER.ADD`, `PROJECT_MEMBER.REMOVE`, `TASK.DELETE`).
  - **Vai trò tùy chỉnh (VD: Nhân sự / HR):** nếu được gán `EMPLOYEE.CREATE` hoặc `EMPLOYEE.UPDATE` thì tự động có thêm `DEPARTMENT.VIEW` và `POSITION.VIEW` để chọn phòng ban/chức vụ khi tạo hồ sơ.

---

## 2. Danh mục Permission tiếng Việt hiển thị trên UI (`rbacMetadata.ts`)

Mọi mã permission trong `PermissionConstants.cs` đã được ánh xạ sang nhãn tiếng Việt dễ hiểu trong mục **Quản lý vai trò → Thiết lập quyền**:

| Nhóm | Mã Permission | Nhãn tiếng Việt trên giao diện |
|---|---|---|
| `AUTH` | `AUTH.CHANGE_PASSWORD` | Đổi mật khẩu cá nhân |
| `AUTH` | `AUTH.RESET_PASSWORD` | Đặt lại mật khẩu người dùng |
| `AUTH` | `AUTH.SET_INITIAL_PASSWORD` | Thiết lập mật khẩu ban đầu |
| `AUTH` | `AUTH.REVOKE_SESSION` | Thu hồi phiên đăng nhập |
| `AUTH` | `AUTH.REVOKE_ALL_SESSIONS` | Đăng xuất tất cả phiên toàn hệ thống |
| `AUTH` | `AUTH.UNLOCK_ACCOUNT` | Mở khóa tài khoản bị khóa |
| `AUTH` | `AUTH.VIEW_ACTIVE_SESSION` | Xem phiên đăng nhập đang hoạt động |
| `AUTH` | `AUTH.VIEW_LOGIN_HISTORY` | Xem lịch sử đăng nhập |
| `USER` | `USER.VIEW` / `VIEW_DETAIL` / `CREATE` / `UPDATE` / `DELETE` / `EXPORT` | Xem DS / Xem chi tiết / Tạo / Chỉnh sửa / Xóa / Xuất DS tài khoản |
| `USER` | `USER.LOCK` / `UNLOCK` / `CHANGE_ROLE` / `CHANGE_DEPARTMENT` / `CHANGE_POSITION` / `CHANGE_AVATAR` / `IMPERSONATE` | Khóa / Mở khóa / Đổi vai trò / Chuyển phòng ban / Đổi chức vụ / Đổi ảnh đại diện / Truy cập dưới quyền tài khoản khác |
| `ROLE` | `ROLE.VIEW` / `CREATE` / `UPDATE` / `DELETE` / `ASSIGN_PERMISSION` / `REMOVE_PERMISSION` / `ASSIGN_TO_USER` / `REMOVE_FROM_USER` | Xem / Tạo / Sửa / Xóa vai trò / Thiết lập quyền / Gỡ quyền / Gán vai trò / Gỡ vai trò |
| `PERMISSION` | `PERMISSION.VIEW` / `CREATE` / `UPDATE` / `DELETE` | Xem / Thêm / Cập nhật / Xóa quyền hệ thống |
| `DEPARTMENT` | `DEPARTMENT.VIEW` / `VIEW_DETAIL` / `VIEW_STATISTIC` / `CREATE` / `UPDATE` / `DELETE` / `ASSIGN_MANAGER` / `TRANSFER_MEMBER` | Xem DS / Chi tiết / Thống kê / Tạo / Sửa / Xóa phòng ban / Bổ nhiệm trưởng phòng / Điều chuyển nhân sự |
| `DEPARTMENT_MEMBER` | `DEPARTMENT_MEMBER.VIEW` / `ADD` / `CHANGE_ROLE` / `REMOVE` | Xem / Thêm / Đổi vai trò / Gỡ thành viên phòng ban |
| `POSITION` | `POSITION.VIEW` / `CREATE` / `UPDATE` / `DELETE` | Xem / Tạo / Sửa / Xóa chức vụ |
| `EMPLOYEE` | `EMPLOYEE.VIEW` / `VIEW_DETAIL` / `CREATE` / `UPDATE` / `DELETE` | Xem DS / Chi tiết / Thêm / Sửa / Xóa hồ sơ nhân viên |
| `PROJECT` | `PROJECT.VIEW` / `VIEW_DETAIL` / `VIEW_STATISTIC` / `CREATE` / `UPDATE` / `DELETE` / `EXPORT` / `ARCHIVE` / `RESTORE` / `CLOSE` / `REOPEN` | Xem DS / Chi tiết / Thống kê / Tạo / Sửa / Xóa / Xuất / Lưu trữ / Khôi phục / Đóng / Mở lại dự án |
| `PROJECT_MEMBER` | `PROJECT_MEMBER.VIEW` / `ADD` / `REMOVE` / `CHANGE_ROLE` / `CHANGE_PERMISSION` | Xem / Thêm / Gỡ / Đổi vai trò / Điều chỉnh quyền thành viên dự án |
| `TASK` | `TASK.VIEW` / `CREATE` / `UPDATE` / `DELETE` / `MOVE` / `ASSIGN` / `COMMENT` | Xem / Tạo / Sửa / Xóa / Di chuyển / Giao / Bình luận công việc |
| `CHAT` | `CHAT.VIEW` / `CREATE_GROUP` / `CREATE_DEPARTMENT_GROUP` / `ADD_CROSS_DEPARTMENT_MEMBERS` / `MANAGE_CONVERSATIONS` | Xem & gửi tin nhắn / Tạo nhóm / Tạo nhóm phòng ban / Thêm thành viên liên phòng / Quản lý cuộc trò chuyện |
| `REPORT` | `REPORT.VIEW` / `EXPORT` | Xem / Xuất báo cáo hệ thống |
| `AUDIT_LOG` | `AUDIT_LOG.VIEW` | Xem nhật ký kiểm toán |

---

## 3. Các Controller Backend đang chặn quyền như thế nào

| Controller | Route gốc | Policy / Quyền yêu cầu | Phạm vi dữ liệu trong Handler / Service |
|---|---|---|---|
| `AuthController` | `/auth` | `AllowAnonymous` cho login/register/verify/forgot/reset; `AUTH.CHANGE_PASSWORD` cho đổi mật khẩu; `AUTH.REVOKE_SESSION` cho `logout-all-devices` | Chính tài khoản đang đăng nhập |
| `SessionManagementController` | `/api/v1/auth/sessions` | `AUTH.VIEW_ACTIVE_SESSION` (`GET`), `AUTH.REVOKE_SESSION` (`revoke`, `revoke-all` user), `AUTH.REVOKE_ALL_SESSIONS` (`revoke-all` toàn hệ thống) | Xem/thu hồi phiên người khác yêu cầu Admin; tự thu hồi phiên của mình được phép |
| `UserPermissionsController` | `/api/users` & `/users` | `USER.VIEW` (`GET`), `USER.UPDATE` (`PUT /access`) | Toàn cục; `UpdateUserAccess` bắt buộc `ROLE.ASSIGN_TO_USER` nếu đổi role, cấm động vào `SUPER_ADMIN` nếu không phải `SUPER_ADMIN`, chặn đổi email chưa xác minh |
| `RoleController` | `/api/v1/roles` | `ROLE.VIEW`, `ROLE.CREATE`, `ROLE.UPDATE`, `ROLE.DELETE`, `ROLE.ASSIGN_PERMISSION` | Toàn hệ thống (chỉ `SUPER_ADMIN` có mặc định) |
| `PermissionController` | `/api/v1/permissions` | `PERMISSION.VIEW`, `PERMISSION.CREATE`, `PERMISSION.UPDATE`, `PERMISSION.DELETE` | Toàn hệ thống (chỉ `SUPER_ADMIN` có mặc định) |
| `AuditLogController` | `/api/v1/audit-logs` | `AUDIT_LOG.VIEW` | Nhật ký kiểm toán hệ thống (chỉ Admin) |
| `ActivityLogsController` | `/api/v1/activity-logs` | `PROJECT.VIEW` *(đã sửa từ `AUDIT_LOG.VIEW` để `EMPLOYEE` không bị 403 trên Dashboard)* | `ActivityLogRepository` tự lọc theo dự án user có quyền xem |
| `DashboardController` | `/api/v1/dashboard` | `PROJECT.VIEW` | Số liệu lọc theo phạm vi dự án/công việc cá nhân của người xem |
| `DepartmentController` | `/department`, `/api/v1/departments` | `DEPARTMENT.*` và `DEPARTMENT_MEMBER.*` theo từng action | `DepartmentAccessService`: Admin toàn cục; Head/Deputy quản lý phòng mình; Member chỉ xem |
| `PositionController` | `/api/v1/positions` | `POSITION.VIEW` (`GET`), `POSITION.CREATE/UPDATE/DELETE` | Danh mục chung toàn công ty |
| `EmployeeController` | `/api/v1/employees` | `EMPLOYEE.VIEW` (`GET`), `EMPLOYEE.CREATE` (`POST`, `import`, `pending-accounts`, `next-code`), `EMPLOYEE.UPDATE` (`PUT`), `EMPLOYEE.DELETE` (`DELETE`) | `GET /employees` và `/paged` lọc theo phạm vi phòng ban của caller; `Create/Update/Import` giới hạn Head/Deputy trong phòng mình |
| `EmployeeSearchController` | `/api/v1/employees/search` | `EMPLOYEE.VIEW` | Lọc theo phạm vi phòng ban caller; chỉ trả `UserId`, `FullName`, `AvatarUrl` |
| `ProjectController` | `/api/v1/projects` | `PROJECT.*` và `PROJECT_MEMBER.*` theo từng action | `ProjectAccessService`: Admin toàn cục; Head phòng chủ quản / PM / Member đúng dự án |
| `BoardController` & `KanbanController` | `/api/v1/boards`, `/api/v1/projects/{id}/boards` | `PROJECT.VIEW_DETAIL`, `PROJECT.UPDATE` | `ProjectAccessBehavior` xác minh thành viên/PM/Head của dự án |
| `TaskController`, `CheckList*`, `Comment*`, `Label*`, `TaskAttachment*`, `TaskWatchers*`, `TaskActivity*` | `/api/v1/...` | `TASK.VIEW/CREATE/UPDATE/MOVE/ASSIGN/COMMENT/DELETE`, `PROJECT.UPDATE` | `ProjectAccessBehavior` + `TaskPermissionGuard` + `TaskAssignmentGuard` (chặn Viewer ghi, chặn tự ý sửa việc người khác) |
| `CalendarController` | `/api/v1/calendar` | `TASK.VIEW`, `PROJECT.VIEW_STATISTIC` (`workload`), `TASK.ASSIGN` (`remind`) | `CalendarScopeGuard` lọc theo project/việc của user |
| `RecycleBinController` | `/api/v1/recycle-bin` | `PROJECT.RESTORE`, `PROJECT.DELETE`, `TASK.DELETE` | Admin toàn cục; Head/PM chỉ thấy & khôi phục dự án/task trong phạm vi |
| `ReportsController` | `/api/v1/reports` | `REPORT.VIEW`, `REPORT.EXPORT` | `ReportRepository` lọc qua `ProjectAccessService.ApplyScope` |
| `ConversationController` & `MessageController` | `/api/v1/conversations`, `/api/v1/messages` | `CHAT.VIEW`, `CHAT.CREATE_GROUP` | Kiểm tra active member / owner của cuộc hội thoại |
| `NotificationsController` & `PushController` | `/api/notifications`, `/api/push` | `USER.VIEW_DETAIL`; riêng `/system` thêm `AUDIT_LOG.VIEW` + check `IsAdmin` | Dữ liệu thông báo của chính user; `/system` chỉ cho Admin |
| `ProfileController` | `/api/v1/my-profile` | `[Authorize]` + `USER.VIEW_DETAIL`; riêng `/avatar` thêm `USER.CHANGE_AVATAR` | Chính tài khoản đang đăng nhập |
| `AIAssistantController` & `AIChatController` | `/api/v1/ai`, `/ai-chat` | `TASK.VIEW/CREATE/UPDATE`, `PROJECT.VIEW_STATISTIC`, `CHAT.VIEW` | Lọc RAG/ngữ cảnh đúng theo dự án và hội thoại của user |

---

## 4. Các Page ở Frontend đang chặn Role / Permission như thế nào (`_nav.tsx` & `routes.ts`)

| Trang (Route) | Menu Sidebar (`_nav.tsx`) | Route Guard (`routes.ts` & Component) | Ai vào được |
|---|---|---|---|
| `/dashboard` | Mọi user đã đăng nhập | Không chặn role/permission | Tất cả người dùng đã đăng nhập |
| `/departments` | Hiện khi có ít nhất 1 quyền: `DEPARTMENT.CREATE`, `DEPARTMENT.UPDATE`, `DEPARTMENT.DELETE`, `DEPARTMENT_MEMBER.ADD` | `Departments.tsx` & `routes.ts` kiểm tra tương tự | Admin, HR có quyền phòng ban, hoặc Trưởng/Phó phòng |
| `/employees` | Mọi user đã đăng nhập | Không chặn ở route; bên trong chia scope (`Employees.tsx`): tab **Chức vụ** ẩn nếu không có `POSITION.CREATE/UPDATE/DELETE` | Mọi nhân viên (xem đồng nghiệp phòng mình); Admin/HR/Trưởng phòng được duyệt & quản lý nhân sự |
| `/projects`, `/projects/:projectId/*` | Mọi user đã đăng nhập | `ProjectDetail` & Backend lọc theo dự án tham gia | Mọi nhân viên (chỉ thấy dự án mình tham gia hoặc quản lý) |
| `/tasks`, `/tasks/:taskId` | Mọi user đã đăng nhập | Không chặn ở route; action bên trong kiểm tra theo quyền project/task | Mọi nhân viên có tham gia dự án |
| `/calendar` | Mọi user đã đăng nhập | Không chặn ở route | Mọi nhân viên |
| `/positionuser` | `roles`: Admin + `permission`: `POSITION.VIEW` | `routes.ts`: `ADMIN_ROLES` + `POSITION.VIEW` | Chỉ Admin |
| `/roles` | `permission`: `ROLE.VIEW` | `routes.ts`: `ROLE.VIEW` | `SUPER_ADMIN` (hoặc role được cấp `ROLE.VIEW`) |
| `/permissions` | `permission`: `PERMISSION.VIEW` | `routes.ts`: `PERMISSION.VIEW` | `SUPER_ADMIN` (hoặc role được cấp `PERMISSION.VIEW`) |
| `/users` | `permission`: `USER.VIEW` | `routes.ts`: `USER.VIEW` | Admin (`SUPER_ADMIN`, `ORG_ADMIN`, `ADMINS`) |
| `/files` | Mọi user đã đăng nhập | Không chặn ở route | Mọi nhân viên (theo phạm vi tệp/dự án) |
| `/sessions` | `roles`: `SUPER_ADMIN`, `ADMINS`, `ADMIN`, `ADMINISTRATOR` *(hoặc cần bổ sung `ORG_ADMIN` nếu dùng tên này)* | `routes.ts`: `ADMIN_ROLES` | Chỉ Admin |
| `/activities` | Mọi user đã đăng nhập | Không chặn ở route (gọi `/api/v1/activity-logs` yêu cầu `PROJECT.VIEW`) | Mọi nhân viên có quyền xem dự án |
| `/audit` | `permission`: `AUDIT_LOG.VIEW` | `routes.ts`: `AUDIT_LOG.VIEW` | Admin |
| `/messages` | Mọi user đã đăng nhập | Không chặn ở route | Mọi nhân viên |
| `/notifications` | Mọi user đã đăng nhập | Không chặn ở route | Mọi nhân viên |
| `/reports` | `permission`: `REPORT.VIEW` | `routes.ts`: `REPORT.VIEW` | Admin hoặc role được cấp `REPORT.VIEW` |
| `/recycle-bin` | `permissions` (1 trong): `PROJECT.RESTORE`, `PROJECT.DELETE`, `TASK.DELETE` | `routes.ts`: cùng danh sách | Admin, Trưởng phòng hoặc PM dự án |
| `/settings` | Mọi user đã đăng nhập | Không chặn ở route | Tất cả người dùng |
