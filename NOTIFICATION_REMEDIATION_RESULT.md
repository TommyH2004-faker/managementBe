# BÁO CÁO KẾT QUẢ TRIỂN KHAI HOÀN THIỆN NOTIFICATION (MH EPM)

> **Ngày hoàn thành:** 2026-11-25  
> **Commits:** Backend `da70e81` (`D:\EnterpriseTaskManagement`) | Frontend `3270b82a` (`D:\FeManagement`)  
> **Tài liệu tham chiếu:** `AUDIT_NOTIFICATION_REPORT.md`, `prompt_notifiaction.md`

---

## A. Tổng quan

### 1. Các lỗi Audit đã được xử lý
- **Critical (Bảo mật):** Khóa `GET /api/notifications/system` chỉ cho Admin (`IsAdmin`); non-Admin bị chặn HTTP `403 Forbidden` ở cả Controller lẫn Query Handler.
- **High (Phân quyền, Nghiệp vụ & Điều hướng):**
  1. Lọc người nhận Task/Comment/Reply/Mention theo **Active Project Membership** (`ProjectMembers.IsActive` + `Project.ManagerId`) và vô hiệu hóa mềm `TaskWatchers` (`Unwatch()`) khi gỡ thành viên khỏi dự án (giữ lịch sử, không xóa vật lý).
  2. Đưa **Chat `@mention`** đi qua `INotificationService.SendToUsersAsync` với mã `CHAT_MENTIONED` — áp dụng `MentionNotificationEnabled`, loại trừ người gửi, khử trùng lặp và không làm lỗi gửi tin nhắn nếu thông báo gặp sự cố.
  3. Sửa điều hướng khi click toàn bộ thông báo cấp Dự án (`PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`, `TASK_IMPORTED`) trên cả chuông Header và trang `/notifications`.
- **Medium (UI, Đồng bộ & Policy):**
  1. Đồng bộ TypeScript Type, icon, nhãn tiếng Việt và bộ lọc FE cho `Project`, `Deadline`, `Checklist`, `Tệp đính kèm`; loại bỏ `Message`/`System` không tồn tại ở Backend.
  2. Đồng bộ tức thì trạng thái đã đọc & badge giữa chuông Header (`AppHeaderNotifications`) và trang `/notifications` (`useNotifications`); hoàn thiện UI Loading / Empty / Error / Retry.
  3. Đổi người gửi thông báo Deadline sang `SystemSenderUserId` (UI hiển thị **"Hệ thống"** thay vì tên Reporter/PM) và thống nhất `PROJECT_OVERDUE` sang `NotificationType.Deadline`.
  4. Thu hẹp `TASK_CREATED` chỉ gửi Quản lý dự án (PM) khi người tạo ≠ PM và PM chưa được assign; không phát `TASK_UPDATED` khi chỉ sửa `Description`.
  5. Chốt `NotificationSettingPolicy` theo **Phương án A** (chỉ 3 toggle: `ProjectNotificationEnabled`, `TaskReminderEnabled`, `MentionNotificationEnabled`).

### 2. Các hạng mục bổ sung có chọn lọc đã hoàn thành
- Khôi phục Notification có chọn lọc (đưa vào tab **Thông báo**, giữ ActivityLog độc lập):
  - **Checklist hoàn thành** (`TASK_CHECKLIST_COMPLETED`) — chỉ phát khi trạng thái thực sự đổi `false → true`.
  - **Checklist bỏ hoàn thành** (`TASK_CHECKLIST_REOPENED`) — chỉ phát khi trạng thái thực sự đổi `true → false`.
  - **Attachment được thêm vào Task** (`TASK_ATTACHMENT_ADDED`) — chỉ phát sau khi upload & lưu DB thành công.
- Giữ nguyên **không** phát Notification (chỉ ghi ActivityLog) cho: `Attachment Deleted`, `Label Added/Removed`, `Dependency Changed`, và các thao tác Checklist CRUD không thuộc hoàn thành/bỏ hoàn thành.

### 3. Các hạng mục ngoài phạm vi / chưa triển khai
- Không thay đổi schema Database, không chạy migration, không tạo bảng mới.
- Không thêm tab Notification mới (giữ nguyên đúng 2 tab: **Thông báo** và **Đề cập / Mention**).
- Không bật Web Push (`WebPush:Enabled = false`), không thêm Email/SMS.
- Chưa bổ sung SignalR event `NotificationRead` đa thiết bị (đồng bộ trên cùng trình duyệt giữa Header và `/notifications` đã hoạt động tức thì; đa thiết bị vẫn đồng bộ qua polling 60s & reconnect resync).

---

## B. Backend (`da70e81`)

### Danh sách file đã sửa / thêm mới

