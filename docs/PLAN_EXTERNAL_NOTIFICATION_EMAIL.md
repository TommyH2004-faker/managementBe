# Kế hoạch bổ sung thông báo ra ngoài hệ thống (Email / Offline & Logout)

> **Mục tiêu:** Khi có sự kiện quan trọng (tạo task, giao task, nhắc tên `@mention`, duyệt/từ chối task, sắp/quá hạn, mời vào dự án) mà người dùng **không mở web hoặc đã Logout**, hệ thống vẫn thông báo ra ngoài qua **Gmail / Email** (song song với In-app, SignalR và Web Push hiện có) tương tự Jira / Linear / ClickUp, đồng thời tránh spam hộp thư.

---

## 1. Bảng tổng hợp các Controller đang có trong hệ thống

*(Khảo sát từ `EnterpriseTaskManagement.API/Controllers`)*

| Nhóm | Controller | Route chính | Dữ liệu / Nghiệp vụ phục vụ |
|---|---|---|---|
| **Thông báo & Push** | `NotificationsController` | `/api/notifications` | Lấy danh sách thông báo (`kind=general\|mention`), `unread-count`, đánh dấu đã đọc (`read`, `read-all`), `system`, `GET/PUT settings`, `push/subscribe`, `push/public-key` |
| **Web Push** | `PushController` | `/api/push` | Lấy VAPID `public-key`, kiểm tra `status` thiết bị đang đăng ký, `subscribe`, `unsubscribe` (hủy khi logout) |
| **Công việc (Task)** | `TaskController` | `/api/v1/tasks` | Tạo task, chi tiết task, cập nhật, giao việc (`assign`), chuyển cột Kanban, duyệt/từ chối review, xóa |
| **Thành phần Task** | `CommentController`, `CheckListController`, `CheckListItemController`, `LabelController`, `TaskAttachmentController`, `TaskWatchersController`, `TaskActivityController` | `/api/v1/tasks/...` | Bình luận & `@mention`, checklist, nhãn, tệp đính kèm, người theo dõi (`watchers`), lịch sử hoạt động task |
| **Dự án & Board** | `ProjectController`, `BoardController`, `KanbanController` | `/api/v1/projects`, `/api/v1/boards`, `/api/v1/kanban` | Tạo/sửa/đóng/mở/lưu trữ dự án, thêm/gỡ thành viên dự án, chuyển PM, cấu hình cột & WIP limit |
| **Chat nội bộ** | `ConversationController`, `MessageController`, `EmployeeSearchController` | `/api/v1/conversations`, `/api/v1/messages`, `/api/v1/chat/employees` | Nhắn tin 1-1 / nhóm dự án, tìm người toàn công ty để chat |
| **Tổ chức & Nhân sự** | `DepartmentController`, `EmployeeController`, `PositionController` | `/api/v1/departments`, `/api/v1/employees`, `/api/v1/positions` | Phòng ban, thành viên phòng ban (`Head`/`DeputyHead`/`Member`), nhân sự, duyệt tài khoản chờ, chức vụ |
| **Xác thực & Tài khoản** | `AuthController`, `SessionManagementController`, `ProfileController`, `UserPermissionsController` | `/api/v1/auth`, `/api/v1/sessions`, `/api/v1/profile`, `/api/v1/users` | Đăng nhập, tự đăng ký, xác thực OTP Gmail, quên/đặt lại mật khẩu, quản lý phiên, phân quyền user |
| **Quản trị & Báo cáo** | `RoleController`, `PermissionController`, `DashboardController`, `ReportsController`, `CalendarController`, `ActivityLogsController`, `AuditLogController`, `RecycleBinController` | `/api/v1/roles`, `/api/v1/dashboard`, `/api/v1/reports`, `/api/v1/calendar`, `/api/v1/activity-logs`, `/api/v1/audit-logs`, `/api/v1/recycle-bin` | Phân quyền RBAC, thống kê dashboard, báo cáo tiến độ, lịch task, log hoạt động, thùng rác |
| **Trợ lý AI** | `AIAssistantController`, `AIChatController` | `/api/v1/ai-assistant`, `/api/v1/ai-chat` | Gợi ý chia nhỏ task/phân tích dự án và chatbot AI |

---

## 2. Bảng các Service & Background Worker thông báo / Email đang dùng

*(Khảo sát từ `Application/Abstractions` và `Infrastructure/Services`)*

