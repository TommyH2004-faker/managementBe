# Enterprise Notification Plan cho Project và Task

## 1. Mục tiêu

Chuẩn hóa notification cho hệ thống EPM theo các nguyên tắc:

- Database là nguồn dữ liệu chính; SignalR chỉ là realtime delivery.
- Mỗi notification phải có event code ổn định, recipient xác định được và deep-link an toàn.
- Không gửi cho actor, không gửi trùng, không gửi ra ngoài project scope.
- Không mất notification khi transaction thành công nhưng process hoặc SignalR lỗi.
- Không làm hỏng thao tác chính nếu realtime notification thất bại.
- Hỗ trợ audit, retry, idempotency, preference, retention và observability.

Phạm vi gồm:

- Project notification.
- Task notification.
- Comment, mention và reply comment.
- Notification center và SignalR.

---

## 2. Hiện trạng đã xác nhận

### 2.1 Hạ tầng hiện có

| Thành phần | Hiện trạng | Vị trí |
|---|---|---|
| Notification entity | Có title, content, type, priority, status, task/project/board reference | `Domain/Entities/Notification/Notification.cs` |
| Recipient | Có UserId, read/unread, archive, delete | `Domain/Entities/Notification/NotificationRecipient.cs` |
| Persistence service | Lưu DB trước, sau đó push SignalR | `Infrastructure/Services/NotificationService.cs` |
| Notification API | List, unread count, mark one read, mark all read | `API/Controllers/NotificationChatController/NotificationsController.cs` |
| Realtime | Có `NotificationReceived` | `API/Hubs/NotificationNotifier.cs` |
| Task metadata | Có TaskId, ProjectId, BoardId, NotificationCode | `Application/DTOs/NotificationItem.cs` |
| Comment reply | Có ParentCommentId và event reply | `Application/HandlerEvents/Tasks/TaskCommentEvent/` |
| Migration | Đã có metadata notification và FK reply comment | `Infrastructure/Migrations/` |

### 2.2 Event hiện có

| Code | Event | Recipient hiện tại |
|---|---|---|
| `TASK_CREATED` | Tạo task | Assignee |
| `TASK_ASSIGNED` | Thêm/khôi phục assignee | Assignee mới |
| `TASK_MOVED` | Đổi column/status | Reporter, assignee |
| `TASK_UPDATED` | Sửa thông tin task | Recipient do resolver xác định |
| `TASK_PRIORITY_CHANGED` | Đổi priority | Recipient do resolver xác định |
| `TASK_DUE_DATE_CHANGED` | Đổi due date | Recipient do resolver xác định |
| `TASK_DELETED` | Xóa task | Recipient snapshot trước khi xóa |
| `TASK_ATTACHMENT_ADDED` | Thêm file | Recipient do resolver xác định |
| `TASK_ATTACHMENT_DELETED` | Xóa file | Recipient do resolver xác định |
| `TASK_CHECKLIST_CHANGED` | Checklist thay đổi | Recipient do resolver xác định |
| `TASK_LABEL_ADDED` | Gắn label | Recipient do resolver xác định |
| `TASK_LABEL_REMOVED` | Gỡ label | Recipient do resolver xác định |
| `TASK_COMMENTED` | Comment mới | Reporter, assignee |
| `TASK_MENTIONED` | Mention | Người được mention |
| `TASK_COMMENT_REPLIED` | Reply comment | **Chỉ tác giả comment cha** |

### 2.3 Điểm đã đúng

- Actor bị loại khỏi recipient trong `NotificationService`.
- Recipient được distinct.
- Reply comment hiện chỉ gửi tới tác giả comment cha.
- Mention được tách thành notification riêng.
- Notification được lưu trước khi push SignalR.
- DTO đã có metadata để frontend điều hướng.
- Comment reply dùng `ParentCommentId` nullable và FK self-reference.

---

## 3. Khoảng thiếu so với chuẩn enterprise

### 3.1 Reliability và transaction

Hiện event được publish sau `SaveChanges`, nhưng notification creation vẫn chạy trong request và chưa có Outbox đầy đủ.

Cần bổ sung:

- Outbox message cho task/project domain events.
- Event ID duy nhất.
- Correlation ID cho một thao tác request.
- Idempotency key cho notification.
- Worker retry với exponential backoff.
- Dead-letter/error state sau số lần retry tối đa.
- Không publish event trước khi transaction commit.

### 3.2 Recipient và security

Recipient hiện chưa được chuẩn hóa thành một policy dùng chung cho toàn bộ event.

Cần xác định rõ:

- Reporter.
- Assignee hiện tại.
- Assignee vừa bị gỡ.
- Project Manager.
- Watcher.
- Người được mention.
- Tác giả comment cha.
- Người tham gia thread reply.

Mọi recipient phải:

- Là user active.
- Đúng project scope tại thời điểm phát sinh event.
- Không bị soft-delete hoặc bị loại khỏi project theo policy hiện tại.
- Không nhận dữ liệu project/task mà họ không còn quyền xem.

Không dùng lẫn `EmployeeId` và `UserId`. Các event application phải thống nhất actor/recipient là `UserId`; chỉ resolver mới chuyển EmployeeProfileId sang UserId.

### 3.3 Event còn thiếu

| Event cần bổ sung | Mục đích |
|---|---|
| `TASK_UNASSIGNED` | Thông báo người vừa bị gỡ khỏi task |
| `TASK_COMPLETED` | Phân biệt task hoàn thành với move thông thường |
| `TASK_OVERDUE` | Thông báo task đã quá hạn |
| `TASK_DUE_SOON` | Thông báo trước hạn |
| `TASK_RESTORED` | Thông báo task được khôi phục |
| `PROJECT_MEMBER_ADDED` | Thành viên được thêm vào project |
| `PROJECT_MEMBER_REMOVED` | Thành viên bị gỡ khỏi project |
| `PROJECT_STATUS_CHANGED` | Planning/Active/OnHold/Completed/Cancelled/Reopen |
| `PROJECT_MANAGER_CHANGED` | Đổi quản lý project |
| `PROJECT_DEADLINE_CHANGED` | Đổi hạn project |
| `PROJECT_INVITATION` | Mời user vào project |

### 3.4 Chống spam

Cần tránh tạo nhiều notification cho một request:

- Một lần update task chỉ tạo một notification aggregate.
- Priority/due date/title thay đổi trong cùng command phải gộp.
- Checklist/label/attachment thay đổi nhanh có thể debounce theo task.
- Không gửi notification comment chung cho reply; reply dùng `TASK_COMMENT_REPLIED`.
- Mention và reply cùng một user phải chỉ nhận một notification ưu tiên cao.
- Có thể nhóm notification trong 30–120 giây theo `ProjectId + TaskId + NotificationCode + RecipientId`.

### 3.5 User preferences và retention

Cần bổ sung:

- Tắt notification theo project.
- Tắt theo notification code.
- Tắt realtime nhưng vẫn lưu DB.
- Email digest tùy chọn.
- Retention policy.
- Archive/delete notification cá nhân.
- Dọn notification cũ bằng background job.

### 3.6 API và frontend contract

`NotificationItem` cần duy trì các trường:

```json
{
  "id": "uuid",
  "type": "Comment",
  "title": "Có người trả lời trong chuỗi bình luận",
  "content": "Có phản hồi mới...",
  "taskId": "uuid",
  "projectId": "uuid",
  "boardId": "uuid",
  "notificationCode": "TASK_COMMENT_REPLIED",
  "senderId": "uuid",
  "senderName": "Nguyễn Văn A",
  "createdAt": "2026-11-04T14:00:00Z",
  "isRead": false
}
```

Nên bổ sung:

- `entityType`.
- `entityId`.
- `deepLink`.
- `metadata` JSON có schema version.
- `groupKey`.
- `isArchived`.

---

## 4. Kiến trúc mục tiêu

```text
Command Handler
    |
    | thay đổi domain + audit/activity
    v
ApplicationDbContext transaction
    |
    | commit thành công
    v
OutboxMessage
    |
    v
Notification Worker
    |
    +--> Recipient Policy
    +--> Preference Policy
    +--> Idempotency check
    +--> NotificationRepository
    +--> SignalR notifier
    +--> Retry / Dead-letter
```

### Quy tắc layer