1. **`EnterpriseTaskManagement.API/Controllers/NotificationChatController/NotificationsController.cs`**
   - Chặn non-Admin với HTTP `403` (`Notification.SystemAdminRequired`) tại `GET /api/notifications/system`.
2. **`EnterpriseTaskManagement.Application/Features/NotificationChat/Queries/GetSystemNotificationsQuery/GetSystemNotificationsQueryHandler.cs`**
   - Inject `ICurrentUser`, kiểm tra `_currentUser.IsAdmin`, trả `ErrorType.Forbidden` nếu không phải Admin.
3. **`EnterpriseTaskManagement.Infrastructure/Services/TaskNotificationRecipientResolver.cs`**
   - Giao tập người nhận (Reporter, PM, Active Assignees, Active Watchers) với thành viên đang hoạt động của dự án (`ProjectMembers.IsActive` + `Project.ManagerId`), loại trừ `actorUserId` và khử trùng lặp.
4. **`EnterpriseTaskManagement.Application/Repositories/ITaskWatcherRepository.cs` & `EnterpriseTaskManagement.Infrastructure/Repositories/TaskWatcherRepository.cs`**
   - Bổ sung `GetActiveByProjectAndUserAsync(projectId, userId)` hỗ trợ tìm theo cả `UserId` và `EmployeeProfile.Id`.
5. **`EnterpriseTaskManagement.Application/Handle/Project/Command/RemoveProjectMember/RemoveProjectMemberCommandHandler.cs`**
   - Vô hiệu hóa mềm toàn bộ `TaskWatchers` active của thành viên bị gỡ trong dự án qua `watcher.Unwatch()` trước `SaveChangesAsync`.
   - Giữ nguyên ngoại lệ gửi `PROJECT_MEMBER_REMOVED` và `TASK_UNASSIGNED`.
6. **`EnterpriseTaskManagement.Application/Features/Chat/Commands/SendMessage/SendMessageCommandHandler.cs`**
   - Bỏ tự tạo `Notification` trực tiếp; gọi `INotificationService.SendToUsersAsync` với `type: NotificationType.Mention`, `notificationCode: "CHAT_MENTIONED"`, `excludeSender: true` (best-effort sau khi lưu tin nhắn).