| Thành phần | Đường dẫn | Vai trò & Dữ liệu đang xử lý | Trạng thái với user Offline / Logout |
|---|---|---|---|
| **`NotificationService`** | `Infrastructure/Services/NotificationService.cs` | Tạo `Notification` + `NotificationRecipient` trong DB, chống trùng theo `DeduplicationKey`, đẩy SignalR (`INotificationNotifier`) và Web Push (`IWebPushService`) | **Đã có:** Lưu DB + SignalR + Web Push.<br>**Thiếu:** Chưa kiểm tra `NotificationSetting.EmailNotificationEnabled` và chưa đẩy Email khi user offline/logout |
| **`TaskNotificationRecipientResolver`** | `Infrastructure/Services/TaskNotificationRecipientResolver.cs` | Gom danh sách người nhận hợp lệ cho sự kiện Task (người được giao, người tạo, `watchers`, PM) và loại bỏ thành viên đã bị gỡ khỏi dự án | Đã sẵn sàng dùng chung cho cả Email |
| **`ProjectNotificationRecipientResolver`** | `Infrastructure/Services/ProjectNotificationRecipientResolver.cs` | Gom người nhận thuộc phạm vi dự án | Đã sẵn sàng dùng chung cho cả Email |
| **`WebPushService` & `WebPushClientTransport`** | `Infrastructure/Services/WebPushService.cs` | Quản lý subscription theo thiết bị, gửi VAPID push, tự xóa endpoint lỗi `410 Gone` | Chỉ báo khi **đóng tab nhưng chưa Logout**; tự hủy khi Logout |
| **`IEmailService`** *(SMTP / Gmail)* | `Application/Abstractions/Email/IEmailService.cs` | Gửi email HTML qua `SendEmailAsync(toEmail, subject, htmlBody)` | Hiện mới dùng cho xác thực đăng ký, cấp mật khẩu nhân viên, quên mật khẩu; **chưa dùng cho thông báo Task/Dự án** |
| **`NotificationSetting`** *(Entity)* | `Domain/Entities/Identity/NotificationSetting.cs` | Đã có sẵn các cờ: `EmailNotificationEnabled` (mặc định `true`), `PushNotificationEnabled`, `TaskReminderEnabled`, `ProjectNotificationEnabled`, `MentionNotificationEnabled` | `NotificationsController.UpdateSettings` **chưa nhận/cập nhật** `EmailNotificationEnabled` |
| **`DeadlineNotificationService`** | `Infrastructure/Services/` (`BackgroundService`) | Quét định kỳ task sắp đến hạn / quá hạn và gọi `NotificationService` | Mới tạo In-app + Push, chưa gửi Email nhắc hạn |
| **`OutboxWorker` / `OutboxProcessorService`** | `Infrastructure/Services/` (`BackgroundService`) | Xử lý tác vụ bất đồng bộ theo Outbox pattern (tránh làm chậm API tạo task khi gửi mạng ngoài) | Có thể mở rộng thêm loại job gửi Email thông báo |

---

## 3. Vấn đề hiện tại khi tạo Task / giao việc mà người dùng không ở trên web

1. **Đang mở web:** Nhận ngay qua SignalR + chuông thông báo.
2. **Đóng tab nhưng chưa Logout:** Nhận qua Web Push (`sw.js`) nếu trình duyệt còn chạy và đã bật quyền thông báo.
3. **Đã Logout hoặc không bật Web Push (hoặc dùng máy khác):**
   - Thông báo vẫn nằm trong DB, nhưng người dùng **không hề biết có task mới** cho tới khi tự nhớ mở web đăng nhập lại.
   - Dù DB đã có sẵn `NotificationSetting.EmailNotificationEnabled`, hệ thống chưa có luồng gửi Email cho sự kiện Task/Dự án.

---

## 4. Kế hoạch triển khai gửi thông báo qua Email (giống Jira / Linear / ClickUp)

### Giai đoạn 1: Chuẩn hóa quy tắc gửi Email (Tránh spam & tốn quota Gmail)
Phân loại thông báo thành 2 nhóm:
- **Gửi Email tức thời (Instant Email — sự kiện quan trọng):**
  - Được giao task mới (`TASK_ASSIGNED`), hoặc **tạo task mới có gán người thực hiện ngay lúc tạo**.
  - Được nhắc tên trong bình luận (`COMMENT_MENTION`).
  - Task được chuyển sang chờ duyệt (gửi cho PM) hoặc bị từ chối review (`TASK_REVIEW_REQUESTED`, `TASK_REJECTED`).
  - Được mời / thêm vào dự án mới (`PROJECT_MEMBER_ADDED`).
  - Task sắp hết hạn / quá hạn (`TASK_DUE_SOON`, `TASK_OVERDUE` từ `DeadlineNotificationService`).
- **KHÔNG gửi Email tức thời (chỉ In-app + Web Push):**
  - Kéo cột Kanban thông thường, tick từng item checklist nhỏ, sửa mô tả nhỏ, tin nhắn chat liên tục (tránh làm hộp thư Gmail bị tràn và bị đánh dấu Spam).
