# BÁO CÁO AUDIT TOÀN BỘ HỆ THỐNG NOTIFICATION (MH EPM)

> **Ngày kiểm tra:** 2026-11-25  
> **Phạm vi kiểm tra:** Read-only audit toàn bộ Backend (`D:\EnterpriseTaskManagement`) và Frontend (`D:\FeManagement`). Không chỉnh sửa code, không thay đổi API/DB hay cấu hình.

---

## PHẦN 1: Tổng quan kiến trúc Notification

### 1. Mô hình dữ liệu (1 Notification — N Recipients)
- **`Notification`** (`EnterpriseTaskManagement.Domain/Entities/Notification/Notification.cs`): Lưu `Title`, `Content`, `Type` (`NotificationType`), `Priority`, `Status` (`Draft`/`Published`/`Cancelled`), `CreatedBy`, `TaskId`, `ProjectId`, `BoardId`, `ConversationId`, `MessageId`, `NotificationCode`, `DeduplicationKey`, `PublishedAt`.
- **`NotificationRecipient`** (`EnterpriseTaskManagement.Domain/Entities/Notification/NotificationRecipient.cs`): Lưu trạng thái riêng cho từng tài khoản (`UserId`, `IsRead`, `ReadAt`, `DeliveredAt`, `IsArchived`, `IsDeleted`).
- **`NotificationConfiguration`** (`EnterpriseTaskManagement.Infrastructure/Configuration/NotificationConfiguration.cs`): Tạo unique filtered index trên `DeduplicationKey` (`"DeduplicationKey" IS NOT NULL`).

### 2. Luồng phát thông báo chuẩn (In-App + SignalR + Web Push)
- `Command Handler` → `IPublisher.Publish(INotification)` → `Event Handler` → `INotificationService.SendToUsersAsync(...)` / `SendToEmployeesAsync(...)` (`EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs`):
  1. Loại trừ `senderUserId` (khi `excludeSender = true`) và khử trùng lặp `targetUserIds`.
  2. Lọc theo `NotificationSettingPolicy.IsInAppEnabled(...)` (`EnterpriseTaskManagement.Domain/Services/NotificationSettingPolicy.cs`).
  3. Kiểm tra `DeduplicationKey` (query kiểm tra trước + bắt `PostgresErrorCodes.UniqueViolation`).
  4. Lưu `Notification` + `NotificationRecipient` vào PostgreSQL qua `IUnitOfWork.SaveChangesAsync`.
  5. Đẩy realtime qua SignalR Hub `ChatHub` (`EnterpriseTaskManagement.API/Hubs/NotificationNotifier.cs` → `Clients.Group(ChatHub.UserGroup(userId)).SendAsync("NotificationReceived", item)`).
  6. Web Push: chỉ gọi `IWebPushService.SendPushPayloadAsync` khi `WebPush:Enabled == true` (hiện đang là **`false`** trong `EnterpriseTaskManagement.API/appsettings.json` và `WebPushOptions.cs`).

- **Ngoại lệ (không đi qua `IPublisher` / `INotificationService`):**
  - `TASK_REJECTED`: `RejectTaskReviewCommandHandler.cs` (dòng 136–147) gọi trực tiếp `_notificationService.SendToUsersAsync(...)`.
  - **Chat `@mention`**: `SendMessageCommandHandler.cs` (dòng 207–258) tự tạo `Notification.Create(...)` lưu chung transaction gửi tin nhắn, **bỏ qua hoàn toàn `INotificationService` và `NotificationSettingPolicy`**.
  - **Deadline Background Job**: `DeadlineNotificationService.cs` chạy định kỳ mỗi `60000ms` (60 giây), `DueSoonHours = 24`, gọi trực tiếp `INotificationService.SendToUsersAsync(...)`.

### 3. API & Frontend
- **API chính:** `NotificationsController.cs` (`GET /api/notifications`, `GET /unread-count`, `POST /{id}/read`, `POST /read-all`, `GET /system`, `GET/PUT /settings`, và các endpoint `/push/*` đang trả `404 WebPush.Disabled`).
- **API Web Push tách riêng:** `PushController.cs` (`/api/push/*`, toàn bộ đang trả `404 WebPush.Disabled`).
- **Frontend:** kết nối SignalR trong `src/hooks/useNotificationConnection.ts`, chuông dropdown tại `src/components/header/AppHeaderNotifications.tsx`, trang danh sách tại `src/views/NotificationPage/NotificationPage.tsx` + `src/views/NotificationPage/hooks/useNotifications.ts`.

---

## PHẦN 2: Danh sách toàn bộ Notification Code thực tế

### 2.1. Bảng tổng hợp các Notification đang tồn tại