- Domain chỉ chứa entity, value object, domain rule.
- Application chứa event contract, recipient policy interface và orchestration interface.
- Infrastructure chứa EF repository, Outbox worker, SignalR implementation.
- API chỉ expose endpoint và authorize.
- Không để handler tự format recipient hoặc tự truy vấn nhiều bảng lặp lại.

---

## 5. Event contract chuẩn

Mọi task/project event nên có:

```text
EventId
CorrelationId
OccurredAtUtc
ActorUserId
ProjectId
TaskId (nullable)
BoardId (nullable)
NotificationCode
ChangedFields
OldValues
NewValues
```

Không lưu câu tiếng Việt cố định làm dữ liệu nghiệp vụ. Lưu:

- `NotificationCode`.
- Resource IDs.
- Metadata có version.

Frontend hoặc notification template service chịu trách nhiệm render ngôn ngữ.

---

## 6. Recipient policy chuẩn

### 6.1 Task

| Event | Recipient |
|---|---|
| Task created | Assignee |
| Task assigned | Assignee mới |
| Task unassigned | Người vừa bị gỡ |
| Task updated | Assignee, Reporter; Manager chỉ với event quan trọng |
| Task moved | Assignee, Reporter |
| Task completed | Assignee, Reporter, Manager |
| Due soon/overdue | Assignee, Reporter, Manager |
| Comment | Assignee, Reporter |
| Mention | Người được mention |
| Reply | Tác giả comment cha |
| Delete | Snapshot assignee, Reporter, Manager trước khi xóa |

### 6.2 Project

| Event | Recipient |
|---|---|
| Member added | Thành viên mới |
| Member removed | Thành viên bị gỡ |
| Manager changed | Manager cũ và mới |
| Status changed | Manager, active members theo policy |
| Deadline changed | Manager và member liên quan |
| Invitation | Người được mời |

Mọi bảng recipient phải loại actor và distinct.

---

## 7. API mục tiêu

Các API hiện có cần giữ tương thích:

```text
GET  /api/notifications
GET  /api/notifications/unread-count
POST /api/notifications/{id}/read
POST /api/notifications/read-all
```

Nên bổ sung:

```text
GET    /api/notifications?projectId={projectId}
GET    /api/notifications?taskId={taskId}
GET    /api/projects/{projectId}/notifications
POST   /api/notifications/{id}/archive
DELETE /api/notifications/{id}
GET    /api/notification-settings
PUT    /api/notification-settings
```

Yêu cầu:

- Tất cả query lọc theo current user.
- Filter project/task phải đi qua project access policy.
- Notification của user khác luôn trả `404` hoặc `403` theo convention API.
- Deep link phải kiểm tra quyền khi click, không chỉ dựa vào link đã lưu.

---

## 8. SignalR chuẩn enterprise

- Hub yêu cầu JWT authentication.
- Không broadcast toàn hub.
- Gửi theo `UserId` hoặc group `user:{UserId}`.
- Reconnect phải gọi lại unread count và load delta notification.
- SignalR failure không rollback database notification.
- Có log correlation ID và recipient user ID.
- Không đưa content nhạy cảm vào log.

---

## 9. Background jobs

### 9.1 Deadline job

Chạy định kỳ để phát:

- `TASK_DUE_SOON`: trước hạn theo timezone/project policy.
- `TASK_OVERDUE`: sau khi quá hạn.

Phải có unique key:

```text
TaskId + NotificationCode + DueDate
```

để job chạy lặp không gửi trùng.

### 9.2 Outbox worker

Trạng thái đề xuất:

```text
Pending
Processing
Processed
Failed
DeadLetter
```

Có:

- `AttemptCount`.
- `NextAttemptAt`.
- `LastError`.
- `ProcessedAt`.
- Lock/lease để tránh hai worker xử lý cùng message.

---

## 10. Test plan bắt buộc

### 10.1 Recipient unit tests

| # | Test |
|---|---|
| 1 | Actor là assignee và reporter vẫn không nhận |
| 2 | Duplicate assignee chỉ nhận một |
| 3 | User inactive không nhận |
| 4 | User ngoài project không nhận |
| 5 | Người bị unassign vẫn nhận `TASK_UNASSIGNED` |
| 6 | Reply chỉ gửi cho tác giả comment cha |
| 7 | Mention không tạo duplicate comment notification |
| 8 | Manager chỉ nhận event theo policy |
| 9 | Project soft-deleted không phát event mới |
| 10 | User bị gỡ khỏi project không nhận event mới |

