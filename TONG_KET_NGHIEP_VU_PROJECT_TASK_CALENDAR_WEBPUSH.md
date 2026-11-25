# TỔNG KẾT CHI TIẾT NGHIỆP VỤ: TẠO PROJECT → TẠO TASK → LỊCH CÔNG VIỆC & WEB PUSH

> **Thời điểm cập nhật:** 25/11/2026 *(đồng bộ sau hoàn tất `simplify-1` → `simplify-5`)*  
> **Phạm vi đối chiếu:** Trực tiếp trên mã nguồn thực tế của Backend (`D:\EnterpriseTaskManagement`) và Frontend (`D:\FeManagement`).  
> **Mục tiêu tài liệu:** Khai báo chính xác 100% hành vi **hiện hành** của hệ thống sau đơn giản hóa: **cho phép ai làm gì**, **chặn ai vì lý do gì**, **điều kiện thành công / cảnh báo (`warnings`) / mã lỗi thất bại**, **cơ chế Lịch công việc**, **Báo cáo hiệu suất**, và **toàn cảnh Web Push Notification (đã tắt mức B bằng cấu hình, danh sách file/bảng giữ lại để xóa sau)**.

---

## MỤC LỤC

1. [Cơ chế phân quyền & kiểm soát truy cập 4 lớp](#1-cơ-chế-phân-quyền--kiểm-soát-truy-cập-4-lớp)
2. [Nghiệp vụ Dự án (Project): Tạo → Cập nhật → Vòng đời → Thành viên & Đổi PM → Xóa](#2-nghiệp-vụ-dự-án-project-tạo--cập-nhật--vòng-đời--thành-viên--đổi-pm--xóa)
3. [Nghiệp vụ Công việc (Task & Kanban): Tạo → Import 7 cột → Sửa → Phân công → Kéo thả & Kiểm duyệt](#3-nghiệp-vụ-công-việc-task--kanban-tạo--import-7-cột--sửa--phân-công--kéo-thả--kiểm-duyệt)
4. [Nghiệp vụ Lịch công việc (Calendar View)](#4-nghiệp-vụ-lịch-công-việc-calendar-view)
5. [Toàn cảnh Thông báo & Web Push Notification (Trạng thái ĐÃ TẮT mức B)](#5-toàn-cảnh-thông-báo--web-push-notification-trạng-thái-đã-tắt-mức-b)
6. [Ma trận tổng hợp quyền theo vai trò & Màn dùng chung (Nhóm C)](#6-ma-trận-tổng-hợp-quyền-theo-vai-trò--màn-dùng-chung-nhóm-c)
7. [Bảng tra cứu mã lỗi chuẩn hiện hành](#7-bảng-tra-cứu-mã-lỗi-chuẩn-hiện-hành)

---

## 1. Cơ chế phân quyền & kiểm soát truy cập 4 lớp

Mọi yêu cầu từ Frontend tới Backend (Project, Task, Calendar, Reports, Admin) đều đi qua chuỗi kiểm tra tập trung gồm **4 lớp bảo vệ**:

```mermaid
flowchart LR
    A["1. JWT & Session DB<br/>(OnTokenValidated)"] --> B["2. Controller Policy &<br/>AuthorizePermission"]
    B --> C["3. ProjectAccessBehavior<br/>(Scope + Member + CanWrite)"]
    C --> D["4. ProjectGuard, TaskFieldAuthorization<br/>& Handler Business Rules"]
```

| Lớp | Thành phần thực thi | Nhiệm vụ kiểm soát | Phản hồi khi bị chặn |
|---|---|---|---|
| **Lớp 1: Xác thực phiên** | `JwtBearerEvents.OnTokenValidated` (`Program.cs`) | Kiểm tra chữ ký JWT, hạn token (`ClockSkew = Zero`) và phiên `session_id` còn `IsActive` trong DB (chưa bị revoke/logout). | `401 Unauthorized` (`Auth.Unauthorized`) |
| **Lớp 2: Quyền chức năng (RBAC)** | `[Authorize(Policy = "...")]`, `[Authorize(Roles = "...")]`, `CustomAuthorizationMiddlewareResultHandler` + `AuthorizationBehavior` + FE `RouteAccessGuard` | Kiểm tra quyền (`PROJECT.CREATE`, `TASK.CREATE`, `TASK.MOVE`, `USER.VIEW`, `ROLE.VIEW`, `REPORT.VIEW`, ...) hoặc vai trò Admin (VD `/sessions` chỉ cho `SUPER_ADMIN`/`ADMINS`). | `403 Forbidden` (`Auth.Forbidden` / `Session.AdminRequired`) kèm **tên chính xác quyền/vai trò đang thiếu**. FE `axiosClient` chỉ redirect `/403` cho `GET` chính của trang; các dropdown phụ đặt `skipAuthRedirect403: true` để không đá văng user ở màn dùng chung. |
| **Lớp 3: Phạm vi tài nguyên dự án** | `ProjectAccessBehavior` + `ProjectAccessService` | 1. Kiểm tra dự án/task/attachment/checklist/comment/label/dependency/worklog có thuộc phạm vi dự án user được phép xem không.<br/>2. Với lệnh ghi (`*Command`), bắt buộc người gọi là **Member active / PM / Admin**.<br/>3. Chặn ghi nếu dự án không ở trạng thái `Planning` hoặc `Active` (`CanWriteAsync`). | - Ngoài phạm vi: **`404 NotFound` (`Project.NotFound`)** *(cố ý ẩn sự tồn tại dự án, ghi Audit `Reject`)*<br/>- Không phải thành viên: `403 Forbidden` (`Project.NotMember`)<br/>- Dự án khóa ghi: `400 Validation` (`Project.NotWritable`) |
| **Lớp 4: Luật nghiệp vụ chi tiết** | `ProjectGuard`, `TaskFieldAuthorization`, `TaskScheduleValidator`, `WipLimitChecker`, `TaskStatusMapper`, từng Handler | Kiểm tra bảng trạng thái dự án × thao tác, lịch dự án/task, cảnh báo mềm (`warnings`), WIP Limit, cổng `Review → Done`, chống tự duyệt, phân quyền theo 2 nhóm trường Task. | `400 Validation` / `403 Forbidden` / `404 NotFound` / `409 Conflict` kèm thông báo tiếng Việt chi tiết *(hoặc `200/201` kèm mảng `warnings` màu vàng cho quy tắc mềm)* |

### Các nhóm vai trò tham gia luồng Project – Task – Calendar

| Nhóm người dùng | Cách hệ thống nhận diện trong code | Phạm vi nhìn thấy dự án (`ProjectAccessService.ApplyScope`) |
|---|---|---|
| **Admin** | `_currentUser.IsAdmin` (`SUPER_ADMIN`, `ADMINS`, `ADMIN`, `ADMINISTRATOR`) | **Toàn bộ** dự án trong hệ thống |
| **Quản lý phòng ban (Department Manager)** | `Department.ManagerUserId == currentUserId / employeeId` | Dự án thuộc phòng ban mình quản lý + dự án mình làm PM/Member *(nếu không phải PM/Member dự án thì chỉ xem — read-only)* |
| **Quản lý dự án (PM)** | `Project.ManagerId == currentUserId / employeeId` | Dự án mình quản lý + dự án mình là thành viên |
| **Người giao việc (Reporter)** | `TaskItem.ReporterId == currentUserId` | Trong phạm vi dự án mình tham gia (có quyền sửa 5 trường, gia hạn task quá hạn, phân công, duyệt/từ chối/mở lại task do mình tạo) |
| **Thành viên dự án (Member / Assignee)** | Có bản ghi `ProjectMembers` với `IsActive = true` | **Chỉ** các dự án mình đang là thành viên active |
| **Nhân viên ngoài dự án (Non-member)** | Không phải Admin, không phải Dept Manager của phòng chứa dự án, không phải PM, không có trong `ProjectMembers` | **Không thấy** trong danh sách; gõ trực tiếp ID dự án/task sẽ nhận `404 Project.NotFound` |

---

## 2. Nghiệp vụ Dự án (Project): Tạo → Cập nhật → Vòng đời → Thành viên & Đổi PM → Xóa

### 2.1. Tạo dự án mới (`POST /api/v1/projects`)

- **File xử lý:** `ProjectController.cs` → `CreateProjectCommand.cs` → `CreateProjectCommandHandler.cs`
- **Ai được phép:** Tài khoản có quyền **`PROJECT.CREATE`**.
- **Ai bị chặn:** Mọi tài khoản không có quyền `PROJECT.CREATE` (ví dụ Employee thông thường) → `403 Forbidden` (`Auth.Forbidden`, nêu rõ thiếu quyền `PROJECT.CREATE`).

#### Điều kiện & quy trình khi thành công
1. Phòng ban (`DepartmentId`) tồn tại, chưa xóa mềm và đang `IsActive = true`.
2. Mã dự án (`Code`) chưa trùng với dự án nào trong hệ thống.
3. `Project.Create(...)` hợp lệ (tên, ngày bắt đầu, ngày kết thúc `>= StartDate` nếu có, độ ưu tiên, `ManagerId`). Trạng thái khởi tạo mặc định là **`Planning`**.
4. Hệ thống **tự động thêm `ManagerId` (PM) vào `ProjectMembers`** với vai trò `ProjectManager` (`EnsureManagerMember`), sau đó thêm các `MemberIds` còn lại (cho phép thêm nhân viên liên phòng ban).
5. **Tự động tạo bảng Kanban mặc định**: tên `"Main Board"` (`IsDefault = true`) kèm 4 cột chuẩn (`Todo`, `InProgress`, `Review`, `Done`).
6. Ghi `AuditLog` (`ProjectManagement / Project / Create`) + `ActivityLog` (`ProjectCreated`).
7. Lưu DB trong cùng 1 transaction (`SaveChangesAsync`).
8. Phát `ProjectMemberAddedEvent` (`PROJECT_MEMBER_ADDED` — In-App + SignalR) tới toàn bộ thành viên được thêm (kể cả PM nếu PM khác người tạo).

#### Các trường hợp thất bại
| Tình huống | HTTP | Mã lỗi |
|---|---|---|
| Không có quyền `PROJECT.CREATE` | `403` | `Auth.Forbidden` |
| Phòng ban không tồn tại / đã bị xóa | `404` | `Department.NotFound` |
| Phòng ban đang ngừng hoạt động (`IsActive = false`) | `400` | `Department.Inactive` |
| Trùng mã dự án | `409` / `400` | `Project.CodeDuplicate` |
| Dữ liệu ngày/tên/mã không hợp lệ | `400` | Lỗi validation của `Project.Create` |

---

### 2.2. Xem danh sách & Chi tiết dự án

- **Endpoints:** `GET /api/v1/projects`, `GET /api/v1/projects/{projectId}`, `GET /api/v1/projects/{projectId}/progress`, `.../statistics`, `.../boards`, `.../boards/{boardId}`, `.../members`.
- **Ai được xem:** Admin (tất cả); Department Manager / PM / Member active (theo `ApplyScope`).
- **Ai bị chặn:** Người ngoài dự án gọi thẳng `GET /api/v1/projects/{id}` hoặc endpoint con → **`404 NotFound` (`Project.NotFound`)** nhằm ẩn sự tồn tại dự án (kèm Audit `Reject`); FE hiển thị `ErrorStatusPage` nêu rõ lý do + nút **Quay về trang chủ (Dashboard)**.

---

### 2.3. Cập nhật thông tin & Gia hạn dự án (`PUT /api/v1/projects/{projectId}`)

- **File xử lý:** `UpdateProjectCommand.cs`, `UpdateProjectCommandHandler.cs` + `ProjectGuard.cs`
- **Payload hiện hành (`UpdateProjectRequest`):** `Name`, `Description`, `StartDate`, `EndDate`, `Priority`. *(Đã gỡ `ManagerId` khỏi form cập nhật dự án theo S14; việc đổi PM được tách sang API riêng chỉ cho Admin ở Mục 2.5).*
- **Ai được phép:** Có quyền **`PROJECT.UPDATE`** **VÀ** phải là **Admin hoặc PM của chính dự án đó**.
- **Ai bị chặn:**
  - Không có quyền `PROJECT.UPDATE` → `403 Auth.Forbidden`.
  - Thành viên thường (không phải PM/Admin) → `403 Project.UpdateForbidden` (hoặc `403 Project.OnHoldManagerRequired` nếu đang `OnHold`).
  - Dự án đang **`Completed`** hoặc **`Cancelled`** → **chặn cả PM lẫn Admin** (`400 Project.ClosedBlocked`, thông điệp hướng dẫn rõ: *"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi"*).

#### Ràng buộc khi sửa ngày
1. **Dời `StartDate` về sau:** Nếu còn task chưa hoàn thành có `StartDate < StartDate mới` → chặn (`400 Project.TasksBeforeStartDate`).
2. **Rút ngắn `EndDate`:** Nếu còn task chưa hoàn thành có `DueDate > EndDate mới` → chặn (`400 Project.TasksExceedEndDate`).
3. **Gia hạn dự án quá hạn (`Active` có `EndDate < hiện tại`):** Admin/PM được phép kéo dài `EndDate` để đồng bộ tiến độ.
4. **Thông báo:** Nếu có trường thực sự thay đổi, phát `ProjectUpdatedEvent` (`PROJECT_UPDATED` — In-App + SignalR).

---

### 2.4. Vòng đời trạng thái dự án & Ma trận `ProjectGuard`

**5 giá trị enum thật của `ProjectStatus`:** `Planning (1)`, `Active (2)`, `OnHold (3)`, `Completed (4)`, `Cancelled (5)`.

```mermaid
stateDiagram-v2
    [*] --> Planning : CreateProject (PM tự vào ProjectMembers)
    Planning --> Active : start / activate (PM, Admin)
    Planning --> Cancelled : cancel + reason (PM, Admin)
    Active --> OnHold : hold / onhold / deactivate + reason (PM, Admin)
    OnHold --> Active : resume / activate (PM, Admin)
    Active --> Completed : complete (PM, Admin; hộp xác nhận nếu còn task)
    Active --> Cancelled : cancel + reason (PM, Admin)
    OnHold --> Cancelled : cancel + reason (PM, Admin)
    Completed --> Active : reopen (CHỈ ADMIN)
    Cancelled --> Active : reopen (CHỈ ADMIN)
```

#### Quyền đổi trạng thái (`ChangeProjectStatusCommandHandler.cs`)
- **`start`, `hold`/`onhold`/`deactivate`, `resume`, `complete`, `cancel`:** yêu cầu quyền **`PROJECT.CLOSE`** + phải là **Admin hoặc PM của dự án** (Member thường bị `403 Project.StatusChangeForbidden`).
- **Hoàn thành (`complete` — S7):**
  - Không còn chặn cứng phía FE theo `progress < 100`.
  - Khi còn task chưa `Done` và `force = false` → BE trả `400 Project.IncompleteTasksExist` nêu rõ số task chưa xong (không nhắc tham số kỹ thuật `"force"`).
  - FE (`Projects.tsx`) mở hộp thoại xác nhận: *"Dự án '...' vẫn còn N công việc chưa hoàn thành. Bạn vẫn muốn hoàn thành dự án?"* → đồng ý thì gửi `force = true` → BE hoàn thành dự án và ghi rõ số task tồn đọng vào `AuditLog` & `ActivityLog`.
- **Mở lại (`reopen`):** yêu cầu quyền **`PROJECT.REOPEN`** **VÀ bắt buộc là Admin**. **PM cũng bị chặn** với **`403 Forbidden` (`Project.ReopenRequiresAdmin`)**.
- **Xung đột đồng thời (`xmin`):** trả `409 Conflict` (`Project.ConcurrencyConflict`).

#### Bảng `ProjectGuard`: Trạng thái dự án × Thao tác được phép

| Trạng thái dự án | Tạo / Import Task (`CreateOrImportTask`) | Sửa / Gán / Xóa Task (`ModifyTask`) | Di chuyển / Duyệt Task (`MoveTask`) | Quản trị thành viên (`ManageMembers`) | Cập nhật / Gia hạn dự án (`UpdateProject`) | Xóa mềm dự án (`DeleteProject`) |
|---|---|---|---|---|---|---|
| **`Planning`** | ✅ Member, PM, Admin | ✅ Theo `TaskFieldAuthorization` | ✅ Member, PM, Admin | ✅ PM, Admin *(đổi PM chỉ Admin)* | ✅ PM, Admin | ✅ Quyền `PROJECT.DELETE` |
| **`Active` (còn hạn)** | ✅ Member, PM, Admin | ✅ Theo `TaskFieldAuthorization` | ✅ Member, PM, Admin | ✅ PM, Admin *(đổi PM chỉ Admin)* | ✅ PM, Admin | ❌ Chặn (`CannotDeleteActiveProject`) |
| **`Active` (đã quá `EndDate` — S5)** | ✅ **Cho phép + Cảnh báo vàng (`warnings`)** *(kể cả đặt `DueDate >= hôm nay`)* | ✅ Cho phép | ✅ Cho phép | ✅ PM, Admin *(đổi PM chỉ Admin)* | ✅ PM, Admin *(có thể gia hạn)* | ❌ Chặn |
| **`OnHold`** | ❌ Chặn (`400 Project.OnHoldBlocked`) | ❌ Chặn (`400 Project.OnHoldBlocked`) | ❌ Chặn (`400 Project.OnHoldBlocked`) | ✅ **Chỉ PM, Admin** *(Member bị `403`)* | ✅ **Chỉ PM, Admin** *(Member bị `403`)* | ❌ Chặn |
| **`Completed`** | ❌ Chặn kể cả Admin (`400 Project.ClosedBlocked`, hướng dẫn Admin Reopen) | ❌ Chặn | ❌ Chặn | ❌ Chặn | ❌ Chặn | ❌ Chặn |
| **`Cancelled`** | ❌ Chặn kể cả Admin (`400 Project.ClosedBlocked`, hướng dẫn Admin Reopen) | ❌ Chặn | ❌ Chặn | ❌ Chặn | ❌ Chặn | ✅ Quyền `PROJECT.DELETE` |

---

### 2.5. Quản lý thành viên & Chuyển giao Quản lý dự án (PM)

| Thao tác | Endpoint | Quyền & Vai trò bắt buộc | Quy tắc & Hiệu ứng khi thành công | Trường hợp bị chặn |
|---|---|---|---|---|
| **Thêm thành viên** | `POST /api/v1/projects/{id}/members` | Policy `PROJECT_MEMBER.ADD` + **Admin hoặc PM** | - User & EmployeeProfile phải tồn tại.<br/>- Nếu từng bị gỡ (`IsActive = false`) → **khôi phục lại**.<br/>- Ghi Audit + Activity + bắn `PROJECT_MEMBER_ADDED` (In-App + SignalR). | - Không phải PM/Admin → `403 ProjectMember.AddForbidden`<br/>- Dự án `Completed`/`Cancelled` → `400 Project.ClosedBlocked`<br/>- Đã là thành viên active → `400/409 ProjectMemberAlreadyExists` |
| **Gỡ thành viên** | `DELETE /api/v1/projects/{id}/members/{userId}` | Policy `PROJECT_MEMBER.REMOVE` + **Admin hoặc PM** | - FE hiện cảnh báo số task đang giao trước khi xác nhận.<br/>- Soft-remove `ProjectMember` (`IsActive = false`) và **tự động hủy phân công toàn bộ task active** của người đó trong dự án.<br/>- Bắn `PROJECT_MEMBER_REMOVED` tới người bị gỡ + bắn `TASK_UNASSIGNED` (`NotifyOwnersOnly = true`) cho PM/Reporter của từng task bị hủy phân công. | - Không phải PM/Admin → `403 ProjectMember.RemoveForbidden`<br/>- Cố gỡ chính PM của dự án → **`400 Project.CannotRemoveManager`**<br/>- Dự án `Completed`/`Cancelled` → `400 Project.ClosedBlocked` |
| **Đổi Quản lý dự án (S14)** | `POST /api/v1/projects/{id}/change-manager` | **CHỈ ADMIN** (`_currentUser.IsAdmin`; nút *"Đổi Quản lý dự án"* tại `ProjectMembers.tsx`) | - Tự động thêm hoặc nâng PM mới vào `ProjectMembers` với vai trò `ProjectManager`.<br/>- **Giữ PM cũ làm thành viên thường (`Developer`)** trong dự án.<br/>- Ghi Audit + Activity + phát `PROJECT_MEMBER_ADDED` (nếu là thành viên mới) và `PROJECT_UPDATED`. | - Non-Admin (kể cả PM hiện tại) → **`403 Project.ChangeManagerRequiresAdmin`**<br/>- Dự án `Completed`/`Cancelled` → `400 Project.ClosedBlocked`<br/>- Nhân sự không tồn tại / inactive → `ProjectMember.EmployeeNotFound` |

---

## 3. Nghiệp vụ Công việc (Task & Kanban): Tạo → Import 7 cột → Sửa → Phân công → Kéo thả & Kiểm duyệt

### 3.1. Tạo công việc đơn (`POST /api/v1/projects/{projectId}/tasks`)

- **File xử lý:** `TaskController.cs` → `CreateTaskCommand.cs` → `CreateTaskCommandHandler.cs`
- **Ai được phép:** Tài khoản có quyền **`TASK.CREATE`** **VÀ** là **Thành viên active / PM / Admin** của dự án.
- **Ai bị chặn:** Không có quyền `TASK.CREATE` (`403 Auth.Forbidden`); không thuộc dự án (`404 Project.NotFound` / `403 Project.NotMember`); dự án `OnHold`/`Completed`/`Cancelled` (`400`).

#### Chuỗi kiểm tra tuần tự khi tạo Task (10 bước)
1. **Xác thực JWT:** `ReporterId = _currentUser.UserId`.
2. **Kiểm tra Project & `ProjectGuard`:** Dự án tồn tại, cho phép `CreateOrImportTask`. Nếu dự án `Active` đã quá `EndDate` → **không chặn**, thu cảnh báo qua `ProjectGuard.GetWarnings(...)` (S5).
3. **Kiểm tra thành viên:** `EnsureMemberOrManagerAsync` xác nhận Member/PM/Admin.
4. **Kiểm tra Board & Column:** Board thuộc Project, Column thuộc Board.
5. **Ánh xạ trạng thái & Cấm tạo thẳng vào Done:** Dùng `TaskStatusMapper.FromColumnType(column.ColumnType)`; nếu cột đích là `Done` → **chặn** `400 Task.CannotCreateDirectlyInDone`.
6. **Kiểm tra WIP Limit (`WipLimitChecker`):** `số task hiện tại + 1 > WipLimit` → chặn `400 Task.WipLimitExceeded`.
7. **Kiểm tra Lịch & Subtask (`TaskScheduleValidator`, `rejectPastDueDate: true`):**
   - `StartDate <= DueDate` (sai → `400 Task.InvalidDateRange`).
   - `DueDate >= hôm nay (UTC)` (sai → `400 Task.DueDateInPast`).
   - `StartDate >= Project.StartDate` (sai → `400 Task.StartDateBeforeProject`).
   - `DueDate <= Project.EndDate`:
     - Nếu dự án đang **`Active` và đã quá `EndDate`** (S5) → **cho phép + thêm cảnh báo vàng (`warnings`)** để team tạo được việc mới (datepicker FE cũng tự bỏ giới hạn `max`).
     - Các trường hợp còn lại (dự án `Planning` hoặc `Active` còn hạn) → **chặn `400 Task.DueDateAfterProject`**.
   - Nếu có `ParentTaskId` (S3): kiểm tra cùng dự án (`Task.InvalidParent`) và chống vòng lặp cha–con (`Task.ParentCycle`); **không chặn lệch ngày cha–con**.
8. **Kiểm tra `StoryPoint >= 0` và `EstimateHour >= 0`.**
9. **Kiểm tra từng Assignee (`AssigneeIds`):** Phải là thành viên active/PM hợp lệ (`400 Task.InvalidAssignee`).
10. **Lưu DB, ghi Audit/Activity & Phát sự kiện:** Phát `TaskCreatedEvent` (`TASK_CREATED` — trừ assignees để tránh trùng) và `TaskAssignedEvent` (`TASK_ASSIGNED` — In-App + SignalR). Trả `TaskCard` kèm mảng `warnings` để FE hiện toast vàng (`showWarningToasts`).

---

### 3.2. Import công việc hàng loạt từ CSV 7 cột (`POST /api/v1/projects/{projectId}/tasks/import`)

- **File xử lý:** `BulkImportTasksCommandHandler.cs` + FE `ImportTaskModal.tsx`
- **Ai được phép:** Quyền **`TASK.CREATE`** + Thành viên active / PM / Admin (cho phép trên `Planning`, `Active` còn hạn, và `Active` quá hạn kèm cảnh báo vàng).
- **Cột đích mặc định:** Cột `Todo` trên Board đầu tiên của dự án.
- **Định dạng chuẩn 7 cột (S13):** `Title, Description, Priority, StartDate, DueDate, StoryPoint, EstimateHour` *(đã bỏ cột thứ 8 `AssigneeEmails` — nếu file cũ có cột 8 sẽ tự bỏ qua, mọi task import tạo ở trạng thái chưa phân công)*.
- **Thứ tự validate từng dòng (nghiêm ngặt, dừng ở lỗi đầu tiên của dòng):**
  1. **Tiêu đề rỗng** → `Task.TitleRequired`
  2. **Trùng tiêu đề** trong file (`Task.DuplicateInFile`) hoặc trong dự án (`Task.DuplicateInProject`)
  3. **Parse ngày** `StartDate` (`Task.InvalidStartDate`) / `DueDate` (`Task.InvalidDueDate`) — hỗ trợ `dd/MM/yyyy`, `yyyy-MM-dd`
  4. **`TaskScheduleValidator`** (`rejectPastDueDate: true`) → `Task.InvalidDateRange`, `Task.DueDateInPast`, `Task.StartDateBeforeProject`, `Task.DueDateAfterProject` *(hoặc thu `warnings` nếu dự án `Active` đã quá hạn)*
  5. **WIP Limit cộng dồn (`WipLimitChecker`)** → **chỉ cộng dồn cho dòng đã vượt qua bước 1–4**; vượt giới hạn cột `Todo` → `Task.WipLimitExceeded`
- **Sau khi import thành công (`successCount > 0`):** Ghi Audit + Activity + phát **duy nhất 1 thông báo tổng hợp** `TASK_IMPORTED` cho PM (chỉ khi người import ≠ PM). Trả `BulkImportResultDto` kèm `warnings`.

---

### 3.3. Chỉnh sửa thông tin công việc (`PUT /api/v1/tasks/{taskId}`)

- **File xử lý:** `UpdateTaskCommandHandle.cs` + nguồn chân lý phân quyền `TaskFieldAuthorization.cs` (S8)
- **Phân quyền 2 nhóm (`TaskFieldAuthorization.cs`):**
  - **Nhóm "Nội dung & lịch"** (`Title`, `Description`, `Priority`, `StartDate`, `DueDate`, `Assignees`): **Chỉ Admin, PM của dự án, hoặc Reporter** (kèm quyền `TASK.UPDATE`).
  - **Nhóm "Làm việc"** (`MoveColumn`, `Checklist`, `WorkLog`, `Comment`, `Attachment`): **Mọi thành viên active của dự án**.
- **Ai bị chặn:**
  - **Assignee / Member thường** cố sửa bất kỳ trường nào trong 5 trường thông tin → **`403 Forbidden` (`Task.FieldUpdateForbidden`)** nêu rõ tên các trường bị cấm.
- **Quy tắc gia hạn & lịch (S2, S3, S4, S5):**
  - **Task quá hạn (S4):** **Reporter cùng Admin và PM đều được gia hạn `DueDate`** (đã gỡ `Task.DueDateLocked`). Assignee vẫn bị chặn `403 Task.FieldUpdateForbidden`.
  - **Subtask (S3):** Không chặn lệch ngày cha–con; giữ chống vòng lặp `Task.ParentCycle` và `Task.InvalidParent`.
  - **Dependency Finish-to-Start (S2):** Nếu sửa ngày gây lệch (`Predecessor.DueDate > Successor.StartDate`) → **vẫn lưu thành công**, trả cảnh báo trong `warnings` để FE hiện toast vàng (không còn chặn `Task.DependencyDateConflict`).
  - **Dự án `Active` quá `EndDate` (S5):** Sửa `DueDate > Project.EndDate` trả `warnings` thay vì chặn.
- **Khi thành công:** Ghi Audit + Activity + phát **duy nhất 1** `TaskUpdatedEvent` (`TASK_UPDATED`) gộp toàn bộ trường thay đổi (`cũ → mới`, định dạng giờ Việt Nam `Asia/Ho_Chi_Minh`).

---

### 3.4. Phân công / Gỡ người thực hiện (`PUT /api/v1/tasks/{taskId}/assignees`)

- **File xử lý:** `AssignTaskCommandHandle.cs` (dùng chung `TaskFieldAuthorization.CanManageContentAndSchedule`)
- **Ai được phép:** Quyền **`TASK.ASSIGN`** **VÀ** phải là **Admin, PM, hoặc Reporter**.
- **Ai bị chặn:** Member/Assignee thường (`403 Task.AssigneeForbidden`); dự án `OnHold`/`Completed`/`Cancelled` (`400`); bất kỳ `EmployeeId` nào không phải thành viên active/PM (`400 Task.InvalidAssignee`).
- **Khi thành công:** Chỉ ghi Audit/Activity khi có thay đổi; phát `TASK_ASSIGNED` (người mới gán) và `TASK_UNASSIGNED` (người bị gỡ) — In-App + SignalR.

---

### 3.5. Di chuyển cột Kanban & Cổng Phê duyệt (`MoveTask`, `ApproveReview`, `RejectReview`)

- **Endpoints:** `PUT /api/v1/tasks/{taskId}/move` (Policy `TASK.MOVE`), `POST /api/v1/tasks/{taskId}/review/approve`, `POST /api/v1/tasks/{taskId}/review/reject` (`{ reason }`).
- **File xử lý:** `MoveTaskCommandHandler.cs`, `ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`.

```mermaid
flowchart LR
    T["Todo"] -->|"Member / PM / Admin<br/>(Mặc định KHÔNG chặn bởi tiền nhiệm - S1)"| IP["InProgress"]
    IP -->|"Member / PM / Admin<br/>(Nộp kiểm duyệt)"| RV["Review"]
    RV -->|"Approve / Kéo sang Done<br/>CHỈ Admin / PM / Reporter<br/>+ Checklist 100% + Subtasks Done<br/>+ Predecessors Done + Chống tự duyệt"| DN["Done"]
    RV -->|"Reject (Lý do >= 5 ký tự)<br/>CHỈ Admin / PM / Reporter"| IP
    DN -->|"Mở lại (Reopen)<br/>CHỈ Admin / PM / Reporter"| IP
```

#### Toàn bộ luật kiểm soát khi di chuyển & phê duyệt

| Bước / Tình huống | Cho phép ai? | Chặn ai & điều kiện chặn | HTTP & Mã lỗi |
|---|---|---|---|
| **Kéo trong cùng cột / giữa `Todo ↔ InProgress ↔ Review`** | Member active, PM, Admin (có quyền `TASK.MOVE`) | - Người ngoài dự án (`404 Project.NotFound` / `403 Project.NotMember`)<br/>- Dự án `OnHold`/`Completed`/`Cancelled` (`400`)<br/>- Cột đích khác Board (`400 Task.ColumnDifferentBoard`)<br/>- Cột đích vượt WIP Limit (`400 Task.WipLimitExceeded`) | `400` / `403` / `404` |
| **Dự án `Active` quá `EndDate`** | Member, PM, Admin **vẫn kéo/duyệt bình thường** | Không chặn `MoveTask` | — |
| **Luật phụ thuộc Finish-to-Start (S1)** | Mặc định `TaskRules:BlockStartWhenPredecessorUnfinished = false`: **cho phép kéo sang `InProgress`/`Review`** khi tiền nhiệm chưa xong để làm song song | **Luôn chặn khi kéo sang `Done`** nếu tiền nhiệm chưa `Done`. *(Giữ công tắc cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished` nếu muốn bật lại chặn sớm).* | `400 Task.PredecessorIncomplete` |
| **Kéo sang `Done` từ cột khác `Review`** | **KHÔNG AI ĐƯỢC PHÉP** *(kể cả Admin)* | Bắt buộc đi qua `Review` trước | `400 Task.MustPassReviewBeforeDone` |
| **Kéo / Duyệt `Review → Done` khi còn Subtask hoặc Checklist chưa xong** | Chỉ khi 100% Subtask đã `Done` và 100% ChecklistItem đã tích xong | - Còn subtask chưa `Done` → `Task.SubtasksIncomplete`<br/>- Còn checklist item chưa tích → `Task.ChecklistIncomplete` | `400` |
| **Phê duyệt `Review → Done`** | **Admin, PM, hoặc Reporter** | Assignee/Member thường | `403 Task.ReviewApprovalRequired` |
| **Chống tự duyệt (`Review → Done` khi người duyệt là Assignee active)** | - **Employee / Reporter là Assignee:** **BỊ CHẶN**<br/>- **Admin / PM là Assignee:** Được phép nhưng **bắt buộc ghi Audit cờ `SelfApprovedByAdminOrPm = true`** & ActivityLog *"Tự duyệt hoàn thành công việc (Admin/PM)"* | Reporter/Employee tự duyệt task của mình | `403 Task.SelfApprovalForbidden` |
| **Từ chối kiểm duyệt (`RejectReview`: `Review → InProgress`)** | **Admin, PM, hoặc Reporter** | - Member thường (`403 Task.ReviewApprovalRequired`)<br/>- Không ở `Review` (`400 Task.NotInReviewStatus`)<br/>- Lý do trống / < 5 ký tự (`400 Task.RejectReasonRequired` / `Task.RejectReasonTooShort`) | `400` / `403` |
| **Mở lại task đã `Done`** | **Admin, PM, hoặc Reporter** | Member/Assignee thường | `403 Task.ReopenFromDoneForbidden` |

- **Thông báo chống trùng sau Move / Approve / Reject (S9, S10):**
  - Kéo thông thường: phát `TASK_MOVED` (In-App + SignalR); `TaskMovedEventHandler` tự bỏ qua khi `NewStatus == Done`.
  - `Review → Done`: chỉ phát duy nhất `TASK_APPROVED` (đã xóa nhánh `TASK_COMPLETED` khi `IsApproved = false`).
  - `RejectReview`: truyền `SuppressMovedNotification = true` khi gọi `MoveTaskCommand`, chỉ gửi đúng 1 `TASK_REJECTED` kèm lý do.

---

### 3.6. Xóa công việc, Các thao tác phụ & Giao diện Task Detail

| Chức năng | Endpoint / Vị trí | Ai được phép / Trạng thái hiện hành | Ghi chú |
|---|---|---|---|
| **Xóa mềm công việc** | `DELETE /api/v1/tasks/{taskId}` | Quyền **`TASK.DELETE`** + Member/PM/Admin (khi dự án `Planning`/`Active`) | Ghi Audit + Activity + phát `TASK_DELETED`. Khôi phục trong `/recycle-bin`. |
| **Checklist / Comment / Attachment / Watcher** | `/api/v1/tasks/{id}/...` | Đi qua `ProjectAccessBehavior`: bắt buộc Member active / PM / Admin, khóa khi dự án `OnHold`/`Completed`/`Cancelled`. | - Comment có `@mention` bắn `TASK_MENTIONED`, comment thường bắn `TASK_COMMENTED`, trả lời bắn `TASK_COMMENT_REPLIED` (chống trùng tự động).<br/>- **S9:** Label, Attachment, Checklist **không còn bắn thông báo in-app**, vẫn ghi đầy đủ `ActivityLog`/`AuditLog`. |
| **Dependency & Giờ làm (WorkLog)** | `TaskDetailModal.tsx` (FE) & `/api/v1/task-dependencies`, `/api/v1/tasks/{id}/worklogs` (BE) | **Đã ẩn 2 khối `DependencySection` và `WorkLogSection` khỏi `TaskDetailModal.tsx` ở mức B** (giữ nguyên component FE, API BE và bảng DB để không vỡ dữ liệu cũ). | - Ở BE, thêm Dependency lệch ngày chỉ trả `warnings` (S2), không bắn thông báo `TASK_DEPENDENCY_CHANGED` (S9), vẫn chặn `Dependency.Self`/`Circular`/`DifferentProjects`/`AlreadyExists`. |
| **Nạp thành viên ở Task Detail** | `useTaskDetail.ts` | Chỉ gọi `projectService.getProjectMembers(projectId)` (đã gỡ lời gọi `/api/v1/employees` toàn công ty). | Đảm bảo người dùng ở màn dùng chung không bị lỗi 403 và không chọn nhầm người ngoài dự án. |

---

## 4. Nghiệp vụ Lịch công việc (Calendar View)

### 4.1. Kiến trúc & Luồng dữ liệu

- **Backend:** `CalendarController.cs` (`GET /api/v1/calendar/tasks?startDate=...&endDate=...&projectId=...&onlyMine=...`) → `GetCalendarTasksQueryHandler.cs` → `CalendarRepository.cs`.
- **DTO (`CalendarTaskDto` — S15a):** Trả đầy đủ `Id`, `Title`, `ProjectId`, `ProjectName`, `StartDate`, `DueDate`, `Status`, `Priority`, `IsOverdue`, `Progress` và **`CreatedAt`**.
- **Frontend:** Route `/calendar` → [CalendarPage.tsx](file:///d:/FeManagement/src/views/calendar/CalendarPage.tsx) + [calendarService.ts](file:///d:/FeManagement/src/services/calendarService.ts).

### 4.2. Ai được phép xem gì & Bị chặn gì?

| Đối tượng | Có mở được `/calendar`? | Dữ liệu công việc trả về | Khi cố lọc `projectId` ngoài phạm vi |
|---|---|---|---|
| **Chưa đăng nhập / Token hết hạn** | ❌ Chặn ở `ProtectedRoute` & `[Authorize]` (`401`) | Không có | `401 Unauthorized` |
| **Admin** | ✅ Có | Tất cả task `!IsDeleted` thuộc **mọi dự án** trong khoảng ngày | Thấy mọi dự án |
| **Department Manager** | ✅ Có | Task thuộc dự án trong phòng ban mình quản lý + dự án tham gia | Trả mảng rỗng `[]` |
| **PM / Employee (Thành viên dự án)** | ✅ Có | **Chỉ** task thuộc dự án mình là PM hoặc Member active (`ApplyScope`) | Trả mảng rỗng `[]` |
| **Nhân viên chưa tham gia dự án nào** | ✅ Có (trang trống) | Mảng rỗng `[]` | Trả mảng rỗng `[]` |

### 4.3. Quy tắc lọc & hiển thị sau sửa lỗi S15

1. **Lọc phạm vi dự án:** `_projectAccessService.ApplyScope(_db.Projects)` + giao `projectId` nếu có.
2. **Loại bỏ task xóa mềm:** `!t.IsDeleted`.
3. **Điều kiện khoảng thời gian (`CalendarRepository.cs:42-45`):** Lấy task thỏa `DueDate` trong khoảng, HOẶC `StartDate` trong khoảng, HOẶC **không có cả `StartDate` lẫn `DueDate` nhưng `CreatedAt` trong khoảng**.
4. **Bộ lọc "Việc của tôi" (`onlyMine = true`):** Chỉ giữ task mà user là Assignee active hoặc Reporter.
5. **Hiển thị đầy đủ trên FE (`CalendarPage.tsx` — đã sửa S15a & S15b):**
   - `getTasksForDay()` (`:138-146`): hiển thị task theo `dueDate`, `startDate`, và **fallback sang `createdAt` cho task không có cả 2 ngày** (khớp 100% với điều kiện lọc BE).
   - `handleOpenTask()` (`:51-85`): khi bấm vào thẻ công việc trên Lịch, tự động gọi song song `taskService.getTaskDetail`, `projectService.getProjectMembers`, `projectService.getBoards` → `projectService.getBoard` để truyền đầy đủ **`columns` và `members` thật** vào `TaskDetailModal` (không còn mảng rỗng).
6. **Giới hạn hiện tại còn lại của Lịch:** Lưới tháng là chế độ xem (chưa có kéo-thả đổi ngày trên lưới lịch) và task có cả `StartDate` lẫn `DueDate` hiển thị ở 2 ô ngày bắt đầu & hạn chót (chưa vẽ thanh ngang nối giữa).

---

## 5. Toàn cảnh Thông báo & Web Push Notification (Trạng thái ĐÃ TẮT mức B)

### 5.1. Đánh giá tổng thể trạng thái hiện tại của Web Push (S12)

| Hạng mục | Trạng thái hiện tại | Chi tiết xác minh từ mã nguồn |
|---|---|---|
| **Công tắc vận hành (`WebPush:Enabled`)** | ⛔ **ĐÃ TẮT TOÀN HỆ THỐNG (`false`)** | `appsettings.json:17` và `WebPushOptions.cs:8` đặt mặc định `Enabled = false` (`IsConfigured` luôn trả `false` khi `Enabled = false`). |
| **Luồng gửi thông báo (`NotificationService.cs`)** | ✅ **Chỉ gửi In-App + SignalR** | `NotificationService.cs:257`: chỉ gọi `IWebPushService` khi `_webPushOptions.Enabled == true`. Hiện tại hoàn toàn không gọi Web Push. |
| **Các API Push (`/api/push/*` & `/api/notifications/push/*`)** | ⛔ **Trả `404 WebPush.Disabled`** | `PushController.cs` (4 endpoints) và `NotificationsController.cs` (3 endpoints legacy) đều trả `404 NotFound` (`code: "WebPush.Disabled"`). `GET/PUT /api/notifications/settings` bỏ toàn bộ trường `push*`, chỉ còn 3 cờ in-app. |
| **Frontend UI, Service Worker & Auth Hooks** | ⛔ **Đã ẩn & ngắt toàn bộ** | Đã ẩn công tắc Push ở `Settings.tsx` và thanh Push ở `NotificationPage.tsx`; gỡ đăng ký `/sw.js` ở `index.tsx`; gỡ `resubscribeIfEligible` ở `DefaultLayout.tsx`/`Login.tsx`; gỡ `unsubscribeOnLogout` ở `authStorage.ts`. |
| **Dữ liệu DB, Migration & Code Web Push** | 📦 **Giữ ở danh sách "Đã tắt, có thể xóa sau"** | **Không xóa** bảng `PushSubscriptions`, cột `NotificationSettings.PushNotificationEnabled`, migration `20261124141647_AddPushSubscriptionsTable`, các file `WebPushService.cs`, `PushController.cs`, `webPushService.ts`, `public/sw.js` và 7 test Web Push (đánh dấu `Skip`). |

### 5.2. Danh sách 20 mã thông báo cốt lõi đang hoạt động (In-App + SignalR)

- **Chống trùng (S10):** Đã bỏ cơ chế hash + cửa sổ 5 giây cho thao tác người dùng (`BuildUserActionKey`). Chống trùng thao tác kép xử lý ở tầng luồng (`TaskMoved` bỏ qua `Done`, `Reject` truyền `SuppressMovedNotification = true`, `UpdateTask` gộp 1 event, `BulkImport` phát 1 event). Job nền `DeadlineNotificationService` giữ nguyên `DeduplicationKey` + partial unique index `IX_Notifications_DeduplicationKey` trên PostgreSQL.
- **Nhóm bắt buộc luôn gửi in-app (`NotificationSettingPolicy.cs:12-19` — S11):** `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`.
- **Các mã đã ngừng phát & xóa handler (S9):** `TASK_LABEL_ADDED/REMOVED`, `TASK_ATTACHMENT_ADDED/DELETED`, `TASK_CHECKLIST_CHANGED`, `TASK_DEPENDENCY_CHANGED`, `TASK_COMPLETED` (nhánh `IsApproved = false`).

| Mã thông báo (`NotificationCode`) | Nguồn phát sinh | In-App + SignalR | Web Push | Cờ Setting (`NotificationSettingPolicy`) |
|---|---|---|:---:|---|
| `TASK_ASSIGNED` | Tạo task có assignee / Phân công task | ✅ | ❌ *(Tắt)* | **Luôn gửi in-app** |
| `TASK_UNASSIGNED` | Gỡ assignee / Gỡ thành viên dự án (`NotifyOwnersOnly`) | ✅ | ❌ *(Tắt)* | **Luôn gửi in-app** |
| `TASK_APPROVED` | Duyệt hoàn thành task (`Review → Done`) | ✅ | ❌ *(Tắt)* | **Luôn gửi in-app** |
| `TASK_REJECTED` | Từ chối kiểm duyệt (`Review → InProgress`) | ✅ | ❌ *(Tắt)* | **Luôn gửi in-app** |
| `TASK_IMPORTED` | Import CSV 7 cột (1 thông báo tổng hợp cho PM nếu actor ≠ PM) | ✅ | ❌ *(Tắt)* | **Luôn gửi in-app** |
| `TASK_CREATED` | Tạo task mới (trừ actor & assignees) | ✅ | ❌ *(Tắt)* | Luôn bật (type `Task`) |
| `TASK_UPDATED` | Cập nhật task (gộp 1 event `cũ → mới`) | ✅ | ❌ *(Tắt)* | Luôn bật (type `Task`) |
| `TASK_DELETED` | Xóa mềm task | ✅ | ❌ *(Tắt)* | Luôn bật (type `Task`) |
| `TASK_MOVED` | Kéo cột Kanban (bỏ qua chuyển sang `Done` & Reject) | ✅ | ❌ *(Tắt)* | Luôn bật (type `Task`) |
| `TASK_MENTIONED` | `@mention` trong bình luận | ✅ | ❌ *(Tắt)* | `MentionNotificationEnabled` |
| `TASK_COMMENTED` | Bình luận mới (trừ người đã được `@mention`) | ✅ | ❌ *(Tắt)* | Luôn bật (type `Comment`) |
| `TASK_COMMENT_REPLIED` | Trả lời chuỗi bình luận (trừ khi đã `@mention`) | ✅ | ❌ *(Tắt)* | Luôn bật (type `Comment`) |
| `TASK_DUE_SOON` / `TASK_OVERDUE` | `DeadlineNotificationService` (có `DeduplicationKey`) | ✅ | ❌ *(Tắt)* | `TaskReminderEnabled` |
| `PROJECT_MEMBER_ADDED` / `PROJECT_MEMBER_REMOVED` | Tạo dự án / Thêm / Gỡ thành viên / Đổi PM | ✅ | ❌ *(Tắt)* | `ProjectNotificationEnabled` |
| `PROJECT_STATUS_CHANGED` / `PROJECT_UPDATED` | Đổi trạng thái / Cập nhật dự án / Đổi PM | ✅ | ❌ *(Tắt)* | `ProjectNotificationEnabled` |
| `PROJECT_DUE_SOON` / `PROJECT_OVERDUE` | `DeadlineNotificationService` (có `DeduplicationKey`) | ✅ | ❌ *(Tắt)* | `ProjectNotificationEnabled` |

### 5.3. Cách bật lại Web Push (nếu cần về sau)
1. Đặt `"WebPush": { "Enabled": true, ... }` và nạp cặp khóa VAPID (`PublicKey`, `PrivateKey`, `Subject`) qua User Secrets / biến môi trường.
2. Khôi phục đăng ký `/sw.js` (`index.tsx`), các hook `resubscribeIfEligible`/`unsubscribeOnLogout` (`DefaultLayout.tsx`, `Login.tsx`, `authStorage.ts`) và công tắc UI ở `Settings.tsx`, sau đó bỏ `Skip` trên 7 test Web Push.

---

## 6. Ma trận tổng hợp quyền theo vai trò & Màn dùng chung (Nhóm C)

### 6.1. Ma trận quyền nghiệp vụ

| Hành động nghiệp vụ | Admin | Dept Manager *(phòng chứa dự án)* | PM *(của dự án)* | Reporter *(người tạo task)* | Member / Assignee *(trong dự án)* | Employee *(ngoài dự án)* |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| Tạo dự án (`PROJECT.CREATE`) | ✅ | ✅ *(nếu có quyền)* | ✅ *(nếu có quyền)* | ❌ | ❌ | ❌ |
| Xem danh sách / chi tiết dự án | ✅ Tất cả | ✅ Dự án phòng mình | ✅ Dự án mình quản | ✅ Dự án tham gia | ✅ Dự án tham gia | ❌ `404` |
| Cập nhật / Gia hạn dự án (`PROJECT.UPDATE`) | ✅ | ❌ *(trừ khi là PM)* | ✅ *(Planning/Active/OnHold)* | ❌ | ❌ `403` | ❌ `404` |
| **Chuyển giao Quản lý dự án (`change-manager` — S14)** | ✅ **Duy nhất** | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `404` |
| Đổi trạng thái Start/Hold/Resume/Complete/Cancel | ✅ | ❌ | ✅ | ❌ | ❌ `403` | ❌ `404` |
| Mở lại dự án Completed/Cancelled (**Reopen**) | ✅ **Duy nhất** | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `404` |
| Thêm / Gỡ thành viên dự án | ✅ | ❌ | ✅ *(trừ gỡ PM)* | ❌ | ❌ `403` | ❌ `404` |
| Xóa mềm dự án (`Planning`/`Cancelled`) | ✅ | Theo `PROJECT.DELETE` | Theo `PROJECT.DELETE` | ❌ | ❌ | ❌ |
| Tạo / Import CSV 7 cột (`TASK.CREATE` — S5, S13) | ✅ | ❌ *(nếu không là member)* | ✅ | ✅ | ✅ *(cả dự án quá hạn + cảnh báo vàng)* | ❌ `404` |
| Sửa 5 trường Task (`Title/Desc/Priority/Dates`) | ✅ | ❌ | ✅ | ✅ | ❌ `403` | ❌ `404` |
| **Gia hạn `DueDate` task quá hạn (S4)** | ✅ | ❌ | ✅ | ✅ | ❌ `403` | ❌ `404` |
| Phân công / Gỡ Assignee (`TASK.ASSIGN`) | ✅ | ❌ | ✅ | ✅ | ❌ `403` | ❌ `404` |
| Kéo thả Task (`Todo ↔ InProgress ↔ Review`) | ✅ | ❌ *(nếu không là member)* | ✅ | ✅ | ✅ *(không bị chặn bởi tiền nhiệm — S1)* | ❌ `404` |
| Phê duyệt `Review → Done` / Từ chối `Reject` | ✅ *(tự duyệt ghi Audit)* | ❌ | ✅ *(tự duyệt ghi Audit)* | ✅ *(cấm tự duyệt nếu là Assignee)* | ❌ `403` | ❌ `404` |
| Mở lại Task đã `Done` | ✅ | ❌ | ✅ | ✅ | ❌ `403` | ❌ `404` |
| Checklist / Comment / Attachment | ✅ | ❌ *(nếu không là member)* | ✅ | ✅ | ✅ | ❌ `404` |
| Xem Lịch công việc (`/calendar` — S15) | ✅ Mọi dự án | ✅ Dự án phòng mình | ✅ Dự án mình quản/tham gia | ✅ Dự án tham gia | ✅ Dự án tham gia | ✅ *(chỉ thấy rỗng)* |
| Xem Báo cáo hiệu suất (`/reports` — đã sửa 4 lỗi) | ✅ Toàn công ty | Theo `REPORT.VIEW` *(lọc theo phạm vi dự án)* | Theo `REPORT.VIEW` *(lọc theo phạm vi dự án)* | ❌ `403` | ❌ `403` | ❌ `403` |
| Quản trị (`/users`, `/roles`, `/permissions`, `/audit`, `/positionuser`, `/sessions`) | ✅ | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `403` | ❌ `403` |
| Web Push (`/api/push/*`, `/settings` push) | ⛔ Đã tắt (`404`) | ⛔ Đã tắt (`404`) | ⛔ Đã tắt (`404`) | ⛔ Đã tắt (`404`) | ⛔ Đã tắt (`404`) | ⛔ Đã tắt (`404`) |

### 6.2. Bảo vệ Nhóm C (Màn dùng chung sau khi siết quyền quản trị)
- Các màn dùng chung cho `EMPLOYEE` (`/dashboard`, `/projects`, `/projects/:id/kanban`, `/tasks`, `/calendar`, `/departments`, `/notifications`, `/settings`, `TaskDetailModal`) hoạt động bình thường, đã kiểm chứng trực tiếp trên PostgreSQL thật `beepm` (`LiveChecklistAndGroupCVerificationTests`).
- Các lời gọi dropdown phụ ở FE (`Projects.tsx`, `TaskListPage.tsx`, `useEmployees.ts`, `ProjectMembers.tsx`) gắn cờ `skipAuthRedirect403: true` trên `axiosClient` để không bao giờ đá người dùng về `/403` nếu vai trò thiếu quyền phụ; `useTaskDetail.ts` chỉ nạp thành viên của chính dự án (`getProjectMembers`).
- Endpoint `GET /api/v1/auth/sessions` đã khóa cứng chỉ Admin ở cả Controller (`[Authorize(Roles = "SUPER_ADMIN,ADMINS,ADMIN,ADMINISTRATOR")]`) và Handler (`403 Session.AdminRequired`).

---

## 7. Bảng tra cứu mã lỗi chuẩn hiện hành

Mọi lỗi `401 / 403 / 404 / 409 / 429 / 500` trên Backend đều trả JSON tiếng Việt thống nhất (`isSuccess`, `statusCode`, `code`, `message`, `detail`, `path`, `traceId`) và Frontend hiển thị rõ lý do qua Toast hoặc `ErrorStatusPage` kèm nút **Quay về trang chủ (Dashboard)**.

| HTTP | Mã lỗi (`code`) | Ý nghĩa thực tế |
|---|---|---|
| `401` | `Auth.Unauthorized` | Chưa đăng nhập, token hết hạn hoặc session đã bị thu hồi trong DB |
| `403` | `Auth.Forbidden` | Thiếu quyền (`Policy`/`AuthorizePermission`) hoặc thiếu vai trò — nêu đích danh quyền/vai trò bị thiếu |
| `403` | `Session.AdminRequired` | Non-Admin cố gọi API quản lý phiên tập trung (`GET /api/v1/auth/sessions`) |
| `403` | `Project.NotMember` | Không phải thành viên active / PM / Admin của dự án |
| `403` | `Project.UpdateForbidden` / `Project.StatusChangeForbidden` / `Project.OnHoldManagerRequired` | Không phải PM hoặc Admin khi thao tác quản trị dự án |
| `403` | `Project.ReopenRequiresAdmin` | Non-Admin (kể cả PM) cố mở lại dự án đã `Completed` hoặc `Cancelled` |
| `403` | `Project.ChangeManagerRequiresAdmin` | Non-Admin (kể cả PM) cố chuyển giao Quản lý dự án (`POST /api/v1/projects/{id}/change-manager`) |
| `403` | `ProjectMember.AddForbidden` / `ProjectMember.RemoveForbidden` | Không phải PM hoặc Admin khi thêm/gỡ thành viên |
| `403` | `Task.FieldUpdateForbidden` | Thành viên thường (không phải Admin/PM/Reporter) cố sửa tiêu đề/mô tả/độ ưu tiên/ngày của task |
| `403` | `Task.AssigneeForbidden` | Không phải Admin/PM/Reporter khi phân công người làm |
| `403` | `Task.ReviewApprovalRequired` | Không phải Admin/PM/Reporter khi duyệt hoặc từ chối kiểm duyệt |
| `403` | `Task.SelfApprovalForbidden` | Employee/Reporter là Assignee cố tự duyệt hoàn thành task của chính mình |
| `403` | `Task.ReopenFromDoneForbidden` | Member thường cố kéo task đã `Done` sang cột khác |
| `404` | `Project.NotFound` | Dự án không tồn tại **hoặc** người gọi không thuộc phạm vi dự án (cố ý ẩn tồn tại) |
| `404` | `WebPush.Disabled` | Gọi bất kỳ endpoint Web Push nào khi `WebPush:Enabled = false` |
| `400` | `Project.OnHoldBlocked` / `Project.ClosedBlocked` / `Project.NotWritable` | Thao tác bị khóa do trạng thái dự án (`OnHold` / `Completed` / `Cancelled`; dự án đóng hướng dẫn Admin Reopen) |
| `400` | `Project.IncompleteTasksExist` | Hoàn thành dự án khi còn task chưa `Done` và chưa xác nhận (`force = false`) |
| `400` | `Project.TasksBeforeStartDate` / `Project.TasksExceedEndDate` | Sửa ngày dự án xung đột với lịch các task chưa hoàn thành |
| `400` | `Project.CannotRemoveManager` | Cố gỡ PM ra khỏi dự án trước khi Admin chuyển giao PM |
| `400` | `Task.CannotCreateDirectlyInDone` | Cố tạo task mới trực tiếp vào cột `Done` |
| `400` | `Task.WipLimitExceeded` | Cột Kanban đạt giới hạn WIP tối đa |
| `400` | `Task.InvalidDateRange` / `Task.DueDateInPast` / `Task.StartDateBeforeProject` / `Task.DueDateAfterProject` | Lịch công việc không hợp lệ hoặc vượt khung dự án *(riêng dự án `Active` đã quá `EndDate` thì `DueDate > Project.EndDate` chỉ trả `warnings`)* |
| `400` | `Task.InvalidParent` / `Task.ParentCycle` | Task cha khác dự án/không tồn tại hoặc tạo vòng lặp cha–con *(đã bỏ chặn lệch ngày cha–con)* |
| `400` | `Dependency.Self` / `Dependency.Circular` / `Dependency.DifferentProjects` / `Dependency.AlreadyExists` / `Task.PredecessorIncomplete` | Vi phạm phụ thuộc Finish-to-Start *(lệch ngày chỉ trả `warnings`; chặn kéo sang `Done` luôn bật)* |
| `400` | `Task.InvalidAssignee` | Gán người không phải thành viên active/PM của dự án (trong `CreateTask` / `AssignTask`) |
| `400` | `Task.SubtasksIncomplete` / `Task.ChecklistIncomplete` / `Task.MustPassReviewBeforeDone` | Chưa đủ điều kiện hoàn thành công việc ở cổng `Review → Done` |
| `400` | `Task.RejectReasonRequired` / `Task.RejectReasonTooShort` / `Task.NotInReviewStatus` | Lỗi đầu vào hoặc sai trạng thái khi từ chối kiểm duyệt |
| `409` | `Project.ConcurrencyConflict` / `CONCURRENCY_CONFLICT` | Xung đột cập nhật đồng thời (`xmin`) giữa nhiều người dùng |
| `429` | `TOO_MANY_REQUESTS` | Vượt ngưỡng Rate Limiting |

> **Các mã lỗi đã gỡ bỏ hoàn toàn sau đợt đơn giản hóa:** `Task.DueDateLocked`, `Task.ProjectExpired`, `Task.SubtaskExceedsParentDueDate`, `Task.ParentDueDateBeforeSubtask`, `Task.DependencyDateConflict`, `Dependency.InvalidSchedule`.