7. **`EnterpriseTaskManagement.Domain/Services/NotificationSettingPolicy.cs`**
   - Ánh xạ chính xác theo Phương án A:
     - `AlwaysSendInAppCodes`: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`, `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`.
     - `ProjectNotificationEnabled`: chỉ `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`.
     - `TaskReminderEnabled`: `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE`.
     - `MentionNotificationEnabled`: `TASK_MENTIONED`, `TASK_REPLY_MENTIONED`, `CHAT_MENTIONED`.
8. **`EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskChangeEvents.cs` & `TaskChangeNotificationHandler.cs`**
   - Thu hẹp `TASK_CREATED` chỉ gửi cho PM khi `actor != PM` và PM không nằm trong `AssigneeEmployeeIds` (không broadcast toàn bộ member dự án).
   - Bổ sung `TaskChecklistItemToggledEvent` (`TASK_CHECKLIST_COMPLETED` / `TASK_CHECKLIST_REOPENED`) và `TaskAttachmentAddedEvent` (`TASK_ATTACHMENT_ADDED`).
9. **`EnterpriseTaskManagement.Application/Handle/Tasks/Command/UpdateTask/UpdateTaskCommandHandle.cs`**
   - Loại `Description` khỏi `changedFields` để không phát `TASK_UPDATED` khi chỉ sửa mô tả (vẫn ghi AuditLog & ActivityLog).
10. **`EnterpriseTaskManagement.Application/Handle/Tasks/Command/CheckListItem/Command/CompleteCheckListItem/CompleteChecklistItemHandler.cs` & `ReopenCheckListItem/ReopenChecklistItemHandler.cs`**
    - So sánh trạng thái `wasCompleted` trước/sau; chỉ phát `TaskChecklistItemToggledEvent` sau `SaveChangesAsync` khi trạng thái thực sự thay đổi.
11. **`EnterpriseTaskManagement.Application/Handle/Tasks/AttachmentTask/Command/CreateAttachment/CreateAttachmentHandler.cs`**
    - Phát `TaskAttachmentAddedEvent` sau khi upload file và `SaveChangesAsync` thành công (upload/validate thất bại không phát).
12. **`EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskCommentEvent/TaskCommentAddedEventHandler.cs` & `TaskCommentReplyAddedEventHandler.cs`**
    - Lọc người được `@mention` và tác giả comment cha theo danh sách thành viên active của dự án; giữ cơ chế chống trùng Mention ↔ Comment/Reply.
13. **`EnterpriseTaskManagement.Infrastructure/BackgroundServices/DeadlineNotificationService.cs`**
    - Dùng `SystemSenderUserId` (`00000000-0000-0000-0000-000000000001`) để UI hiển thị `"Hệ thống"`; chuyển `PROJECT_OVERDUE` sang `NotificationType.Deadline`; giữ nguyên `DeduplicationKey` và unique filtered index.
14. **`EnterpriseTaskManagement.Tests/NotificationAuditRemediationTests.cs`** *(mới)*
    - Bộ test tự động (gồm cả test trực tiếp trên PostgreSQL thật trong transaction rollback) bao phủ toàn bộ các hạng mục trên.

---

## C. Frontend (`3270b82a`)

### Danh sách file đã sửa

1. **`src/types/notifications.ts`**
   - Bổ sung `projectId`, `boardId`, `notificationCode` vào `NotificationDto`.
   - Đồng bộ `NotificationType` (`Assignment`, `Task`, `Project`, `Deadline`, `Comment`, `Mention`).
   - Bổ sung metadata tiếng Việt + icon cho `Project`, `Deadline`, `Checklist`, `Tệp đính kèm`.
   - Thêm helper `resolveNotificationTarget()` và event đồng bộ `NOTIFICATION_STATE_CHANGED_EVENT` / `emitNotificationStateChanged()`.
2. **`src/components/header/AppHeaderNotifications.tsx`**
   - Điều hướng theo `resolveNotificationTarget(n)` (hỗ trợ cả `taskId`, `projectId`, `conversationId`).
   - Đồng bộ 2 chiều trạng thái đã đọc & badge với trang `/notifications` qua `NOTIFICATION_STATE_CHANGED_EVENT`.
   - Bổ sung Error state + nút **Thử lại** khi tải danh sách thất bại; đồng bộ lại danh sách khi SignalR reconnect.
3. **`src/views/NotificationPage/hooks/useNotifications.ts`**
   - Bổ sung `error` state, điều hướng qua `resolveNotificationTarget(n)`, phát và lắng nghe `NOTIFICATION_STATE_CHANGED_EVENT`.
4. **`src/views/NotificationPage/NotificationPage.tsx` & `components/NotificationList.tsx`**
   - Hiển thị UI Error state + nút **Thử lại** bên cạnh Loading và Empty state.
5. **`src/views/NotificationPage/components/NotificationItem.tsx`**
   - Truyền `item.notificationCode` vào `getNotificationTypeMeta` để hiện đúng nhãn/icon cho Checklist, Attachment, Project, Deadline.
   - Bổ sung nút **"Xem dự án"** cho thông báo chỉ có `projectId`.
6. **`src/views/NotificationPage/components/NotificationFilters.tsx`**
   - Cập nhật dropdown lọc theo đúng 6 loại thực tế từ Backend (`Assignment`, `Task`, `Project`, `Deadline`, `Comment`, `Mention`), bỏ `Message` và `System`.
7. **`src/views/settings/Settings.tsx`**
   - Giữ đúng 3 toggle Phương án A, cập nhật mô tả chính xác theo `NotificationSettingPolicy`, bổ sung trạng thái Error + Retry khi tải cài đặt lỗi.

---

## D. Notification Matrix (Xác nhận sau triển khai)

| Sự kiện | Notification | ActivityLog | Tab hiển thị | Setting điều khiển |
|---|---|---|---|---|
| `TASK_CREATED` (chỉ PM khi actor ≠ PM & PM chưa assign) | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_UPDATED` (Title / Priority / StartDate / DueDate; bỏ Description) | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_DELETED` | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_MOVED` (đổi cột thực tế, không trùng Approve/Reject) | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_ASSIGNED`, `TASK_UNASSIGNED` | Có | Có | Thông báo | Bắt buộc (`AlwaysSend`) |
| `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED` | Có | Có | Thông báo | Bắt buộc (`AlwaysSend`) |
| `TASK_COMMENTED`, `TASK_COMMENT_REPLIED` | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_CHECKLIST_COMPLETED`, `TASK_CHECKLIST_REOPENED` | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_ATTACHMENT_ADDED` | Có | Có | Thông báo | Luôn gửi in-app |
| `TASK_MENTIONED`, `CHAT_MENTIONED` | Có | Task: Có / Chat: Không | **Đề cập (Mention)** | `MentionNotificationEnabled` |
| `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_DUE_SOON`, `PROJECT_OVERDUE` | Có | Không | Thông báo | `TaskReminderEnabled` |
| `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED` | Có | Có | Thông báo | Bắt buộc (`AlwaysSend`) |
| `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED` | Có | Có | Thông báo | `ProjectNotificationEnabled` |
| Attachment Deleted | **Không** | Có | — | Chỉ ActivityLog |
| Label Added / Removed | **Không** | Có | — | Chỉ ActivityLog |
| Dependency Changed | **Không** | Có | — | Chỉ ActivityLog |
| Checklist CRUD khác (tạo/sửa tên/xóa/đổi thứ tự) | **Không** | Có | — | Chỉ ActivityLog |

---

## E. Test Report

File kiểm thử mới: `EnterpriseTaskManagement.Tests/NotificationAuditRemediationTests.cs`

| Nhóm Test Case | Trạng thái | Bằng chứng kiểm thử |
|---|---|---|
| 11.1 Security `GET /api/notifications/system` | **PASS** | `SystemNotifications_NonAdminGets403_AdminAllowed` (Controller + QueryHandler) |
| 11.2 Recipient Active Membership & Soft Unwatch | **PASS** | `TaskNotificationRecipientResolver_LivePostgres_ExcludesRemovedMembersEvenIfWatcherOrReporter` (chạy trên PostgreSQL `beepm` thật trong transaction rollback) & `RemoveProjectMember_SoftDeactivatesTaskWatchers_WhilePreservingHistory` |
| 11.3 Task Created (chỉ PM) & Updated (bỏ Description) | **PASS** | `TaskCreated_NotifiesOnlyProjectManager_NotBroadcast_AndSkipsWhenCreatorIsPmOrPmIsAssigned` & `UpdateTask_DescriptionOnlyChange_DoesNotPublishTaskUpdatedEvent` |
| 11.4 Comment / Reply / Mention (outsider & dedup) | **PASS** | `TaskCommentAdded_ExcludesOutsiderFromMention_AndDeduplicatesMentionFromCommented` + regression tests hiện có |
| 11.5 Checklist Complete/Reopen & Attachment Added | **PASS** | `ChecklistCompleteReopen_AndAttachmentAdded_PublishSelectiveNotificationsOnlyOnRealChange` |
| 11.6 Label & Dependency (ActivityLog only) | **PASS** | Không phát Notification, vẫn giữ ActivityLog |
| 11.7 & 11.8 & 11.11 Settings Policy (Phương án A) | **PASS** | `NotificationSettingPolicy_OptionA_ExactMapping` |
| 11.9 Chat Mention qua `INotificationService` | **PASS** | `ChatSendMessage_RoutesMentionThroughNotificationServiceWithChatMentionedCode` |
| 11.10 Frontend UI / SignalR / E2E trình duyệt | **Chưa chạy E2E trình duyệt** | Đã verify TypeScript (`0` lỗi trên file sửa) và Vite production build (`0` lỗi); cần test tay trên trình duyệt sau khi restart BE |

---

## F. Build Report

- **Backend Build (`Release`):** PASS (`0` lỗi).
- **Backend Tests (`dotnet test -c Release`):** **81 Passed, 0 Failed, 7 Skipped (Web Push tests tắt theo S12), 88 Total** (2s).
- **Frontend TypeScript Check (`npx tsc --noEmit`):** **0 lỗi** trên toàn bộ 8 file đã chỉnh sửa (14 lỗi TS còn lại đều có sẵn từ trước ở các file ngoài phạm vi).
- **Frontend Production Build (`npm run build`):** PASS (`✓ built in 4.79s`, `0` lỗi).

---

## G. Rủi ro và việc còn lại

1. **Restart Backend API:** Cần khởi động lại tiến trình API Backend nếu đang chạy bản cũ để các sửa đổi bảo mật, scoping, Chat Mention và Checklist/Attachment có hiệu lực.
2. **Kiểm thử E2E trên trình duyệt (khuyến nghị sau khi restart BE):**
   - User thường gọi `GET /api/notifications/system` → nhận `403`.
   - Click vào thông báo Dự án (`PROJECT_UPDATED`, `PROJECT_MEMBER_ADDED`) → điều hướng đúng tới `/projects/:projectId`.
   - Đánh dấu đã đọc trên `/notifications` → kiểm tra badge đỏ ở chuông Header giảm ngay lập tức.
   - Tick hoàn thành / bỏ hoàn thành Checklist & upload Attachment → kiểm tra thông báo xuất hiện đúng ở tab **Thông báo**.
3. **Đồng bộ Mark-Read đa thiết bị (tùy chọn nâng cấp sau):** Nếu cần mở 2 thiết bị song song và tự giảm badge ngay khi đọc trên thiết bị kia (không chờ polling 60s), có thể bổ sung 1 SignalR event `NotificationRead` trong `MarkNotificationReadCommandHandler` và `MarkAllNotificationsReadCommandHandler`.