### 10.2 Integration tests

| # | Test |
|---|---|
| 1 | Task transaction rollback thì không có notification |
| 2 | Commit thành công thì outbox được tạo |
| 3 | Worker xử lý outbox tạo notification và recipient |
| 4 | Worker retry không tạo duplicate |
| 5 | SignalR lỗi nhưng notification DB vẫn tồn tại |
| 6 | Mark read chỉ ảnh hưởng recipient hiện tại |
| 7 | Unread count đúng theo user |
| 8 | Project/task filter không lộ dữ liệu ngoài scope |
| 9 | Deadline job idempotent |
| 10 | Notification retention không xóa notification chưa đọc nếu policy cấm |

### 10.3 API/contract tests

- Kiểm tra camelCase JSON.
- Kiểm tra nullable `taskId`, `projectId`, `boardId`.
- Kiểm tra `NotificationCode`.
- Kiểm tra deep-link metadata.
- Kiểm tra 401/403/404.
- Kiểm tra pagination maximum.

---

## 11. Thứ tự triển khai

### Phase 1 — Chuẩn hóa event và recipient

- Tạo enum/code registry.
- Tạo event base contract.
- Tạo `ITaskNotificationRecipientResolver` và `IProjectNotificationRecipientResolver`.
- Chuẩn hóa UserId/EmployeeId.
- Bổ sung `TASK_UNASSIGNED`, `TASK_COMPLETED`.

### Phase 2 — Reliability

- Tạo Outbox entity/configuration/repository.
- Ghi outbox trong cùng transaction với task/project.
- Worker xử lý outbox.
- Retry, idempotency, dead-letter.

### Phase 3 — Deadline và project events

- Deadline scheduler.
- Project member/status/manager/deadline events.
- Project scope verification.

### Phase 4 — Chống spam

- Aggregate changed fields.
- Group/debounce notification.
- Manager notification policy.

### Phase 5 — API/frontend

- Filter theo project/task.
- Archive/delete.
- Preference API.
- Deep-link.
- Reconnect sync unread/delta.

### Phase 6 — Test và vận hành

- Unit/integration/contract tests.
- Structured logging.
- Metrics:
  - created.
  - delivered.
  - failed.
  - retried.
  - duplicate prevented.
  - unread count latency.

---

## 12. Acceptance criteria

Hạng mục chỉ được coi là hoàn thành khi:

- Mỗi event có code, actor, resource ID và correlation ID.
- Recipient policy có test tự động.
- Không có notification ngoài project scope.
- Transaction rollback không sinh notification.
- Retry không sinh duplicate.
- SignalR lỗi không làm thất bại thao tác task/project.
- Reply chỉ thông báo cho người được reply.
- Deadline notification idempotent.
- API list/unread/read hoạt động theo current user.
- Migration được tạo và review trước khi chạy.
- Build, test và migration check đều thành công.

---

## 13. Quy tắc triển khai cho các giai đoạn tiếp theo

- Mỗi giai đoạn chỉ sửa đúng phạm vi được duyệt.
- Không sửa migration đã chạy; tạo migration mới.
- Không chạy database update nếu chưa được duyệt riêng.
- Không thay đổi response cũ nếu chưa có version/compatibility plan.
- Sau mỗi phase chạy:

```powershell
dotnet build .\EnterpriseTaskManagement.sln --no-restore
dotnet test .\EnterpriseTaskManagement.sln --no-build
dotnet ef migrations has-pending-model-changes `
  --project .\EnterpriseTaskManagement.Infrastructure\EnterpriseTaskManagement.Infrastructure.csproj `
  --startup-project .\EnterpriseTaskManagement.API\EnterpriseTaskManagement.API.csproj
```

- Báo cáo phải nêu:
  - File đã sửa.
  - Event/recipient đã thay đổi.
  - Migration đã tạo nhưng chưa chạy hoặc đã chạy.
  - Kết quả build/test thật.
  - Known limitations và bước tiếp theo.

