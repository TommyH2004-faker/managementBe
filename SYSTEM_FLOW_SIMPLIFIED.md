# Tài liệu Luồng Hệ thống Hiện trạng (Sau Đơn giản hóa)

> **Nguyên tắc biên soạn:** Chỉ mô tả đúng hành vi đang tồn tại trong mã nguồn hiện hành sau đợt đơn giản hóa (`simplify-1` → `simplify-4`). Mọi quy tắc đều dẫn chứng trực tiếp **file + hàm + dòng**.

## Mục lục
1. [Vòng đời Dự án & Bảng Trạng thái × Thao tác](#1-vòng-đời-dự-án--bảng-trạng-thái--thao-tác)
2. [Ma trận Phân quyền (Hệ thống, Dự án, Task)](#2-ma-trận-phân-quyền-hệ-thống-dự-án-task)
3. [Trình tự Validate các luồng Task cốt lõi](#3-trình-tự-validate-các-luồng-task-cốt-lõi)
4. [Ma trận Thông báo đầy đủ](#4-ma-trận-thông-báo-đầy-đủ)
5. [Bảng Mã lỗi hiện hành](#5-bảng-mã-lỗi-hiện-hành)
6. [Sơ đồ trạng thái (State Diagrams)](#6-sơ-đồ-trạng-thái-state-diagrams)
7. [Luồng Lịch công việc (Calendar View)](#7-luồng-lịch-công-việc-calendar-view)
8. [Vấn đề còn lại](#8-vấn-đề-còn-lại)

---

## 1. Vòng đời Dự án & Bảng Trạng thái × Thao tác

Điểm kiểm tra tập trung duy nhất: `EnterpriseTaskManagement.Domain/Services/ProjectGuard.cs` (`ProjectGuard.EnsureAllowed` dòng 22–95, `ProjectGuard.GetWarnings` dòng 100–122) và `EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs` (`Handle` dòng 44–148).

### 1.1. Bảng Trạng thái Dự án × Thao tác (`ProjectGuard.EnsureAllowed`)

| Trạng thái dự án | `CreateOrImportTask` | `ModifyTask` | `MoveTask` | `ManageMembers` | `UpdateProject` | Ghi chú / Cảnh báo |
|---|---|---|---|---|---|---|
| **`Planning`** | Cho phép (Thành viên/PM/Admin) | Cho phép (theo `TaskFieldAuthorization`) | Cho phép (Thành viên/PM/Admin) | Cho phép (PM/Admin) | Chỉ PM/Admin (`Project.UpdateForbidden` nếu Member) | Khởi tạo từ `Project.Create` (`Project.cs:140`). |
| **`Active` (còn hạn)** | Cho phép | Cho phép | Cho phép | Cho phép (PM/Admin) | Chỉ PM/Admin (`Project.UpdateForbidden`) | Trạng thái vận hành chính. |
| **`Active` (quá `EndDate`)** | **Cho phép + Cảnh báo** (`ProjectGuard.GetWarnings:110-119`, `TaskScheduleValidator.cs:60-78`) | Cho phép | Cho phép | Cho phép (PM/Admin; đổi PM chỉ Admin) | Chỉ PM/Admin (có thể gia hạn `EndDate`) | Không chặn `Task.ProjectExpired`. Đặt `DueDate >= hôm nay` (dù vượt `Project.EndDate`) được phép kèm cảnh báo vàng; `DueDate < hôm nay` vẫn chặn `Task.DueDateInPast`. |
| **`OnHold`** | **Chặn** (`Project.OnHoldBlocked`) | **Chặn** (`Project.OnHoldBlocked`) | **Chặn** (`Project.OnHoldBlocked`) | Chỉ PM/Admin (`Project.OnHoldManagerRequired`) | Chỉ PM/Admin (`Project.OnHoldManagerRequired`) | Khóa thao tác task; PM/Admin vẫn quản trị thành viên và cập nhật thông tin dự án. |
| **`Completed`** | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | Thông điệp hướng dẫn: *"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi."* (`ProjectGuard.cs:81-87`). |
| **`Cancelled`** | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | **Chặn kể cả Admin** (`Project.ClosedBlocked`) | Giống `Completed`; muốn thay đổi bắt buộc Admin Reopen. |

### 1.2. Các chuyển trạng thái dự án (`ChangeProjectStatusCommandHandler.Handle` & `Project.cs`)

| Action API | Trạng thái nguồn → đích | Vai trò được phép | Điều kiện bổ sung & Dẫn chứng |
|---|---|---|---|
| `start` | `Planning` → `Active` | Admin, PM | `Project.Start` (`Project.cs:252-260`) |
| `onhold` / `deactivate` | `Active` → `OnHold` | Admin, PM | `Project.PutOnHold` (`Project.cs:282-290`), lưu `Reason` |
| `resume` / `activate` | `OnHold` → `Active` (hoặc `Planning` → `Active` với `activate`) | Admin, PM | `Project.Resume` (`Project.cs:292-300`), `ChangeProjectStatusCommandHandler.cs:97-99` |
| `complete` | `Active` → `Completed` | Admin, PM | Nếu còn `incompleteTasks > 0` và `Force == false` → chặn `Project.IncompleteTasksExist` (`ChangeProjectStatusCommandHandler.cs:76-89`). Nếu `Force == true` → cho phép, ghi Audit & Activity số task tồn đọng (`:107-121`). FE mở hộp xác nhận thay vì lộ tham số `force` (`Projects.tsx`). |
| `cancel` | `Planning`/`Active`/`OnHold` → `Cancelled` | Admin, PM | `Project.Cancel` (`Project.cs:272-280`), lưu `Reason` |
| `reopen` | `Completed`/`Cancelled` → `Active` | **Chỉ Admin** | Non-admin trả `403 Project.ReopenRequiresAdmin` (`ChangeProjectStatusCommandHandler.cs:62-63`, `ProjectErrors.cs:22`, `Project.Reopen` `:302-310`). |

---

## 2. Ma trận Phân quyền (Hệ thống, Dự án, Task)

### 2.1. Phân quyền quản trị hệ thống (BE + FE)

| Module / Route FE | Permission BE (`[AuthorizePermission]` & `[Authorize(Policy=...)]`) | Guard FE (`AppContent.tsx:17-68`, `routes.ts`) | Nếu không đủ quyền |
|---|---|---|---|
| Người dùng (`/users`) | `USER.VIEW`, `USER.CREATE`, `USER.CHANGE_POSITION` (`UserPermissionsController`, `GetUsersQuery`, `CreateUserCommand`, `InviteUserCommand`, `ChangePositionCommand`) | `RouteAccessGuard` kiểm tra permission/role | BE: `403 Forbidden`; FE: chuyển `/403` nêu rõ quyền bị thiếu |
| Vai trò (`/roles`) | `ROLE.VIEW`, `ROLE.CREATE`, `ROLE.UPDATE`, `ROLE.DELETE` (`RoleController`, `GetRolesQuery`, `GetRolePermissionsQuery`) | `RouteAccessGuard` | BE: `403`; FE: `/403` |
| Quyền hạn (`/permissions`) | `PERMISSION.VIEW` (`PermissionController`, `GetPermissionsQuery`, `GetPermissionByIdQuery`) | `RouteAccessGuard` | BE: `403`; FE: `/403` |
| Nhân sự / Phòng ban / Chức vụ | `EMPLOYEE.VIEW`/`CREATE`, `POSITION.VIEW`, `DEPARTMENT.*` (`GetAllEmployeesQuery`, `BulkImportEmployeesCommand`, `GetPendingAccountsQuery`, `GetAllPositionsQuery`, ...) | `RouteAccessGuard` | BE: `403`; FE: `/403` |
| Phiên đăng nhập (`/sessions`) | `SUPER_ADMIN`/`ADMINS` + `AUTH.VIEW_ACTIVE_SESSION` (`SessionManagementController.cs:25-26`, `GetSessionManagementQueryHandler.cs:36-42` trả `403 Session.AdminRequired`) | `RouteAccessGuard` (`roles: ['SUPER_ADMIN', 'ADMINS']`) | BE: `403`; FE: `/403` |
| Nhật ký kiểm toán (`/audit-logs`) | `AUDIT_LOG.VIEW` (`AuditLogController`, `GetAuditLog*Query`) | `RouteAccessGuard` | BE: `403`; FE: `/403` |
| Báo cáo (`/reports`) | `REPORT.VIEW` (`ReportsController`, `Get*ReportQuery`) | `RouteAccessGuard` | BE: `403`; FE: `/403` |

### 2.2. Phạm vi truy cập Dự án (`ProjectAccessService.cs`)

| Đối tượng | `ApplyScope` (`ProjectAccessService.cs:24-63`) | `EnsureMemberOrManagerAsync` (`:75-101`) | Hành vi khi không có quyền |
|---|---|---|---|
| **Admin** | Xem toàn bộ dự án | Luôn pass (`:88-89`) | — |
| **Quản lý phòng ban** (`Department.ManagerUserId`) | Xem được dự án thuộc phòng ban mình | Chỉ thao tác task nếu đồng thời là PM hoặc thành viên | Thao tác ghi task bị `403 Project.NotMember` |
| **Quản lý dự án (PM)** (`Project.ManagerId`) | Luôn có quyền (luôn có bản ghi active trong `ProjectMembers`, không thể bị gỡ: `Project.EnsureManagerMember` tại `Project.cs:182-207`) | Pass (`:125-130`) | Không thể bị gỡ (`Project.CannotRemoveManager`) |
| **Thành viên dự án** (`ProjectMembers.IsActive`) | Xem và tham gia dự án | Pass (`:132-138`) | Khi bị gỡ khỏi dự án → hủy phân công tất cả task active trong dự án + bắn `TASK_UNASSIGNED` cho PM/Reporter (`RemoveProjectMemberCommandHandler.cs`) |
| **Người ngoài dự án** | Không thấy trong danh sách; truy cập trực tiếp trả **`404 Project.NotFound`** (`ProjectErrors.ProjectAccessDenied`, `ProjectErrors.cs:12`) để ẩn sự tồn tại dự án | Trả `403 Project.NotMember` ở các command tác động trực tiếp | Không để lộ thông tin dự án |

### 2.3. Phân quyền theo trường & thao tác trên Task (`TaskFieldAuthorization.cs`)

Nguồn chân lý duy nhất: `EnterpriseTaskManagement.Domain/Services/TaskFieldAuthorization.cs` (dòng 8–65).

| Nhóm quyền | Danh sách trường / thao tác | Admin | PM | Reporter | Assignee / Member | Dẫn chứng mã nguồn |
|---|---|---|---|---|---|---|
| **Nội dung & lịch** (`ContentAndScheduleFields`) | `Title`, `Description`, `Priority`, `StartDate`, `DueDate`, `Assignees` (bao gồm gia hạn `DueDate` task quá hạn) | Được | Được | Được | **Bị chặn** (`403 Task.FieldUpdateForbidden` / phân công) | `TaskFieldAuthorization.CanManageContentAndSchedule` (`:31-35`), `UpdateTaskCommandHandle.cs:94-124`, `AssignTaskCommandHandle.cs` |
| **Làm việc** (`WorkExecutionActions`) | Kéo cột (`Todo ↔ InProgress ↔ Review`), `Checklist`, `WorkLog`, `Comment`, `Attachment` | Được | Được | Được | **Được** | `TaskFieldAuthorization.CanExecuteWork` (`:37-38`), `MoveTaskCommandHandler.cs:115-117` |
| **Phê duyệt `Review → Done`** | Chuyển task từ `Review` sang `Done` | Được (kể cả tự duyệt → ghi Audit/Activity) | Được (kể cả tự duyệt → ghi Audit/Activity) | Được **nếu KHÔNG là Assignee active**; nếu tự giao cho mình → chặn `403 Task.SelfApprovalForbidden` | **Bị chặn** (`403 Task.ReviewApprovalRequired`) | `MoveTaskCommandHandler.cs:197-227` |
| **Từ chối `Review → InProgress`** | Reject kèm lý do ≥ 5 ký tự | Được | Được | Được | **Bị chặn** (`403 Task.ReviewApprovalRequired`) | `RejectTaskReviewCommandHandler.cs:60-93` |
| **Mở lại từ `Done`** | Kéo task từ `Done` ra cột khác | Được | Được | Được | **Bị chặn** (`403 Task.ReopenFromDoneForbidden`) | `MoveTaskCommandHandler.cs:231-240` |

---

## 3. Trình tự Validate các luồng Task cốt lõi

Các thành phần dùng chung bắt buộc:
- **`ProjectGuard`** (`ProjectGuard.cs`)
- **`TaskScheduleValidator`** (`TaskScheduleValidator.cs`) — dùng chung cho `CreateTask`, `BulkImport`, `UpdateTask`, `AddTaskDependency`
- **`WipLimitChecker`** (`WipLimitChecker.cs`) — dùng chung cho `CreateTask`, `BulkImport`, `MoveTask`
- **`TaskStatusMapper`** (`TaskStatusMapper.cs`) — ánh xạ duy nhất `ColumnType ↔ TaskStatus` (từ chối `Custom` bằng `Kanban.UnsupportedColumnType`)

### 3.1. Luồng `CreateTask` (`CreateTaskCommandHandler.Handle`, `CreateTaskCommandHandler.cs:67-438`)
1. Xác thực người gọi `ICurrentUser.UserId` (`:75-80`) → `401`.
2. Tìm `Project` (`:86-94`) → `Project.NotFound`.
3. `ProjectGuard.EnsureAllowed(project, CreateOrImportTask)` (`:101-105`) + thu thập `ProjectGuard.GetWarnings` (`:107`, cảnh báo nếu dự án `Active` quá hạn).
4. `IProjectAccessService.EnsureMemberOrManagerAsync` (`:109-116`) → `Project.NotMember`.
5. Kiểm tra `Board` thuộc `Project` (`:122-129`) và `Column` thuộc `Board` (`:135-144`).
6. `TaskStatusMapper.FromColumnType(column.ColumnType)` (`:146-151`); **chặn tạo trực tiếp ở cột `Done`** → `Task.CannotCreateDirectlyInDone` (`:154-160`).
7. `WipLimitChecker.EnsureCanAddAsync(column, 1)` (`:166-174`) → `Task.WipLimitExceeded`.
8. `TaskScheduleValidator.ValidateTaskScheduleAsync(..., rejectPastDueDate: true, parentTaskId)` (`:180-195`):
   - `StartDate <= DueDate` → `Task.InvalidDateRange` (`TaskScheduleValidator.cs:34-40`)
   - `DueDate >= Today (UTC)` → `Task.DueDateInPast` (`:43-49`)
   - `StartDate >= Project.StartDate` → `Task.StartDateBeforeProject` (`:52-58`)
   - `DueDate <= Project.EndDate`: nếu dự án đang `Active` và **đã quá `EndDate`** thì trả **cảnh báo vàng (`warnings`)** thay vì chặn (`TaskScheduleValidator.cs:60-78`); các trường hợp còn lại chặn `Task.DueDateAfterProject`.
   - Nếu có `ParentTaskId`: kiểm tra cùng dự án (`Task.InvalidParent`) + chống vòng lặp cha–con (`Task.ParentCycle`), **không chặn lệch ngày cha–con** (`:69-108`).
9. Validate `StoryPoint >= 0`, `EstimateHour >= 0` (`:201-211`).
10. Khởi tạo `TaskItem`, gán `ParentTaskId`, `StoryPoint`, `EstimateHour`, `Position`, `Status`.
11. Validate từng `AssigneeId` là thành viên/PM hợp lệ (`Task.InvalidAssignee`, `:328-351`) và gán `LabelIds` (`:357-366`).
12. Lưu DB + ghi `AuditTrail` + `ActivityTrail` (`:372-390`).
13. Phát `TaskCreatedEvent` (`:392-402`) và `TaskAssignedEvent` nếu có assignees (`:404-409`). Trả `TaskCard` kèm `Warnings` (`:414-437`).

### 3.2. Luồng `BulkImport` CSV 7 cột (`BulkImportTasksCommandHandler.Handle`, `BulkImportTasksCommandHandler.cs:67-293`)
- **Kiểm tra cấp dự án (trước khi duyệt dòng):**
  1. Xác thực `UserId` (`:69-71`) → `Project` tồn tại (`:73-75`) → `ProjectGuard.EnsureAllowed(CreateOrImportTask)` + `GetWarnings` (`:78-82`) → `EnsureMemberOrManagerAsync` (`:84-86`).
  2. Lấy `Board` mặc định (`Board.NotFound`, `:88-91`), cột `Todo` (`Column.NotFound`, `:93-96`), `TaskStatusMapper.FromColumnType` (`:98-100`).
  3. Đọc file CSV (bỏ dòng trống); nếu `lines.Count <= 1` trả lỗi dòng `BulkImport.EmptyFile` (`:102-117`).
- **Định dạng 7 cột:** `Title, Description, Priority, StartDate, DueDate, StoryPoint, EstimateHour` (cột thứ 8 trở đi bị bỏ qua hoàn toàn, task tạo ra chưa giao cho ai — `:219`).
- **Thứ tự validate cho TỪNG DÒNG (nghiêm ngặt, dừng ở lỗi đầu tiên của dòng và KHÔNG cộng dồn WIP nếu dòng lỗi):**
  1. **Tiêu đề bắt buộc** (`Task.TitleRequired`, `:136-140`).
  2. **Trùng tiêu đề**: trùng trong file (`Task.DuplicateInFile`, `:144-148`) → trùng trong dự án (`Task.DuplicateInProject`, `:150-154`).
  3. **Parse ngày**: `StartDate` (`Task.InvalidStartDate`, `:166-179`) → `DueDate` (`Task.InvalidDueDate`, `:181-194`).
  4. **`TaskScheduleValidator.ValidateTaskScheduleAsync(..., rejectPastDueDate: true)`** (`:197-209`): trả đúng mã lỗi lịch (`Task.InvalidDateRange`, `Task.DueDateInPast`, `Task.StartDateBeforeProject`, `Task.DueDateAfterProject`).
  5. **WIP Limit cộng dồn (`WipLimitChecker.EnsureWithinLimit(targetColumn, runningCountInColumn + 1)`)** (`:221-226`) → `Task.WipLimitExceeded`. Chỉ tăng `runningCountInColumn++` và thêm vào `seenTitlesInFile` khi dòng hợp lệ (`:252-255`).
- **Kết thúc:** Nếu `successCount > 0`, lưu DB + ghi Audit/Activity + phát duy nhất 1 `TasksBulkImportedEvent` (`:258-285`). Trả `BulkImportResultDto` kèm `Warnings` dự án quá hạn (`:287-292`).

### 3.3. Luồng `UpdateTask` (`UpdateTaskCommandHandler.Handle`, `UpdateTaskCommandHandle.cs:56-227`)
1. Validate `TaskId`, `UserId`, tồn tại `Task` (`:60-71`).
2. `EnsureMemberOrManagerAsync` (`:73-78`) → tải `Project` (`:84-89`).
3. `ProjectGuard.EnsureAllowed(project, ModifyTask)` (`:96-98`).
4. Phân quyền theo trường qua `TaskFieldAuthorization.CanManageContentAndSchedule` & `GetForbiddenContentFields` (`:94, 103-124`) → nếu không phải Admin/PM/Reporter mà sửa bất kỳ trường nào thuộc nhóm Nội dung & lịch → trả `403 Task.FieldUpdateForbidden`.
5. `TaskScheduleValidator.ValidateTaskScheduleAsync(..., rejectPastDueDate: false, currentTaskId: task.Id, parentTaskId: task.ParentTaskId)` (`:130-141`):
   - Chặn lỗi phạm vi ngày dự án / `StartDate > DueDate` / vòng lặp cha–con.
   - **Không chặn** task quá hạn (Reporter/PM/Admin gia hạn được).
   - **Lệch ngày Dependency FS** (predecessor/successor) → thu vào danh sách `warnings` (`TaskScheduleValidator.cs:111-142`), không chặn.
6. Cập nhật entity (`Update`, `ChangePriority`, `SetSchedule`), ghi Audit + Activity + `SaveChangesAsync` (`:144-176`).
7. Nếu có ít nhất 1 trường thay đổi → phát **duy nhất 1** `TaskUpdatedEvent` gộp toàn bộ `FieldChanges` (`:178-224`). Trả `UpdateTaskResult(task.Id, warnings)`.

### 3.4. Luồng `MoveTask` (`MoveTaskCommandHandler.Handle`, `MoveTaskCommandHandler.cs:67-299`)
1. Validate `TaskId`, `ColumnId`, `Position >= 0`, `UserId`, tồn tại `Task` & `Column` (`:72-90`).
2. Kiểm tra cột đích cùng Board (`Task.ColumnDifferentBoard`, `:93-99`).
3. `ProjectGuard.EnsureAllowed(project, MoveTask)` (`:102-112`).
4. `EnsureMemberOrManagerAsync` (`:115-117`).
5. `TaskStatusMapper.FromColumnType(column.ColumnType)` (`:120-124`).
6. Nếu đổi cột: `WipLimitChecker.EnsureCanAddAsync(column, 1, excludeTaskId: before.Id)` (`:130-139`) → `Task.WipLimitExceeded`.
7. **Finish-to-Start Predecessor check** (`:143-163`):
   - Luôn kiểm tra khi `newStatus == Done`.
   - Chỉ kiểm tra khi `newStatus` là `InProgress`/`Review` nếu `TaskRules:BlockStartWhenPredecessorUnfinished == true` (mặc định `false`).
   - Nếu có tiền nhiệm chưa `Done` → chặn `Task.PredecessorIncomplete`.
8. **Khi chuyển sang `Done` (`newStatus == Done && oldStatus != Done`, `:167-228`):**
   - (8a) Còn subtask chưa `Done` → chặn `Task.SubtasksIncomplete` (`:170-178`).
   - (8b) Còn checklist item chưa tích hoàn thành → chặn `Task.ChecklistIncomplete` (`:181-189`).
   - (8c) **Cổng Review bắt buộc:** `oldStatus != Review` → chặn `Task.MustPassReviewBeforeDone` cho mọi vai trò kể cả Admin (`:197-203`).
   - (8d) Người duyệt phải là Admin, PM hoặc Reporter → `403 Task.ReviewApprovalRequired` (`:206-212`).
   - (8e) **Chống tự duyệt:** nếu người duyệt đồng thời là Assignee đang active: Reporter thường bị chặn `403 Task.SelfApprovalForbidden`; Admin/PM được phép nhưng đánh dấu `isSelfApprovalByAdminOrPm = true` để ghi rõ vào Audit/Activity (`:215-227`).
9. **Khi rời khỏi `Done` (`oldStatus == Done && newStatus != Done`, `:231-240`):** Chỉ Admin/PM/Reporter, ngược lại `403 Task.ReopenFromDoneForbidden`.
10. Reorder + ghi Audit/Activity + `SaveChangesAsync` (`:243-272`).
11. Phát sự kiện (`:275-296`): nếu `!SuppressMovedNotification` phát `TaskMovedEvent` (lưu ý `TaskMovedEventHandler` bỏ qua khi chuyển sang `Done` để không trùng); nếu `Review → Done` phát `TaskCompletedEvent(..., IsApproved: true)`.

---

## 4. Ma trận Thông báo đầy đủ

Mọi thông báo in-app đều đi qua `NotificationService.SendToUsersAsync` (`NotificationService.cs:116-284`): loại trừ người gửi (trừ job nền `excludeSender: false`), lọc theo `NotificationSettingPolicy.IsInAppEnabled` (`NotificationSettingPolicy.cs:24-57`), lưu DB và đẩy realtime qua SignalR (`INotificationNotifier`). Web Push **đang tắt** (`WebPush:Enabled = false` tại `NotificationService.cs:257`).

Deep Link chuẩn (`NotificationService.BuildDeepLinkUrl`, `NotificationService.cs:286-298`):
- Có `projectId + boardId + taskId`: `/projects/{projectId}/kanban?boardId={boardId}&taskId={taskId}`
- Có `projectId + taskId`: `/projects/{projectId}/kanban?taskId={taskId}`
- Chỉ có `projectId`: `/projects/{projectId}`
- Mặc định: `/notifications`

| Mã (`NotificationCode`) | Event / Nguồn phát | Nơi phát (File + Hàm) | Handler xử lý | Người nhận | Cờ Setting (`NotificationSettingPolicy`) | Deep Link | Chống trùng |
|---|---|---|---|---|---|---|---|
| **`TASK_CREATED`** | `TaskCreatedEvent` | `CreateTaskCommandHandler.Handle` (`:392`) | `TaskChangeNotificationHandler.Handle` (`:35`) | Active members + PM của dự án, **trừ actor & trừ Assignees lúc tạo** (vì Assignees nhận `TASK_ASSIGNED`) | Luôn bật (type `Task`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Loại trừ assignees ở `:111-123` |
| **`TASK_ASSIGNED`** | `TaskAssignedEvent` | `CreateTaskCommandHandler.Handle` (`:406`), `AssignTaskCommandHandle.Handle` | `TaskAssignedEventHandler.Handle` (`:22`) | Các Employee được gán (trừ actor) | **Luôn gửi in-app** (`AlwaysSendInAppCodes`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Theo thao tác đơn |
| **`TASK_UNASSIGNED`** | `TaskUnassignedEvent` | `AssignTaskCommandHandle.Handle` (`NotifyOwnersOnly=false`), `RemoveProjectMemberCommandHandler.Handle` (`NotifyOwnersOnly=true`) | `TaskAssignmentNotificationHandler.Handle` (`:34`) | Gỡ bình thường: người bị gỡ. Gỡ thành viên dự án: Reporter + PM (trừ actor & người bị gỡ) | **Luôn gửi in-app** (`AlwaysSendInAppCodes`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Phân nhánh `NotifyOwnersOnly` |
| **`TASK_UPDATED`** | `TaskUpdatedEvent` | `UpdateTaskCommandHandler.Handle` (`:212`) | `TaskChangeNotificationHandler.Handle` (`:38`) | `TaskNotificationRecipientResolver.ResolveAsync`: Reporter + PM + Assignees active + Watchers active (trừ actor) | Luôn bật (type `Task`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Gộp toàn bộ trường đổi vào **1 event duy nhất** |
| **`TASK_DELETED`** | `TaskDeletedEvent` | `DeleteTaskCommandHandler.Handle` | `TaskChangeNotificationHandler.Handle` (`:58`) | Danh sách người liên quan của task (trừ actor) | Luôn bật (type `Task`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Theo thao tác đơn |
| **`TASK_MOVED`** | `TaskMovedEvent` | `MoveTaskCommandHandler.Handle` (`:279`) | `TaskMovedEventHandler.Handle` (`:28`) | `TaskNotificationRecipientResolver.ResolveAsync` (trừ actor) | Luôn bật (type `Task`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Tự bỏ qua khi `NewStatus == Done` (`:34-38`); tắt khi Reject (`SuppressMovedNotification=true`) |
| **`TASK_APPROVED`** | `TaskCompletedEvent` (`IsApproved=true`) | `MoveTaskCommandHandler.Handle` (`:286`) | `TaskAssignmentNotificationHandler.Handle` (`:97`) | `TaskNotificationRecipientResolver.ResolveAsync` (trừ actor) | **Luôn gửi in-app** (`AlwaysSendInAppCodes`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Chỉ chạy khi `IsApproved == true` (`:104-105`) |
| **`TASK_REJECTED`** | Gọi trực tiếp `INotificationService` | `RejectTaskReviewCommandHandler.Handle` (`:136`) | Trực tiếp trong handler | `TaskNotificationRecipientResolver.ResolveAsync` (trừ actor) | **Luôn gửi in-app** (`AlwaysSendInAppCodes`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | `MoveTaskCommand(SuppressMovedNotification: true)` chặn `TASK_MOVED` trùng |
| **`TASK_IMPORTED`** | `TasksBulkImportedEvent` | `BulkImportTasksCommandHandler.Handle` (`:276`) | `TaskChangeNotificationHandler.Handle` (`:68`) | Chỉ PM của dự án (nếu người import ≠ PM) | **Luôn gửi in-app** (`AlwaysSendInAppCodes`) | `/projects/{p}/kanban?boardId={b}` (`projectId` + `boardId` → `/projects/{p}`) | 1 thông báo tổng hợp duy nhất cho cả đợt import |
| **`TASK_MENTIONED`** | `TaskCommentAddedEvent` | `CreateTaskCommentCommandHandler` | `TaskCommentAddedEventHandler.Handle` (`:73`) | Người được `@mention` (trừ tác giả comment) | `MentionNotificationEnabled` | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Tách danh sách mention khỏi comment thường |
| **`TASK_COMMENTED`** | `TaskCommentAddedEvent` (`!ParentCommentId`) | `CreateTaskCommentCommandHandler` | `TaskCommentAddedEventHandler.Handle` (`:105`) | `TaskNotificationRecipientResolver` trừ tác giả & **trừ người đã nhận `TASK_MENTIONED`** | Luôn bật (type `Comment`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Loại trừ `mentionedUserIds` (`:98-101`) |
| **`TASK_COMMENT_REPLIED`** | `TaskCommentReplyAddedEvent` | `CreateTaskCommentCommandHandler` | `TaskCommentReplyAddedEventHandler.Handle` (`:71`) | Tác giả comment cha (trừ nếu tự reply hoặc đã được `@mention`) | Luôn bật (type `Comment`) | `/projects/{p}/kanban?boardId={b}&taskId={t}` | Bỏ qua nếu tác giả comment cha đã có trong `MentionedEmployeeIds` (`:53-65`) |
| **`TASK_DUE_SOON`** | Job nền `DeadlineNotificationService` | `DeadlineNotificationService.ProcessAsync` (`:142`) | Trực tiếp qua `INotificationService` | `TaskNotificationRecipientResolver.ResolveAsync` (`excludeSender: false`) | `TaskReminderEnabled` | `/projects/{p}/kanban?boardId={b}&taskId={t}` | `DeduplicationKey`: `TASK:{id}:DUE_SOON:{DueDate:O}` + PG unique index |
| **`TASK_OVERDUE`** | Job nền `DeadlineNotificationService` | `DeadlineNotificationService.ProcessAsync` (`:199`) | Trực tiếp qua `INotificationService` | `TaskNotificationRecipientResolver.ResolveAsync` (`excludeSender: false`) | `TaskReminderEnabled` | `/projects/{p}/kanban?boardId={b}&taskId={t}` | `DeduplicationKey`: `TASK:{id}:OVERDUE:{DueDate:O}` + PG unique index |
| **`PROJECT_MEMBER_ADDED`** | `ProjectMemberAddedEvent` | `CreateProjectCommandHandler`, `AddProjectMemberCommandHandler` | `ProjectNotificationEventHandler.Handle` (`:30`) | Thành viên được thêm (trừ actor) | `ProjectNotificationEnabled` | `/projects/{p}` | Theo thao tác đơn |
| **`PROJECT_MEMBER_REMOVED`** | `ProjectMemberRemovedEvent` | `RemoveProjectMemberCommandHandler` | `ProjectNotificationEventHandler.Handle` (`:42`) | Thành viên bị gỡ (trừ actor) | `ProjectNotificationEnabled` | `/projects/{p}` | Theo thao tác đơn |
| **`PROJECT_STATUS_CHANGED`** | `ProjectStatusChangedEvent` | `ChangeProjectStatusCommandHandler.Handle` (`:137`) | `ProjectNotificationEventHandler.Handle` (`:54`) | Active members + PM (trừ actor) | `ProjectNotificationEnabled` | `/projects/{p}` | Chỉ phát khi `oldStatus != project.Status` (`:135`) |
| **`PROJECT_UPDATED`** | `ProjectUpdatedEvent` | `UpdateProjectCommandHandler.Handle` | `ProjectNotificationEventHandler.Handle` (`:82`) | Active members + PM (trừ actor) | `ProjectNotificationEnabled` | `/projects/{p}` | Chỉ phát khi có ít nhất 1 `FieldChange` (`:88`) |
| **`PROJECT_DUE_SOON`** | Job nền `DeadlineNotificationService` | `DeadlineNotificationService.ProcessOverdueProjectsAsync` (`:284`) | Trực tiếp qua `INotificationService` | Active members + PM (`excludeSender: false`) | `ProjectNotificationEnabled` (khớp prefix `PROJECT_` tại `NotificationSettingPolicy.cs:40-41`) | `/projects/{p}` | `DeduplicationKey`: `PROJECT:{id}:DUE_SOON:{EndDate:O}` + PG unique index |
| **`PROJECT_OVERDUE`** | Job nền `DeadlineNotificationService` | `DeadlineNotificationService.ProcessOverdueProjectsAsync` (`:247`) | Trực tiếp qua `INotificationService` | Active members + PM (`excludeSender: false`) | `ProjectNotificationEnabled` | `/projects/{p}` | `DeduplicationKey`: `PROJECT:{id}:OVERDUE:{yyyy-MM-dd}` + PG unique index |

> **Các thông báo đã ngừng phát (S9):** Không còn thông báo cho Label, Attachment, Checklist, Dependency, và không còn nhánh `TASK_COMPLETED` (`IsApproved = false`). Mọi thao tác này vẫn ghi `ActivityLogs` / `AuditLogs`.

---

## 5. Bảng Mã lỗi hiện hành

| Mã lỗi (`Error.Code`) | HTTP Status | Nơi phát sinh (File + Hàm) | Ý nghĩa |
|---|---|---|---|
| `Project.NotFound` | `404` | `ProjectErrors.ProjectNotFound` / `ProjectAccessDenied` (`ProjectErrors.cs:11-12`), `ProjectGuard.cs:31` | Dự án không tồn tại, đã xóa, hoặc người gọi là người ngoài dự án (cố ý ẩn sự tồn tại). |
| `Project.NotMember` | `403` | `ProjectAccessService.EnsureMemberOrManagerAsync` (`:83, 95`) | Người gọi không phải thành viên, PM hoặc Admin của dự án. |
| `Project.UpdateForbidden` | `403` | `ProjectGuard.EnsureAllowed` (`:44, 54`) | Chỉ PM hoặc Admin mới được cập nhật/gia hạn dự án. |
| `Project.OnHoldBlocked` | `400` | `ProjectGuard.EnsureAllowed` (`:77`) | Dự án đang `OnHold`, khóa tạo/sửa/di chuyển task. |
| `Project.OnHoldManagerRequired` | `403` | `ProjectGuard.EnsureAllowed` (`:69`) | Dự án đang `OnHold`, chỉ PM/Admin được quản trị thành viên hoặc sửa dự án. |
| `Project.ClosedBlocked` | `400` | `ProjectGuard.EnsureAllowed` (`:85`) | Dự án đang `Completed`/`Cancelled`, khóa mọi thao tác ghi (kể cả Admin); hướng dẫn Admin Reopen. |
| `Project.StatusChangeForbidden` | `403` | `ChangeProjectStatusCommandHandler.Handle` (`:68`) | Chỉ PM/Admin được đổi trạng thái dự án. |
| `Project.ReopenRequiresAdmin` | `403` | `ProjectErrors.ReopenRequiresAdmin` (`ProjectErrors.cs:22`), `ChangeProjectStatusCommandHandler.cs:62-63` | Chỉ Admin được mở lại dự án `Completed`/`Cancelled`. |
| `Project.ChangeManagerRequiresAdmin` | `403` | `ChangeProjectManagerCommandHandler.Handle` (`ChangeProjectManagerCommand.cs:62-68`) | Chỉ Admin được chuyển giao Quản lý dự án (`POST /api/v1/projects/{id}/change-manager`). |
| `Session.AdminRequired` | `403` | `GetSessionManagementQueryHandler.Handle` (`GetSessionManagementQueryHandler.cs:36-42`) | Chỉ Admin được truy cập danh sách quản lý phiên tập trung. |
| `Project.IncompleteTasksExist` | `400` | `ChangeProjectStatusCommandHandler.Handle` (`:85`) | Còn task chưa xong khi bấm Complete mà chưa xác nhận (`Force = false`). |
| `Project.TasksBeforeStartDate` | `400` | `UpdateProjectCommandHandler.Handle` | Rút/dời `Project.StartDate` muộn hơn ngày bắt đầu của các task hiện có. |
| `Project.CannotRemoveManager` / `ProjectMember.CannotRemoveManager` | `400` | `RemoveProjectMemberCommandHandler.Handle`, `ProjectErrors.cs:31` | Không thể gỡ PM khỏi danh sách thành viên dự án. |
| `ProjectMember.RemoveForbidden` | `403` | `RemoveProjectMemberCommandHandler.Handle` | Người không có quyền cố gỡ thành viên. |
| `Kanban.UnsupportedColumnType` | `400` | `TaskStatusMapper.FromColumnType` (`:23`) | Cột Kanban không thuộc 4 loại chuẩn (`Todo`, `InProgress`, `Review`, `Done`). |
| `Task.CannotCreateDirectlyInDone` | `400` | `CreateTaskCommandHandler.Handle` (`:157`) | Cấm tạo task thẳng vào cột `Done`. |
| `Task.WipLimitExceeded` | `400` | `WipLimitChecker.EnsureWithinLimit` (`:42`) | Cột đích đã đạt giới hạn WIP. |
| `Task.ColumnDifferentBoard` | `400` | `MoveTaskCommandHandler.Handle` (`:96`) | Cột đích không cùng bảng Kanban với task. |
| `Task.InvalidDateRange` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:37`) | `DueDate < StartDate`. |
| `Task.DueDateInPast` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:46`) | Tạo/import task có `DueDate` trong quá khứ. |
| `Task.StartDateBeforeProject` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:55`) | `StartDate < Project.StartDate`. |
| `Task.DueDateAfterProject` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:63`) | `DueDate > Project.EndDate`. |
| `Task.InvalidParent` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:83`) | Task cha không tồn tại hoặc khác dự án. |
| `Task.ParentCycle` | `400` | `TaskScheduleValidator.ValidateTaskScheduleAsync` (`:74, 98`) | Quan hệ cha–con tạo vòng lặp hoặc tự trỏ chính mình. |
| `Task.InvalidAssignee` | `400` | `CreateTaskCommandHandler.Handle` (`:337`), `AssignTaskCommandHandle.Handle` | Assignee không phải thành viên/PM hợp lệ của dự án. |
| `Task.FieldUpdateForbidden` | `403` | `UpdateTaskCommandHandler.Handle` (`:120`) | Thành viên không phải Admin/PM/Reporter cố sửa nhóm trường Nội dung & lịch. |
| `Task.PredecessorIncomplete` | `400` | `MoveTaskCommandHandler.Handle` (`:158`) | Tiền nhiệm Finish-to-Start chưa `Done` (luôn chặn khi sang `Done`; chặn `InProgress`/`Review` chỉ khi bật cờ config). |
| `Task.SubtasksIncomplete` | `400` | `MoveTaskCommandHandler.Handle` (`:175`) | Còn subtask chưa `Done` khi kéo task cha sang `Done`. |
| `Task.ChecklistIncomplete` | `400` | `MoveTaskCommandHandler.Handle` (`:186`) | Còn mục checklist chưa hoàn thành khi kéo sang `Done`. |
| `Task.MustPassReviewBeforeDone` | `400` | `MoveTaskCommandHandler.Handle` (`:200`) | Kéo trực tiếp sang `Done` mà không đi từ `Review` (áp dụng cả Admin). |
| `Task.ReviewApprovalRequired` | `403` | `MoveTaskCommandHandler.Handle` (`:209`), `RejectTaskReviewCommandHandler.Handle` (`:92`) | Chỉ Admin/PM/Reporter được duyệt hoặc từ chối task ở `Review`. |
| `Task.SelfApprovalForbidden` | `403` | `MoveTaskCommandHandler.Handle` (`:221`) | Reporter đồng thời là Assignee (không phải Admin/PM) cố tự duyệt task. |
| `Task.ReopenFromDoneForbidden` | `403` | `MoveTaskCommandHandler.Handle` (`:236`) | Chỉ Admin/PM/Reporter được mở lại task đã `Done`. |
| `Task.RejectReasonRequired` / `Task.RejectReasonTooShort` | `400` | `RejectTaskReviewCommandHandler.Handle` (`:62, 65`) | Từ chối duyệt thiếu lý do hoặc lý do < 5 ký tự. |
| `Task.NotInReviewStatus` | `400` | `RejectTaskReviewCommandHandler.Handle` (`:75`) | Gọi Reject cho task không ở trạng thái `Review`. |
| `Dependency.Self` / `DifferentProjects` / `AlreadyExists` / `Circular` | `400` | `AddTaskDependencyCommandHandler.Handle` (`:72, 81, 97, 101`) | Tự phụ thuộc, khác dự án, trùng liên kết, hoặc tạo vòng lặp phụ thuộc. |
| `BulkImport.EmptyFile`, `Task.TitleRequired`, `Task.DuplicateInFile`, `Task.DuplicateInProject`, `Task.InvalidStartDate`, `Task.InvalidDueDate` | `200` (trong `errors[]`) | `BulkImportTasksCommandHandler.Handle` (`:115, 138, 146, 152, 176, 191`) | Lỗi từng dòng khi import CSV 7 cột. |
| `WebPush.Disabled` | `404` | `PushController.PushDisabledNotFound`, `NotificationsController.PushDisabledNotFound` (`:59-65`) | Gọi endpoint Web Push khi `WebPush:Enabled = false`. |

---

## 6. Sơ đồ trạng thái (State Diagrams)

### 6.1. Sơ đồ trạng thái Dự án (`Project.cs` & `ChangeProjectStatusCommandHandler.cs`)

```mermaid
stateDiagram-v2
    [*] --> Planning: CreateProject (PM tự động vào ProjectMembers)
    Planning --> Active: start / activate (Admin, PM)
    Planning --> Cancelled: cancel + reason (Admin, PM)
    Active --> OnHold: onhold / deactivate + reason (Admin, PM)
    OnHold --> Active: resume / activate (Admin, PM)
    OnHold --> Cancelled: cancel + reason (Admin, PM)
    Active --> Completed: complete (Admin, PM; xác nhận force nếu còn task chưa xong)
    Active --> Cancelled: cancel + reason (Admin, PM)
    Completed --> Active: reopen (CHỈ Admin)
    Cancelled --> Active: reopen (CHỈ Admin)
```

### 6.2. Sơ đồ trạng thái Task (`CreateTaskCommandHandler.cs`, `MoveTaskCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`)

```mermaid
stateDiagram-v2
    [*] --> Todo: CreateTask / BulkImport (cấm tạo thẳng ở Done)
    [*] --> InProgress: CreateTask vào cột InProgress
    [*] --> Review: CreateTask vào cột Review
    Todo --> InProgress: MoveTask (Mọi thành viên; mặc định KHÔNG chặn bởi tiền nhiệm)
    InProgress --> Todo: MoveTask (Mọi thành viên)
    InProgress --> Review: MoveTask (Mọi thành viên)
    Todo --> Review: MoveTask (Mọi thành viên)
    Review --> InProgress: MoveTask hoặc RejectTaskReview (Admin/PM/Reporter, lý do >= 5 ký tự)
    Review --> Done: MoveTask (Admin/PM/Reporter; chặn tự duyệt nếu non-Admin/PM; đủ Predecessor + Subtask + Checklist)
    Done --> InProgress: Reopen (Chỉ Admin/PM/Reporter)
    Done --> Review: Reopen (Chỉ Admin/PM/Reporter)
    Done --> Todo: Reopen (Chỉ Admin/PM/Reporter)
```

---

## 7. Luồng Lịch công việc (Calendar View)

- **Backend:** `CalendarRepository.GetCalendarTasksAsync` (`EnterpriseTaskManagement.Infrastructure/Repositories/CalendarRepository.cs:19-77`)
  - Áp dụng phạm vi dự án qua `_projectAccessService.ApplyScope(_db.Projects)` (`:27`) — người ngoài dự án không thấy task.
  - Lọc task trong `[startDate, endDate]` theo 3 nhánh (`:42-45`): `DueDate` trong khoảng, HOẶC `StartDate` trong khoảng, HOẶC **task không có cả `StartDate` và `DueDate` nhưng `CreatedAt` trong khoảng**.
  - Trả về `CalendarTaskDto` gồm đầy đủ `StartDate`, `DueDate` và **`CreatedAt`** (`ICalendarRepository.cs`, `CalendarRepository.cs:64-76`).
- **Frontend:** `CalendarPage.tsx` (`D:\FeManagement\src\views\calendar\CalendarPage.tsx`)
  - `getTasksForDay` (`:138-146`): gắn task vào ô ngày theo `dueDate`, `startDate`, và fallback sang `createdAt` khi thiếu cả 2 ngày.
  - `handleOpenTask` (`:51-85`): khi bấm vào task trên lịch, gọi song song `taskService.getTaskDetail`, `projectService.getProjectMembers`, `projectService.getBoards` → `projectService.getBoard` để nạp đúng danh sách cột Kanban (`activeColumns`) và thành viên dự án (`activeMembers`) truyền vào `TaskDetailModal`.

---

## 8. Vấn đề còn lại

1. **Cờ setting của `PROJECT_DUE_SOON`:** Trong `NotificationSettingPolicy.cs:40-41`, mọi mã bắt đầu bằng `PROJECT_` (kể cả `PROJECT_DUE_SOON` có `NotificationType.Deadline`) được ánh xạ sang `ProjectNotificationEnabled` thay vì `TaskReminderEnabled`. Nếu muốn tách riêng nhắc hạn dự án theo `TaskReminderEnabled`, cần chỉnh nhánh kiểm tra trong `NotificationSettingPolicy`.
2. **Dữ liệu & mã Web Push / Dependency UI / WorkLog UI còn lưu dạng tắt (Mức B):** Bảng `PushSubscriptions`, cột `NotificationSettings.PushNotificationEnabled`, `WebPushService.cs`, `PushController.cs`, `webPushService.ts`, `public/sw.js` (tắt qua `WebPush:Enabled = false`), cùng `DependencySection.tsx` và `WorkLogSection.tsx` (đã ẩn khỏi `TaskDetailModal.tsx`) vẫn giữ trong mã nguồn/DB để sẵn sàng bật lại hoặc dọn bỏ ở đợt bảo trì hạ tầng riêng.
3. **Tác vụ `ProjectAccessService.ApplyScope` với Quản lý phòng ban:** `ApplyScope` (`ProjectAccessService.cs:36-44`) cho phép Trưởng phòng ban xem dự án thuộc phòng ban mình, nhưng `EnsureMemberOrManagerAsync` (`:75-101`) chỉ cho thành viên/PM/Admin ghi dữ liệu task — tức Trưởng phòng ban không phải thành viên dự án chỉ có quyền xem (read-only).
4. **Hành vi Báo cáo hiệu suất (`ReportRepository.cs`):** Đã vá 4 lỗi số liệu (scope non-Admin theo `scopedProjects`, tách dự án `Cancelled` khỏi `Behind`, không xếp `"Xuất sắc"` khi có task hoàn thành trễ `CompletedDate > DueDate`, và lọc `ToDate` đối xứng với `FromDate`). Lưu ý: điểm hiệu suất hiện vẫn tính theo tỷ lệ số lượng task (chưa gắn trọng số `StoryPoint` / `Priority`).
