# HIỆN TRẠNG LUỒNG HỆ THỐNG SAU KHI CHUẨN HÓA (SYSTEM FLOW AFTER CHANGES)

> Tài liệu phản ánh **100% hiện trạng thực tế trong source code sau thay đổi** (Backend .NET 8 `D:\EnterpriseTaskManagement` + Frontend React `D:\FeManagement`). Mọi quy tắc đều gắn dẫn chứng file + hàm cụ thể.

## Mục lục
1. [Bảng trạng thái dự án × thao tác](#1-bảng-trạng-thái-dự-án--thao-tác)
2. [Ma trận chuyển trạng thái dự án & State Diagrams (Dự án / Task)](#2-ma-trận-chuyển-trạng-thái-dự-án--state-diagrams-dự-án--task)
3. [Ma trận phân quyền thực tế (RBAC & Vai trò tài nguyên)](#3-ma-trận-phân-quyền-thực-tế-rbac--vai-trò-tài-nguyên)
4. [Trình tự Validate chi tiết (CreateTask, BulkImport, UpdateTask, MoveTask)](#4-trình-tự-validate-chi-tiết-createtask-bulkimport-updatetask-movetask)
5. [Ma trận thông báo ĐẦY ĐỦ (Grep đối chiếu toàn hệ thống)](#5-ma-trận-thông-báo-đầy-đủ-grep-đối-chiếu-toàn-hệ-thống)
6. [Danh sách thao tác KHÔNG bắn thông báo & lý do](#6-danh-sách-thao-tác-không-bắn-thông-báo--lý-do)
7. [Luồng Web Push End-to-End](#7-luồng-web-push-end-to-end)
8. [Sequence Diagram End-to-End (Dự án → Thành viên → Task → Review → Done)](#8-sequence-diagram-end-to-end-dự-án--thành-viên--task--review--done)
9. [Vấn đề còn lại](#9-vấn-đề-còn-lại)

---

## 1. Bảng trạng thái dự án × thao tác

> **Xác nhận giá trị thật của enum `ProjectStatus`** trong [ProjectStatus.cs:3-16](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectStatus.cs#L3-L16):
> `Planning = 1`, `Active = 2`, `OnHold = 3`, `Completed = 4`, `Cancelled = 5` (bắt đầu từ `1`, chỉ có đúng 5 giá trị, **không** bắt đầu từ `0` như tài liệu cũ `SYSTEM_FLOW_CURRENT_STATE.md` ghi nhầm và **không** có trạng thái `Archived` như `HE_THONG_TONG_QUAN_VA_BAO_CAO_VAN_DAP.md` ghi).

Nguồn kiểm tra tập trung duy nhất: `ProjectGuard.EnsureAllowed(...)` trong [ProjectGuard.cs:22-104](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Services/ProjectGuard.cs#L22-L104), phối hợp với `ProjectAccessBehavior.Handle(...)` tại [ProjectAccessBehavior.cs:188-197](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Common/Authorization/ProjectAccessBehavior.cs#L188-L197) và `ProjectPolicy.GetAllowedActions(...)` tại [ProjectPolicy.cs:7-70](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/ProjectManagement/ProjectPolicy.cs#L7-L70).

| Trạng thái dự án (`ProjectStatus`) | Tạo task (`CreateTask`) / Import (`BulkImport`) | Sửa task / Assign / Dependency (`ModifyTask`) | Kéo thả / Duyệt / Từ chối (`MoveTask`) | Thêm / Gỡ thành viên (`ManageMembers`) | Sửa / Gia hạn dự án (`UpdateProject`) | Đổi trạng thái dự án (`ChangeProjectStatus`) |
|---|---|---|---|---|---|---|
| **Planning** (`1`) | Cho phép (Thành viên / PM / Admin) | Cho phép (theo quyền trường) | Cho phép (theo cổng Done & WIP) | Chỉ **Admin / PM** | Chỉ **Admin / PM** (`Project.UpdateForbidden` nếu không) | Chỉ **Admin / PM**: `start`, `delete` |
| **Active** (`2`) — Còn hạn (`EndDate >= UtcNow` hoặc `null`) | Cho phép (Thành viên / PM / Admin) | Cho phép (theo quyền trường) | Cho phép (theo cổng Done & WIP) | Chỉ **Admin / PM** | Chỉ **Admin / PM** | Chỉ **Admin / PM**: `hold`/`onhold`/`deactivate`, `complete` (check task tồn đọng), `cancel` |
| **Active** (`2`) — Quá hạn (`EndDate < UtcNow`) | **BỊ CHẶN** (`Task.ProjectExpired` — `ProjectGuard.cs:60-68`) | Cho phép (nếu sửa `DueDate` task quá hạn: chỉ Admin/PM) | **Cho phép** (kéo nốt task tồn đọng sang Review/Done) | Chỉ **Admin / PM** | Chỉ **Admin / PM** (để gia hạn `EndDate`) | Chỉ **Admin / PM**: `hold`, `complete`, `cancel` |
| **OnHold** (`3`) | **BỊ CHẶN** (`Project.OnHoldBlocked` + `ProjectNotWritable`) | **BỊ CHẶN** (`Project.OnHoldBlocked` + `ProjectNotWritable`) | **BỊ CHẶN** (`Project.OnHoldBlocked` + `ProjectNotWritable`) | Chỉ **Admin / PM** (`Project.OnHoldManagerRequired` nếu khác) | Chỉ **Admin / PM** (`Project.OnHoldManagerRequired` nếu khác) | Chỉ **Admin / PM**: `resume` / `activate` |
| **Completed** (`4`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | Chỉ **Admin**: `reopen` (`ProjectErrors.ReopenRequiresAdmin`) |
| **Cancelled** (`5`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | **BỊ CHẶN** (`Project.ClosedBlocked`) | Chỉ **Admin**: `reopen`; **Admin/PM**: `delete` |

---

## 2. Ma trận chuyển trạng thái dự án & State Diagrams (Dự án / Task)

### 2.1 Ma trận chuyển trạng thái dự án

Nguồn thực thi: [ChangeProjectStatusCommandHandler.cs:61-105](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs#L61-L105) và entity [Project.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs).

| Từ trạng thái | Sang trạng thái | Action string | Ai được phép | Điều kiện ràng buộc thêm |
|---|---|---|---|---|
| `Planning` | `Active` | `start` / `activate` | Admin hoặc PM | Policy `PROJECT.CLOSE` + check `!isAdmin && !isManager` (`Project.StatusChangeForbidden`) |
| `Active` | `OnHold` | `onhold` / `deactivate` | Admin hoặc PM | Policy `PROJECT.CLOSE` + check Admin/PM |
| `OnHold` | `Active` | `resume` / `activate` | Admin hoặc PM | Policy `PROJECT.CLOSE` + check Admin/PM |
| `Active` | `Completed` | `complete` | Admin hoặc PM | Đếm `CountIncompleteTasksAsync`. Nếu `> 0` và `Force == false` → chặn (`Project.IncompleteTasksExist`). Nếu `Force == true` → cho phép & ghi rõ vào `AuditTrail` + `ActivityTrail` (`ChangeProjectStatusCommandHandler.cs:76-89, 107-121`). |
| `Active` | `Cancelled` | `cancel` | Admin hoặc PM | Policy `PROJECT.CLOSE` + check Admin/PM |
| `Completed` | `Active` | `reopen` | **Chỉ Admin** | Policy `PROJECT.REOPEN` + `if (action == "reopen" && !isAdmin)` (`ProjectErrors.ReopenRequiresAdmin`) |
| `Cancelled` | `Active` | `reopen` | **Chỉ Admin** | Policy `PROJECT.REOPEN` + `if (action == "reopen" && !isAdmin)` (`ProjectErrors.ReopenRequiresAdmin`) |

### 2.2 State Diagram Dự án (`ProjectStatus`)

```mermaid
stateDiagram-v2
    [*] --> Planning: CreateProject (auto-add PM)
    Planning --> Active: start / activate (Admin, PM)
    Active --> OnHold: onhold / deactivate (Admin, PM)
    OnHold --> Active: resume / activate (Admin, PM)
    Active --> Completed: complete [0 task ton dong OR force=true] (Admin, PM)
    Active --> Cancelled: cancel (Admin, PM)
    Completed --> Active: reopen (Chi Admin)
    Cancelled --> Active: reopen (Chi Admin)
```

### 2.3 State Diagram Công việc (`TaskStatus` ↔ `ColumnType` qua `TaskStatusMapper`)

```mermaid
stateDiagram-v2
    [*] --> Todo: CreateTask / BulkImport (khong cho tao o Done)
    Todo --> InProgress: MoveTask [WIP OK & Predecessor Done]
    InProgress --> Todo: MoveTask [WIP OK]
    InProgress --> Review: MoveTask [WIP OK & Predecessor Done]
    Review --> InProgress: MoveTask / RejectTaskReview [Reason >= 5 ky tu]
    Review --> Done: MoveTask / ApproveTaskReview [Admin/PM/Reporter, khong tu duyet, Checklist 100%, Subtasks Done, Predecessors Done, WIP OK]
    Done --> InProgress: Reopen [Chi Admin / PM / Reporter]
    Done --> Review: Reopen [Chi Admin / PM / Reporter]
    Done --> Todo: Reopen [Chi Admin / PM / Reporter]
```

*(Lưu ý: Không có cạnh trực tiếp `Todo → Done` hay `InProgress → Done`; bị chặn bắt buộc ở [MoveTaskCommandHandler.cs:197-203](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs#L197-L203) với mã `Task.MustPassReviewBeforeDone`.)*

---

## 3. Ma trận phân quyền thực tế (RBAC & Vai trò tài nguyên)

**Xác nhận:** 100% quy tắc nghiệp vụ và phân quyền đều được cưỡng chế ở Backend (ASP.NET Core Policy `[Authorize(Policy = ...)]` qua `PermissionAuthorizationHandler` + MediatR `AuthorizationBehavior` + `ProjectAccessBehavior` + Handler). Frontend (`KanbanBoard.tsx`, `TaskDetailModal.tsx`, `ProjectMembers.tsx`) chỉ đồng bộ ẩn/khóa UI để cải thiện trải nghiệm — **không còn quy tắc chỉ tồn tại ở FE**.

| Hành động | Controller Policy (`[Authorize]`) | Kiểm tra Pipeline / Handler | Admin | PM | Reporter | Assignee | Thành viên khác | Người ngoài dự án |
|---|---|---|---|---|---|---|---|---|
| Tạo dự án (`POST /projects`) | `PROJECT.CREATE` (`ProjectController.cs:45`) | `AuthorizationBehavior` | Có | Theo quyền | Theo quyền | Không | Không | Không |
| Sửa / Gia hạn dự án (`PUT /projects/{id}`) | `PROJECT.UPDATE` (`ProjectController.cs:68`) | `PermissionChecker` (PM bypass) + `ProjectGuard(UpdateProject)` (`UpdateProjectCommandHandler.cs:70`) | Có | Có | Không | Không | Không | Không |
| Đổi trạng thái (`start/hold/resume/complete/cancel`) | `PROJECT.CLOSE` (`ProjectController.cs:89,119,132,146,159,173,189`) | `ChangeProjectStatusCommandHandler.cs:65` (`!isAdmin && !isManager`) | Có | Có | Không | Không | Không | Không |
| Mở lại dự án (`reopen`) | `PROJECT.REOPEN` (`ProjectController.cs:104`) | `ChangeProjectStatusCommandHandler.cs:62` (`!isAdmin` → `403 Project.ReopenRequiresAdmin`) | Có | Không (`403`) | Không | Không | Không | Không |
| Thêm thành viên (`POST /projects/{id}/members`) | `PROJECT_MEMBER.ADD` (`ProjectController.cs:274`) | `AddProjectMemberCommandHandle.cs` (`!isAdmin && !isManager` + `ProjectGuard`) | Có | Có | Không | Không | Không | **404** (`Project.NotFound`) |
| Gỡ thành viên (`DELETE /projects/{id}/members/{uid}`) | `PROJECT_MEMBER.REMOVE` (`ProjectController.cs:291`) | `RemoveProjectMemberCommandHandler.cs:79-101` (`!isAdmin && !isManager` + chặn gỡ PM) | Có (trừ gỡ PM) | Có (trừ gỡ PM) | Không | Không | Không | **404** (`Project.NotFound`) |
| Tạo task / Bulk Import | `TASK.CREATE` (`TaskController.cs:34,214`) | `ProjectAccessBehavior` (`404 Project.NotFound` với người ngoài) + `EnsureMemberOrManagerAsync` + `ProjectGuard(CreateOrImportTask)` | Có | Có | Có | Có | Có | **404** (`Project.NotFound`) |
| Sửa `Title/Description/Priority/StartDate/DueDate` | `TASK.UPDATE` (`TaskController.cs:52`) | `UpdateTaskCommandHandle.cs:94-124` (`Task.FieldUpdateForbidden`) | Có | Có | Có | **Bị chặn** | **Bị chặn** | **404** (`Project.NotFound`) |
| Gia hạn `DueDate` khi task đã quá hạn (`IsOverdue`) | `TASK.UPDATE` | `UpdateTaskCommandHandle.cs:141-149` (`Task.DueDateLocked`) | Có | Có | **Bị chặn** | **Bị chặn** | **Bị chặn** | **404** (`Project.NotFound`) |
| Phân công (`PUT /tasks/{id}/assignees`) | `TASK.ASSIGN` (`TaskController.cs:164`) | `ProjectAccessBehavior` + `AssignTaskCommandHandle.cs` (`ProjectGuard` + check thành viên) | Có | Có | Có (nếu có quyền) | Có (nếu có quyền) | Có (nếu có quyền) | **404** (`Project.NotFound`) |
| Kéo cột `Todo ↔ InProgress ↔ Review` | `TASK.MOVE` (`TaskController.cs:85`) | `ProjectAccessBehavior` + `MoveTaskCommandHandler.cs:110-163` | Có | Có | Có | Có | Có | **404** (`Project.NotFound`) |
| Duyệt `Review → Done` (`MoveTask` / `ApproveReview`) | `TASK.MOVE` (hoặc `/review/approve`) | `MoveTaskCommandHandler.cs:197-227` (`MustPassReviewBeforeDone`, `ReviewApprovalRequired`, `SelfApprovalForbidden`) | Có (tự duyệt ghi log) | Có (tự duyệt ghi log) | Có **nếu ≠ Assignee** | **Bị chặn** | **Bị chặn** | **404** (`Project.NotFound`) |
| Từ chối Review (`POST /tasks/{id}/review/reject`) | `[Authorize]` | `RejectTaskReviewCommandHandler.cs:74-93` (cùng rule Admin/PM/Reporter + `Status == Review`) | Có | Có | Có | **Bị chặn** | **Bị chặn** | **404** (`Project.NotFound`) |
| Mở lại task từ `Done` (`MoveTask`) | `TASK.MOVE` | `MoveTaskCommandHandler.cs:231-240` (`Task.ReopenFromDoneForbidden`) | Có | Có | Có | **Bị chặn** | **Bị chặn** | **404** (`Project.NotFound`) |
| Thêm / Xóa Dependency (`Add/RemoveTaskDependency`) | `[Authorize]` | `ProjectAccessBehavior` (`SuccessorTaskId`/`DependencyId`) + `EnsureMemberOrManagerAsync` + `ProjectGuard` | Có | Có | Có | Có | Có | **404** (`Project.NotFound`) |
| Comment / Checklist / Attachment / WorkLog | `[Authorize]` | `ProjectAccessBehavior.cs:168-197` (`EnsureMemberOrManagerAsync` + `CanWriteAsync`) | Có | Có | Có | Có | Có | **404** (`Project.NotFound`) |
| Quản trị **Users** (`/users`, `/api/users/*`) | `USER.VIEW` / `USER.UPDATE` (`UserPermissionsController.cs`) | `[AuthorizePermission(USER.VIEW/CREATE/UPDATE)]` + FE `RouteAccessGuard` → `/403` | Có | Theo quyền | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| Quản trị **Roles** (`/api/v1/roles/*`) | `ROLE.VIEW/CREATE/UPDATE/DELETE/ASSIGN_PERMISSION` (`RoleController.cs`) | `[AuthorizePermission(ROLE.*)]` + FE `RouteAccessGuard` → `/403` | Có | Theo quyền | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| Quản trị **Permissions** (`/api/v1/permissions/*`) | `PERMISSION.VIEW/CREATE/UPDATE/DELETE` (`PermissionController.cs`) | `[AuthorizePermission(PERMISSION.*)]` + FE `RouteAccessGuard` → `/403` | Có | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| **Audit Logs** (`/api/v1/audit-logs/*`) | `AUDIT_LOG.VIEW` (`AuditLogController.cs`) | `[AuthorizePermission(AUDIT_LOG.VIEW)]` trên cả 4 query + FE `RouteAccessGuard` → `/403` | Có | Theo quyền | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| **Báo cáo** (`/api/v1/reports/*`) | `REPORT.VIEW` / `REPORT.EXPORT` (`ReportsController.cs`) | `[AuthorizePermission(REPORT.*)]` trên cả 7 query + FE `RouteAccessGuard` → `/403` | Có | Theo quyền | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| Quản trị **Positions** (`/api/v1/positions/*`) | `POSITION.VIEW/CREATE/UPDATE/DELETE` (`PositionController.cs`) | `[AuthorizePermission(POSITION.*)]` trên toàn bộ query/command + FE `RouteAccessGuard` → `/403` | Có | Theo quyền | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) |
| Quản trị **Employees** (`/api/v1/employees/*`) | `EMPLOYEE.VIEW/CREATE/UPDATE/DELETE` (`EmployeeController.cs`) | `Create/Update/Delete/Import/PendingAccounts` chặn `EMPLOYEE` (`403`); FE ẩn & chặn `/employees` với `EMPLOYEE` | Có | Theo quyền | Xem danh sách nếu có `EMPLOYEE.VIEW`; chặn ghi (`403`) | Chặn ghi (`403`) | Chặn ghi (`403`) | Chặn ghi (`403`) |
| Quản trị **Departments** (`/api/v1/departments/*`) | `DEPARTMENT.*` / `DEPARTMENT_MEMBER.*` (`DepartmentController.cs`) | `[AuthorizePermission]` + Trưởng/Phó phòng ngữ cảnh cho `DEPARTMENT_MEMBER.*` | Có | Trưởng phòng | Chỉ xem (`DEPARTMENT.VIEW`) | Chỉ xem | Chỉ xem | Chỉ xem |
| Quản lý **Sessions** (`/api/v1/auth/sessions/*`) | `AUTH.VIEW_ACTIVE_SESSION` & `[Authorize(Roles = Admin)]` cho `revoke-all` (`SessionManagementController.cs`) | Handler giới hạn user thường chỉ xem/thu hồi phiên của chính mình; FE chặn `/sessions` với non-Admin | Toàn hệ thống | Bản thân | Bản thân | Bản thân | Bản thân | Bản thân |
| Web Push & NotificationSettings (`/api/push/*`, `/api/notifications/settings`) | `[Authorize]` (`PushController.cs:16`, `NotificationsController.cs:33`) | Tự thao tác trên `_currentUser.UserId`; hủy endpoint người khác → `403 Push.UnsubscribeForbidden` | Bản thân | Bản thân | Bản thân | Bản thân | Bản thân | Bản thân |

> **Quyết định bảo mật cho người ngoài dự án (`404 Not Found`):** `ProjectErrors.ProjectAccessDenied` ([ProjectErrors.cs:12](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ProjectErrors.cs#L12)) giữ nguyên mã `"Project.NotFound"` và trả HTTP **`404 Not Found`** (`ErrorType.NotFound`) thay vì `403`, nhằm ẩn sự tồn tại của dự án trước các yêu cầu thăm dò `projectId`/`taskId` từ người không phải thành viên.

---

## 4. Trình tự Validate chi tiết (CreateTask, BulkImport, UpdateTask, MoveTask)

### 4.1 `CreateTaskCommandHandler.Handle` ([CreateTaskCommandHandler.cs:67-431](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/CreateTask/CreateTaskCommandHandler.cs#L67-L431))

1. Kiểm tra JWT `reporterId != Empty` → `CommonErrors.Unauthorized` (L75-80).
2. Tồn tại `Project` → `ProjectErrors.ProjectNotFound` (L86-94).
3. `ProjectGuard.EnsureAllowed(project, CreateOrImportTask, isAdminOrManager)` → `Project.OnHoldBlocked` / `Project.ClosedBlocked` / `Task.ProjectExpired` (L100-105).
4. `IProjectAccessService.EnsureMemberOrManagerAsync(project.Id, reporterId)` → `Project.AccessDenied` (L107-114).
5. `Board` thuộc `Project` → `CommonErrors.Validation` (L120-127).
6. `Column` tồn tại & thuộc `Board` → `CommonErrors.Validation` (L133-142).
7. `TaskStatusMapper.FromColumnType(column.ColumnType)` → `Kanban.UnsupportedColumnType` (L144-149).
8. Chặn tạo trực tiếp ở cột `Done` → `Task.CannotCreateDirectlyInDone` (L152-158).
9. `IWipLimitChecker.EnsureCanAddAsync(column, 1, null)` → `Task.WipLimitExceeded` (L164-172).
10. `ITaskScheduleValidator.ValidateTaskScheduleAsync(project, StartDate, DueDate, rejectPastDueDate: true, null, ParentTaskId)` → `Task.InvalidDateRange` → `Task.DueDateInPast` → `Task.StartDateBeforeProject` → `Task.DueDateAfterProject` → `Task.ParentCycle` / `Task.InvalidParent` / `Task.SubtaskExceedsParentDueDate` (L178-189).
11. `StoryPoint >= 0` & `EstimateHour >= 0` → `CommonErrors.Validation` (L195-205).
12. Tạo `TaskItem`, gán `ParentTaskId`, `StoryPoint`, `EstimateHour`, `Position`, `Status` (L232-317).
13. Với mỗi `AssigneeId`: `IsMemberOrManagerAsync(ProjectId, employeeId)` → `Task.InvalidAssignee` (L322-345).
14. Lưu DB + Audit + Activity → Phát `TaskCreatedEvent` và (nếu có assignee) `TaskAssignedEvent` (L366-403).

### 4.2 `BulkImportTasksCommandHandler.Handle` ([BulkImportTasksCommandHandler.cs:67-327](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs#L67-L327))

1. Kiểm tra JWT `currentUserId` → `CommonErrors.Unauthorized` (L69-71).
2. Tồn tại `Project` chưa xóa → `ProjectErrors.ProjectNotFound` (L73-75).
3. `ProjectGuard.EnsureAllowed(project, CreateOrImportTask, isAdminOrManager)` → `Project.OnHoldBlocked` / `Project.ClosedBlocked` / `Task.ProjectExpired` (L77-80).
4. `EnsureMemberOrManagerAsync(project.Id, currentUserId)` → `Project.AccessDenied` (L82-84).
5. Tìm `Board` mặc định (`Board.NotFound`) → tìm cột `Todo` (`Column.NotFound`) → `TaskStatusMapper.FromColumnType` (`Kanban.UnsupportedColumnType`) (L86-98).
6. Kiểm tra tệp có ít nhất 1 dòng sau tiêu đề → `BulkImport.EmptyFile` (L109-115).
7. Lặp từng dòng CSV (báo lỗi từng dòng không làm hủy dòng hợp lệ khác — **đúng thứ tự validate**):
   - Tiêu đề rỗng → `Task.TitleRequired` (L142-146).
   - Trùng tiêu đề trong file → `Task.DuplicateInFile`; trùng trong dự án → `Task.DuplicateInProject` (L150-160).
   - Parse ngày `StartDate` (`Task.InvalidStartDate`), `DueDate` (`Task.InvalidDueDate`) (L172-200).
   - `TaskScheduleValidator.ValidateTaskScheduleAsync(project, startDate, dueDate, rejectPastDueDate: true, null, null)` → dùng chung toàn bộ mã lỗi ngày như `CreateTask` (`Task.InvalidDateRange`, `Task.DueDateInPast`, `Task.StartDateBeforeProject`, `Task.DueDateAfterProject`) (L203-215).
   - Cột tùy chọn thứ 8 `AssigneeEmails`: kiểm tra từng email thuộc `ProjectMembers` active → `Task.InvalidAssignee` (L226-246).
   - **Kiểm tra WIP Limit cộng dồn (sau khi dữ liệu dòng đã hợp lệ):** `WipLimitChecker.EnsureWithinLimit(targetColumn, runningCountInColumn + 1)` → `Task.WipLimitExceeded` (L248-254).
   - Chỉ khi vượt qua tất cả bước trên mới tạo `TaskItem`, tăng `runningCountInColumn++` & tích lũy `assignedCountByUserId` (L256-290).
8. Nếu `successCount > 0`: Lưu DB + Audit + Activity → phát duy nhất 1 `TasksBulkImportedEvent` (L292-320).

### 4.3 `UpdateTaskCommandHandler.Handle` ([UpdateTaskCommandHandle.cs:56-235](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/UpdateTask/UpdateTaskCommandHandle.cs#L56-L235))

1. `TaskId != Empty` → `CommonErrors.Validation`; JWT hợp lệ → `CommonErrors.Unauthorized` (L60-64).
2. Tồn tại `Task` → `CommonErrors.NotFound` (L66-71).
3. `EnsureMemberOrManagerAsync(task.ProjectId, currentUserId)` → `Project.AccessDenied` (L73-78).
4. Tồn tại `Project` chưa xóa → `ProjectErrors.ProjectNotFound` (L84-89).
5. `ProjectGuard.EnsureAllowed(project, ModifyTask, isAdmin || isManager)` → `Project.OnHoldBlocked` / `Project.ClosedBlocked` (L96-98).
6. **Phân quyền theo trường:** nếu `!isAdmin && !isManager && !isReporter` mà có bất kỳ thay đổi nào ở `Title`, `Description`, `Priority`, `StartDate`, `DueDate` → `Task.FieldUpdateForbidden` (L103-124).
7. `TaskScheduleValidator.ValidateTaskScheduleAsync(project, StartDate, DueDate, rejectPastDueDate: false, currentTaskId: task.Id, parentTaskId: task.ParentTaskId)` → kiểm tra `InvalidDateRange`, `StartDateBeforeProject`, `DueDateAfterProject`, `SubtaskExceedsParentDueDate`, `ParentDueDateBeforeSubtask`, `Task.DependencyDateConflict` (2 chiều predecessor & successor) (L129-138).
8. Nếu `task.IsOverdue` và đổi `DueDate`, mà `!isAdmin && !isManager` → `Task.DueDateLocked` (L141-149).
9. Cập nhật entity (`Update`, `ChangePriority`, `SetSchedule`) + Audit + Activity + `SaveChangesAsync` (L152-184).
10. Tổng hợp `FieldChanges` (cũ → mới theo `Notification:DisplayTimeZone`) và nếu có thay đổi thì phát duy nhất 1 `TaskUpdatedEvent` (L186-232).

### 4.4 `MoveTaskCommandHandler.Handle` ([MoveTaskCommandHandler.cs:67-300](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs#L67-L300))

1. Input (`TaskId`, `ColumnId`, `Position >= 0`) → `CommonErrors.Validation`; JWT → `CommonErrors.Unauthorized`; tồn tại `Task` & `Column` → `CommonErrors.NotFound` (L72-90).
2. `column.BoardId == before.BoardId` → `Task.ColumnDifferentBoard` (L93-99).
3. `ProjectGuard.EnsureAllowed(project, MoveTask, isAdmin || isManager)` → `Project.OnHoldBlocked` / `Project.ClosedBlocked` (L102-112).
4. `EnsureMemberOrManagerAsync(before.ProjectId, currentUserId)` → `Project.AccessDenied` (L115-117).
5. `TaskStatusMapper.FromColumnType(column.ColumnType)` → `Kanban.UnsupportedColumnType` (L120-124).
6. Nếu đổi cột: `WipLimitChecker.EnsureCanAddAsync(column, 1, excludeTaskId: before.Id)` → `Task.WipLimitExceeded` (L130-139).
7. Luật phụ thuộc Finish-to-Start: nếu kéo sang `Done`, hoặc (`BlockStartWhenPredecessorUnfinished == true` và kéo sang `InProgress`/`Review` khác trạng thái cũ) → kiểm tra mọi Predecessor chưa xóa phải `Status == Done`, nếu chưa → `Task.PredecessorIncomplete` (L143-163).
8. Nếu kéo sang `Done` (từ trạng thái khác `Done`):
   - **8a.** Mọi subtask chưa xóa phải `Status == Done` → `Task.SubtasksIncomplete` (L170-178).
   - **8b.** Checklist hoàn thành 100% → `Task.ChecklistIncomplete` (L181-194).
   - **8c.** Cổng Review bắt buộc: `oldStatus == Review` (mọi vai trò kể cả Admin) → `Task.MustPassReviewBeforeDone` (L197-203).
   - **8d.** Quyền duyệt: `isAdmin || isManager || isReporter` → `Task.ReviewApprovalRequired` (L206-212).
   - **8e.** Chống tự duyệt: nếu `currentUserId` là Assignee đang active: không phải Admin/PM → `Task.SelfApprovalForbidden`; nếu là Admin/PM → bật cờ `isSelfApprovalByAdminOrPm = true` để ghi vào Audit/Activity (L215-227).
9. Nếu rời khỏi `Done` (`oldStatus == Done && newStatus != Done`): yêu cầu `isAdmin || isManager || isReporter` → `Task.ReopenFromDoneForbidden` (L231-240).
10. `ReorderAsync(..., newStatus)` + Audit + Activity + `SaveChangesAsync` (L243-272).
11. Nếu đổi cột: phát `TaskMovedEvent` (trừ khi `SuppressMovedNotification == true`; handler cũng tự bỏ qua khi đích là `Done`); nếu đích là `Done` thì phát `TaskCompletedEvent(isApproved: oldStatus == Review)` (L275-297).

---

## 5. Ma trận thông báo ĐẦY ĐỦ (Grep đối chiếu toàn hệ thống)

Đối chiếu bằng grep đệ quy `INotificationHandler<`, `notificationCode:` và `.Publish(` trên toàn bộ codebase sau thay đổi. **Xác nhận:** không còn event chết hoặc handler mồ côi.

*(Lưu ý các kênh khác ngoài luồng Dự án/Task: `SendMessageCommandHandler.cs:254` cho Chat; 4 cặp Domain/Integration Event cho Employee/User auth/email kích hoạt & quên mật khẩu.)*

| Event / Job | Handler (File) | Nơi phát (`Publish` / gọi trực tiếp) | `NotificationCode` | `Type` | `Priority` | Người gửi (Actor) | Người nhận (Resolve) | Loại actor? | Cờ `NotificationSettings` (`NotificationSettingPolicy`) | `DeduplicationKey` | Title | Content (nguyên văn) | Deep link (`BuildDeepLinkUrl`) | Có Web Push? (`WebPush:ImportantCodes`) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `ProjectMemberAddedEvent` | `ProjectNotificationEventHandler` (`ProjectNotificationEventHandler.cs:30`) | `CreateProjectCommandHandler.cs:201`, `AddProjectMemberCommandHandle.cs:159,213` | `PROJECT_MEMBER_ADDED` | `Project` | `Normal` | `ActorUserId` | `AddedUserId` | Có | `ProjectNotificationEnabled` | `BuildUserActionKey("PROJECT_MEMBER_ADDED", ProjectId, "{Added}:{Actor}")` | `Bạn đã được thêm vào dự án` | `Bạn đã được thêm vào dự án '{ProjectName}'.` | `/projects/{ProjectId}` | **Có** |
| `ProjectMemberRemovedEvent` | `ProjectNotificationEventHandler` (`ProjectNotificationEventHandler.cs:43`) | `RemoveProjectMemberCommandHandler.cs:177` | `PROJECT_MEMBER_REMOVED` | `Project` | `Normal` | `ActorUserId` | `RemovedUserId` | Có | `ProjectNotificationEnabled` | `BuildUserActionKey("PROJECT_MEMBER_REMOVED", ProjectId, "{Removed}:{Actor}")` | `Bạn đã bị gỡ khỏi dự án` | `Bạn đã bị gỡ khỏi dự án '{ProjectName}'.` | `/projects/{ProjectId}` | **Có** |
| `ProjectStatusChangedEvent` | `ProjectNotificationEventHandler` (`ProjectNotificationEventHandler.cs:56`) | `ChangeProjectStatusCommandHandler.cs:137` | `PROJECT_STATUS_CHANGED` | `Project` | `Normal` | `ActorUserId` | `ResolveActiveMembersAsync(ProjectId, ActorUserId)` | Có | `ProjectNotificationEnabled` | `BuildUserActionKey("PROJECT_STATUS_CHANGED", ProjectId, "{From}->{To}")` | `Trạng thái dự án đã thay đổi` | `Dự án '{ProjectName}' đã chuyển từ {FromStatus} sang {ToStatus}.` | `/projects/{ProjectId}` | Không |
| `ProjectUpdatedEvent` | `ProjectNotificationEventHandler` (`ProjectNotificationEventHandler.cs:88`) | `UpdateProjectCommandHandler.cs:204` | `PROJECT_UPDATED` | `Project` | `High` (đổi Ngày kết thúc / Quản lý) hoặc `Normal` | `ActorUserId` | `ResolveActiveMembersAsync(ProjectId, ActorUserId)` | Có | `ProjectNotificationEnabled` | `BuildUserActionKey("PROJECT_UPDATED", ProjectId, summary)` | `Dự án đã được cập nhật` | `Dự án '{ProjectName}' có cập nhật: {Field}: {OldValue} → {NewValue}; ....` | `/projects/{ProjectId}` | **Có** |
| `TaskCreatedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:43,199`) | `CreateTaskCommandHandler.cs:386` | `TASK_CREATED` | `Task` | `Normal` | `ActorUserId` (Reporter) | Thành viên active của dự án **trừ** Actor & **trừ** `AssigneeEmployeeIds` | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_CREATED", TaskId, TaskTitle)` | `Task mới được tạo` | `Task '{TaskTitle}' đã được tạo trong dự án.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskAssignedEvent` | `TaskAssignedEventHandler` (`TaskAssignedEventHandler.cs:22`) | `CreateTaskCommandHandler.cs:400`, `AssignTaskCommandHandle.cs:283` | `TASK_ASSIGNED` | `Assignment` | `High` | `AssignedByUserId` | `AssigneeEmployeeIds` (map sang `Users.Id`) | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_ASSIGNED", TaskId, sortedIds)` | `Phân công công việc mới` | `Bạn đã được phân công vào task '{TaskTitle}'.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TaskUnassignedEvent` (`NotifyOwnersOnly=false`) | `TaskAssignmentNotificationHandler` (`TaskAssignmentNotificationHandler.cs:34,76`) | `AssignTaskCommandHandle.cs:290` | `TASK_UNASSIGNED` | `Assignment` | `Normal` | `ActorUserId` | `RemovedAssigneeEmployeeIds` | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_UNASSIGNED", TaskId, sortedIds)` | `Gỡ phân công công việc` | `Bạn đã được gỡ khỏi task '{TaskTitle}'.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TaskUnassignedEvent` (`NotifyOwnersOnly=true`) | `TaskAssignmentNotificationHandler` (`TaskAssignmentNotificationHandler.cs:40-74`) | `RemoveProjectMemberCommandHandler.cs:188` | `TASK_UNASSIGNED` | `Assignment` | `Normal` | `ActorUserId` | `{Task.ReporterId, Project.ManagerId}` trừ `RemovedMemberUserId` | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_UNASSIGNED", TaskId, "owner:{RemovedId}")` | `Công việc bị hủy phân công do gỡ thành viên` | `Công việc '{TaskTitle}' đã được tự động hủy phân công do thành viên bị gỡ khỏi dự án.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TaskUpdatedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:46,301`) | `UpdateTaskCommandHandle.cs:220` | `TASK_UPDATED` | `Task` | `High` (đổi hạn chót / ưu tiên) hoặc `Normal` | `ActorUserId` | `ITaskNotificationRecipientResolver` (Reporter, PM, Assignees, Watchers) | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_UPDATED", TaskId, content)` | `Task đã được cập nhật` | `Task '{TaskTitle}' đã được cập nhật ({Field}: {OldValue} → {NewValue}; ...).` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskDeletedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:67`) | `DeleteTaskHandler.cs:126` | `TASK_DELETED` | `Task` | `High` | `ActorUserId` | `RecipientUserIds` (snapshot trước khi xóa) | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_DELETED", TaskId, TaskTitle)` | `Task đã bị xóa` | `Task '{TaskTitle}' đã bị xóa khỏi dự án.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskMovedEvent` | `TaskMovedEventHandler` (`TaskMovedEventHandler.cs:28`) | `MoveTaskCommandHandler.cs:279` (bỏ qua nếu đích là `Done` hoặc `SuppressMovedNotification=true`) | `TASK_MOVED` | `Task` | `Normal` | `MovedByUserId` | `ITaskNotificationRecipientResolver` | Có | Luôn bật (type `Task`) | *(null)* | `Trạng thái công việc đã thay đổi` | `Task '{TaskTitle}' đã được chuyển sang cột '{ColumnName}' ({NewStatus}).` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskCompletedEvent` (`IsApproved=true`) | `TaskAssignmentNotificationHandler` (`TaskAssignmentNotificationHandler.cs:105`) | `MoveTaskCommandHandler.cs:287` (chuyển `Review → Done`) | `TASK_APPROVED` | `Task` | `Normal` | `ActorUserId` | `ITaskNotificationRecipientResolver` | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_APPROVED", TaskId, "True:{Actor}")` | `Phê duyệt hoàn thành công việc` | `Công việc '{TaskTitle}' đã được phê duyệt hoàn thành.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TaskCompletedEvent` (`IsApproved=false`) | `TaskAssignmentNotificationHandler` (`TaskAssignmentNotificationHandler.cs:105`) | Nhánh dự phòng `MoveTaskCommandHandler.cs:287` | `TASK_COMPLETED` | `Task` | `Normal` | `ActorUserId` | `ITaskNotificationRecipientResolver` | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_COMPLETED", TaskId, "False:{Actor}")` | `Task đã hoàn thành` | `Task '{TaskTitle}' đã được đánh dấu hoàn thành.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| *(Gọi trực tiếp)* | `RejectTaskReviewCommandHandler` (`RejectTaskReviewCommandHandler.cs:136`) | `RejectTaskReviewCommandHandler.cs:136` (`SuppressMovedNotification=true`) | `TASK_REJECTED` | `Task` | `High` | `currentUserId` | `ITaskNotificationRecipientResolver` | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_REJECTED", TaskId, trimmedReason)` | `Yêu cầu chỉnh sửa công việc` | `Công việc '{TaskTitle}' cần chỉnh sửa lại: {trimmedReason}` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TasksBulkImportedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:96`) | `BulkImportTasksCommandHandler.cs:310` | `TASK_IMPORTED` | `Assignment` (Assignee) / `Task` (PM) | `High` (Assignee) / `Normal` (PM) | `ActorUserId` | Mỗi Assignee (1 thông báo gộp) + PM nếu ≠ Actor và chưa có trong map Assignee | Có | **Luôn gửi in-app** (`AlwaysSend`) | `BuildUserActionKey("TASK_IMPORTED", ProjectId, "assignee/pm:...")` | `Phân công công việc từ Import` / `Import công việc hàng loạt` | `Bạn được giao {count} công việc mới từ import trong dự án '{ProjectName}'.` / `Dự án '{ProjectName}' vừa được import thêm {TotalImportedCount} công việc mới.` | `/projects/{ProjectId}` | Không *(mặc định ngoài danh sách 10 mã Push)* |
| `TaskDependencyChangedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:154`) | `AddTaskDependencyCommandHandler.cs:132`, `RemoveTaskDependencyCommandHandler.cs:96` | `TASK_DEPENDENCY_CHANGED` | `Task` | `Normal` | `ActorUserId` | Assignees active của cả `Predecessor` và `Successor` | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_DEPENDENCY_CHANGED", SuccessorTaskId, "{Removed}:{PredId}")` | `Đã thêm phụ thuộc công việc` / `Đã gỡ phụ thuộc công việc` | `Công việc '{SuccessorTitle}' đã được thiết lập phụ thuộc vào công việc tiền nhiệm '{PredecessorTitle}'.` / `Quan hệ phụ thuộc giữa '{SuccessorTitle}' và công việc tiền nhiệm '{PredecessorTitle}' đã được gỡ bỏ.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={SuccessorTaskId}` | Không |
| `TaskCommentAddedEvent` (Mention) | `TaskCommentAddedEventHandler` (`TaskCommentAddedEventHandler.cs:73`) | `CreateCommentHandler.cs:89` | `TASK_MENTIONED` | `Mention` | `High` | `AuthorUserId` | `MentionedEmployeeIds` (map `Users.Id`) | Có | `MentionNotificationEnabled` | *(null)* | `Bạn được nhắc đến trong bình luận` | `Đã nhắc đến bạn trong task '{taskTitle}': "{preview}"` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| `TaskCommentAddedEvent` (Comment gốc) | `TaskCommentAddedEventHandler` (`TaskCommentAddedEventHandler.cs:105`) | `CreateCommentHandler.cs:89` (chỉ khi `!ParentCommentId.HasValue`) | `TASK_COMMENTED` | `Comment` | `Normal` | `AuthorUserId` | `ITaskNotificationRecipientResolver` **trừ** nhóm đã nhận `TASK_MENTIONED` | Có | Luôn bật (type `Comment`) | *(null)* | `Bình luận mới trên task` | `Bình luận mới trên task '{taskTitle}': "{preview}"` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskCommentReplyAddedEvent` | `TaskCommentReplyAddedEventHandler` (`TaskCommentReplyAddedEventHandler.cs:71`) | `CreateCommentHandler.cs:106` | `TASK_COMMENT_REPLIED` | `Comment` | `Normal` | `AuthorUserId` | Tác giả comment cha (bỏ qua nếu đã được `@mention`) | Có | Luôn bật (type `Comment`) | *(null)* | `Có người trả lời trong chuỗi bình luận` | `Có phản hồi mới trong chuỗi bình luận của task '{TaskTitle}': "{preview}"` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskAttachmentChangedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:74`) | `CreateAttachmentHandler.cs:117`, `DeleteAttachmentHandler.cs:77` | `TASK_ATTACHMENT_ADDED` / `TASK_ATTACHMENT_DELETED` | `Task` | `Normal` | `ActorUserId` | `ITaskNotificationRecipientResolver` | Có | Luôn bật (type `Task`) | `BuildUserActionKey(code, TaskId, "{Deleted}:{FileName}")` | `Tệp đính kèm mới` / `Tệp đính kèm đã bị xóa` | `Tệp '{FileName}' đã được thêm vào task '{TaskTitle}'.` / `Tệp '{FileName}' của task '{TaskTitle}' đã bị xóa.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskChecklistChangedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:82`) | `CreateChecklistHandler.cs:89`, `CompleteChecklistHandler.cs:93`, `DeleteChecklistHandler.cs:170` | `TASK_CHECKLIST_CHANGED` | `Task` | `Normal` | `ActorUserId` | `ITaskNotificationRecipientResolver` | Có | Luôn bật (type `Task`) | `BuildUserActionKey("TASK_CHECKLIST_CHANGED", TaskId, "{Title}:{Action}")` | `Checklist task đã thay đổi` | `Checklist '{ChecklistTitle}' của task '{TaskTitle}' đã {Action}.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| `TaskLabelChangedEvent` | `TaskChangeNotificationHandler` (`TaskChangeNotificationHandler.cs:88`) | `AssignTaskLabelHandler.cs:167`, `RemoveTaskLabelHandler.cs:74` | `TASK_LABEL_ADDED` / `TASK_LABEL_REMOVED` | `Task` | `Low` | `ActorUserId` | `ITaskNotificationRecipientResolver` | Có | Luôn bật (type `Task`) | `BuildUserActionKey(code, TaskId, "{Removed}:{LabelName}")` | `Nhãn mới trên task` / `Nhãn task đã bị gỡ` | `Nhãn '{LabelName}' đã được gắn vào task '{TaskTitle}'.` / `Nhãn '{LabelName}' đã bị gỡ khỏi task '{TaskTitle}'.` | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | Không |
| Job `DeadlineNotificationService` (60s/lần) | `DeadlineNotificationService.ProcessAsync` (`DeadlineNotificationService.cs:142`) | Nền (`DueDate` còn ≤ `DueSoonHours=24h`) | `TASK_DUE_SOON` | `Deadline` | `High` | `Task.ReporterId` | `ITaskNotificationRecipientResolver` | **Không** (`excludeSender: false`) | `TaskReminderEnabled` | `TASK:{TaskId}:DUE_SOON:{DueDate:O}` | `Task sắp đến hạn` | `Task '{Title}' sẽ đến hạn vào {dd/MM/yyyy HH:mm}.` *(múi giờ VN)* | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| Job `DeadlineNotificationService` (60s/lần) | `DeadlineNotificationService.ProcessAsync` (`DeadlineNotificationService.cs:199`) | Nền (`DueDate <= UtcNow`, chưa Done) | `TASK_OVERDUE` | `Deadline` | `High` | `Task.ReporterId` | `ITaskNotificationRecipientResolver` | **Không** (`excludeSender: false`) | `TaskReminderEnabled` | `TASK:{TaskId}:OVERDUE:{DueDate:O}` | `Task đã quá hạn` | `Task '{Title}' đã quá hạn từ {dd/MM/yyyy HH:mm}.` *(múi giờ VN)* | `/projects/{ProjectId}/kanban?boardId={BoardId}&taskId={TaskId}` | **Có** |
| Job `DeadlineNotificationService` (60s/lần) | `DeadlineNotificationService.ProcessOverdueProjectsAsync` (`DeadlineNotificationService.cs:247`) | Nền (`Project.Active` & `EndDate <= UtcNow`) | `PROJECT_OVERDUE` | `Project` | `High` | `Project.ManagerId` | Thành viên active + `ManagerId` | **Không** (`excludeSender: false`) | `ProjectNotificationEnabled` | `PROJECT:{ProjectId}:OVERDUE:{yyyy-MM-dd}` | `Dự án đã quá hạn kết thúc` | `Dự án '{Name}' đã quá thời hạn kết thúc từ {dd/MM/yyyy}. Vui lòng cập nhật tiến độ hoặc gia hạn dự án.` | `/projects/{ProjectId}` | Không |
| Job `DeadlineNotificationService` (60s/lần) | `DeadlineNotificationService.ProcessOverdueProjectsAsync` (`DeadlineNotificationService.cs:284`) | Nền (`EndDate` còn ≤ `DueSoonHours=24h`) | `PROJECT_DUE_SOON` | `Deadline` | `High` | `Project.ManagerId` | Thành viên active + `ManagerId` | **Không** (`excludeSender: false`) | `ProjectNotificationEnabled` | `PROJECT:{ProjectId}:DUE_SOON:{EndDate:O}` | `Dự án sắp hết hạn` | `Dự án '{Name}' sẽ hết hạn vào {dd/MM/yyyy HH:mm}.` *(múi giờ VN)* | `/projects/{ProjectId}` | Không |

---

## 6. Danh sách thao tác KHÔNG bắn thông báo & lý do

| Thao tác nghiệp vụ | Lý do không bắn thông báo |
|---|---|
| Tạo / sửa / xóa **WorkLog** (`CreateWorkLogCommandHandler`) | Ghi nhận giờ công là dữ liệu chấm công nội bộ của người thực hiện, tần suất cao; bắn thông báo sẽ gây nhiễu cho cả nhóm (vẫn ghi `AuditTrail`/`ActivityTrail`). |
| Kéo sắp xếp thứ tự task **trong cùng một cột** (`MoveTaskCommandHandler` với `oldColumnId == request.ColumnId`) | Chỉ thay đổi vị trí hiển thị (`Position`), không thay đổi trạng thái nghiệp vụ (`isChangingColumn == false`). |
| Thêm / gỡ **Watcher** (người theo dõi task) | Thao tác tự đăng ký theo dõi cá nhân; khi có thay đổi trên task, Watcher sẽ tự động nhận thông báo qua `ITaskNotificationRecipientResolver`. |
| Tạo / đổi tên / sắp xếp **KanbanBoard / KanbanColumn** | Thay đổi cấu trúc bảng quản trị, không gắn trực tiếp tới từng công việc cụ thể. |
| Xóa dự án (`DeleteProjectCommand`) | Chỉ áp dụng cho dự án ở trạng thái `Planning` hoặc `Cancelled`; chưa thiết kế thông báo hàng loạt khi soft-delete. |
| Đổi trạng thái các mục con checklist riêng lẻ ngoài sự kiện `Create/Complete/DeleteChecklist` | Tránh bắn quá nhiều thông báo nhỏ liên tục; tổng thể vẫn có `TASK_CHECKLIST_CHANGED`. |

---

## 7. Luồng Web Push End-to-End

Nguồn thực thi:
- Frontend: [webPushService.ts](file:///d:/FeManagement/src/services/webPushService.ts) (`registerAndSubscribe`, `unsubscribe`, `unsubscribeOnLogout`, `resubscribeIfEligible`), [authStorage.ts:342-367](file:///d:/FeManagement/src/services/authStorage.ts#L342-L367) (`logout`), [Login.tsx:123-139](file:///d:/FeManagement/src/views/pages/login/Login.tsx#L123-L139), [DefaultLayout.tsx:39-44](file:///d:/FeManagement/src/layout/DefaultLayout.tsx#L39-L44), [sw.js](file:///d:/FeManagement/public/sw.js).
- Backend: [PushController.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/NotificationChatController/PushController.cs), [NotificationsController.cs:157-238](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/NotificationChatController/NotificationsController.cs#L157-L238), [WebPushService.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/WebPushService.cs), [WebPushClientTransport.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/WebPushClientTransport.cs), [NotificationService.cs:252-278](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs#L252-L278).
- Ràng buộc Unique Index đã xác minh trực tiếp trên PostgreSQL `beepm` (`PostgreSqlUniqueConstraintTests.cs`):
  - `IX_PushSubscriptions_Endpoint`: `CREATE UNIQUE INDEX "IX_PushSubscriptions_Endpoint" ON public."PushSubscriptions" ("Endpoint")`
  - `IX_Notifications_DeduplicationKey`: `CREATE UNIQUE INDEX "IX_Notifications_DeduplicationKey" ON public."Notifications" ("DeduplicationKey") WHERE ("DeduplicationKey" IS NOT NULL)`

```mermaid
sequenceDiagram
    actor User as Nguoi dung (Trinh duyet)
    participant FE as Auth / DefaultLayout / Settings / webPushService
    participant SW as Service Worker (public/sw.js)
    participant API as PushController / NotificationService
    participant DB as PostgreSQL (PushSubscriptions & NotificationSettings)
    participant PushSvc as Browser Push Service (FCM / Mozilla / APNs)

    Note over User,DB: 1. DANG KY LAN DAU (SUBSCRIBE TU SETTINGS)
    User->>FE: Bat cong tac "Thong bao day trinh duyet"
    FE->>User: Notification.requestPermission()
    User-->>FE: Granted
    FE->>API: GET /api/push/public-key (JWT)
    API-->>FE: { publicKey, configured: true }
    FE->>SW: navigator.serviceWorker.register('/sw.js')
    SW->>PushSvc: pushManager.subscribe(applicationServerKey)
    PushSvc-->>SW: PushSubscription { endpoint, keys.p256dh, keys.auth }
    FE->>API: POST /api/push/subscribe { endpoint, p256dh, auth }
    API->>DB: Upsert PushSubscriptions theo Endpoint (unique -> chuyen chu neu doi user) + PushNotificationEnabled = true
    API-->>FE: 200 OK { activeSubscriptions }

    Note over User,DB: 2. DANG XUAT (LOGOUT - KHONG CHAN MANG, KHONG HUY SUB TRINH DUYET)
    User->>FE: Bam Logout (authStorage.logout)
    FE->>SW: pushManager.getSubscription() (KHONG goi subscription.unsubscribe())
    SW-->>FE: endpoint hien tai
    FE->>API: POST /api/push/unsubscribe { endpoint, preserveSetting: true } (timeout 3s, try/catch)
    alt Endpoint thuoc user dang goi
        API->>DB: PushSubscription.IsActive = false (GIU NGUYEN PushNotificationEnabled)
        API-->>FE: 200 OK { deactivated: 1 }
    else Endpoint thuoc user khac
        API-->>FE: 403 Forbidden (Push.UnsubscribeForbidden)
    end
    FE->>API: POST /auth/logout + authStorage.clearAuth()

    Note over User,DB: 3. DANG NHAP / MO LAI APP (LOGIN / REOPEN - TU DONG BO HOAC CHUYEN CHU USER B)
    User->>FE: Login thanh cong (Login.tsx) hoac mo app da co phien (DefaultLayout.tsx)
    FE->>FE: Kiem tra Notification.permission == 'granted' (khong bat popup)
    FE->>API: GET /api/notifications/settings
    API-->>FE: { pushPreferenceEnabled, webPushConfigured, ... }
    alt pushPreferenceEnabled == true AND webPushConfigured == true
        FE->>SW: Lay (hoac tao) PushSubscription hien tai
        FE->>API: POST /api/push/subscribe { endpoint, p256dh, auth }
        API->>DB: Upsert Endpoint -> RefreshSubscription(currentUserId, IsActive=true) (chuyen chu A -> B neu cung trinh duyet)
        API-->>FE: 200 OK
    end

    Note over API,User: 4. GUI THONG BAO & XU LY LOI
    API->>DB: Luu Notification + NotificationRecipients (commit truoc)
    API->>User: SignalR NotificationReceivedAsync (realtime neu dang mo tab)
    alt NotificationCode thuoc ImportantCodes AND PushNotificationEnabled == true
        API->>DB: Lay cac PushSubscriptions IsActive == true cua user
        loop Moi thiet bi cua user
            API->>PushSvc: WebPushClient.SendNotificationAsync (VAPID JWT + ma hoa payload)
            alt 201 Created (Delivered)
                PushSvc-->>API: OK
                API->>DB: MarkDelivered() (FailureCount=0, LastUsedAt=UtcNow)
                PushSvc->>SW: Push Event (JSON { title, body, url, tag, notificationId })
                SW->>User: self.registration.showNotification(...)
            else 404 NotFound / 410 Gone
                PushSvc-->>API: 404/410
                API->>DB: sub.Deactivate() (IsActive = false)
            else Loi mang / 5xx (TransientFailure)
                PushSvc-->>API: Exception / 5xx
                API->>DB: sub.RecordTransientFailure(MaxFailureCount=5) -> tu Deactivate neu >= 5
                Note right of API: Bat trong try/catch, KHONG lam fail nghiep vu chinh
            end
        end
    end

    Note over User,SW: 5. CLICK THONG BAO
    User->>SW: Click thong bao he dieu hanh (notificationclick)
    SW->>SW: Tim tab dang mo cung origin -> focus() + navigate(url) hoac openWindow(url)
```

---

## 8. Sequence Diagram End-to-End (Dự án → Thành viên → Task → Review → Done)

```mermaid
sequenceDiagram
    actor PM as Quan ly du an (PM)
    actor Emp as Nhan vien (Assignee)
    participant API as Backend API + MediatR + Guards
    participant DB as PostgreSQL
    participant Notif as NotificationService (In-App + SignalR + WebPush)

    PM->>API: POST /api/v1/projects (ManagerId=PM, MemberIds=[Emp])
    API->>DB: Tao Project + KanbanBoard + 4 Cot + ProjectMembers(PM=ProjectManager, Emp=Member)
    API->>Notif: ProjectMemberAddedEvent -> PROJECT_MEMBER_ADDED (In-App + SignalR + Web Push)
    Notif-->>Emp: Thong bao duoc them vao du an

    PM->>API: POST /api/v1/projects/{id}/start
    API->>DB: Planning -> Active
    API->>Notif: ProjectStatusChangedEvent -> PROJECT_STATUS_CHANGED (In-App + SignalR)

    PM->>API: POST /api/v1/projects/{id}/tasks (AssigneeIds=[Emp], DueDate)
    API->>API: ProjectGuard -> MemberCheck -> TaskStatusMapper -> WipLimitChecker -> TaskScheduleValidator -> AssigneeMemberCheck
    API->>DB: Tao TaskItem (Todo) + TaskAssignment(Emp)
    API->>Notif: TaskCreatedEvent (tru Emp) + TaskAssignedEvent -> TASK_ASSIGNED (High + Web Push)
    Notif-->>Emp: Thong bao duoc giao viec (In-App + Web Push)

    Emp->>API: PUT /api/v1/tasks/{id}/move (InProgress)
    API->>API: ProjectGuard -> MemberCheck -> WIP -> Predecessor Done Check
    API->>DB: Status = InProgress
    API->>Notif: TaskMovedEvent -> TASK_MOVED (In-App + SignalR)

    Emp->>API: PUT /api/v1/tasks/{id}/move (Review)
    API->>DB: Status = Review
    API->>Notif: TaskMovedEvent -> TASK_MOVED (In-App + SignalR)
    Notif-->>PM: Task da chuyen sang Review

    alt PM yeu cau chinh sua (Reject)
        PM->>API: POST /api/v1/tasks/{id}/review/reject { reason (>=5 ky tu) }
        API->>API: Check Status==Review + Admin/PM/Reporter + MoveTask(InProgress, SuppressMovedNotification=true)
        API->>DB: Status = InProgress + Audit + Activity
        API->>Notif: TASK_REJECTED (High + Web Push, KHONG trung TASK_MOVED)
        Notif-->>Emp: Thong bao yeu cau sua lai + ly do
    else PM phe duyet (Approve / Move Review -> Done)
        PM->>API: POST /api/v1/tasks/{id}/review/approve (hoac MoveTask Review->Done)
        API->>API: Check Subtasks Done + Checklist 100% + OldStatus==Review + Admin/PM/Reporter + Chống tự duyệt
        API->>DB: Status = Done + Audit + Activity
        API->>Notif: TaskCompletedEvent(IsApproved=true) -> TASK_APPROVED (Web Push; TaskMovedEventHandler tu bo qua)
        Notif-->>Emp: Thong bao phe duyet hoan thanh (dung 1 thong bao)
    end
```

---

## 9. Vấn đề còn lại

| # | Mô tả vấn đề | Vị trí code | Ảnh hưởng | Mức độ |
|---|---|---|---|---|
| 1 | Migration lịch sử tạo trùng bảng `MessageAttachments` khi chạy EF migration từ DB trắng hoàn toàn. | `EnterpriseTaskManagement.Infrastructure/Migrations/20261007144657_FixConversation.cs:15` vs `20260802033348_InitialCreate.cs:1118` | `dotnet ef database update` trên DB rỗng 100% bị dừng ở migration cũ này (không ảnh hưởng DB đã tồn tại `beepm` hay 2 migration mới). | **Trung bình** |
| 2 | `TaskMovedEventHandler`, `TaskCommentAddedEventHandler` và `TaskCommentReplyAddedEventHandler` chưa truyền `deduplicationKey` khi gọi `SendToUsersAsync`. | `TaskMovedEventHandler.cs:56`, `TaskCommentAddedEventHandler.cs:73,105`, `TaskCommentReplyAddedEventHandler.cs:71` | Nếu client retry 2 request y hệt trong vài mili-giây cho Move hoặc Comment, vẫn có khả năng tạo 2 thông báo giống nhau (các thao tác Project, Assign, Update, Reject, Import, Dependency đã có `DeduplicationKey`). | **Thấp** |
| 3 | `ApproveReview` và `RejectReview` trên `TaskController` dùng `[Authorize]` cấp Controller mà chưa gắn Policy chuyên biệt như `TASK.MOVE` (hiện đang kiểm tra vai trò chặt trong Handler). | [TaskController.cs:244-263](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/TaskController/TaskController.cs#L244-L263) | Về bảo mật đã an toàn nhờ check `Admin/PM/Reporter` tại Handler + `ProjectAccessBehavior`, nhưng chưa đồng nhất style gắn `[Authorize(Policy = ...)]` như các endpoint còn lại trên `TaskController`. | **Thấp** |
| 4 | 3 task cũ trên DB `beepm` có `DueDate > Project.EndDate` phát sinh trước khi có `TaskScheduleValidator`. | Dữ liệu DB `beepm` (khảo sát V13) | Khi sửa các task cũ này sẽ cần điều chỉnh lại ngày task hoặc gia hạn dự án cho hợp lệ. | **Thấp** |
| 5 | Web Push phụ thuộc cấu hình cặp khóa VAPID ở biến môi trường / User Secrets và yêu cầu HTTPS (hoặc `localhost`). | [WebPushOptions.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Common/Settings/WebPushOptions.cs) | Nếu triển khai quên nạp khóa VAPID, hệ thống bỏ qua push an toàn (ghi warning log) và hiển thị cảnh báo trên trang Cài đặt FE. | **Thấp** |
