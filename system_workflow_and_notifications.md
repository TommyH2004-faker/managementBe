# TỔNG KẾT TOÀN DIỆN LUỒNG HOẠT ĐỘNG HỆ THỐNG & CƠ CHẾ THÔNG BÁO
**Enterprise Task & Project Management System**
*Ngày cập nhật tài liệu: 24/11/2026*

---

## MỤC LỤC
1. [Tổng quan Kiến trúc & Mô hình Dữ liệu](#1-tổng-quan-kiến-trúc--mô-hình-dữ-liệu)
2. [Luồng 1: Vòng đời & Quản lý Dự án (Project Lifecycle)](#2-luồng-1-vòng-đời--quản-lý-dự-án-project-lifecycle)
3. [Luồng 2: Khởi tạo, Giao việc & Quản lý Lịch trình Công việc (Task & Scheduling)](#3-luồng-2-khởi-tạo-giao-việc--quản-lý-lịch-trình-công-việc-task--scheduling)
4. [Luồng 3: Điều phối Kanban, Phụ thuộc & Quy trình Nghiệm thu (Workflow & Approval)](#4-luồng-3-điều-phối-kanban-phụ-thuộc--quy-trình-nghiệm-thu-workflow--approval)
5. [Luồng 4: Toàn bộ Hệ thống Thông báo (Notification Architecture)](#5-luồng-4-toàn-bộ-hệ-thống-thông-báo-notification-architecture)
   - [5.1 Cấu trúc thực thể & Bảng dữ liệu Notification](#51-cấu-trúc-thực-thể--bảng-dữ-liệu-notification)
   - [5.2 Bảng Ma trận Kích hoạt Thông báo: Ai gửi - Ai nhận - Mã code](#52-bảng-ma-trận-kích-hoạt-thông-báo-ai-gửi---ai-nhận---mã-code)
   - [5.3 Cơ chế Lọc người nhận, Khử trùng lặp & Phân phối Realtime](#53-cơ-chế-lọc-người-nhận-khử-trùng-lặp--phân-phối-realtime)
6. [Tóm tắt Ma trận Phân quyền (RBAC & Resource Ownership)](#6-tóm-tắt-ma-trận-phân-quyền-rbac--resource-ownership)

---

## 1. TỔNG QUAN KIẾN TRÚC & MÔ HÌNH DỮ LIỆU

Hệ thống được xây dựng theo kiến trúc **Clean Architecture + CQRS (MediatR)**:
* **Tài khoản đăng nhập (`Users`)** và **Hồ sơ nhân sự (`EmployeeProfiles`)** tách biệt theo mô hình 1-1. Mọi nghiệp vụ liên quan đến phân quyền, thông báo SignalR/WebPush đều ánh xạ về `Users.Id`.
* **Phân quyền đa tầng (Defense-in-Depth)**:
  1. *RBAC*: Dựa trên danh sách Roles (`SuperAdmin`, `Admin`, `Director`, `DepartmentManager`, `TeamLeader`, `Manager`, `Employee`) và Permissions tĩnh.
  2. *Domain Policy & Resource Ownership*: Quyền hạn động dựa trên vai trò trong thực thể (`Project.ManagerId`, `Task.ReporterId`, `TaskAssignment`, `TaskWatcher`).

```
[Users] <──(1:1)──> [EmployeeProfiles]
  │                      │
  ▼                      ▼
[ProjectMembers] <─── [Projects] (ManagerId)
                         │
                         ├─► [KanbanBoards] ──► [KanbanColumns]
                         │                         │
                         └─► [TaskItems] ◄─────────┘
                               │
                               ├─► [TaskAssignments] (Assignees)
                               ├─► [TaskWatchers] (Watchers)
                               ├─► [TaskDependencies] (Predecessor / Successor)
                               └─► [TaskAttachments, Checklists, Comments, WorkLogs]
```

---

## 2. LUỒNG 1: VÒNG ĐỜI & QUẢN LÝ DỰ ÁN (PROJECT LIFECYCLE)

### 2.1 Tạo dự án mới (`CreateProjectCommandHandler`)
* **Người thực hiện**: Admin hoặc Quản lý có quyền `PROJECT.CREATE`.
* **Dữ liệu đầu vào**:
  * `Code` (Mã dự án - viết hoa, duy nhất toàn hệ thống).
  * `Name` (Tên dự án), `Description` (Mô tả).
  * `DepartmentId` (Phòng ban chủ quản - bắt buộc phòng ban phải `IsActive`).
  * `ManagerId` (Quản lý dự án - chọn từ danh sách nhân sự).
  * `StartDate` (Ngày bắt đầu) & `EndDate` (Hạn chót kết thúc dự án).
  * `Priority` (Độ ưu tiên: Low, Medium, High, Urgent).
  * `MemberIds` (Danh sách thành viên ban đầu đưa vào dự án).
* **Quy trình tự động khi tạo**:
  1. Kiểm tra mã dự án trùng lặp (`ExistsByCodeAsync`).
  2. Tạo thực thể `Project` với trạng thái ban đầu là `Planning` (Lên kế hoạch).
  3. Tự động thêm toàn bộ `MemberIds` vào bảng `ProjectMembers` với cờ `IsActive = true`.
  4. **Tự động sinh Bảng Kanban mặc định**: Khởi tạo `KanbanBoard` tên `"Main Board"` (`IsDefault = true`) kèm 4 cột mặc định:
     * Cột 1: `Cần làm` (To Do - Status 0)
     * Cột 2: `Đang thực hiện` (In Progress - Status 1)
     * Cột 3: `Chờ duyệt` (Review - Status 2)
     * Cột 4: `Hoàn thành` (Done - Status 3)
  5. Ghi vết kiểm toán (`AuditTrail`) và nhật ký hoạt động (`ActivityTrail`).

### 2.2 Cập nhật, Gia hạn & Phân quyền dự án
* **Quyền hạn cập nhật (`UpdateProjectCommandHandler`)**:
  * Chỉ **Admin** hoặc **Quản lý của dự án đó (`project.ManagerId == currentUserId`)** mới được phép chỉnh sửa tên, mô tả, ngày bắt đầu, ngày kết thúc và gia hạn dự án. Người dùng khác bị chặn `403 Forbidden` (`Project.UpdateForbidden`).
* **Quy tắc rút ngắn ngày kết thúc**:
  * Nếu giảm `EndDate` dự án, hệ thống đếm các task chưa hoàn thành có `DueDate > EndDate mới`. Nếu tồn tại task vượt quá, hệ thống từ chối cập nhật để bảo toàn tính nhất quán.
* **Cơ chế bảo vệ khi Dự án quá hạn (`isProjectExpired`)**:
  * Khi `Project.EndDate < Ngày hiện tại`, dự án rơi vào trạng thái quá hạn.
  * **Kanban Board** tự động hiển thị Banner cảnh báo màu vàng nổi bật.
  * **Khóa cứng tính năng tạo mới**: Nút `+ Thêm công việc`, nút tạo nhanh dưới cột, và tính năng `Nhập Excel/CSV` bị vô hiệu hóa hoàn toàn cho đến khi dự án được gia hạn.
  * Nút **"Gia hạn dự án nhanh"** chỉ hiển thị cho Admin hoặc PM của dự án.

---

## 3. LUỒNG 2: KHỞI TẠO, GIAO VIỆC & QUẢN LÝ LỊCH TRÌNH CÔNG VIỆC (TASK & SCHEDULING)

### 3.1 Khởi tạo công việc (`CreateTaskCommandHandler` & `BulkImportTasksCommandHandler`)
* **Dữ liệu của một Task Item**:
  * `Id` (Guid), `ProjectId` (Guid), `BoardId` (Guid), `ColumnId` (Guid).
  * `Title` (Tiêu đề), `Description` (Mô tả chi tiết).
  * `TaskType` (Story, Bug, Task, Subtask).
  * `Priority` (Thấp = 0, Trung bình = 1, Cao = 2, Khẩn cấp = 3).
  * `Status` (0: ToDo, 1: InProgress, 2: Review, 3: Done).
  * `StoryPoint` (Điểm độ phức tạp), `EstimateHour` (Ước lượng thời gian).
  * `StartDate` & `DueDate` (Hạn chót công việc).
  * `ReporterId` (Người giao việc - tự động lấy từ Token JWT của người bấm tạo).
  * `AssigneeIds` (Danh sách nhân viên được giao việc).
  * `LabelIds` (Nhãn công việc).
* **Ràng buộc thời gian & nghiệp vụ**:
  * Không cho tạo task nếu dự án đã quá hạn kết thúc.
  * `StartDate` của task không được sớm hơn `StartDate` của dự án.
  * `DueDate` của task không được vượt quá `EndDate` của dự án (Công việc không thể kéo dài hơn dự án).
  * `DueDate` phải `>= StartDate` và không được nằm trong quá khứ.
  * Kiểm tra hạn ngạch WIP (`WipLimit`) của cột Kanban.
  * Chống trùng lặp task khi Import từ CSV/Excel (kiểm tra đối chiếu cả trong file và trong database).

### 3.2 Phân công & Giao việc (`AssignTaskCommandHandle`)
* **Phân quyền giao việc**:
  * Chỉ **Admin**, **Quản lý dự án (PM)** hoặc **Người tạo task (Reporter)** mới có quyền thêm/bớt người thực hiện.
* **Xác thực thành viên dự án**:
  * Nhân viên được phân công bắt buộc phải là thành viên chính thức của dự án (`ProjectMembers`). Không thể giao task cho nhân sự ngoài dự án.

### 3.3 Khóa quyền sửa lịch trình & DueDate (`UpdateTaskCommandHandle`)
* **Nguyên tắc bảo vệ Deadline**:
  * Chỉ **Admin**, **Quản lý dự án (PM)** hoặc **Người tạo task (Reporter)** mới có quyền điều chỉnh `StartDate` hoặc `DueDate`.
  * **Nhân viên thông thường (kể cả người đang được giao làm task đó)** hoàn toàn bị **KHÓA** ô chọn ngày trong `TaskDetailModal`, hiển thị icon ổ khóa kèm ghi chú: *"Thời hạn do Quản lý hoặc Người giao việc thiết lập"*.
  * Nếu task đã quá hạn: Chỉ Admin hoặc PM mới có quyền gia hạn thêm thời gian.

---

## 4. LUỒNG 3: ĐIỀU PHỐI KANBAN, PHỤ THUỘC & QUY TRÌNH NGHIỆM THU (WORKFLOW & APPROVAL)

### 4.1 Liên kết phụ thuộc công việc (Task Dependencies - Finish-to-Start)
* **Mô hình phụ thuộc**: `TaskDependency` theo chuẩn **Finish-to-Start (FS)**:
  * `PredecessorTaskId` (Công việc tiền đề / Điều kiện tiên quyết): Phải hoàn thành trước.
  * `SuccessorTaskId` (Công việc kế tiếp / Phụ thuộc sau): Bị chặn cho đến khi tiền đề xong.
* **Bảo vệ toàn vẹn luồng**:
  * Hai task phụ thuộc phải cùng thuộc một dự án.
  * Chặn phụ thuộc chính mình (`Dependency.Self`).
  * Kiểm tra và ngăn chặn chu trình lặp vòng vô tận (`Dependency.Circular`).
* **Khóa tiến độ khi kéo sang Done**:
  * Khi người dùng kéo task sang cột `Done` (`MoveTaskCommandHandler`), hệ thống tự động kiểm tra xem task đó có công việc tiền đề nào chưa hoàn thành hay không (`HasUnfinishedPredecessorsAsync`).
  * Nếu còn việc tiền đề chưa xong: Chặn không cho hoàn thành với mã lỗi `Task.DependenciesUnfinished` ("Không thể hoàn thành task này vì còn công việc tiền đề chưa hoàn thành").

### 4.2 Quy trình Nghiệm thu & Phê duyệt (Review & Approval Flow)
```
[ To Do ] ──► [ In Progress ] ──► [ Review (Chờ duyệt) ]
                                            │
               ┌────────────────────────────┴────────────────────────────┐
               ▼                                                         ▼
       [ Phê duyệt (Approved) ]                                  [ Từ chối (Rejected) ]
  Kéo sang Cột Done (Chỉ Admin/PM/Reporter)             Nút "Từ chối duyệt" + Nhập lý do
  Bắn thông báo: TASK_APPROVED                          Bắn thông báo: TASK_REJECTED
  Nội dung: "Đã phê duyệt hoàn thành"                   Task bị đẩy ngược về In Progress
```
1. **Yêu cầu nghiệm thu**: Khi nhân viên hoàn thành công việc, họ kéo task vào cột **Review**.
2. **Phê duyệt hoàn thành**:
   * Khi Quản lý dự án hoặc Reporter duyệt bằng cách kéo task từ cột `Review` sang `Done`, `MoveTaskCommandHandler` đánh dấu cờ `isApproved = true`.
   * Hệ thống phát hành sự kiện `TaskCompletedEvent(isApproved: true)`.
   * Bắn thông báo `TASK_APPROVED`: *"Công việc '...' đã được phê duyệt hoàn thành"*.
3. **Từ chối nghiệm thu (`RejectTaskReviewCommandHandler`)**:
   * Nếu công việc chưa đạt yêu cầu, Quản lý/Reporter bấm nút "Từ chối" và nhập lý do.
   * Hệ thống tự động chuyển task ngược về cột `In Progress`.
   * Bắn thông báo `TASK_REJECTED`: *"Yêu cầu hoàn thành task '...' bị từ chối. Lý do: ..."*.

---

## 5. LUỒNG 4: TOÀN BỘ HỆ THỐNG THÔNG BÁO (NOTIFICATION ARCHITECTURE)

### 5.1 Cấu trúc thực thể & Bảng dữ liệu Notification

Hệ thống thông báo được chuẩn hóa với hai bảng dữ liệu chính trong PostgreSQL:

#### 1. Bảng `Notifications` (Thông tin thông báo gốc)
| Tên trường | Kiểu dữ liệu | Ý nghĩa & Mô tả |
| :--- | :--- | :--- |
| `Id` | `UUID (PK)` | Mã định danh duy nhất của thông báo. |
| `Title` | `VARCHAR(250)` | Tiêu đề thông báo ngắn gọn. |
| `Content` | `TEXT` | Nội dung chi tiết thông báo. |
| `Type` | `INT (Enum)` | Loại thông báo: `1: System`, `2: Project`, `3: Task`, `4: Comment`, `5: Mention`, `6: Message`, `7: Deadline`, `8: Assignment`, `9: Approval`. |
| `Priority` | `INT (Enum)` | Mức độ ưu tiên: `Low`, `Normal`, `High`, `Urgent`. |
| `Status` | `INT (Enum)` | Trạng thái: `0: Draft`, `1: Published`, `2: Archived`. |
| `CreatedBy` | `UUID` | **ID người gửi / Actor UserId** (Người thực hiện hành động gây ra thông báo). |
| `PublishedAt` | `TIMESTAMPTZ` | Thời điểm phát hành thông báo. |
| `ProjectId` | `UUID (Nullable)` | ID dự án liên quan (dùng cho điều hướng Deep Link trên Frontend). |
| `BoardId` | `UUID (Nullable)` | ID bảng Kanban liên quan. |
| `TaskId` | `UUID (Nullable)` | ID công việc liên quan. |
| `ConversationId` | `UUID (Nullable)` | ID cuộc hội thoại chat (nếu có nhắc tên @mention trong chat). |
| `MessageId` | `UUID (Nullable)` | ID tin nhắn liên quan. |
| `NotificationCode` | `VARCHAR(100)` | Mã hành vi chuẩn hóa (ví dụ: `TASK_ASSIGNED`, `TASK_APPROVED`, v.v.). |
| `DeduplicationKey` | `VARCHAR(255)` | Khóa chống trùng lặp / chống bắn spam thông báo. |

#### 2. Bảng `NotificationRecipients` (Người nhận & Trạng thái đọc)
| Tên trường | Kiểu dữ liệu | Ý nghĩa & Mô tả |
| :--- | :--- | :--- |
| `Id` | `UUID (PK)` | Mã bản ghi người nhận. |
| `NotificationId` | `UUID (FK)` | Khóa ngoại liên kết tới bảng `Notifications`. |
| `UserId` | `UUID (FK)` | **ID tài khoản đăng nhập nhận thông báo (`Users.Id`)**. |
| `DeliveredAt` | `TIMESTAMPTZ` | Thời điểm thông báo được chuyển giao đến hộp thư. |
| `ReadAt` | `TIMESTAMPTZ (Null)` | Thời điểm người dùng bấm vào xem / đọc thông báo. |
| `IsRead` | `BOOLEAN` | Cờ trạng thái đã đọc (`true` / `false`). |
| `IsArchived` | `BOOLEAN` | Cờ trạng thái đã lưu trữ. |
| `IsDeleted` | `BOOLEAN` | Cờ trạng thái đã xóa khỏi hòm thư. |

---

### 5.2 Bảng Ma trận Kích hoạt Thông báo: Ai gửi - Ai nhận - Mã code

Dưới đây là bảng thống kê toàn bộ các sự kiện kích hoạt thông báo trong hệ thống hiện tại:

| Sự kiện kích hoạt (Event) | Mã thông báo (`NotificationCode`) | Người gửi (`Sender / Actor`) | Người nhận (`Recipients`) | Tiêu đề thông báo | Nội dung thông báo |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Thêm thành viên vào dự án** | `PROJECT_MEMBER_ADDED` | Admin / PM thêm thành viên | Thành viên vừa được thêm (`AddedUserId`) | *Bạn đã được thêm vào dự án* | Bạn đã được thêm vào dự án '{ProjectName}'. |
| **Xóa thành viên khỏi dự án** | `PROJECT_MEMBER_REMOVED` | Admin / PM gỡ thành viên | Thành viên bị gỡ khỏi dự án (`RemovedUserId`) | *Bạn đã bị gỡ khỏi dự án* | Bạn đã bị gỡ khỏi dự án '{ProjectName}'. |
| **Thay đổi trạng thái dự án** | `PROJECT_STATUS_CHANGED` | Admin / PM đổi trạng thái | Toàn bộ thành viên đang hoạt động trong dự án + PM | *Trạng thái dự án đã thay đổi* | Dự án '{ProjectName}' đã chuyển từ {FromStatus} sang {ToStatus}. |
| **Giao việc mới cho nhân viên** | `TASK_ASSIGNED` | Người bấm giao task (`Reporter / PM`) | Các nhân viên vừa được phân công (`AssigneeEmployeeIds`) | *Phân công công việc mới* | Bạn đã được phân công vào task '{TaskTitle}'. |
| **Gỡ phân công công việc** | `TASK_UNASSIGNED` | Người bấm gỡ (`Reporter / PM`) | Các nhân viên vừa bị gỡ khỏi task | *Gỡ phân công công việc* | Bạn đã được gỡ khỏi task '{TaskTitle}'. |
| **Tạo task mới trong dự án** | `TASK_CREATED` | Người tạo task (`ReporterId`) | Toàn bộ thành viên trong dự án (trừ những người đã được gán task này) | *Task mới được tạo* | Task '{TaskTitle}' đã được tạo trong dự án. |
| **Cập nhật nội dung task** | `TASK_UPDATED` | Người chỉnh sửa task | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Task đã được cập nhật* | Task '{TaskTitle}' đã được cập nhật: {Changes}. |
| **Xóa task khỏi dự án** | `TASK_DELETED` | Người xóa task | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Task đã bị xóa* | Task '{TaskTitle}' đã bị xóa khỏi dự án. |
| **Thay đổi độ ưu tiên task** | `TASK_PRIORITY_CHANGED` | Người đổi độ ưu tiên | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Độ ưu tiên task đã thay đổi* | Độ ưu tiên task '{TaskTitle}' đã đổi từ {Old} sang {New}. |
| **Thay đổi hạn chót (DueDate)** | `TASK_DUEDATE_CHANGED` | Admin / PM / Reporter đổi hạn | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Hạn task đã thay đổi* | Hạn task '{TaskTitle}' đã đổi từ {OldDate} sang {NewDate}. |
| **Kéo thả chuyển cột Kanban** | `TASK_MOVED` | Người kéo thẻ task | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Trạng thái công việc đã thay đổi* | Task '{TaskTitle}' đã được chuyển sang cột '{ColumnName}'. |
| **Phê duyệt hoàn thành task** | `TASK_APPROVED` | Quản lý / Reporter duyệt | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Phê duyệt hoàn thành công việc* | Công việc '{TaskTitle}' đã được phê duyệt hoàn thành. |
| **Từ chối nghiệm thu task** | `TASK_REJECTED` | Quản lý / Reporter từ chối | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Yêu cầu hoàn thành công việc bị từ chối* | Yêu cầu hoàn thành task '{TaskTitle}' bị từ chối. Lý do: {Reason}. |
| **Đính kèm / Xóa tệp tài liệu** | `TASK_ATTACHMENT_CHANGED` | Người đính kèm / xóa tệp | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Tệp đính kèm mới / đã xóa* | Tệp '{FileName}' đã được thêm/xóa trong task '{TaskTitle}'. |
| **Thay đổi Checklist** | `TASK_CHECKLIST_CHANGED` | Người cập nhật checklist | Reporter + PM + Tất cả Assignees + Tất cả Watchers | *Checklist task đã thay đổi* | Checklist '{ChecklistTitle}' của task '{TaskTitle}' đã {Action}. |
| **Thêm bình luận mới** | `TASK_COMMENT_ADDED` | Người viết bình luận | Reporter + PM + Assignees + Watchers (trừ người viết) | *Bình luận mới trên task* | {SenderName} đã bình luận trên task '{TaskTitle}': {PreviewContent}. |
| **Nhắc tên @mention trong task**| `TASK_MENTIONED` | Người gõ @mention | Những người được tag tên trong bình luận | *Bạn được nhắc đến trong bình luận* | {SenderName} đã nhắc đến bạn trong task '{TaskTitle}'. |

---

### 5.3 Cơ chế Lọc người nhận, Khử trùng lặp & Phân phối Realtime

#### 1. Quy tắc Lọc người nhận (Recipient Resolution)
* **Loại bỏ người gửi (`excludeSender = true`)**: Người thực hiện hành động không bao giờ nhận thông báo do chính mình tạo ra.
* **Tự động ánh xạ `EmployeeProfile.Id -> Users.Id`**: Dù sự kiện truyền vào `EmployeeId` hay `UserId`, hệ thống đều chuẩn hóa về `Users.Id` để lưu trữ và gửi SignalR.
* **Bộ lọc Cài đặt cá nhân (`NotificationSettings`)**: Người dùng có thể chủ động tắt thông báo theo từng danh mục (`ProjectNotificationEnabled`, `MentionNotificationEnabled`, `TaskReminderEnabled`). Nếu tắt, thông báo của loại đó sẽ không gửi đến người dùng.

#### 2. Cơ chế Khử trùng lặp (Deduplication)
* Các sự kiện quan trọng (như chuyển cột Done và Hoàn thành task) sử dụng cơ chế chặn trùng lặp:
  * Trong `TaskMovedEventHandler`: Nếu task chuyển sang cột `Done`, sự kiện này chủ động dừng (`return`), nhường quyền gửi thông báo duy nhất cho `TaskCompletedEvent`.
  * Hỗ trợ trường `DeduplicationKey` và Unique Constraint trong Database để tránh việc duplicate thông báo khi client retry mạng.

#### 3. Kênh phân phối Realtime & Web Push
1. **Lưu trữ CSDL**: Tạo bản ghi trong `Notifications` và các dòng tương ứng trong `NotificationRecipients`.
2. **SignalR WebSocket (`NotificationNotifier` qua `ChatHub`)**:
   * Gửi gói tin `NotificationItem` trực tiếp đến nhóm người dùng:
     ```csharp
     _hub.Clients.Group(ChatHub.UserGroup(userId)).SendAsync("NotificationReceived", item);
     ```
   * Frontend (`useNotificationConnection.ts`) ngay lập tức nhận sự kiện, hiển thị Toast thông báo popup góc màn hình, tăng biến đếm số thông báo chưa đọc trên thanh Header và phát âm thanh thông báo.
3. **Web Push Notification (`WebPushService`)**:
   * Bắn thông báo đẩy ra màn hình Desktop/Mobile thông qua Service Worker (`sw.js`) ngay cả khi người dùng đang chuyển tab khác hoặc ẩn trình duyệt.

---

## 6. TÓM TẮT MA TRẬN PHÂN QUYỀN (RBAC & RESOURCE OWNERSHIP)

| Chức năng hệ thống | SuperAdmin / Admin | Quản lý dự án (Project Manager) | Người giao việc (Reporter) | Người được phân công (Assignee) | Nhân viên khác trong dự án |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Tạo dự án mới** |  Có |  Có (nếu có quyền) | ❌ Không | ❌ Không | ❌ Không |
| **Sửa thông tin & Gia hạn dự án** |  Toàn quyền |  Dự án mình quản lý | ❌ Không | ❌ Không | ❌ Không |
| **Thêm / Gỡ thành viên dự án** |  Toàn quyền |  Dự án mình quản lý | ❌ Không | ❌ Không | ❌ Không |
| **Tạo công việc (Task)** |  Toàn quyền |  Dự án mình quản lý |  Trong dự án |  Trong dự án |  Trong dự án |
| **Phân công người làm (Assignees)** |  Toàn quyền |  Dự án mình quản lý |  Task mình tạo | ❌ Không (Chỉ xem) | ❌ Không |
| **Sửa Ngày bắt đầu & DueDate** |  Toàn quyền |  Dự án mình quản lý |  Task mình tạo | ❌ Không (Bị khóa) | ❌ Không (Bị khóa) |
| **Gia hạn task đã quá hạn** |  Toàn quyền |  Dự án mình quản lý | ❌ Không | ❌ Không | ❌ Không |
| **Thiết lập liên kết phụ thuộc** |  Toàn quyền |  Dự án mình quản lý |  Task mình tạo | ❌ Không (Chỉ xem) | ❌ Không |
| **Cập nhật tiến độ, Checklist, Log**|  Toàn quyền |  Có |  Có |  Có | ❌ Chỉ xem |
| **Kéo sang Review (Nghiệm thu)** |  Toàn quyền |  Có |  Có |  Có | ❌ Không |
| **Phê duyệt / Từ chối nghiệm thu** |  Toàn quyền |  Dự án mình quản lý |  Task mình tạo | ❌ Không | ❌ Không |
| **Truy cập tab Quản lý Nhân sự** |  Có |  Có | ❌ Không | ❌ Không (Bị ẩn) | ❌ Không (Bị ẩn) |

---
*Tài liệu này phản ánh chính xác 100% logic mã nguồn đang hoạt động tại Backend (.NET 8) và Frontend (React Vite) của hệ thống EnterpriseTaskManagement.*
