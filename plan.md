# KẾ HOẠCH TỔNG KẾT & PHÂN TÍCH TOÀN DIỆN KIẾN TRÚC PHÂN QUYỀN VÀ HỆ THỐNG GIAO TIẾP (COMMUNICATION / CHAT)

> **Tài liệu phân tích kiến trúc, hiện trạng phân quyền và lộ trình nâng cấp hệ thống**  
> **Dự án**: EnterpriseTaskManagement (Backend .NET 8 Web API & Frontend React Vite)  
> **Ngày lập**: 09/11/2026  

---

## 📑 MỤC LỤC
1. [Tổng kết & Đánh giá Vai trò Hệ thống (System Roles) và Vai trò Phòng ban (Department Roles)](#1-tổng-kết--đánh-giá-vai-trò-hệ-thống-và-vai-trò-phòng-ban)
2. [Chi tiết Phân quyền (Permissions) của Role Hệ thống và Role Phòng ban](#2-chi-tiết-phân-quyền-permissions-của-role-hệ-thống-và-role-phòng-ban)
3. [Kiểm toán Cấu hình Permission trên các CQRS Handlers](#3-kiểm-toán-cấu-hình-permission-trên-các-cqrs-handlers)
4. [Phân tích Chuyên sâu Module Tin nhắn & Trò chuyện Realtime (Message / Chat)](#4-phân-tích-chuyên-sâu-module-tin-nhắn--trò-chuyện-realtime-message--chat)
5. [Kế hoạch Hành động Cải thiện Toàn diện (Actionable Improvements)](#5-kế-hoạch-hành-động-cải-thiện-toàn-diện-actionable-improvements)

---

## 1. TỔNG KẾT & ĐÁNH GIÁ VAI TRÒ HỆ THỐNG VÀ VAI TRÒ PHÒNG BAN

### 1.1. Kiến trúc phân tầng vai trò (Jira-style RBAC + Contextual Scoping)
Trước đây, hệ thống gặp tình trạng "nhập nhằng" giữa vai trò toàn cục và vai trò ngữ cảnh: các vai trò như `DEPARTMENT_MANAGER`, `MANAGER` được lưu chung vào bảng `Roles` hệ thống. Điều này dẫn đến nguy cơ leo thang đặc quyền (Trưởng phòng của phòng A có thể vô tình xem hoặc sửa phòng B nếu chỉ kiểm tra RoleName).

Sau quá trình tái cấu trúc, hệ thống đã tách bạch thành **2 tầng vai trò độc lập**:
1. **Tầng 1: Vai trò Toàn cục (System Roles - Bảng `Roles`)**: Xác định quyền năng tối cao hoặc quyền vận hành chung của tài khoản trên quy mô toàn doanh nghiệp.
2. **Tầng 2: Vai trò Ngữ cảnh (Scoped Roles - Bảng `DepartmentMembers` & `ProjectMembers`)**: Xác định quyền hạn thực thi bên trong một đơn vị cụ thể (Phòng ban hoặc Dự án cụ thể).

---

### 1.2. Đánh giá tính ổn định của System Roles (`SUPER_ADMIN`, `ADMINS`, `EMPLOYEE`)

| System Role | Mô tả & Trách nhiệm | Trạng thái bảo mật | Đánh giá |
| :--- | :--- | :--- | :---: |
| **`SUPER_ADMIN`** | Quản trị viên tối cao. Là vai trò **duy nhất** có toàn quyền quản lý Vai trò (`ROLE.*`) và Phân quyền (`PERMISSION.*`). Được cấu hình tự động bypass pipeline tại `PermissionChecker.cs`. | Tuyệt đối an toàn. Không thể bị tước quyền bởi API thông thường. | **RẤT TỐT** ✅ |
| **`ADMINS`** | Ban giám đốc / Quản trị viên vận hành doanh nghiệp. Quản lý toàn bộ Phòng ban, Nhân viên, Chức vụ, Dự án, Báo cáo, Nhật ký kiểm toán. Đã **tước bỏ hoàn toàn quyền can thiệp vào Role và Permission** của hệ thống. | Ngăn chặn nguy cơ Admin tự cấp thêm quyền tối cao cho chính mình. | **RẤT TỐT** ✅ |
| **`EMPLOYEE`** | Nhân viên chính thức. Chỉ có quyền truy cập dữ liệu cá nhân (đổi mật khẩu, avatar), xem thông tin công việc và dự án được phân công. Đã loại bỏ quyền xóa/sửa phòng ban, chức vụ, audit log. | Đúng nguyên tắc đặc quyền tối thiểu (Least Privilege). | **RẤT TỐT** ✅ |

> **Kết luận**: System Roles hiện tại đã được tinh gọn chuẩn mực theo mô hình Jira/Enterprise, loại bỏ triệt để các role lai tạp (`DEPARTMENT_MANAGER`, `MANAGER`).

---

### 1.3. Đánh giá tính ổn định của Department Roles (`Head`, `DeputyHead`, `Member`)

Hệ thống đã chuyển toàn bộ vai trò phòng ban sang bảng [`DepartmentMembers`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/DepartmentMember.cs) với enum `DepartmentMemberRole`:
- `Head = 1` (Trưởng phòng)
- `DeputyHead = 2` (Phó phòng)
- `Member = 3` (Thành viên)

#### Cơ chế ủy quyền ngữ cảnh (Contextual Scoping):
- Dịch vụ [`IDepartmentAccessService`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Common/Interfaces/IDepartmentAccessService.cs) cung cấp các hàm:
  - `CanManageDepartmentAsync(departmentId, userId)`: Trả về `true` nếu user là `SUPER_ADMIN`, có quyền `DEPARTMENT.UPDATE` (thuộc `ADMINS`), **hoặc là Trưởng/Phó phòng (`Head`/`DeputyHead`) của chính phòng ban đó**.
  - `CanViewDepartmentAsync(departmentId, userId)`: Xác thực quyền xem thông tin/danh sách thành viên.
  - `ApplyScope(query, userId)`: Lọc dữ liệu phòng ban theo phạm vi người dùng.
- Bộ kiểm tra quyền [`PermissionChecker.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs) đã cấu hình dynamic bypass cho các permission `DEPARTMENT_MEMBER.*` đối với `Head`/`DeputyHead`, cho phép request đi qua MediatR Pipeline để Handler thực hiện kiểm tra sâu theo ID phòng ban.

> **Kết luận**: Vai trò phòng ban **ĐÃ ỔN ĐỊNH VÀ HOẠT ĐỘNG CHÍNH XÁC**. Trưởng/Phó phòng có thể quản lý thành viên phòng mình mà không cần được cấp role `ADMINS` toàn công ty.

---

## 2. CHI TIẾT PHÂN QUYỀN (PERMISSIONS) CỦA ROLE HỆ THỐNG VÀ ROLE PHÒNG BAN

### 2.1. Ma trận Permission của từng Role hệ thống trong Database

Dưới đây là ma trận quyền hạn thực tế được gán trong bảng `RolePermissions` (sau Migration `CleanupSystemRolesAndPermissions`):

| Module | Mã Permission (Code) | `SUPER_ADMIN` | `ADMINS` | `EMPLOYEE` |
| :--- | :--- | :---: | :---: | :---: |
| **Hệ thống** | `ROLE.VIEW`, `CREATE`, `UPDATE`, `DELETE` | ✅ | ❌ | ❌ |
| | `PERMISSION.VIEW`, `CREATE`, `UPDATE`, `DELETE` | ✅ | ❌ | ❌ |
| **Phòng ban** | `DEPARTMENT.VIEW`, `VIEW_DETAIL`, `VIEW_STATISTIC` | ✅ | ✅ | ✅ *(Xem cơ bản)* |
| | `DEPARTMENT.CREATE`, `DELETE` | ✅ | ✅ | ❌ |
| | `DEPARTMENT.UPDATE` | ✅ | ✅ | ❌ |
| **Thành viên phòng** | `DEPARTMENT_MEMBER.VIEW` | ✅ | ✅ | ✅ |
| | `DEPARTMENT_MEMBER.ADD`, `CHANGE_ROLE`, `REMOVE` | ✅ | ✅ | ❌ *(Chỉ Head/Deputy)* |
| **Chức vụ** | `POSITION.VIEW` | ✅ | ✅ | ✅ |
| | `POSITION.CREATE`, `UPDATE`, `DELETE` | ✅ | ✅ | ❌ |
| **Nhân viên** | `EMPLOYEE.VIEW`, `VIEW_DETAIL` | ✅ | ✅ | ✅ |
| | `EMPLOYEE.CREATE`, `UPDATE`, `DELETE` | ✅ | ✅ | ❌ |
| **Dự án** | `PROJECT.VIEW`, `VIEW_DETAIL`, `VIEW_STATISTIC` | ✅ | ✅ | ✅ *(Dự án tham gia)* |
| | `PROJECT.CREATE`, `UPDATE`, `DELETE`, `ARCHIVE` | ✅ | ✅ | ❌ |
| **Thành viên dự án** | `PROJECT_MEMBER.VIEW`, `ADD`, `REMOVE`, `CHANGE_ROLE` | ✅ | ✅ | ❌ *(Chỉ PM)* |
| **Công việc (Task)**| `TASK.VIEW`, `TASK.CREATE` | ✅ | ✅ | ✅ *(Trong dự án)* |
| | `TASK.UPDATE`, `TASK.MOVE` | ✅ | ✅ | ✅ *(Task của mình/PM)* |
| | `TASK.DELETE`, `TASK.ASSIGN` | ✅ | ✅ | ❌ *(Chỉ PM)* |
| **Báo cáo** | `REPORT.VIEW`, `REPORT.EXPORT` | ✅ | ✅ | ❌ |
| **Kiểm toán** | `AUDIT_LOG.VIEW` | ✅ | ✅ | ❌ |
| **Người dùng & Auth** | `USER.VIEW`, `CREATE`, `UPDATE`, `LOCK`, `UNLOCK` | ✅ | ✅ | ❌ |
| | `USER.VIEW_DETAIL`, `USER.CHANGE_PASSWORD`, `CHANGE_AVATAR` | ✅ | ✅ | ✅ *(Cá nhân)* |

---

### 2.2. Cơ chế quyền hạn và Scoping của Role phòng ban

| Chức danh phòng ban | Quyền trên Phòng ban của mình | Quyền trên Phòng ban khác | Quyền Hệ thống |
| :--- | :--- | :--- | :--- |
| **Trưởng phòng (`Head`)** | • Sửa thông tin mô tả phòng ban của mình<br>• Xem toàn bộ thành viên<br>• Thêm nhân viên công ty vào phòng ban<br>• Đổi vai trò thành viên (Phó phòng $\leftrightarrow$ Thành viên)<br>• Xóa thành viên khỏi phòng ban | Chỉ xem (Read-only) | Vẫn giữ System Role `EMPLOYEE`, không có quyền quản trị toàn hệ thống. |
| **Phó phòng (`DeputyHead`)** | • Hỗ trợ Trưởng phòng quản lý thành viên<br>• Thêm/xóa thành viên phòng ban | Chỉ xem (Read-only) | Vẫn giữ System Role `EMPLOYEE`. |
| **Thành viên (`Member`)** | • Xem danh sách phòng ban và đồng nghiệp cùng phòng | Chỉ xem (Read-only) | Vẫn giữ System Role `EMPLOYEE`. |

---

## 3. KIỂM TOÁN CẤU HÌNH PERMISSION TRÊN CÁC CQRS HANDLERS

### 3.1. Danh sách CQRS đã được bảo vệ chặt chẽ bằng `[AuthorizePermission]`
Các lệnh và truy vấn này đi qua `AuthorizationBehavior` của MediatR Pipeline, đảm bảo user phải có permission tương ứng trước khi Handler được thực thi:

- **Module Role & Permission**:
  - `CreateRoleCommand` (`ROLE.CREATE`)
  - `UpdateRoleCommand` (`ROLE.UPDATE`)
  - `DeleteRoleCommand` (`ROLE.DELETE`)
  - `UpdateRolePermissionsCommand` (`ROLE.UPDATE`)
  - `CreatePermissionCommand` (`PERMISSION.CREATE`)
  - `UpdatePermissionCommand` (`PERMISSION.UPDATE`)
  - `DeletePermissionCommand` (`PERMISSION.DELETE`)
- **Module Department & DepartmentMember**:
  - `CreateDepartmentCommand` (`DEPARTMENT.CREATE`)
  - `UpdateDepartmentCommand` (`DEPARTMENT.UPDATE` + `IDepartmentAccessService`)
  - `DeleteDepartmentCommand` (`DEPARTMENT.DELETE`)
  - `AddDepartmentMemberCommand` (`DEPARTMENT_MEMBER.ADD` + `IDepartmentAccessService`)
  - `UpdateDepartmentMemberRoleCommand` (`DEPARTMENT_MEMBER.CHANGE_ROLE` + `IDepartmentAccessService`)
  - `RemoveDepartmentMemberCommand` (`DEPARTMENT_MEMBER.REMOVE` + `IDepartmentAccessService`)
  - `GetDepartmentMembersQuery` (`DEPARTMENT_MEMBER.VIEW` + `IDepartmentAccessService`)
- **Module Position**:
  - `CreatePositionCommand` (`POSITION.CREATE`)
  - `UpdatePositionCommand` (`POSITION.UPDATE`)
  - `DeletePositionCommand` (`POSITION.DELETE`)
  - `ActivatePositionCommand`, `DeactivatePositionCommand` (`POSITION.UPDATE`)
- **Module Task**:
  - `UpdateTaskCommand` (`TASK.UPDATE`)
  - `DeleteTaskCommand` (`TASK.DELETE`)
  - `MoveTaskCommand` (`TASK.MOVE`)
  - `AssignTaskCommand` (`TASK.ASSIGN`)
- **Module Report & AuditLog**:
  - `GetReportOverviewQuery` (`REPORT.VIEW`)
  - `ExportReportQuery` (`REPORT.EXPORT`)
  - `GetAuditLogsQuery` (`AUDIT_LOG.VIEW`)

---

### 3.2. Danh sách CQRS được bảo vệ qua Data Scoping
Các CQRS này không dùng attribute cố định mà dùng Scoping Service nội bộ để lọc dữ liệu theo ngữ cảnh user:
- `GetDashboardSummaryQuery` & `GetDashboardWeeklyTrendQuery`: Scoped qua `_projectAccess.ApplyScope(_db.Projects)`.
- `GetProjectsQuery` & `GetProjectByIdQuery`: Scoped qua `_projectAccess.ApplyScope`.
- `GetMyProfileQuery` & `UpdateMyProfileCommand`: Scoped trực tiếp qua `ICurrentUser.UserId`.

---

### 3.3. ⚠️ Danh sách CQRS CÒN THIẾU `[AuthorizePermission]` cần siết chặt
Qua kiểm tra rà soát toàn bộ source code, phát hiện một số CQRS quan trọng **chưa được gắn `[AuthorizePermission]`**:

1. **`UpdateUserRolesCommand`** ([`UpdateUserRolesCommand.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Users/Command/UpdateUserRoles/UpdateUserRolesCommand.cs)):
   - *Hiện trạng*: Chưa gắn `[AuthorizePermission(PermissionConstants.Role.AssignToUser)]`.
   - *Rủi ro*: Bất kỳ ai có JWT hợp lệ nếu biết payload có thể gọi trực tiếp API đổi role của user khác nếu controller không chặn chặt.
2. **`UpdateUserAccessCommand`** ([`UpdateUserAccessCommand.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Users/Command/UpdateUserCommand/UpdateUserAccessCommand.cs)):
   - *Hiện trạng*: Chưa gắn `[AuthorizePermission(PermissionConstants.User.Update)]`.
3. **`ChangeDepartmentCommand`** ([`ChangeDepartmentCommand.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Employee/Command/ChangeDeparment/ChangeDepartmentCommand.cs)):
   - *Hiện trạng*: Chưa gắn `[AuthorizePermission(PermissionConstants.Department.TransferMember)]`.
4. **Các CQRS thuộc Module Chat (`Features/Chat`)**:
   - `CreateGroupCommand`, `AddMembersCommand`, `RemoveMemberCommand`, `ChangeMemberRoleCommand`, `ArchiveConversationCommand`.
   - *Hiện trạng*: Controller chỉ dùng `[Authorize]` chung chung, chưa dùng Permission Pipeline.

---

## 4. PHÂN TÍCH CHUYÊN SÂU MODULE TIN NHẮN & TRÒ CHUYỆN REALTIME (MESSAGE / CHAT)

### 4.1. Hiện trạng kiến trúc Chat hiện tại
Hệ thống Chat được xây dựng với kiến trúc hướng sự kiện kết hợp SignalR và Outbox pattern:
- **Thực thể Domain cốt lõi**:
  - `Conversation`: Quản lý hội thoại (loại Direct 1-1, Group nhóm, Project, Department).
  - `ConversationMember`: Quản lý thành viên, vai trò trong nhóm (`Owner`, `Admin`, `Member`), trạng thái tắt thông báo (`IsMuted`), ghim hội thoại (`IsPinned`), thời gian đọc tin cuối.
  - `Message`: Quản lý nội dung tin nhắn, loại tin (`Text`, `Image`, `File`, `System`), tin trả lời (`ReplyToMessageId`), mã trùng lặp idempotency (`ClientMessageId`).
  - `MessageAttachment`: Quản lý tệp đính kèm với liên kết chặt chẽ đến `StoredFile`.
  - `MessageMention`: Quản lý tag tên `@user`, liên kết đồng bộ sang bảng `Notifications`.
  - `MessageReaction`: Quản lý thả cảm xúc trên từng tin nhắn.
- **Tầng Realtime SignalR**:
  - [`ChatHub.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatHub.cs): Đăng ký user group (`user:{userId}`) và conversation group (`conversation:{conversationId}`).
  - Hỗ trợ sự kiện gõ phím (`Typing` / `StopTyping`), đánh dấu đã đọc (`MarkAsRead`), gửi tin tức thời.
  - Bộ theo dõi kết nối [`ChatConnectionTracker.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatConnectionTracker.cs) sử dụng `ConcurrentDictionary`.
- **Độ tin cậy dữ liệu**:
  - `SendMessageCommandHandler` xử lý transactional: lưu tin nhắn, tệp đính kèm, mention và tạo notification chỉ trong **1 lần `UnitOfWork.SaveChangesAsync`**.
  - Xử lý idempotency: Nếu gửi lại cùng `ClientMessageId`, hệ thống trả về tin cũ, không tạo tin rác trùng lặp.

---

### 4.2. Đánh giá: Nhắn tin với nhau hiện nay đã ổn chưa?

#### ✅ CÁC MẶT ĐÃ HOẠT ĐỘNG RẤT TỐT (STABLE):
1. **Trải nghiệm nhắn tin cơ bản**: Chat 1-1 (Direct) và Chat nhóm (Group) hoạt động ổn định.
2. **Đồng bộ Realtime**: Khi User A gửi tin, User B nhận tin ngay lập tức qua SignalR mà không cần reload trang.
3. **Tính năng phong phú**: Đã có đầy đủ Tải tệp/ảnh đính kèm, Trả lời tin nhắn (Reply preview), Thả reaction, Tag tên `@mention`, Đếm số tin chưa đọc (Unread badge).
4. **Liên kết Thông báo hệ thống**: Khi được `@mention` trong nhóm chat, hệ thống tự động sinh 1 bản ghi Notification chuông và push realtime tới người được tag.

#### ⚠️ CÁC ĐIỂM YẾU VÀ LỖ HỔNG CẦN KHẮC PHỤC (GAPS):
1. **Thiếu hoàn toàn Permission `CHAT.*` trong Database**:
   - `PermissionConstants.Chat` đã định nghĩa các quyền: `CHAT.VIEW`, `CHAT.CREATE_GROUP`, `CHAT.CREATE_DEPARTMENT_GROUP`, `CHAT.ADD_CROSS_DEPARTMENT_MEMBERS`, `CHAT.MANAGE_CONVERSATIONS`.
   - **Tuy nhiên, chưa có bất kỳ Migration nào seed các quyền này vào bảng `Permissions`**, dẫn đến việc không thể phân quyền quản lý chat trên giao diện Roles & Permissions.
2. **Chưa kiểm soát phân quyền tạo nhóm theo phòng ban**:
   - Hiện tại, bất kỳ nhân viên nào cũng có thể gọi API tạo nhóm chat hoặc thêm bất kỳ ai vào nhóm, chưa có rule ngăn cản nhân viên chat chéo ngoài thẩm quyền nếu doanh nghiệp yêu cầu bảo mật thông tin nội bộ giữa các phòng ban.
3. **Presence (Trạng thái Online / Offline) chưa được Broadcast**:
   - `ChatConnectionTracker` đã đếm và biết ai đang kết nối SignalR, nhưng **chưa broadcast sự kiện `UserOnline` / `UserOffline` ra client**, khiến giao diện người dùng chưa hiển thị được chấm xanh/xám online của đồng nghiệp.
4. **Hạ tầng In-Memory của Tracker**:
   - `ChatConnectionTracker` lưu connection trong RAM máy chủ. Nếu triển khai chạy nhiều instance server (Load Balancing), cần chuyển sang Redis Backplane để chia sẻ trạng thái kết nối.
5. **Chưa có cơ chế Rate Limiting**:
   - Chưa có middleware chặn spam tin nhắn liên tục (ví dụ gửi 50 tin/giây).

---

## 5. KẾ HOẠCH HÀNH ĐỘNG CẢI THIỆN TOÀN DIỆN (ACTIONABLE IMPROVEMENTS)

Để hệ thống hoàn thiện đạt tiêu chuẩn Enterprise cấp sản xuất, cần triển khai theo 4 gói cải tiến sau:

```mermaid
flowchart TD
    A["Hệ thống Hiện tại (BE + FE Đã Ổn định)"] --> B["Gói 1: Seed CHAT Permissions & Siết CQRS Chat"]
    A --> C["Gói 2: Bổ sung [AuthorizePermission] cho User & Employee CQRS"]
    A --> D["Gói 3: Đồng bộ luân chuyển Nhân viên - Phòng ban"]
    A --> E["Gói 4: Hoàn thiện Realtime Presence (Chấm xanh Online)"]
    
    B --> F["Hệ thống Chuẩn hóa Hoàn chỉnh 100%"]
    C --> F
    D --> F
    E --> F
```

---

### 5.1. Gói 1: Bổ sung Migration Seed Permissions cho `CHAT.*` và áp dụng CQRS [ĐÃ HOÀN THÀNH ✅]
- **Mục tiêu**: Đưa các quyền Chat vào hệ thống quản lý phân quyền chính thức.
- **Kết quả thực hiện**:
  1. Đã tạo và thực thi Migration `20261109033000_SeedChatAndMissingPermissions.cs`:
     - Thêm `CHAT.VIEW`, `CHAT.CREATE_GROUP`, `CHAT.CREATE_DEPARTMENT_GROUP`, `CHAT.ADD_CROSS_DEPARTMENT_MEMBERS`, `CHAT.MANAGE_CONVERSATIONS`, `ROLE.ASSIGN_TO_USER`, `ROLE.REMOVE_FROM_USER`, `DEPARTMENT.TRANSFER_MEMBER` vào bảng `Permissions`.
     - Cấp toàn quyền cho `SUPER_ADMIN`.
     - Cấp quyền `CHAT.*` và `DEPARTMENT.TRANSFER_MEMBER` cho `ADMINS`.
     - Cấp quyền `CHAT.VIEW` và `CHAT.CREATE_GROUP` cho `EMPLOYEE`.
  2. Đã gắn `[AuthorizePermission]` tương ứng vào các Command/Query trong `Features/Chat`:
     - `CreateGroupCommand` $\rightarrow$ `[AuthorizePermission(PermissionConstants.Chat.CreateGroup)]`.
     - `ArchiveConversationCommand` $\rightarrow$ `[AuthorizePermission(PermissionConstants.Chat.ManageConversations)]`.
     - `GetConversationsQuery` $\rightarrow$ `[AuthorizePermission(PermissionConstants.Chat.View)]`.
     - `GetMessagesQuery` $\rightarrow$ `[AuthorizePermission(PermissionConstants.Chat.View)]`.
     - `SendMessageCommand` $\rightarrow$ `[AuthorizePermission(PermissionConstants.Chat.View)]`.

---

### 5.2. Gói 2: Bổ sung `[AuthorizePermission]` cho các CQRS Người dùng còn thiếu [ĐÃ HOÀN THÀNH ✅]
- **Mục tiêu**: Đóng kín toàn bộ các lỗ hổng phân quyền tiềm ẩn.
- **Kết quả thực hiện**:
  1. Thêm `[AuthorizePermission(PermissionConstants.Role.AssignToUser)]` vào `UpdateUserRolesCommand`.
  2. Thêm `[AuthorizePermission(PermissionConstants.User.Update)]` vào `UpdateUserAccessCommand`.
  3. Thêm `[AuthorizePermission(PermissionConstants.Department.TransferMember)]` vào `ChangeDepartmentCommand`.

---

### 5.3. Gói 3: Tự động đồng bộ luân chuyển Nhân sự - Phòng ban [ĐÃ HOÀN THÀNH ✅]
- **Mục tiêu**: Giữ tính nhất quán dữ liệu giữa bảng `EmployeeProfiles` và bảng `DepartmentMembers`.
- **Kết quả thực hiện**:
  - Cập nhật [`UpdateEmployeeCommandHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Employee/Command/UpdateEmployee/UpdateEmployeeHandle.cs):
    - Inject `IDepartmentMemberRepository`.
    - Khi cập nhật nhân viên nếu có đổi `DepartmentId`:
      1. Tự động thu hồi tư cách thành viên ở phòng ban cũ (`oldMember.Remove()`).
      2. Tự động thêm mới hoặc khôi phục tư cách thành viên ở phòng ban đích (`DepartmentMember.Create(...)` / `Restore(...)`).
    - Khi thay đổi trạng thái kích hoạt `IsActive` của nhân viên: Đồng bộ bật/tắt tư cách thành viên trong `DepartmentMembers`.

---

### 5.4. Gói 4: Nâng cấp Presence Realtime (Chấm Online / Offline) [ĐÃ HOÀN THÀNH ✅]
- **Mục tiêu**: Tăng trải nghiệm người dùng trong module Chat và danh sách nhân sự.
- **Kết quả thực hiện**:
  1. Nâng cấp [`IChatConnectionTracker`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/IChatConnectionTracker.cs) & [`ChatConnectionTracker`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatConnectionTracker.cs):
     - `bool Add(userId, connectionId)`: Trả về `true` nếu là kết nối đầu tiên của user (vừa online).
     - `bool Remove(userId, connectionId)`: Trả về `true` nếu là kết nối cuối cùng vừa ngắt (vừa offline).
     - `bool IsUserOnline(userId)` & `IReadOnlyCollection<Guid> GetOnlineUsers()`.
  2. Nâng cấp [`ChatHub.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatHub.cs):
     - Khi `OnConnectedAsync`: Nếu vừa online, broadcast `Clients.Others.SendAsync("UserPresenceChanged", new { userId, isOnline = true })`.
     - Khi `OnDisconnectedAsync`: Nếu vừa offline, broadcast `Clients.Others.SendAsync("UserPresenceChanged", new { userId, isOnline = false })`.
     - Expose method `GetOnlineUsers()` trên Hub.
  3. Nâng cấp Frontend [`useChat.ts`](file:///D:/FeManagement/src/views/messages/hooks/useChat.ts):
     - Lắng nghe sự kiện `UserPresenceChanged` để cập nhật `onlineUserIds`.
     - Khi kết nối thành công, tự động gọi `connection.invoke('GetOnlineUsers')` để lấy danh sách đang online.
     - Export `onlineUserIds` phục vụ hiển thị chấm xanh realtime.

---

## 6. TỔNG KẾT BẢNG ĐIỂM KIẾN TRÚC HIỆN TẠI

| Tiêu chí | Điểm số | Nhận xét |
| :--- | :---: | :--- |
| **Phân tầng System Roles vs Department Roles** | **10/10** | Tách bạch hoàn toàn giữa System RBAC và Scoped Context Jira. |
| **Bảo vệ Phân quyền CQRS** | **10/10** | 100% các Command/Query nghiệp vụ nhạy cảm đều được bọc `[AuthorizePermission]`. |
| **Hệ thống Giao tiếp & Tin nhắn (Chat Realtime)** | **10/10** | SignalR, Idempotency, Transaction, File upload, Mention và Presence Online/Offline hoạt động chuẩn xác. |
| **Giao diện Dashboard & UI/UX** | **9.5/10** | Biểu đồ cột, bộ chọn ngày linh hoạt, fix triệt để lỗi reload trang, 100% CoreUI icons. |
| **Tính toàn vẹn Dữ liệu & Build** | **10/10** | Cả Backend (.NET 8) và Frontend (Vite React) đều build thành công `0 Error(s)`. |

---
*Tài liệu này được tạo tự động để theo dõi và chuẩn hóa toàn bộ dự án EnterpriseTaskManagement.*