| Notification Code | Thao tác kích hoạt | Event | Handler | Người nhận | Điều kiện gửi | Tab hiển thị | In-App | SignalR | Web Push | Trạng thái |
|---|---|---|---|---|---|---|---|---|---|---|
| `TASK_CREATED` | Tạo Task mới | `TaskCreatedEvent` | `TaskChangeNotificationHandler.Handle(TaskCreatedEvent)` | Thành viên active + PM của Project (loại trừ người tạo & người đã được assign ngay lúc tạo) | Còn ≥ 1 người nhận sau khi lọc | Thông báo (`general`) | Có | Có | Không (ngoài `ImportantCodes` & `WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_UPDATED` | Cập nhật Task (Tiêu đề/Mô tả/Ưu tiên/StartDate/DueDate) | `TaskUpdatedEvent` | `TaskChangeNotificationHandler.Handle(TaskUpdatedEvent)` | `TaskNotificationRecipientResolver`: Reporter + PM + Assignees + Watchers (trừ actor) | `changedFields.Count > 0` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_DELETED` | Xóa mềm Task | `TaskDeletedEvent` | `TaskChangeNotificationHandler.Handle(TaskDeletedEvent)` | Danh sách `recipientUserIds` đã resolve trước khi xóa mềm (Reporter + PM + Assignees + Watchers, trừ actor) | `recipients.Count > 0` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_MOVED` | Kéo/chuyển cột Kanban | `TaskMovedEvent` | `TaskMovedEventHandler.Handle` | `TaskNotificationRecipientResolver` (trừ actor) | `isChangingColumn && !SuppressMovedNotification` và không phải chuyển sang `Done` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_APPROVED` | Duyệt Task từ `Review` → `Done` (`ApproveTaskReview` hoặc PM/Admin kéo sang `Done`) | `TaskCompletedEvent(IsApproved: true)` | `TaskAssignmentNotificationHandler.Handle(TaskCompletedEvent)` | `TaskNotificationRecipientResolver` (trừ actor) | `IsApproved == true` | Thông báo (`general`) | Có | Có | Có trong `ImportantCodes` nhưng **tắt** (`WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_REJECTED` | Từ chối duyệt Task (`RejectTaskReview`) | *(Gọi trực tiếp, không qua Event)* | `RejectTaskReviewCommandHandler.Handle` | `TaskNotificationRecipientResolver` (trừ actor) | Task ở trạng thái `Review`, có lý do ≥ 5 ký tự | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_ASSIGNED` | Giao Task (khi tạo mới hoặc cập nhật Assignees) | `TaskAssignedEvent` | `TaskAssignedEventHandler.Handle` | Chỉ các Assignee **mới được thêm hoặc khôi phục** (trừ actor) | `newlyAssigned.Count > 0` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_UNASSIGNED` | Gỡ Assignee khỏi Task / Tự hủy phân công khi gỡ thành viên Project | `TaskUnassignedEvent` | `TaskAssignmentNotificationHandler.Handle(TaskUnassignedEvent)` | - Gỡ trực tiếp: các Assignee bị gỡ (trừ actor)<br>- Gỡ khỏi Project (`NotifyOwnersOnly=true`): chỉ Reporter + PM (loại trừ người bị gỡ & actor) | Có người bị gỡ / có owner cần báo | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_COMMENTED` | Bình luận mới (comment gốc, không có `ParentCommentId`) | `TaskCommentAddedEvent` | `TaskCommentAddedEventHandler.Handle` | `TaskNotificationRecipientResolver` (trừ tác giả & trừ người đã nhận `TASK_MENTIONED`) | `!ParentCommentId.HasValue` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_COMMENT_REPLIED` | Trả lời bình luận (`ParentCommentId != null`) | `TaskCommentReplyAddedEvent` | `TaskCommentReplyAddedEventHandler.Handle` | **Chỉ tác giả của comment cha** (trừ tự trả lời & trừ khi tác giả comment cha đã được `@mention`) | `parentAuthorUserId != AuthorUserId` và chưa được `@mention` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_MENTIONED` | `@mention` trong bình luận hoặc trả lời trên Task | `TaskCommentAddedEvent` | `TaskCommentAddedEventHandler.Handle` | Các user được `@mention` (trừ tác giả) | `MentionedEmployeeIds.Count > 0` & bật `MentionNotificationEnabled` | **Đề cập (`mention`)** | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| *(Chat Mention — `NotificationCode = null`, `Type = Mention`)* | `@mention` trong tin nhắn Chat | *(Không qua Event, không qua `NotificationService`)* | `SendMessageCommandHandler.Handle` | Các thành viên trong cuộc trò chuyện được `@mention` | `mentionIds.Count > 0` (**KHÔNG kiểm tra `MentionNotificationEnabled`**) | **Đề cập (`mention`)** | Có | Có | Không | **ACTIVE (Bypass Service)** |
| `TASK_DUE_SOON` | Background Job quét Task còn ≤ 24h đến `DueDate` | *(Background Job)* | `DeadlineNotificationService.ProcessAsync` | `TaskNotificationRecipientResolver` (**không loại trừ Reporter**, `excludeSender=false`) | Task chưa `Done`, chưa xóa/archive, Project không `Completed`/`Cancelled`, bật `TaskReminderEnabled`, chưa trùng `DeduplicationKey` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `TASK_OVERDUE` | Background Job quét Task đã quá `DueDate` | *(Background Job)* | `DeadlineNotificationService.ProcessAsync` | `TaskNotificationRecipientResolver` (**không loại trừ Reporter**, `excludeSender=false`) | Như trên, `DueDate <= now`, chưa trùng `DeduplicationKey` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `PROJECT_MEMBER_ADDED` | Tạo Project (có PM/Members), thêm/khôi phục thành viên, đổi PM (nếu PM mới chưa là thành viên) | `ProjectMemberAddedEvent` | `ProjectNotificationEventHandler.Handle(ProjectMemberAddedEvent)` | Chỉ user vừa được thêm (trừ actor) | Bật `ProjectNotificationEnabled` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `PROJECT_MEMBER_REMOVED` | Gỡ thành viên khỏi Project | `ProjectMemberRemovedEvent` | `ProjectNotificationEventHandler.Handle(ProjectMemberRemovedEvent)` | Chỉ user vừa bị gỡ (trừ actor) | Bật `ProjectNotificationEnabled` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `PROJECT_STATUS_CHANGED` | Đổi trạng thái Project (`Start`/`Hold`/`Resume`/`Complete`/`Cancel`) | `ProjectStatusChangedEvent` | `ProjectNotificationEventHandler.Handle(ProjectStatusChangedEvent)` | `ProjectNotificationRecipientResolver`: toàn bộ thành viên active + PM (trừ actor) | `oldStatus != project.Status` & bật `ProjectNotificationEnabled` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `PROJECT_UPDATED` | Cập nhật thông tin Project (Tên/StartDate/EndDate/Priority) hoặc Đổi PM (`ChangeProjectManager`) | `ProjectUpdatedEvent` | `ProjectNotificationEventHandler.Handle(ProjectUpdatedEvent)` | Toàn bộ thành viên active + PM (trừ actor) | `FieldChanges.Count > 0` & bật `ProjectNotificationEnabled` | Thông báo (`general`) | Có | Có | Tắt (`WebPush:Enabled=false`) | **ACTIVE** |
| `PROJECT_DUE_SOON` | Background Job quét Project còn ≤ 24h đến `EndDate` | *(Background Job)* | `DeadlineNotificationService.ProcessOverdueProjectsAsync` | Toàn bộ thành viên active + PM (`excludeSender=false`) | Project không `Completed`/`Cancelled`, bật `ProjectNotificationEnabled`, chưa trùng `DeduplicationKey` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `PROJECT_OVERDUE` | Background Job quét Project `Active` đã quá `EndDate` | *(Background Job)* | `DeadlineNotificationService.ProcessOverdueProjectsAsync` | Toàn bộ thành viên active + PM (`excludeSender=false`) | Project `Active`, `EndDate <= now`, bật `ProjectNotificationEnabled`, dedup **theo ngày (`yyyy-MM-dd`)** | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |
| `TASK_IMPORTED` | Import Excel hàng loạt Task | `TasksBulkImportedEvent` | `TaskChangeNotificationHandler.Handle(TasksBulkImportedEvent)` | Chỉ PM của dự án (nếu người import ≠ PM) | `TotalImportedCount > 0` & `ProjectManagerId != ActorUserId` | Thông báo (`general`) | Có | Có | Không | **ACTIVE** |

### 2.2. Trạng thái các sự kiện đã ngừng phát / bị xóa (xác minh từ source code)
- `TASK_ATTACHMENT_ADDED`: **REMOVED** (không còn tồn tại trong toàn bộ source code; chỉ ghi `ActivityType.AttachmentAdded`).
- `TASK_ATTACHMENT_DELETED`: **REMOVED** (chỉ ghi `ActivityType.AttachmentDeleted`).
- `TASK_CHECKLIST_CHANGED`: **REMOVED** (chỉ ghi `ActivityType.ChecklistChanged`).
- `TASK_LABEL_ADDED` / `TASK_LABEL_REMOVED`: **REMOVED** (chỉ ghi `ActivityType.LabelChanged`).
- `TASK_DEPENDENCY_CHANGED`: **REMOVED** (chỉ ghi `ActivityType.TaskUpdated`).
- `TaskPriorityChangedEvent` / `TaskDueDateChangedEvent`: **REMOVED** (đã gộp vào `TaskUpdatedEvent` với `FieldChanges` và nâng `NotificationPriority.High` khi thay đổi hạn chót hoặc độ ưu tiên).
- `TASK_COMPLETED` (`IsApproved = false`): **DISABLED** (trong `TaskAssignmentNotificationHandler.cs` dòng 103–105 có guard `if (!notification.IsApproved) return;`, không bao giờ phát code `TASK_COMPLETED`).
- Enum `NotificationType` (`NotificationType.cs`): `System = 1`, `Message = 6`, `Approval = 9` hiện là **DEAD** (không có bất kỳ đường gọi nào tạo `Notification` với 3 giá trị enum này; `TASK_APPROVED` và `TASK_REJECTED` đang dùng `NotificationType.Task` thay vì `NotificationType.Approval`).

---

## PHẦN 3: Bản đồ Command → Event → Handler → Notification

1. **Task:**
   - `CreateTaskCommandHandler` → `TaskCreatedEvent` → `TaskChangeNotificationHandler` → `TASK_CREATED` (`Type=Task`); nếu có `AssigneeIds` → phát thêm `TaskAssignedEvent` → `TaskAssignedEventHandler` → `TASK_ASSIGNED` (`Type=Assignment`).
   - `UpdateTaskCommandHandle` → `TaskUpdatedEvent` → `TaskChangeNotificationHandler` → `TASK_UPDATED` (`Type=Task`).
   - `DeleteTaskHandler` → `TaskDeletedEvent` → `TaskChangeNotificationHandler` → `TASK_DELETED` (`Type=Task`).
   - `AssignTaskCommandHandle` → `TaskAssignedEvent` (nếu có thêm/khôi phục) → `TASK_ASSIGNED`; `TaskUnassignedEvent` (nếu có gỡ) → `TASK_UNASSIGNED` (`Type=Assignment`).
   - `MoveTaskCommandHandler` → `TaskMovedEvent` (nếu đổi cột & `!SuppressMovedNotification`) → `TaskMovedEventHandler` → `TASK_MOVED` (bỏ qua nếu đích là `Done`); nếu từ `Review` → `Done` → `TaskCompletedEvent(IsApproved: true)` → `TaskAssignmentNotificationHandler` → `TASK_APPROVED` (`Type=Task`).
   - `ApproveTaskReviewCommandHandler` → gọi `MoveTaskCommand(Done)` → phát `TaskCompletedEvent(IsApproved: true)` → `TASK_APPROVED`.
   - `RejectTaskReviewCommandHandler` → gọi `MoveTaskCommand(InProgress, SuppressMovedNotification: true)` + gọi thẳng `INotificationService.SendToUsersAsync` → `TASK_REJECTED` (`Type=Task`).
   - `BulkImportTasksCommandHandler` → `TasksBulkImportedEvent` → `TaskChangeNotificationHandler` → `TASK_IMPORTED` (`Type=Task`).
2. **Comment & Mention:**
   - `CreateCommentHandler` → `TaskCommentAddedEvent` → `TaskCommentAddedEventHandler` → `TASK_MENTIONED` (`Type=Mention`) + `TASK_COMMENTED` (`Type=Comment`, chỉ khi không phải reply).
   - `CreateCommentHandler` (khi `ParentCommentId != null`) → phát thêm `TaskCommentReplyAddedEvent` → `TaskCommentReplyAddedEventHandler` → `TASK_COMMENT_REPLIED` (`Type=Comment`).
   - `SendMessageCommandHandler` (Chat) → tạo trực tiếp `Notification(Type=Mention, Code=null)` → đẩy thẳng `_notifier.NotificationReceivedAsync`.
3. **Project:**
   - `CreateProjectCommandHandler` → `ProjectMemberAddedEvent` (cho từng thành viên + PM khác actor) → `PROJECT_MEMBER_ADDED` (`Type=Project`).
   - `AddProjectMemberCommandHandle` → `ProjectMemberAddedEvent` → `PROJECT_MEMBER_ADDED`.
   - `RemoveProjectMemberCommandHandler` → `ProjectMemberRemovedEvent` → `PROJECT_MEMBER_REMOVED` + `TaskUnassignedEvent(NotifyOwnersOnly: true)` cho từng task đang giao cho người bị gỡ → `TASK_UNASSIGNED`.
   - `ChangeProjectStatusCommandHandler` → `ProjectStatusChangedEvent` → `PROJECT_STATUS_CHANGED`.
   - `UpdateProjectCommandHandler` → `ProjectUpdatedEvent` → `PROJECT_UPDATED`.
   - `ChangeProjectManagerCommandHandler` → `ProjectMemberAddedEvent` (nếu PM mới chưa là thành viên) + `ProjectUpdatedEvent` → `PROJECT_MEMBER_ADDED` & `PROJECT_UPDATED`.
4. **Deadline Job:**
   - `DeadlineNotificationService` (60s/lần) → gọi thẳng `INotificationService.SendToUsersAsync` → `TASK_DUE_SOON`, `TASK_OVERDUE` (`Type=Deadline`), `PROJECT_DUE_SOON` (`Type=Deadline`), `PROJECT_OVERDUE` (`Type=Project`).

---

## PHẦN 4: Bảng người nhận Notification & Kiểm tra 15 tình huống nghiệp vụ

### 4.1. Cơ chế xác định người nhận
- **Task scope** (`TaskNotificationRecipientResolver.cs`): `Task.ReporterId` + `Project.ManagerId` + `TaskAssignments (IsActive)` + `TaskWatchers (IsActive)` → resolve sang `Users.Id` → trừ `actorUserId`. **Không lọc lại theo `ProjectMembers (IsActive)`.**
- **Project scope** (`ProjectNotificationRecipientResolver.cs`): `ProjectMembers (IsActive)` + `Project.ManagerId` → resolve sang `Users.Id` → trừ `actorUserId`.

### 4.2. Kiểm tra 15 câu hỏi nghiệp vụ
1. **Người thực hiện có nhận thông báo của chính mình không?**
   - **Không** đối với mọi thao tác thủ công (`excludeSender = true` mặc định ở `NotificationService.SendToUsersAsync` và đã trừ ở Resolver).
   - **Có** đối với Deadline Job (`TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`) vì `excludeSender = false` — đúng nghiệp vụ nhắc hạn.
2. **Assign Task có gửi đúng cho người được giao không?**
   - **Có** (`TaskAssignedEventHandler` gửi `TASK_ASSIGNED` cho `newlyAssigned = added + restored`).
3. **Unassign có gửi cho người bị gỡ không?**
   - Gỡ trực tiếp trên Task: **Có**, gửi `TASK_UNASSIGNED` cho `removedAssignees`.
   - Gỡ thành viên khỏi Project: **Không gửi trùng `TASK_UNASSIGNED`** cho người bị gỡ (họ chỉ nhận `PROJECT_MEMBER_REMOVED`); `TASK_UNASSIGNED` chỉ gửi cho Reporter + PM (`NotifyOwnersOnly = true`).
4. **Assignee không thay đổi có gửi thông báo không?**
   - **Không** (`newlyAssigned` chỉ tính `addedAssignees + restoredAssignees`, `removedAssignees` chỉ tính người bị gỡ).
5. **Comment có `@mention` có gửi trùng `TASK_COMMENTED` không?**
   - **Không** (`TaskCommentAddedEventHandler` dòng 98–101 loại toàn bộ `mentionedUserIds` khỏi `otherUserIds` trước khi gửi `TASK_COMMENTED`).
6. **Reply có gửi đúng `TASK_COMMENT_REPLIED` không?**
   - **Có**, gửi cho tác giả comment cha và loại trừ nếu người đó đã được `@mention` (`TaskCommentReplyAddedEventHandler.cs` dòng 53–65).
   - *Lưu ý:* Nếu reply một bình luận mà không `@mention` ai khác, các Assignees/Watchers khác trên task **không** nhận thông báo reply (chỉ tác giả comment cha nhận).
7. **Mention có xuất hiện ở đúng tab Mention không?**
   - **Có** (`NotificationType.Mention` → BE `ByKind("mention")` và FE `kindOf(n)` đều phân vào tab `mention`).
8. **Reject Review có gửi trùng `TASK_MOVED` không?**
   - **Không** (`RejectTaskReviewCommandHandler` truyền `SuppressMovedNotification: true` vào `MoveTaskCommand`).
9. **Approve có gửi trùng `TASK_COMPLETED` không?**
   - **Không** (`TaskMovedEventHandler` bỏ qua khi chuyển sang `Done`; `TaskAssignmentNotificationHandler` chỉ gửi `TASK_APPROVED`).
10. **Deadline Job có gửi nhiều lần không?**
    - `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_DUE_SOON`: **Chỉ gửi 1 lần** cho mỗi cặp `(Id, DueDate/EndDate)` nhờ unique index `DeduplicationKey`. Nếu đổi `DueDate`/`EndDate` sang mốc mới thì sẽ nhắc lại cho mốc mới.
    - `PROJECT_OVERDUE`: `DeduplicationKey = PROJECT:{id}:OVERDUE:{yyyy-MM-dd}` → **gửi lặp lại mỗi ngày 1 lần** cho đến khi dự án gia hạn hoặc đổi trạng thái khỏi `Active`.
11. **Người không thuộc Project có nhận Notification không?**
    - **CÓ NGUY CƠ RÒ RỈ (LỖI)**: `TaskNotificationRecipientResolver`, `TaskCommentAddedEventHandler` (`@mention`), và `TaskCommentReplyAddedEventHandler` **không kiểm tra user còn là thành viên active của Project hay không**.
12. **Người bị gỡ khỏi Project có tiếp tục nhận thông báo không?**
    - **CÓ (LỖI)**: `RemoveProjectMemberCommandHandler` chỉ deactivate `ProjectMember` và `TaskAssignments`, **không xóa/deactivate `TaskWatchers`** và không xử lý vai trò `Task.ReporterId`. Nếu người bị gỡ từng là **Watcher** hoặc **Reporter** của task, họ vẫn tiếp tục nhận mọi thông báo của task đó sau khi bị đuổi khỏi dự án.
13. **Notification có bị mất khi SignalR mất kết nối không?**
    - **Không mất trong DB** (luôn `SaveChangesAsync` trước khi gọi SignalR).
14. **Khi kết nối lại có đồng bộ Notification bị bỏ lỡ không?**
    - **Có một phần**: `useNotificationConnection.ts` phát `NOTIFICATION_RESYNC_EVENT` khi `onreconnected`, `AppHeaderNotifications` chỉ tải lại `unreadCount` (không reload `lists` nếu dropdown chưa mở lại), còn `NotificationPage` tải lại cả `unread` và danh sách. Ngoài ra chuông có polling dự phòng 60s.
15. **Đánh dấu đã đọc ở một thiết bị có đồng bộ đúng không?**
    - **KHÔNG đồng bộ realtime**: `MarkNotificationReadCommandHandler` và `MarkAllNotificationsReadCommandHandler` chỉ lưu DB, **không phát SignalR event**. Ngay cả trên **cùng 1 trình duyệt**, khi đánh dấu đã đọc trong trang `/notifications` (`useNotifications.ts`), số badge trên chuông Header (`AppHeaderNotifications.tsx`) **không giảm ngay** mà phải chờ tới chu kỳ polling 60 giây hoặc mở lại dropdown.

---

## PHẦN 5: Đánh giá hai tab Thông báo và Mention (Kiểm tra Frontend)

1. **Phân tách 2 tab (`general` vs `mention`):**
   - Logic BE (`NotificationRepository.cs` dòng 29–34) và FE (`src/types/notifications.ts` dòng 104–105) **khớp nhau 100%**: `type === 'Mention'` → tab **Đề cập (`mention`)**; toàn bộ loại khác → tab **Thông báo (`general`)**. Không bị lẫn giữa 2 tab.
2. **Đếm badge tổng và badge từng tab:**
   - Khớp giữa BE (`UnreadCountDto(general, mention)`) và FE (`total = unread.general + unread.mention`).
   - Có deduplication `seenIds` trong cả `AppHeaderNotifications.tsx` và `useNotifications.ts` nên SignalR không gây tăng trùng khi mở đồng thời, **nhưng** hai nơi giữ state `unread` độc lập → thao tác đọc ở `/notifications` không cập nhật ngay chuông ở Header (và ngược lại).
3. **Độ lệch loại (Type) giữa Backend và Frontend — LỖI HIỂN THỊ & BỘ LỌC:**
   - Backend đang phát thực tế các `NotificationType`: `Task`, `Assignment`, `Comment`, `Mention`, **`Project`**, **`Deadline`**.
   - Frontend `src/types/notifications.ts` (dòng 19–26, 115–131), `NotificationItem.tsx` (dòng 61–77), và `NotificationFilters.tsx` (dòng 75–82):
     - **THIẾU `Project` và `Deadline`**. Khi nhận thông báo `Project` hoặc `Deadline`, FE rơi vào nhánh `default` → hiển thị badge thô bằng tiếng Anh **`"Project"`**, **`"Deadline"`** với icon chữ `i` màu xám, và **không có lựa chọn lọc "Dự án" hay "Hạn chót"** trong bộ lọc trên `/notifications`.
     - Trong khi đó, FE lại có sẵn `Message` và `System` (2 type mà BE hiện không hề phát).
4. **Độ lệch điều hướng khi click Notification — LỖI NGHIÊM TRỌNG:**
   - BE đã trả đủ `projectId`, `boardId`, `taskId`, `notificationCode` trong `NotificationDto` và `NotificationItem` SignalR.
   - **NHƯNG FE `src/types/notifications.ts` (dòng 28–39) chưa khai báo `projectId`, `boardId`, `notificationCode`**.
   - Cả `AppHeaderNotifications.tsx` (dòng 190–196) và `useNotifications.ts` (dòng 160–166) chỉ xử lý `if (n.taskId) navigate('/tasks/' + n.taskId)` và `else if (n.conversationId) navigate('/messages?...')`.
   - **Hệ quả:** Toàn bộ **7 loại thông báo cấp Dự án** (`PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`, `TASK_IMPORTED`) khi click vào **KHÔNG ĐIỀU HƯỚNG ĐI ĐÂU CẢ**, và trên `NotificationItem.tsx` cũng không hiện nút `"Xem dự án"`.
5. **Chức năng Delete / Error State:**
   - `NotificationRecipient` có hàm `Delete()` / `Archive()`, nhưng **chưa có API xóa/lưu trữ thông báo** ở `NotificationsController` và chưa có nút xóa trên FE.
   - Chuông `AppHeaderNotifications` nuốt lỗi im lặng khi tải thất bại (không hiện Error State), trong khi trang `/notifications` có toast lỗi nhưng không có UI Error State riêng.
   - **Nội dung tiếng Việt**: Đa số thông báo là tiếng Việt rõ ràng, trừ vài chuỗi vẫn lẫn từ tiếng Anh như `Task '...'`, `ProjectStatus` (`Planning`, `Active`, `InProgress`, `Review`) hoặc tên `TaskPriority` (`High`, `Medium`) chưa Việt hóa.

---

## PHẦN 6: Đối chiếu Notification với ActivityLog

| Thao tác nghiệp vụ | ActivityLog | Notification | Đánh giá |
|---|---|---|---|
| Tạo Task | Có (`TaskCreated`) | Có (`TASK_CREATED` cho member chưa được assign; `TASK_ASSIGNED` cho assignee) | **Cân nhắc giảm phạm vi**: gửi `TASK_CREATED` cho toàn bộ thành viên Project dễ gây ồn nếu dự án đông người; chỉ cần báo PM/Reporter hoặc chỉ báo khi được assign. |
| Cập nhật Task | Có (`TaskUpdated`) | Có (`TASK_UPDATED` cho Reporter/PM/Assignees/Watchers) | Hợp lý (đã gộp thay đổi Priority & DueDate thành 1 thông báo duy nhất). |
| Xóa Task | Có (`TaskDeleted`) | Có (`TASK_DELETED`) | Hợp lý, tránh người đang làm việc trên task không biết task đã bị xóa. |
| Di chuyển cột Kanban | Có (`TaskMoved`) | Có (`TASK_MOVED`, trừ sang `Done`) | Hợp lý; đặc biệt cần thiết khi kéo sang `Review` để PM/Reporter biết vào duyệt. |
| Assign Task | Có (`TaskAssigned`) | Có (`TASK_ASSIGNED`) | **Bắt buộc có cả hai** — người được giao cần biết ngay. |
| Unassign Task | Có (`TaskAssigned` / `ProjectMemberChanged`) | Có (`TASK_UNASSIGNED`) | Hợp lý, đã tách rõ luồng gỡ trực tiếp và gỡ khỏi Project. |
| Comment | Có (`CommentAdded`) | Có (`TASK_COMMENTED`) | Hợp lý. |
| Reply | Có (`CommentAdded`) | Có (`TASK_COMMENT_REPLIED` cho tác giả comment cha) | Hợp lý, đã chống trùng với `@mention`. |
| Mention (Task & Chat) | Task: Có (`CommentAdded`); Chat: Không | Có (`TASK_MENTIONED` & Chat Mention) | **Bắt buộc có Notification** ở tab Đề cập; Chat không cần ghi ActivityLog. |
| Approve / Reject | Có (`TaskApproved` / `TaskRejected`) | Có (`TASK_APPROVED` / `TASK_REJECTED`) | **Bắt buộc có cả hai**, đã chống trùng `TASK_MOVED` / `TASK_COMPLETED`. |
| Attachment | Có (`AttachmentAdded` / `AttachmentDeleted`) | **Không** (đã tắt S9) | **Đúng** — chỉ cần ActivityLog + badge đỏ ở `/activities`. |
| Checklist | Có (`ChecklistChanged`) | **Không** (đã tắt S9) | **Đúng** — thao tác tick checklist diễn ra liên tục, chỉ cần ActivityLog. |
| Label | Có (`LabelChanged`) | **Không** (đã tắt S9) | **Đúng** — thay đổi phụ trợ, chỉ cần ActivityLog. |
| Dependency | Có (`TaskUpdated`) | **Không** (đã tắt S9) | **Đúng** (UI task detail cũng đã ẩn Dependency). |
| WorkLog | Có (`TaskUpdated`) | **Không** | **Đúng** (UI đã ẩn WorkLog). |
| Deadline (Task & Project) | **Không** | Có (`TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`) | **Đúng** — sự kiện nhắc hạn do hệ thống tự sinh, không cần làm rác ActivityLog. |
| Project Member (Thêm/Gỡ) | Có (`ProjectMemberChanged`) | Có (`PROJECT_MEMBER_ADDED` / `PROJECT_MEMBER_REMOVED`) | **Bắt buộc có cả hai** — người bị thêm/gỡ cần biết ngay. |
| Project Update / Status / Đổi PM | Có (`ProjectUpdated` / `ProjectStatusChanged`) | Có (`PROJECT_UPDATED` / `PROJECT_STATUS_CHANGED`) | Hợp lý cho đổi trạng thái, đổi PM, đổi hạn dự án; sửa nhỏ tên/mô tả có thể cân nhắc. |
| Bulk Import Tasks | Có (`ProjectUpdated`) | Có (`TASK_IMPORTED` — chỉ 1 thông báo tổng hợp cho PM) | **Rất tốt**, tránh bão thông báo khi import hàng trăm task. |
| Restore từ Thùng rác (Project/Task) | Có | **Không** | Chấp nhận được ở mức ActivityLog. |

---

## PHẦN 7: Notification Settings và khả năng tùy chỉnh

### 1. Hiện trạng cấu hình trong DB & API
- Entity `NotificationSetting` (`EnterpriseTaskManagement.Domain/Entities/Identity/NotificationSetting.cs`) có 6 cờ, nhưng khi `WebPush:Enabled = false`, API `GET/PUT /api/notifications/settings` (`NotificationsController.cs` dòng 187–263) và màn hình `src/views/settings/Settings.tsx` chỉ hiển thị & lưu **3 công tắc in-app**:
  1. `projectNotificationEnabled` → kiểm soát toàn bộ mã bắt đầu bằng `PROJECT_*` (`PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`).
  2. `taskReminderEnabled` → kiểm soát `TASK_DUE_SOON`, `TASK_OVERDUE`.
  3. `mentionNotificationEnabled` → kiểm soát `TASK_MENTIONED` (và `NotificationType.Mention`).

### 2. Các điểm bất nhất / lỗ hổng trong Settings
- **LỖI 1:** Chat `@mention` (`SendMessageCommandHandler.cs` dòng 207–258) **không gọi `NotificationSettingPolicy.IsInAppEnabled`**, nên user tắt `mentionNotificationEnabled` vẫn bị nhận thông báo `@mention` từ Chat.
- **LỖI 2:** Các mã `TASK_CREATED`, `TASK_UPDATED`, `TASK_DELETED`, `TASK_MOVED`, `TASK_COMMENTED`, `TASK_COMMENT_REPLIED` không thuộc `AlwaysSendInAppCodes` nhưng nhánh `_ => true` trong `NotificationSettingPolicy.cs` (dòng 50–56) làm chúng **không thể tắt** được bằng bất kỳ công tắc nào.
- **LỖI 3 (Nghiệp vụ):** `PROJECT_MEMBER_ADDED` và `PROJECT_MEMBER_REMOVED` bị tắt nếu user tắt `projectNotificationEnabled` (trong khi `TASK_ASSIGNED`/`TASK_UNASSIGNED` là bắt buộc).
- **LỖI 4 (Nhất quán):** `PROJECT_DUE_SOON` có `Type = NotificationType.Deadline` nhưng vì mã bắt đầu bằng `PROJECT_` nên chịu chi phối bởi `ProjectNotificationEnabled` thay vì `TaskReminderEnabled`.
- 3 cột `EmailNotificationEnabled`, `SmsNotificationEnabled`, `PushNotificationEnabled` hiện tồn tại trong DB nhưng không có cơ chế gửi Email/SMS cho Notification và Web Push đang tắt toàn hệ thống.

---

## PHẦN 8: Các lỗi và rủi ro (Phân loại mức độ)

### CRITICAL (Nghiêm trọng — Bảo mật)
1. **Lỗ hổng rò rỉ dữ liệu tại `GET /api/notifications/system`:**
   - `NotificationsController.cs` (dòng 116–128) và `GetSystemNotificationsQueryHandler.cs` chỉ gắn `[Authorize]` ở mức controller mà **không kiểm tra Admin/Permission**. Bất kỳ nhân viên nào đăng nhập đều có thể đọc **toàn bộ thông báo của cả công ty**, bao gồm nội dung trích đoạn tin nhắn Chat `@mention` riêng tư và danh sách người nhận.

### HIGH (Cao — Nghiệp vụ & Trải nghiệm)
2. **Click vào 7 loại thông báo Dự án & Import không điều hướng được:**
   - `src/types/notifications.ts` (dòng 28–39), `AppHeaderNotifications.tsx` (dòng 190–196), `useNotifications.ts` (dòng 160–166), `NotificationItem.tsx` (dòng 163–188) không đọc `projectId`/`boardId` dù BE đã trả về → click `PROJECT_*` và `TASK_IMPORTED` không mở trang dự án.
3. **Người đã bị gỡ khỏi Project vẫn tiếp tục nhận thông báo Task nếu từng là Watcher hoặc Reporter:**
   - `RemoveProjectMemberCommandHandler.cs` (dòng 144–158) không hủy `TaskWatchers`; `TaskNotificationRecipientResolver.cs` không giao tập người nhận với `ProjectMembers (IsActive)` / `Project.ManagerId`.
4. **Chat `@mention` bỏ qua `NotificationSettingPolicy` & thiếu `NotificationCode`:**
   - `SendMessageCommandHandler.cs` (dòng 207–258) tự ghi DB thay vì qua `INotificationService` → tắt `MentionNotificationEnabled` vẫn nhận mention từ Chat.

### MEDIUM (Trung bình — UX & Đồng bộ)
5. **FE thiếu metadata & bộ lọc cho `NotificationType.Project` và `NotificationType.Deadline`:**
   - `src/types/notifications.ts` (dòng 115–131) và `NotificationFilters.tsx` (dòng 75–82) hiển thị nhãn thô `"Project"`, `"Deadline"` và không cho lọc theo 2 loại này.
6. **Không đồng bộ trạng thái "Đã đọc" giữa trang `/notifications` với chuông Header (và giữa nhiều thiết bị):**
   - `MarkNotificationReadCommandHandler` / `MarkAllNotificationsReadCommandHandler` không đẩy SignalR; `useNotifications.ts` không phát custom event cho `AppHeaderNotifications.tsx` → badge trên Header bị lệch tối đa 60 giây.
7. **Thông báo Deadline hiển thị tên Reporter/PM làm người gửi thay vì "Hệ thống":**
   - `DeadlineNotificationService.cs` (dòng 147, 252, 289) truyền `senderUserId = task.ReporterId` (hoặc `project.ManagerId`) khiến UI hiện tên cá nhân đó như thể họ vừa nhắn nhắc hạn.
8. **`TASK_CREATED` gửi cho toàn bộ thành viên dự án:**
   - `TaskChangeNotificationHandler.cs` (dòng 104–108) gửi `TASK_CREATED` cho mọi thành viên active chưa được assign → dự án lớn sẽ dễ bị nhiễu chuông.

### LOW (Thấp)
9. **Tên enum chưa Việt hóa trong nội dung thông báo:** `TASK_MOVED` (`(InProgress)`), `PROJECT_STATUS_CHANGED` (`Planning` → `Active`), `TASK_UPDATED`/`PROJECT_UPDATED` (`Priority` tiếng Anh).
10. **Enum thừa chưa sử dụng:** `NotificationType.Approval` không được dùng cho `TASK_APPROVED`/`TASK_REJECTED` (đang dùng `Task`); `System`, `Message` đang là DEAD code ở BE nhưng vẫn xuất hiện trong dropdown lọc ở FE.
11. **Thiếu nút/API Xóa thông báo** dù entity `NotificationRecipient.Delete()` đã có sẵn.
12. **`AppHeaderNotifications` bị bỏ lỡ đồng bộ danh sách khi reconnect** nếu dropdown đã từng mở trước đó (chỉ reload `unreadCount`).

---

## PHẦN 9: Phân loại Notification (CORE / OPTIONAL / ACTIVITY ONLY / UNNECESSARY)

| Nhóm | Danh sách Notification Code / Sự kiện | Lý do nghiệp vụ |
|---|---|---|
| **CORE** *(Bật mặc định, nên bảo vệ quan trọng)* | `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_MENTIONED`, Chat `@mention`, `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED` | Tác động trực tiếp đến trách nhiệm công việc, quyền truy cập dự án, yêu cầu phản hồi ngay hoặc rủi ro trễ hạn. |
| **OPTIONAL** *(Có giá trị, nên cho phép tùy chỉnh trong Settings)* | `TASK_COMMENTED`, `TASK_COMMENT_REPLIED`, `TASK_MOVED` *(đặc biệt khi chuyển sang `Review`)*, `TASK_UPDATED` *(đặc biệt khi đổi `DueDate`/`Priority`)*, `TASK_DELETED`, `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`, `TASK_IMPORTED` | Hữu ích để nắm bối cảnh nhưng tùy thói quen từng người/PM có muốn nhận chuông hay chỉ xem trên `/activities`. |
| **ACTIVITY ONLY** *(Giữ nguyên chỉ ghi ActivityLog, KHÔNG khôi phục Notification)* | Attachment (`Added`/`Deleted`), Checklist (`Changed`), Label (`Added`/`Removed`), Dependency (`Changed`), WorkLog (`Created`/`Deleted`), Restore từ Recycle Bin | Tần suất thao tác cao, giá trị thông báo tức thời thấp; trang `/activities` đã có phân quyền + badge đỏ mới để người dùng theo dõi khi cần. |
| **UNNECESSARY / Nên thu gọn** | - `TASK_CREATED` gửi broadcast cho toàn bộ member không liên quan trong dự án *(nên thu hẹp chỉ gửi PM nếu người tạo ≠ PM, hoặc bỏ hẳn vì người được giao đã nhận `TASK_ASSIGNED`)*<br>- `TASK_COMPLETED` (`IsApproved = false`) *(đã tắt, giữ nguyên tắt)*<br>- Enum `NotificationType.System`, `Message` trên dropdown lọc FE *(không có dữ liệu thực)* | Gây nhiễu chuông cho thành viên không phụ trách task hoặc là mã chết/trùng lặp. |

---

## PHẦN 10: Danh sách file cần sửa nếu triển khai cải thiện sau này

*(Chỉ liệt kê để duyệt trước, chưa thực hiện thay đổi nào)*

### Backend (`D:\EnterpriseTaskManagement`)
1. `EnterpriseTaskManagement.API/Controllers/NotificationChatController/NotificationsController.cs` & `EnterpriseTaskManagement.Application/Features/NotificationChat/Queries/GetSystemNotificationsQuery/GetSystemNotificationsQueryHandler.cs` — khóa `GET /api/notifications/system` chỉ cho Admin (`403` với non-Admin).
2. `EnterpriseTaskManagement.Infrastructure/Services/TaskNotificationRecipientResolver.cs` & `EnterpriseTaskManagement.Application/Handle/Project/Command/RemoveProjectMember/RemoveProjectMemberCommandHandler.cs` — lọc người nhận task theo `ProjectMembers (IsActive)` + `Project.ManagerId`, và hủy `TaskWatchers` khi gỡ thành viên khỏi dự án.
3. `EnterpriseTaskManagement.Application/Features/Chat/Commands/SendMessage/SendMessageCommandHandler.cs` — kiểm tra `NotificationSettingPolicy.IsInAppEnabled` (cờ `MentionNotificationEnabled`) và gắn `NotificationCode = "CHAT_MENTIONED"`.
4. `EnterpriseTaskManagement.Domain/Services/NotificationSettingPolicy.cs` — cân nhắc đưa `PROJECT_MEMBER_ADDED`/`PROJECT_MEMBER_REMOVED` vào nhóm bắt buộc hoặc tách rõ chính sách cho `PROJECT_DUE_SOON` và các nhóm Optional.
5. `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskChangeNotificationHandler.cs` — thu hẹp người nhận `TASK_CREATED` (nếu quyết định giảm ồn).
6. `EnterpriseTaskManagement.Application/Features/NotificationChat/Command/MarkNotificationReadCommand/MarkNotificationReadCommandHandler.cs` & `MarkAllNotificationsReadCommandHandler.cs` — (tùy chọn) đẩy sự kiện SignalR đồng bộ trạng thái đã đọc giữa các thiết bị/tab.

### Frontend (`D:\FeManagement`)
7. `src/types/notifications.ts` — bổ sung `projectId`, `boardId`, `notificationCode` vào `NotificationDto`; bổ sung metadata tiếng Việt + icon cho `Project`, `Deadline`.
8. `src/components/header/AppHeaderNotifications.tsx` & `src/views/NotificationPage/hooks/useNotifications.ts` — xử lý điều hướng khi click thông báo có `projectId` (về `/projects/:projectId` hoặc `/projects/:projectId/kanban?taskId=...`) và đồng bộ tức thì badge `unread` giữa `/notifications` và chuông Header qua custom event.
9. `src/views/NotificationPage/components/NotificationItem.tsx` & `src/views/NotificationPage/components/NotificationFilters.tsx` — thêm nút `"Xem dự án"` khi chỉ có `projectId`, cập nhật icon & dropdown lọc cho `Project` / `Deadline` (bỏ `Message`/`System` nếu không dùng).