- **Thông minh theo trạng thái online:**
  - Nếu user **đang online SignalR** (đang mở tab web) → **không cần gửi Email** (hoặc trì hoãn 5 phút nếu chưa đọc mới gửi).
  - Nếu user **offline / đã Logout** và `EmailNotificationEnabled == true` (kèm cờ nhóm tương ứng như `TaskReminderEnabled`, `ProjectNotificationEnabled`, `MentionNotificationEnabled`) → **đưa vào hàng đợi gửi Email**.

### Giai đoạn 2: Gửi Email bất đồng bộ qua Outbox (Không làm chậm nút "Tạo Task")
- Không gọi SMTP trực tiếp trong `CreateTaskCommandHandler` / `AssignTaskCommandHandler` (vì gửi Gmail mất 1–3 giây, dễ timeout nếu mạng chậm).
- Thêm helper hoặc Outbox event `SendNotificationEmailOutboxEvent`:
  1. `NotificationService.SendToUsersAsync` lưu `Notification` + `NotificationRecipient` như hiện tại.
  2. Kiểm tra danh sách `targetUserIds` thỏa mãn: thuộc nhóm sự kiện được gửi mail + `EmailNotificationEnabled == true` + user đang Active + email hợp lệ (bỏ qua email giả như `@example.invalid`).
  3. Đẩy vào `Outbox` để `OutboxWorker` gửi nền qua `IEmailService` kèm retry nếu SMTP lỗi tạm thời.
- **Template HTML Email chuẩn doanh nghiệp:**
  - Tiêu đề rõ ràng: `[MH Work] Bạn được giao công việc mới: <Mã/Tên Task> (<Tên dự án>)`
  - Nội dung: Người giao, tên dự án, độ ưu tiên, hạn hoàn thành (`DueDate`), mô tả ngắn.
  - Nút CTA bấm mở thẳng tới task: `https://<domain>/projects/<projectId>/kanban?taskId=<taskId>` (nếu chưa đăng nhập, FE lưu `redirect` để login xong tự mở đúng task).

### Giai đoạn 3: Chống spam & Email tóm tắt cuối ngày (Daily Digest — Tùy chọn nâng cao)
- **Cooldown / Gom nhóm:** Nếu cùng 1 task có nhiều thay đổi trong 5–10 phút, hoặc 1 người giao 5 task liên tiếp, chỉ gửi hoặc gom theo `DeduplicationKey` để tránh 5 email giống nhau.
- **Daily Digest Worker (chạy 08:00 sáng hoặc 17:30 mỗi ngày làm việc):**
  - Tổng hợp các thông báo chưa đọc trong 24h qua (bao gồm cả các thay đổi nhỏ không gửi mail tức thời) thành **1 email tóm tắt duy nhất** cho mỗi user có thông báo chưa đọc.

### Giai đoạn 4: Cập nhật API & Giao diện Cài đặt người dùng
1. **Backend (`NotificationsController.cs`):**
   - Cập nhật `GET /api/notifications/settings` và `PUT /api/notifications/settings` (`UpdateNotificationSettingsRequest`) để nhận/trả thêm `EmailNotificationEnabled` (đã có sẵn trong DB `NotificationSettings`).
2. **Frontend (`d:\FeManagement` — trang Settings / Thông báo):**
   - Thêm công tắc bật/tắt **"Nhận thông báo qua Email khi không trực tuyến"** (`emailNotificationEnabled`) bên cạnh Web Push, Task Reminder, Project Notification, Mention Notification.

---

## 5. Checklist kiểm thử khi triển khai xong

- [ ] **Case 1 (Đang mở web):** User B đang online SignalR, User A tạo & giao task cho B → B nhận In-app ngay, **không** bị gửi Email thừa.
- [ ] **Case 2 (Đóng tab nhưng chưa Logout):** User B đóng tab web, đã bật Web Push → B nhận popup Web Push góc màn hình (và nhận Email nếu cấu hình gửi khi offline).
- [ ] **Case 3 (Đã Logout hẳn):** User B bấm Logout, User A tạo & giao task cho B → B **không** nhận Web Push (bảo mật), nhưng **nhận được Email Gmail** có link bấm vào mở đúng task sau khi đăng nhập.
- [ ] **Case 4 (Tắt Email trong Cài đặt):** User B tắt `EmailNotificationEnabled` → B không nhận Email khi có task mới, vẫn thấy trong chuông khi đăng nhập lại.
- [ ] **Case 5 (Hiệu năng):** API `POST /api/v1/tasks` vẫn phản hồi nhanh (< 300ms) vì việc gửi SMTP chạy ngầm qua `OutboxWorker`.
