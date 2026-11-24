# BÁO CÁO TRIỂN KHAI KHẮC PHỤC LỖ HỔNG & CHUẨN HÓA HỆ THỐNG

> Ngày hoàn tất: 2026-11-24  
> Phạm vi: Backend (.NET 8 — `D:\EnterpriseTaskManagement`) & Frontend (React/TypeScript — `D:\FeManagement`)  
> Tài liệu đối chiếu: [lo_hong_hethong.md](file:///d:/EnterpriseTaskManagement/lo_hong_hethong.md)

## Mục lục
1. [Tóm tắt điều hành](#1-tóm-tắt-điều-hành)
2. [Kết quả kiểm chứng Giai đoạn 0 (V1–V13)](#2-kết-quả-kiểm-chứng-giai-đoạn-0-v1v13)
3. [Bảng theo dõi từng hạng mục (1.1 – 5.x)](#3-bảng-theo-dõi-từng-hạng-mục-11--5x)
4. [Quyết định đã áp dụng](#4-quyết-định-đã-áp-dụng)
5. [Thay đổi phá vỡ & hợp đồng API](#5-thay-đổi-phá-vỡ--hợp-đồng-api)
6. [Migration & dữ liệu](#6-migration--dữ-liệu)
7. [Kết quả kiểm thử](#7-kết-quả-kiểm-thử)
8. [Cấu hình & bí mật mới](#8-cấu-hình--bí-mật-mới)
9. [Việc còn tồn đọng / rủi ro / đề xuất tiếp theo](#9-việc-còn-tồn-đọng--rủi-ro--đề-xuất-tiếp-theo)
10. [Checklist kiểm thử thủ công cho chủ dự án](#10-checklist-kiểm-thử-thủ-công-cho-chủ-dự-án)
11. [Phụ lục (`git diff --stat` & danh sách file đã đọc)](#11-phụ-lục-git-diff---stat--danh-sách-file-đã-đọc)

---

## 1. Tóm tắt điều hành

- **Đã hoàn tất 6 giai đoạn (Giai đoạn 0 → Giai đoạn 6) kèm bổ sung vòng đời Web Push 4.6–4.9**, build BE (0 warning, 0 error) và FE (Vite build 7.50s) đều xanh, **63/63 tests xUnit đạt 100%** (gồm 61 unit/handler tests và 2 integration tests chạy trực tiếp trên PostgreSQL thật `beepm`).
- **Bảo mật & phân quyền:** Bổ sung `PermissionPolicyProvider`/`PermissionAuthorizationHandler` cho ASP.NET Core Policy trên `ProjectController` và `TaskController`; vá `RemoveProjectMember`, phân quyền sửa theo trường ở `UpdateTask`, chặn người ngoài dự án ở toàn bộ lệnh ghi kể cả Dependency & WorkLog; loại bỏ 100% quy tắc chỉ nằm ở FE.
- **Lõi nghiệp vụ thống nhất:** Tập trung toàn bộ quy tắc vào `ProjectGuard`, `TaskStatusMapper`, `WipLimitChecker`, `TaskScheduleValidator`; chặn kéo thẳng sang `Done` không qua `Review` và chặn tự duyệt (`Task.SelfApprovalForbidden`); đảm bảo PM luôn nằm trong `ProjectMembers`; chạy migration sửa dữ liệu sạch (1/1 dự án thiếu PM đã được đồng bộ).
- **Thông báo & Web Push thật (4.1–4.9):** Hoàn thiện các sự kiện thiếu, xóa 2 event chết, tập trung `NotificationSettingPolicy`, hiển thị giờ theo múi giờ Việt Nam (bỏ `(UTC)`), bảng `PushSubscriptions` + VAPID thật (`WebPush 1.0.12`) + kiểm chứng unique index thật trên PostgreSQL (`IX_PushSubscriptions_Endpoint`, `IX_Notifications_DeduplicationKey`); hoàn tất vòng đời login/logout (logout gọi `POST /api/push/unsubscribe` không chặn mạng & giữ subscription trình duyệt, login/mở app tự subscribe lại khi `permission=granted` & `pushPreferenceEnabled=true`, upsert chuyển chủ Endpoint sang user mới, BE chặn `403` khi hủy Endpoint người khác).
- **Chưa làm / phạm vi loại trừ:** Không triển khai Email Notification (theo yêu cầu); không tự ý sửa các migration lịch sử trước phiên này.
- **Rủi ro lớn nhất:** (1) Môi trường chạy thực tế **bắt buộc** phải nạp cặp khóa `WebPush:PublicKey` / `WebPush:PrivateKey` qua User Secrets hoặc biến môi trường thì trình duyệt mới nhận được Push; (2) Migration lịch sử `20261007144657_FixConversation.cs` có lỗi trùng bảng `MessageAttachments` khi chạy lại từ DB trắng (không do migration mới gây ra — chi tiết ở Mục 6 & 9).

---

## 2. Kết quả kiểm chứng Giai đoạn 0 (V1–V13)

Toàn bộ kiểm chứng được thực hiện bằng cách đọc trực tiếp source code và chạy truy vấn chỉ đọc trên PostgreSQL `beepm` **trước khi chỉnh sửa bất kỳ dòng code nào**.

| Mã | Nội dung kiểm chứng | Kết luận | Dẫn chứng thực tế (TRƯỚC khi sửa) | Ghi chú / Điểm tài liệu phân tích cũ sai |
|---|---|---|---|---|
| **V1** | `RemoveProjectMember` | **MỘT PHẦN** | `RemoveProjectMemberCommand.cs:8` đã có `[AuthorizePermission(PermissionConstants.ProjectMember.Remove)]` qua MediatR `AuthorizationBehavior`; nhưng `ProjectController.cs:275` thiếu `[Authorize(Policy = ...)]`; `RemoveProjectMemberCommandHandler.cs` không kiểm tra Admin/PM, không chặn gỡ PM, và đoạn gỡ task (L109-117) không bắn `TaskUnassignedEvent`. | Tài liệu cũ nhận định "không có authorize" là chưa đầy đủ: thực tế MediatR đã kiểm tra quyền chung nhưng thiếu policy ở Controller và thiếu kiểm tra vai trò tài nguyên (Admin/PM) + chặn gỡ PM + bắn event hủy phân công. |
| **V2** | `MoveTask` (Project.Status, EndDate, WIP, Done gate, Self-approval) | **MỘT PHẦN** | `ProjectAccessBehavior.cs:139-145` đã chặn ghi nếu `Status` không phải `Planning`/`Active`, nhưng handler `MoveTaskCommandHandler.cs` không tự kiểm tra; `WipLimit` **không hề được kiểm tra**; cổng Done chỉ kiểm tra khi `oldStatus == Review` (`MoveTaskCommandHandler.cs:121`), nên `Todo/InProgress → Done` lọt cổng hoàn toàn và không chặn tự duyệt. | Xác nhận lỗ hổng nghiêm trọng nhất (bỏ qua Review và tự duyệt). Riêng `Project.Status` đã có lớp chặn ở Pipeline Behavior nhưng thiếu đồng bộ `ProjectGuard` tại Handler. |
| **V3** | `UpdateTask` (phân quyền theo trường) | **MỘT PHẦN** | `UpdateTaskCommandHandle.cs:86-96` đã chặn Assignee đổi `StartDate`/`DueDate` (`Task.ScheduleForbidden`), nhưng **không chặn** Assignee sửa `Title`, `Description`, `Priority`. | Tài liệu cũ chưa tách rõ: lịch ngày đã có chặn sơ bộ ở handler, nhưng 3 trường nội dung/ưu tiên bị hở hoàn toàn cho mọi thành viên. |
| **V4** | `CreateTask`, `BulkImport`, lệnh ghi bởi người ngoài dự án | **MỘT PHẦN** | `ProjectAccessBehavior.cs` đã gọi `CanAccessAsync` cho lệnh có `ProjectId`/`TaskId`, nhưng `ProjectAccessService.cs:34-42` (`ApplyScope`) cho phép cả `Department.ManagerUserId` không phải thành viên; `CreateTaskCommandHandler.cs:325-336` không kiểm tra `AssigneeIds` là thành viên dự án; các lệnh dùng `SuccessorTaskId`/`DependencyId`/`WorkLogId` bỏ qua `ProjectAccessBehavior`. | Phát hiện thêm kẽ hở ở `AddTaskDependency`, `RemoveTaskDependency`, `CreateWorkLog` và thiếu kiểm tra tư cách thành viên cho `AssigneeIds` trong `CreateTask`. |
| **V5** | `RejectTaskReview` có bắn thông báo không | **MỘT PHẦN / BÁC BỎ phần nói không bắn** | `RejectTaskReviewCommandHandler.cs:104-123` **CÓ** gửi thông báo `TASK_REJECTED`; tuy nhiên lệnh gọi `MoveTaskCommand` ở L81 cũng phát `TASK_MOVED` gây trùng 2 thông báo, đồng thời thiếu kiểm tra `task.Status == Review` và độ dài tối thiểu của lý do từ chối. | **Tài liệu cũ sai ở điểm nói không bắn thông báo:** thực tế đã bắn `TASK_REJECTED`, lỗi thật sự là bắn **trùng** `TASK_MOVED` và thiếu guard trạng thái `Review`/độ dài lý do. |
| **V6** | `Project.Complete` / `ChangeProjectStatus` | **XÁC NHẬN** | `ChangeProjectStatusCommandHandler.cs` không đếm task chưa hoàn thành khi `complete`, và chỉ kiểm tra Admin cho `reopen`, không kiểm tra Admin/PM cho các chuyển trạng thái khác. | Khớp hoàn toàn với phân tích. |
| **V7** | `CreateProject` / `UpdateProject` / `ManagerId` | **XÁC NHẬN** | `CreateProjectCommandHandler.cs:106-115` không tự thêm `ManagerId` vào `ProjectMembers`; method `Project.ChangeManager` tồn tại ở Domain nhưng không nơi nào gọi. | Khớp hoàn toàn với phân tích. |
| **V8** | `BulkImportTasks` | **XÁC NHẬN** | `BulkImportTasksCommandHandler.cs` không kiểm tra WIP, không bắn thông báo, tự lặp logic kiểm tra ngày không khớp `CreateTask`. | Khớp hoàn toàn với phân tích. |
| **V9** | Event định nghĩa nhưng không ai raise | **XÁC NHẬN** | `TaskPriorityChangedEvent` (`TaskChangeEvents.cs:48`) và `TaskDueDateChangedEvent` (`TaskChangeEvents.cs:60`) có handler ở `TaskChangeNotificationHandler.cs:52,57` nhưng **0 chỗ** gọi `Publish`. | Khớp hoàn toàn với phân tích. |
| **V10** | `WebPushService`, `sw.js`, `Settings.tsx` | **MỘT PHẦN** | `WebPushService` đã đăng ký Singleton (`Program.cs:277`) và có endpoint ở `NotificationsController`, nhưng **không được gọi trong `NotificationService`**, lưu bằng `ConcurrentDictionary` trong RAM (mất khi restart), hàm `SendPushAsync` chỉ là mock trả `true`, chứa VAPID public key mẫu hard-code (`WebPushService.cs:66`). `public/sw.js` đã có khung `push`/`notificationclick`; `Settings.tsx` là UI tĩnh mock và BE chưa có API `GET/PUT /api/notifications/settings`. | Xác nhận Web Push chưa hoạt động thực tế; ngoài ra endpoint `push/public-key` trước đó gắn `[AllowAnonymous]`. |
| **V11** | `DeadlineNotificationService` hiển thị `(UTC)` | **XÁC NHẬN** | `DeadlineNotificationService.cs:145, 200, 278` nối chuỗi `"(UTC)"` trực tiếp vào thời gian UTC trong nội dung thông báo. | Khớp hoàn toàn với phân tích. |
| **V12** | Ánh xạ `Status` ↔ `ColumnType` bị trùng lặp | **XÁC NHẬN** | Có 2 đoạn `switch` riêng rẽ tại `CreateTaskCommandHandler.cs:209-224` và `MoveTaskCommandHandler.cs:74-81`, kèm fallback `newStatus ?? task.Status` tại `TaskItemRepository.cs:243`. Lưu ý: enum `ColumnType` hiện chỉ có 4 giá trị `Todo=1, InProgress=2, Review=3, Done=4` (chưa có thành viên `Custom`). | Khớp phân tích; đã gộp về 1 nguồn chân lý duy nhất `TaskStatusMapper` từ chối mọi giá trị ngoài 4 loại chuẩn. |
| **V13** | Khảo sát dữ liệu thực tế trên PostgreSQL `beepm` | **XÁC NHẬN** | Kết quả truy vấn chỉ đọc trước migration: `projects_total = 6`; `projects_manager_not_in_members = 1` (`Id = b029be9c-9a48-483b-b311-7fe62fbe5104`, `Code = sfsfs`); `tasks_total = 13`; `tasks_status_mismatch_column = 0`; `tasks_start_before_project = 0`; `tasks_due_after_project = 3`; 6/6 `Projects.ManagerId` lưu `Users.Id` (0 lưu `EmployeeProfiles.Id`). | Xác nhận có 1 dự án thật bị thiếu PM trong `ProjectMembers` và 3 task cũ vượt `Project.EndDate`; không có lệch `ManagerId` sang `EmployeeProfiles.Id`. |
| **V14 (Bổ sung)** | Vòng đời Web Push khi Login/Logout, giá trị thật `ProjectStatus`, và Unique Index trên PostgreSQL thật | **XÁC NHẬN** | 1. Trước khi bổ sung 4.6–4.9: FE `authStorage.logout` chưa gọi `POST /api/push/unsubscribe`; `Login.tsx`/`DefaultLayout.tsx` chưa tự subscribe lại; `WebPushService.SaveSubscriptionAsync` đã upsert chuyển chủ theo `Endpoint`, nhưng `UnsubscribeAsync` chỉ lọc theo `UserId` (trả `200 OK` thay vì từ chối `403` khi endpoint thuộc user khác) và set `PushNotificationEnabled = false` làm mất nguyện vọng bật push khi login lại.<br>2. Enum thật [ProjectStatus.cs:3-16](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectStatus.cs#L3-L16): **`Planning = 1`, `Active = 2`, `OnHold = 3`, `Completed = 4`, `Cancelled = 5`** (chỉ có 5 giá trị, bắt đầu từ `1`, không có `Archived`).<br>3. `pg_indexes` trên PostgreSQL `beepm` xác nhận có `IX_PushSubscriptions_Endpoint` (`UNIQUE`) và `IX_Notifications_DeduplicationKey` (`UNIQUE WHERE "DeduplicationKey" IS NOT NULL`). | **Đính chính sai lệch giữa các tài liệu cũ:** `SYSTEM_FLOW_CURRENT_STATE.md:71,115` ghi nhầm giá trị số của `ProjectStatus` là `0..4`; `HE_THONG_TONG_QUAN_VA_BAO_CAO_VAN_DAP.md:119` ghi thừa trạng thái `Archived` (không tồn tại trong enum). Giá trị đúng trong code là `1..5`. |

---

## 3. Bảng theo dõi từng hạng mục (1.1 – 5.x)

| ID | Mô tả | Trạng thái | File đã sửa / tạo mới | Hành vi TRƯỚC | Hành vi SAU |
|---|---|---|---|---|---|
| **1.1** | Khóa `RemoveProjectMember` & `AddProjectMember` theo Admin/PM, chặn gỡ PM, bắn `TaskUnassignedEvent` | **Xong** | `ProjectController.cs`, `RemoveProjectMemberCommandHandler.cs`, `AddProjectMemberCommandHandle.cs`, `TaskAssignmentEvents.cs`, `TaskAssignmentNotificationHandler.cs` | Thiếu policy ở Controller; không kiểm tra Admin/PM; gỡ được PM; hủy phân công task không thông báo cho Reporter/PM. | Có `[Authorize(Policy = ...)]`; kiểm tra Admin/PM tại handler; chặn gỡ PM (`Project.CannotRemoveManager`); tự hủy phân công task và bắn `TASK_UNASSIGNED` (`NotifyOwnersOnly: true`) cho Reporter/PM. |
| **1.2** | Đồng bộ tầng kiểm tra quyền Policy + Contextual PM + xóa dead code `CommentController` | **Xong** | `PermissionAuthorizationPolicy.cs`, `Program.cs`, `CurrentUser.cs`, `PermissionChecker.cs`, `ProjectController.cs`, `TaskController.cs`, `CommentController.cs` | Chỉ kiểm tra ở MediatR Behavior; thiếu `[Authorize(Policy)]` ở Controller; `CurrentUser.IsAdmin` bỏ sót mã `ADMINS`; đoạn comment dead code 94 dòng ở `CommentController`. | Đăng ký `PermissionPolicyProvider`/`PermissionAuthorizationHandler`; gắn Policy lên toàn bộ write endpoints Project & Task; hỗ trợ PM ngữ cảnh trong `PermissionChecker`; đã dọn dead code. |
| **1.3** | Phân quyền sửa theo trường ở `UpdateTask` | **Xong** | `UpdateTaskCommandHandle.cs` | Assignee vẫn sửa được `Title`, `Description`, `Priority`. | Chỉ Admin / PM / Reporter được sửa `Title`, `Description`, `Priority`, `StartDate`, `DueDate` (nếu không -> `Task.FieldUpdateForbidden`). Task quá hạn đổi `DueDate` chỉ Admin/PM (`Task.DueDateLocked`). |
| **1.4** | Chặn người ngoài dự án trên mọi lệnh ghi & validate `AssigneeIds` trong `CreateTask` | **Xong** | `IProjectAccessService.cs`, `ProjectAccessService.cs`, `ProjectAccessBehavior.cs`, `CreateTaskCommandHandler.cs`, `AddTaskDependencyCommandHandler.cs`, `RemoveTaskDependencyCommandHandler.cs`, `CreateWorkLogCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `UpdateTaskCommandHandle.cs` | Người ngoài (hoặc trưởng phòng không phải thành viên) có thể vượt qua một số lệnh; `AssigneeIds` trong `CreateTask` không kiểm tra thành viên; Dependency/WorkLog không đi qua `ProjectAccessBehavior`. | `EnsureMemberOrManagerAsync` áp dụng thống nhất trên `ProjectAccessBehavior` (bổ sung `SuccessorTaskId`, `DependencyId`, `WorkLogId`) và từng handler; `CreateTask` chặn assignee ngoài dự án (`Task.InvalidAssignee`). |
| **2.1** | Tạo `ProjectGuard` cho ma trận Trạng thái dự án × Thao tác | **Xong** | `ProjectGuard.cs`, `ProjectPolicy.cs`, `CreateTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `UpdateTaskCommandHandle.cs`, `MoveTaskCommandHandler.cs`, `UpdateProjectCommandHandler.cs`, `AddProjectMemberCommandHandle.cs`, `RemoveProjectMemberCommandHandler.cs`, `AssignTaskCommandHandle.cs`, `ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`, `AddTaskDependencyCommandHandler.cs`, `RemoveTaskDependencyCommandHandler.cs` | Logic trạng thái dự án rải rác, không đồng nhất, không khóa rõ `OnHold`/`Completed`/`Cancelled` tại từng handler. | Một điểm kiểm tra duy nhất `ProjectGuard.EnsureAllowed(...)`: `OnHold` chặn mọi thao tác task, cho Admin/PM quản trị dự án & thành viên; `Completed`/`Cancelled` chặn toàn bộ; `Active` quá `EndDate` chặn Create/Import nhưng vẫn cho Move và gia hạn. |
| **2.2** | `TaskStatusMapper` làm nguồn chân lý duy nhất `Status` ↔ `ColumnType` | **Xong** | `TaskStatusMapper.cs`, `TaskItemRepository.cs`, `ITaskItemRepository.cs`, `CreateTaskCommandHandler.cs`, `MoveTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs` | 2 `switch` tách biệt ở Create & Move + fallback `newStatus ?? task.Status` có thể làm lệch Status/Column. | Duy nhất 1 `switch` toàn codebase tại `TaskStatusMapper`; `ReorderAsync` nhận `TaskStatus` bắt buộc (non-null); từ chối mọi `ColumnType` không hỗ trợ (`Kanban.UnsupportedColumnType`). |
| **2.3** | Cổng `Done`, chống tự duyệt, chuẩn hóa `Approve`/`Reject` và thứ tự 11 bước ở `MoveTask` | **Xong** | `MoveTaskCommand.cs`, `MoveTaskCommandHandler.cs`, `ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`, `CreateTaskCommandHandler.cs` | Kéo thẳng `Todo/InProgress → Done` lọt cổng; Assignee kiêm Reporter tự duyệt được; `Reject` bắn trùng `TASK_MOVED` và không kiểm tra `Status == Review` / độ dài lý do; tạo task thẳng ở cột Done được. | Bắt buộc `Review → Done` cho mọi vai trò (`Task.MustPassReviewBeforeDone`); chặn tạo task ở cột `Done` (`Task.CannotCreateDirectlyInDone`); Reporter kiêm Assignee bị chặn (`Task.SelfApprovalForbidden`); Admin/PM tự duyệt ghi `ActivityTrail`; Reopen từ `Done` chỉ Admin/PM/Reporter; `Reject` yêu cầu `Status == Review`, lý do ≥5 ký tự, truyền `SuppressMovedNotification: true`. |
| **2.4** | `WipLimitChecker` dùng chung cho Create / Move / BulkImport | **Xong** | `IWipLimitChecker.cs`, `WipLimitChecker.cs`, `CreateTaskCommandHandler.cs`, `MoveTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `TaskItemRepository.cs` | `WipLimit` không kiểm tra khi Move và Import; chỉ kiểm tra cục bộ khi Create. | Dùng chung `WipLimitChecker` (`Task.WipLimitExceeded`); Move loại trừ chính task đang kéo; BulkImport tính cộng dồn theo từng dòng hợp lệ trong batch. |
| **2.5** | `TaskScheduleValidator` (2 chiều dự án, Dependency ngày & chặn Start, Subtask) | **Xong** | `ITaskScheduleValidator.cs`, `TaskScheduleValidator.cs`, `TaskRulesOptions.cs`, `CreateTaskCommand.cs`, `CreateTaskCommandHandler.cs`, `UpdateTaskCommandHandle.cs`, `BulkImportTasksCommandHandler.cs`, `UpdateProjectCommandHandler.cs`, `AddTaskDependencyCommandHandler.cs`, `MoveTaskCommandHandler.cs` | Không kiểm tra dời `Project.StartDate` ra sau task hiện có; Dependency không kiểm tra ngày và không chặn kéo sang `InProgress`; Subtask không ràng buộc ngày/hoàn thành với task cha; BulkImport copy-paste validation khác CreateTask. | Dùng chung `TaskScheduleValidator`: kiểm tra `[Project.StartDate, Project.EndDate]`, `Project.TasksBeforeStartDate`, `Dependency.InvalidSchedule` / `Task.DependencyDateConflict`, `Task.SubtaskExceedsParentDueDate` / `Task.ParentDueDateBeforeSubtask`, chặn cha sang Done nếu còn subtask chưa Done (`Task.SubtasksIncomplete`), chặn kéo sang `InProgress`/`Review` khi predecessor chưa Done (cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished = true`). |
| **2.6** | Tự động thêm PM vào `ProjectMembers` & đồng bộ dữ liệu bằng Migration | **Xong** | `Project.cs`, `ProjectMember.cs`, `CreateProjectCommandHandler.cs`, `UpdateProjectCommand.cs`, `UpdateProjectCommandHandler.cs`, `ProjectController.cs`, `20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus.cs` | `CreateProject` không thêm `ManagerId` vào `ProjectMembers`; `UpdateProject` không hỗ trợ đổi `ManagerId`; 1 dự án thật trong DB thiếu PM. | `CreateProject` tự thêm PM với `Role = ProjectManager`; `UpdateProject` hỗ trợ đổi `ManagerId` và tự thêm/khôi phục PM mới vào `ProjectMembers`; migration dữ liệu đã đồng bộ 6/6 dự án (0 thiếu PM, 0 lệch Status). |
| **2.7** | Chặn `Complete` dự án khi còn task chưa xong + hỗ trợ `force` | **Xong** | `ChangeProjectStatusCommand.cs`, `ChangeProjectStatusCommandHandler.cs`, `ProjectController.cs`, `ITaskItemRepository.cs`, `TaskItemRepository.cs` | Cho phép `Complete` dự án ngay cả khi còn nhiều task chưa xong; không kiểm tra quyền PM/Admin thống nhất. | Chỉ Admin/PM được đổi trạng thái (`reopen` chỉ Admin); `complete` chặn với `Project.IncompleteTasksExist` nếu còn task chưa `Done`, trừ khi truyền `force = true` (ghi rõ `AuditTrail` + `ActivityTrail`). |
| **3.1** | Xóa event chết, chuẩn hóa nội dung cũ → mới, bổ sung event thiếu | **Xong** | `TaskChangeEvents.cs`, `ProjectNotificationEvents.cs`, `TaskChangeNotificationHandler.cs`, `ProjectNotificationEventHandler.cs`, `CreateProjectCommandHandler.cs`, `UpdateProjectCommandHandler.cs`, `UpdateTaskCommandHandle.cs`, `BulkImportTasksCommandHandler.cs`, `AddTaskDependencyCommandHandler.cs`, `RemoveTaskDependencyCommandHandler.cs`, `TaskAssignedEventHandler.cs`, `TaskAssignmentNotificationHandler.cs` | Có 2 event chết (`TaskPriorityChangedEvent`, `TaskDueDateChangedEvent`); thiếu thông báo khi tạo dự án có thành viên, cập nhật/gia hạn dự án, BulkImport, thêm/xóa Dependency; `UpdateTask` không hiện giá trị cũ → mới. | Xóa 2 event chết; `TaskUpdatedEvent` đính kèm `FieldChanges` (cũ → mới) và nâng `Priority = High` khi đổi hạn/ưu tiên; bổ sung `PROJECT_MEMBER_ADDED` lúc tạo dự án, `PROJECT_UPDATED`, `TASK_IMPORTED` (gộp 1/assignee + 1/PM), `TASK_DEPENDENCY_CHANGED`. |
| **3.2** | Tập trung kiểm tra `NotificationSettings` tại `NotificationSettingPolicy` | **Xong** | `NotificationSettingPolicy.cs`, `NotificationService.cs` | Kiểm tra cờ cài đặt rải rác theo `NotificationType`, không bảo vệ nhóm thông báo bắt buộc. | Duy nhất `NotificationSettingPolicy.IsInAppEnabled`: luôn gửi in-app với `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`; các mã khác tôn trọng cờ `ProjectNotificationEnabled`, `TaskReminderEnabled`, `MentionNotificationEnabled`. |
| **3.3** | Format múi giờ hiển thị (bỏ `(UTC)`) & `DeduplicationKey` idempotent | **Xong** | `NotificationOptions.cs`, `DeadlineNotificationService.cs`, `Program.cs`, `ProjectNotificationEventHandler.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `TaskAssignedEventHandler.cs`, `RejectTaskReviewCommandHandler.cs` | `DeadlineNotificationService` gắn chuỗi `(UTC)`; các thao tác người dùng chưa có `DeduplicationKey` chống retry trùng. | Dùng `NotificationTimeFormatter` theo `Notification:DisplayTimeZone` (`Asia/Ho_Chi_Minh`), không còn `(UTC)`; dùng `NotificationDeduplication.BuildUserActionKey` (cửa sổ 5 giây + hash nội dung) chống bắn trùng do retry. |
| **4.1–4.5** | Web Push thật end-to-end (DB + VAPID + PushController + NotificationSettings API + FE SW & Settings) | **Xong** | BE: `PushSubscription.cs`, `PushSubscriptionConfiguration.cs`, `20261124141647_AddPushSubscriptionsTable.cs`, `WebPushOptions.cs`, `IWebPushService.cs`, `WebPushClientTransport.cs`, `WebPushService.cs`, `NotificationService.cs`, `PushController.cs`, `NotificationsController.cs`, `appsettings.json`, `Program.cs`, `EnterpriseTaskManagement.Infrastructure.csproj`<br>FE: `public/sw.js`, `src/services/webPushService.ts`, `src/views/settings/Settings.tsx` | Lưu RAM `ConcurrentDictionary`; mock `SendPushAsync`; hard-code VAPID key mẫu; không gọi từ `NotificationService`; `push/public-key` gắn `[AllowAnonymous]`; FE `Settings.tsx` là UI tĩnh mock có công tắc Email giả. | Lưu bảng `PushSubscriptions` (upsert theo `Endpoint`, unique index); gửi VAPID thật qua `WebPush 1.0.12`; tự vô hiệu khi 404/410 hoặc vượt `MaxFailureCount=5`; gọi an toàn trong `try/catch` từ `NotificationService` cho `ImportantCodes`; có `PushController` và `GET/PUT /api/notifications/settings` đồng bộ `PushNotificationEnabled`; FE xử lý đủ trạng thái trình duyệt (unsupported/denied/iOS Safari non-standalone), ẩn công tắc Email. |
| **4.6** | Hủy kích hoạt Web Push khi Logout (không chặn logout, không hủy subscription trình duyệt) | **Xong** | BE: `IWebPushService.cs`, `WebPushService.cs`, `PushController.cs`<br>FE: `src/services/webPushService.ts` (`unsubscribeOnLogout`), `src/services/authStorage.ts` (`logout`) | Khi đăng xuất, `authStorage.logout` chỉ gọi `/auth/logout` rồi xóa token; không gọi `/api/push/unsubscribe` nên user A sau khi logout vẫn có thể nhận push trên trình duyệt đó. | Trước khi xóa token, `authStorage.logout` gọi `webPushService.unsubscribeOnLogout()` → `POST /api/push/unsubscribe` với `{ endpoint, preserveSetting: true }` (`timeout: 3000ms`, bọc `try/catch` không bao giờ chặn logout); **không gọi `subscription.unsubscribe()`** phía trình duyệt; BE đặt `IsActive = false` và giữ nguyên `PushNotificationEnabled` của tài khoản. |
| **4.7** | Tự đăng ký lại Web Push khi Login / mở lại ứng dụng | **Xong** | BE: `NotificationsController.cs` (trả thêm `pushPreferenceEnabled`)<br>FE: `src/services/webPushService.ts` (`resubscribeIfEligible`), `src/views/pages/login/Login.tsx`, `src/layout/DefaultLayout.tsx` | Khi user đăng nhập hoặc mở lại ứng dụng, FE không tự đồng bộ lại `PushSubscription` với BE. | Sau `authStorage.saveAuth(...)` ở `Login.tsx` và khi mount `DefaultLayout.tsx`, FE gọi `webPushService.resubscribeIfEligible()`: chỉ chạy ngầm (không bật popup xin quyền) khi `Notification.permission === 'granted'` VÀ `pushPreferenceEnabled === true` + `webPushConfigured === true`, gọi `POST /api/push/subscribe` kích hoạt/gắn lại `Endpoint` cho user đang đăng nhập. |
| **4.8** | Upsert chuyển chủ `Endpoint` khi đổi tài khoản trên cùng trình duyệt | **Xong** | BE: `PushSubscription.cs` (`RefreshSubscription`), `WebPushService.cs` (`SaveSubscriptionAsync`), `PushSubscriptionConfiguration.cs` (`IX_PushSubscriptions_Endpoint` UNIQUE) | Cần xác minh việc User B đăng nhập trên cùng trình duyệt với User A không tạo bản ghi trùng và không còn đẩy push nhầm cho User A. | `SaveSubscriptionAsync` tìm theo `Endpoint` duy nhất toàn cục: nếu đã tồn tại (kể cả đang thuộc User A) thì gọi `RefreshSubscription(userB, ...)` chuyển `UserId = userB`, `IsActive = true`, `FailureCount = 0`. Chỉ tồn tại duy nhất 1 bản ghi thuộc User B; User A không còn nhận push. Đã kiểm chứng trên PostgreSQL thật (`IX_PushSubscriptions_Endpoint`). |
| **4.9** | BE kiểm tra quyền sở hữu khi `POST /api/push/unsubscribe` | **Xong** | BE: `WebPushService.cs` (`UnsubscribeAsync`), `PushController.cs` (`Unsubscribe`) | Khi truyền `endpoint` thuộc tài khoản khác, `UnsubscribeAsync` im lặng trả `200 OK` (`deactivated: 0`) thay vì từ chối rõ ràng. | `UnsubscribeAsync` tra `Endpoint` trước: nếu thuộc user khác (`existing.UserId != userId`) thì ném `UnauthorizedAccessException` và không sửa DB; `PushController` bắt ngoại lệ trả **`403 Forbidden`** (`code: "Push.UnsubscribeForbidden"`). |
| **5.1–5.4** | Đồng bộ Frontend với quy tắc mới (Kanban, TaskDetail, ProjectMembers, lỗi BE) | **Xong** | FE: `KanbanBoard.tsx`, `KanbanHeader.tsx`, `KanbanColumnView.tsx`, `useKanban.ts`, `TaskDetailModal.tsx`, `TaskDetailOverview.tsx`, `ProjectMembers.tsx` | Không khóa Kanban theo `OnHold`/`Completed`/`Cancelled`; cho kéo thẳng sang `Done`; Assignee thấy ô sửa Title/Description/Priority/Ngày; chưa ẩn nút xóa PM và chưa cảnh báo task khi gỡ thành viên. | Hiển thị banner chỉ đọc & khóa tạo/import/kéo-thả/xóa trên dự án `OnHold`/`Completed`/`Cancelled`; chặn kéo thẳng sang `Done` từ cột khác `Review`; hiện WIP `n/limit` và ẩn `+ Thêm công việc` trên cột Done; khóa toàn bộ trường thông tin task với Assignee; ẩn nút duyệt khi thiếu quyền/tự duyệt & yêu cầu lý do từ chối ≥5 ký tự; bảo vệ PM và cảnh báo số task sẽ bị hủy phân công khi gỡ thành viên. |

---

## 4. Quyết định đã áp dụng

| # | Hạng mục | Quyết định đã áp dụng | Lý do | Cách đảo ngược (nếu chủ dự án muốn) |
|---|---|---|---|---|
| 1 | Dự án `Active` nhưng quá hạn `EndDate` | Chặn `CreateTask` & `BulkImport` (`Task.ProjectExpired`), **vẫn cho** `MoveTask`, `UpdateTask`, và Admin/PM gia hạn `EndDate`. | Phù hợp thực tế vận hành: nhóm vẫn cần kéo nốt công việc tồn đọng sang `Review`/`Done` hoặc PM gia hạn dự án mà không bị khóa cứng. | Sửa `ProjectGuard.EnsureAllowed` ([ProjectGuard.cs:60-68](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Services/ProjectGuard.cs#L60-L68)) để chặn thêm `MoveTask`/`ModifyTask`. |
| 2 | Chống tự duyệt `Review → Done` | Chặn Reporter kiêm Assignee (`Task.SelfApprovalForbidden`); cho phép Admin hoặc PM tự duyệt nhưng bắt buộc ghi rõ vào `AuditTrail` và `ActivityTrail` (`"Tự duyệt hoàn thành công việc (Admin/PM)..."`). | Tránh deadlock cho dự án nhỏ khi PM trực tiếp làm task, vẫn bảo toàn truy vết kiểm toán. | Bỏ nhánh `if (!isAdmin && !isManager)` tại [MoveTaskCommandHandler.cs:218](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs#L218) nếu muốn cấm cả Admin/PM tự duyệt. |
| 3 | Luật Finish-to-Start khi kéo sang `InProgress`/`Review` | Bật mặc định qua cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished = true` (chặn cả `InProgress`/`Review` lẫn `Done`). | Đúng nghĩa Finish-to-Start chặt chẽ và có thể nới lỏng không cần sửa code. | Đổi `"BlockStartWhenPredecessorUnfinished": false` trong `appsettings.json` để chỉ chặn khi kéo sang `Done`. |
| 4 | Nhóm `NotificationCode` bắt buộc luôn gửi in-app | `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`. | Các sự kiện giao việc và nghiệm thu mang tính trách nhiệm bắt buộc, người nhận không nên vô tình tắt nhầm trên kênh in-app. | Chỉnh `AlwaysSendInAppCodes` tại [NotificationSettingPolicy.cs:12-19](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Services/NotificationSettingPolicy.cs#L12-L19). |
| 5 | Phạm vi Web Push (`WebPush:ImportantCodes`) | Chỉ đẩy push cho 10 mã quan trọng: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_MENTIONED`, `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_UPDATED`. | Tránh làm phiền (notification fatigue) từ các thay đổi nhỏ như gắn nhãn, tick checklist, sửa mô tả. | Chỉnh danh sách `WebPush:ImportantCodes` trong `appsettings.json`. |
| 6 | Email Notification | Không triển khai backend gửi email thông báo; ẩn công tắc Email trên `Settings.tsx`. | Theo yêu cầu rõ ràng trong kế hoạch (tránh UI giả không chạy). | Bật lại UI khi triển khai worker gửi email thật. |
| 7 | `BulkImportTasks` phân công người làm | Giữ nguyên 7 cột CSV cũ tương thích ngược và bổ sung **cột tùy chọn thứ 8 `AssigneeEmails`** (phân cách bằng `|`), validate email thuộc thành viên dự án để hỗ trợ gộp thông báo `TASK_IMPORTED` theo từng assignee. | Không làm hỏng mẫu CSV cũ, đồng thời cho phép import kèm phân công có kiểm soát và test thông báo gộp. | Nếu không cần, bỏ đọc `parts[7]` ở [BulkImportTasksCommandHandler.cs:235](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs#L235). |
| 8 | Cửa sổ chống trùng `DeduplicationKey` thao tác người dùng | Công thức `{code}:{entityId}:{sha256_8chars}:{5sBucket}` (cửa sổ 5 giây). | Chống double-click / retry mạng mà không chặn hai lần chỉnh sửa hợp lệ liên tiếp khác nội dung. | Chỉnh mẫu số `/ 5` tại [NotificationOptions.cs:76](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Common/Settings/NotificationOptions.cs#L76). |

---

## 5. Thay đổi phá vỡ & hợp đồng API

### 5.1 Endpoint mới & cập nhật

| Method & Route | Thay đổi | Yêu cầu Auth | Request / Response chính |
|---|---|---|---|
| `GET /api/push/public-key` | **Mới** (`PushController`) | `[Authorize]` | `200 OK`: `{ publicKey, configured }` |
| `GET /api/push/status` | **Mới** (`PushController`) | `[Authorize]` | `200 OK`: `{ configured, activeSubscriptions, hasActiveSubscription }` |
| `POST /api/push/subscribe` | **Mới** (`PushController`) | `[Authorize]` | Body `{ endpoint, p256dh, auth }` → `200 OK`: `{ message, activeSubscriptions }` |
| `POST /api/push/unsubscribe` | **Mới** (`PushController`) | `[Authorize]` | Body `{ endpoint?, preserveSetting?: false }` (`preserveSetting = true` khi logout để giữ nguyện vọng bật Push; `endpoint` thuộc user khác → `403 Forbidden` `Push.UnsubscribeForbidden`) → `200 OK`: `{ message, deactivated, activeSubscriptions }` |
| `GET /api/notifications/push/public-key` | **Breaking (Auth)** | Đổi từ `[AllowAnonymous]` → `[Authorize]` | Trả thêm `configured: bool`. Client chưa đăng nhập sẽ nhận `401 Unauthorized`. |
| `GET /api/notifications/settings` | **Mới** (`NotificationsController`) | `[Authorize]` | `200 OK`: `{ pushNotificationEnabled, pushPreferenceEnabled, hasActivePushSubscription, activePushSubscriptions, webPushConfigured, taskReminderEnabled, projectNotificationEnabled, mentionNotificationEnabled }` |
| `PUT /api/notifications/settings` | **Mới** (`NotificationsController`) | `[Authorize]` | Body `{ pushNotificationEnabled, taskReminderEnabled, projectNotificationEnabled, mentionNotificationEnabled }` → `200 OK` (tự động ép `pushNotificationEnabled = false` nếu `activeSubscriptions == 0`). |
| `PUT /api/v1/projects/{projectId}` | **Mở rộng trường tùy chọn** | `PROJECT.UPDATE` | Body `UpdateProjectRequest` thêm `ManagerId?: Guid` (tương thích ngược). |
| `PUT /api/v1/projects/{projectId}/status` | **Mở rộng trường tùy chọn** | `PROJECT.CLOSE` | Body `ChangeStatusRequest` thêm `Force?: bool = false`. |
| `POST /api/v1/projects/{projectId}/complete` | **Mở rộng query tùy chọn** | `PROJECT.CLOSE` | Thêm query `?force=false`. |
| `POST /api/v1/projects/{projectId}/tasks` | **Mở rộng trường tùy chọn** | `TASK.CREATE` | `CreateTaskCommand` thêm `ParentTaskId?: Guid`. |
| `POST /api/v1/projects/{projectId}/tasks/import` | **Mở rộng response lỗi** | `TASK.CREATE` | `BulkImportErrorDto` thêm trường `ErrorCode?: string` (tương thích ngược). |

### 5.2 Mã lỗi mới & thay đổi hành vi client cần lưu ý

| Mã lỗi (`Error.Code`) | HTTP | Ngữ cảnh phát sinh |
|---|---|---|
| `ProjectMember.RemoveForbidden` / `ProjectMember.AddForbidden` | 403 | Người không phải Admin/PM gọi thêm hoặc gỡ thành viên. |
| `Project.CannotRemoveManager` | 400 | Cố gắng gỡ `Project.ManagerId` khỏi `ProjectMembers`. |
| `Project.OnHoldBlocked` / `Project.OnHoldManagerRequired` | 400 / 403 | Thao tác task trên dự án `OnHold` hoặc người không phải Admin/PM quản trị dự án `OnHold`. |
| `Project.ClosedBlocked` | 400 | Thao tác ghi trên dự án `Completed` hoặc `Cancelled`. |
| `Project.StatusChangeForbidden` | 403 | Người không phải Admin/PM đổi trạng thái dự án. |
| `Project.IncompleteTasksExist` | 400 | Gọi `complete` dự án khi còn task chưa `Done` và `force = false`. |
| `Project.TasksBeforeStartDate` | 400 | Dời `Project.StartDate` ra sau ngày bắt đầu của task chưa hoàn thành. |
| `Task.ProjectExpired` | 400 | Tạo hoặc Import task mới khi dự án `Active` nhưng đã quá `EndDate`. |
| `Task.FieldUpdateForbidden` | 403 | Assignee hoặc thành viên không phải Admin/PM/Reporter sửa `Title`, `Description`, `Priority`, `StartDate`, `DueDate`. |
| `Task.InvalidAssignee` | 400 | Gán người không phải thành viên dự án trong `CreateTask` hoặc `BulkImport`. |
| `Task.ColumnDifferentBoard` | 400 | `MoveTask` sang cột thuộc board khác. |
| `Kanban.UnsupportedColumnType` | 400 | Cột có `ColumnType` không thuộc 4 loại chuẩn `Todo/InProgress/Review/Done`. |
| `Task.CannotCreateDirectlyInDone` | 400 | Tạo task trực tiếp vào cột `Done`. |
| `Task.WipLimitExceeded` | 400 | Cột đích đã chạm giới hạn WIP (Create, Move, Import). |
| `Task.MustPassReviewBeforeDone` | 400 | Kéo task từ cột khác `Review` thẳng sang `Done`, hoặc gọi `Approve` khi task không ở `Review`. |
| `Task.SelfApprovalForbidden` | 403 | Reporter kiêm Assignee (không phải Admin/PM) tự kéo `Review → Done` hoặc gọi `Approve`. |
| `Task.ReopenFromDoneForbidden` | 403 | Người không phải Admin/PM/Reporter kéo task từ `Done` sang cột khác. |
| `Task.NotInReviewStatus` / `Task.RejectReasonTooShort` | 400 | Gọi `Reject` khi task không ở `Review` hoặc lý do < 5 ký tự. |
| `Task.SubtasksIncomplete` | 400 | Kéo task cha sang `Done` khi còn subtask chưa `Done`. |
| `Task.StartDateBeforeProject` / `Task.DueDateAfterProject` | 400 | Lịch task nằm ngoài `[Project.StartDate, Project.EndDate]`. |
| `Task.SubtaskExceedsParentDueDate` / `Task.ParentDueDateBeforeSubtask` / `Task.ParentCycle` / `Task.InvalidParent` | 400 | Vi phạm ràng buộc cha–con. |
| `Dependency.InvalidSchedule` / `Task.DependencyDateConflict` | 400 | `Predecessor.DueDate > Successor.StartDate` khi thêm dependency hoặc sửa ngày task. |
| `Push.UnsubscribeForbidden` | 403 | Gọi `POST /api/push/unsubscribe` với `endpoint` thuộc tài khoản khác. |

---

## 6. Migration & dữ liệu

### 6.1 Danh sách Migration mới

| Migration ID | Loại | Nội dung chính | File |
|---|---|---|---|
| `20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus` | Data-fix SQL | 1. Kích hoạt lại & gán `Role = 1` (`ProjectManager`) cho PM đã có trong `ProjectMembers`;<br>2. Chèn mới bản ghi `ProjectMembers` (`Role = 1, IsActive = true`) cho các dự án chưa có `ManagerId` trong `ProjectMembers`;<br>3. Đồng bộ `TaskItems.Status` theo `KanbanColumns.ColumnType` nếu bị lệch. | [20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Migrations/20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus.cs) |
| `20261124141647_AddPushSubscriptionsTable` | Schema DDL | Tạo bảng `PushSubscriptions` (`Id`, `UserId`, `Endpoint`, `P256dh`, `Auth`, `UserAgent`, `IsActive`, `CreatedAt`, `LastUsedAt`, `FailureCount`) với `IX_PushSubscriptions_Endpoint` (UNIQUE) và `IX_PushSubscriptions_UserId`. | [20261124141647_AddPushSubscriptionsTable.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Migrations/20261124141647_AddPushSubscriptionsTable.cs) |

### 6.2 Thống kê bản ghi thực tế trên DB `beepm` (Trước / Sau)

| Chỉ số kiểm tra (SQL) | TRƯỚC Migration | SAU Migration | Ghi chú |
|---|---:|---:|---|
| Tổng số dự án (`Projects`, chưa xóa) | 6 | 6 | Không mất bản ghi |
| Số dự án có `ManagerId` **chưa** nằm trong `ProjectMembers` | **1** | **0** | Đã chèn PM cho dự án `sfsfs` (`b029be9c-...`) |
| Số bản ghi `ProjectMembers` có `Role = ProjectManager (1)` | 0 (hoặc không đồng bộ) | **6** | 6/6 PM đã ở vai trò `ProjectManager` |
| Tổng số task (`TaskItems`, chưa xóa) | 13 | 13 | Không mất bản ghi |
| Số task có `Status` lệch `KanbanColumns.ColumnType` | 0 | 0 | An toàn |
| Số task có `StartDate < Project.StartDate` | 0 | 0 | An toàn |
| Số task có `DueDate > Project.EndDate` | 3 | 3 | Dữ liệu cũ giữ nguyên (không tự ý cắt hạn task cũ); các thao tác tạo/sửa mới bị chặn bởi `TaskScheduleValidator`. |

### 6.3 Kiểm chứng Rollback & Re-apply

- **Trên bản sao DB thực tế (`beepm_mig_verify` clone qua `pg_dump`):** Đã chạy rollback về `20261110043436_DropRedundantIsActiveColumns` (`ExitCode = 0`, drop bảng `PushSubscriptions` sạch) rồi chạy `dotnet ef database update` nâng lại lên `20261124141647_AddPushSubscriptionsTable` (`ExitCode = 0`).
- **Lưu ý trên DB hoàn toàn trống:** Khi chạy `dotnet ef database update` từ migration đầu tiên (`InitialCreate`) trên một DB rỗng hoàn toàn, migration **cũ có sẵn trong repo** `20261007144657_FixConversation.cs` bị lỗi `42P07: relation "MessageAttachments" already exists` do trùng bảng đã tạo ở `20260802033348_InitialCreate.cs:1118`. Hai migration mới của phiên này không gây lỗi; khuyến nghị sửa migration lịch sử đó trong một đợt bảo trì riêng (xem Mục 9).
- **Lệnh Rollback khi cần:**
  ```powershell
  dotnet ef database update 20261110043436_DropRedundantIsActiveColumns --project EnterpriseTaskManagement.Infrastructure --startup-project EnterpriseTaskManagement.API
  ```
  *(Lưu ý: `20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus.Down()` cố tình giữ nguyên dữ liệu thành viên hợp lệ và không xóa ngược; `20261124141647_AddPushSubscriptionsTable.Down()` sẽ drop bảng `PushSubscriptions`.)*

---

## 7. Kết quả kiểm thử

### 7.1 Tổng hợp Build & Test

| Hạng mục | Lệnh chạy | Kết quả | Chi tiết |
|---|---|---|---|
| **Backend Build** | `dotnet build EnterpriseTaskManagement.API\EnterpriseTaskManagement.API.csproj --no-restore` | **PASS** | `0 Warning(s), 0 Error(s)` (2.71s) |
| **Backend xUnit Suite** | `dotnet test EnterpriseTaskManagement.Tests\EnterpriseTaskManagement.Tests.csproj` | **PASS** | **63/63 Passed, 0 Failed, 0 Skipped** (4.32s; gồm 2 test PostgreSQL thật trên `beepm`) |
| **Frontend Build (TS + Vite)** | `npm run build` tại `D:\FeManagement` | **PASS** | Build production thành công trong 7.50s |

### 7.2 Danh sách Test đã viết (`EnterpriseTaskManagement.Tests`)

| File test | Số test cases | Nhóm nghiệp vụ kiểm chứng |
|---|---:|---|
| [ProjectGuardAndLifecycleTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/ProjectGuardAndLifecycleTests.cs) | 28 | Toàn bộ ma trận `ProjectGuard` (5 trạng thái × 5 thao tác + vai trò), `Active` quá `EndDate`, `TaskStatusMapper` (4 loại chuẩn + loại không hợp lệ), `CreateProject` tự thêm PM + bắn `ProjectMemberAddedEvent`, `UpdateProject` đổi `ManagerId` tự thêm PM mới, `ChangeProjectStatus` chặn `complete` khi còn task và cho `force = true` + audit/activity. |
| [MoveTaskAndApprovalGateTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/MoveTaskAndApprovalGateTests.cs) | 12 | Chặn kéo thẳng `Todo → Done` và `InProgress → Done` (kể cả Admin), cho `Review → Done` với Reporter không phải Assignee, chặn `SelfApprovalForbidden` với Reporter kiêm Assignee, cho Admin/PM tự duyệt kèm `ActivityTrail`, chặn Reopen từ Done bởi Assignee, chặn WIP vượt ngưỡng, chặn kéo `InProgress` khi Predecessor chưa Done, chặn cha sang Done khi Subtask chưa Done, chặn người ngoài dự án. |
| [AuthorizationAndMemberTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/AuthorizationAndMemberTests.cs) | 6 | `RemoveProjectMember` (người thường → `Forbidden`, gỡ PM → `Project.CannotRemoveManager`, gỡ người còn task → hủy phân công + bắn `TaskUnassignedEvent` với `NotifyOwnersOnly = true`), `UpdateTask` (Assignee đổi Title/DueDate → `Task.FieldUpdateForbidden`, Reporter sửa thành công), `CreateTask` chặn assignee ngoài dự án (`Task.InvalidAssignee`). |
| [ScheduleWipAndBulkImportTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/ScheduleWipAndBulkImportTests.cs) | 5 | `TaskScheduleValidator` (task trước `Project.StartDate`, conflict ngày dependency, subtask quá hạn cha), `UpdateProject` dời `StartDate` ra sau task hiện có (`Project.TasksBeforeStartDate`), `CreateTask` chặn vượt WIP (`Task.WipLimitExceeded`), `BulkImportTasks` cộng dồn WIP từng dòng + phát đúng 1 `TasksBulkImportedEvent`. |
| [NotificationsAndWebPushTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/NotificationsAndWebPushTests.cs) | 10 | `TasksBulkImportedEvent` gửi đúng 1 thông báo/assignee + 1 cho PM; `TaskMovedEventHandler` bỏ qua khi chuyển sang Done; `NotificationSettingPolicy`; `NotificationTimeFormatter` múi giờ VN không `(UTC)`; `WebPushService` (upsert, deliver, 410 deactivate, lỗi push không làm fail lưu DB); **vòng đời 4.6–4.9**: A logout → không nhận push & giữ `PushNotificationEnabled = true`; B đăng nhập cùng trình duyệt → chỉ B nhận & chỉ còn 1 bản ghi thuộc B; 2 user subscribe cùng Endpoint → còn 1 bản ghi thuộc user sau; unsubscribe Endpoint của người khác → ném `UnauthorizedAccessException` & `PushController` trả `403 Forbidden`. |
| [PostgreSqlUniqueConstraintTests.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Tests/PostgreSqlUniqueConstraintTests.cs) | 2 | **Chạy trực tiếp trên PostgreSQL thật (`beepm`, rollback sạch trong `finally`, không dùng InMemory):** (1) Chèn trùng `PushSubscriptions.Endpoint` ném `23505` từ `IX_PushSubscriptions_Endpoint`, và `WebPushService.SaveSubscriptionAsync` upsert chuyển chủ từ User A → User B chỉ còn 1 bản ghi; (2) Chèn trùng `Notifications.DeduplicationKey` (non-null) ném `23505` từ `IX_Notifications_DeduplicationKey`, chèn nhiều `NULL` thành công (partial unique index), và `NotificationService.SendToUsersAsync` bắt trùng sạch không lỗi nghiệp vụ. |

### 7.3 Test chưa viết được dưới dạng Full-HTTP Integration & lý do
- **End-to-end HTTP `WebApplicationFactory` (full middleware JWT/SignalR):** Dự án trước đó chưa có fixture khởi tạo server HTTP test tách biệt (và migration lịch sử `FixConversation` bị lỗi khi dựng DB trắng). Tuy nhiên toàn bộ 11 nhóm yêu cầu + vòng đời 4.6–4.9 đã được kiểm chứng qua 61 unit/handler/controller tests **và 2 integration tests chạy trực tiếp trên PostgreSQL thật `beepm`** (tổng **63/63 PASS**). Khuyến nghị bổ sung lớp `WebApplicationFactory` sau khi sửa migration lịch sử.

---

## 8. Cấu hình & bí mật mới

Tất cả cấu hình mặc định (không chứa bí mật) đã được khai báo trong [appsettings.json](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.json#L10-L33):

| Khóa cấu hình | Giá trị mặc định | Nơi đặt | Ghi chú |
|---|---|---|---|
| `TaskRules:BlockStartWhenPredecessorUnfinished` | `true` | `appsettings.json` | Chặn kéo task kế nhiệm sang `InProgress`/`Review` khi task tiền nhiệm chưa `Done`. |
| `Notification:DisplayTimeZone` | `"Asia/Ho_Chi_Minh"` | `appsettings.json` | Múi giờ định dạng ngày/giờ trong nội dung thông báo (DB vẫn lưu UTC). Có fallback sang `"SE Asia Standard Time"` / `+07:00` trên Windows. |
| `WebPush:PublicKey` | `""` (rỗng) | **Biến môi trường / User Secrets** (`WebPush__PublicKey`) | Khóa công khai VAPID (Base64URL). Không commit khóa thật. |
| `WebPush:PrivateKey` | `""` (rỗng) | **Biến môi trường / User Secrets** (`WebPush__PrivateKey`) | Khóa bí mật VAPID (Base64URL). **Tuyệt đối không commit vào git.** |
| `WebPush:Subject` | `"mailto:admin@yourdomain.com"` | `appsettings.json` / Env | Email quản trị hoặc URL HTTPS của hệ thống theo chuẩn RFC 8292. |
| `WebPush:MaxFailureCount` | `5` | `appsettings.json` | Số lần lỗi tạm thời liên tiếp tối đa trước khi tự động đặt `IsActive = false` cho subscription. |
| `WebPush:ImportantCodes` | Danh sách 10 mã (xem Mục 4 #5) | `appsettings.json` | Chỉ các `NotificationCode` nằm trong danh sách này mới gửi Web Push. |

### Hướng dẫn tạo cặp khóa VAPID an toàn (một lần cho từng môi trường)
1. Sinh khóa bằng Node.js hoặc .NET:
   ```bash
   npx web-push generate-vapid-keys
   ```
   *(Hoặc gọi `WebPush.VapidHelper.GenerateVapidKeys()` trong một công cụ nội bộ.)*
2. Nạp khóa vào môi trường phát triển bằng .NET User Secrets (không lưu vào git):
   ```powershell
   dotnet user-secrets set "WebPush:PublicKey" "<PUBLIC_KEY>" --project EnterpriseTaskManagement.API
   dotnet user-secrets set "WebPush:PrivateKey" "<PRIVATE_KEY>" --project EnterpriseTaskManagement.API
   dotnet user-secrets set "WebPush:Subject" "mailto:admin@congty.vn" --project EnterpriseTaskManagement.API
   ```
3. Trên Production (Docker / IIS / Linux), truyền qua biến môi trường: `WebPush__PublicKey`, `WebPush__PrivateKey`, `WebPush__Subject`.

---

## 9. Việc còn tồn đọng / rủi ro / đề xuất tiếp theo

1. **Migration lịch sử lỗi trên DB trắng (`Cao` cho CI/CD mới):** `20261007144657_FixConversation.cs` gọi `CreateTable("MessageAttachments")` trùng với `20260802033348_InitialCreate.cs`. Cần sửa idempotent (`CREATE TABLE IF NOT EXISTS` hoặc dọn migration lịch sử trên môi trường staging) để CI dựng DB sạch tự động.
2. **3 công việc cũ trên DB `beepm` có `DueDate > Project.EndDate` (`Trung bình`):** Do phát sinh trước khi có `TaskScheduleValidator`, các task này hiện vẫn tồn tại trong DB. Khi người dùng mở sửa các task này, hệ thống sẽ yêu cầu gia hạn dự án hoặc rút ngắn hạn chót task.
3. **Nạp khóa VAPID & HTTPS cho Web Push (`Trung bình`):** Web Push chỉ hoạt động trên `https://` hoặc `http://localhost`. Nếu chưa nạp `WebPush:PublicKey` / `WebPush:PrivateKey`, API trả `configured: false` và trang Cài đặt thông báo sẽ hiển thị cảnh báo chưa cấu hình VAPID (không gây lỗi nghiệp vụ).
4. **Cột tùy chỉnh (`ColumnType` mới) (`Thấp`):** Hiện enum `ColumnType` chỉ có 4 giá trị chuẩn (`Todo`, `InProgress`, `Review`, `Done`). Nếu sau này mở tính năng thêm cột tùy chỉnh, cần bổ sung trường `MappedStatus` vào `KanbanColumn` và cập nhật `TaskStatusMapper`.
5. **Bổ sung Integration Tests Full-HTTP (`Thấp`):** Dựng `WebApplicationFactory` + Testcontainers PostgreSQL (sau khi khắc phục mục #1) để kiểm thử luôn chuỗi middleware JWT + Policy + SignalR.

---

## 10. Checklist kiểm thử thủ công cho chủ dự án

| # | Kịch bản kiểm thử | Các bước thao tác trên giao diện / API | Kết quả mong đợi |
|---|---|---|---|
| **QA-1** | Gỡ thành viên không có quyền & gỡ PM | 1. Đăng nhập tài khoản **Employee** là thành viên dự án → mở tab *Thành viên*.<br>2. Đăng nhập tài khoản **PM** → nhìn dòng của chính PM → thử gỡ 1 thành viên đang có task.<br>3. Dùng DevTools/Postman gọi `DELETE /api/v1/projects/{id}/members/{uid}` bằng token Employee. | 1. Employee không thấy nút Thêm/Gỡ thành viên.<br>2. Dòng PM hiển thị badge *"Quản lý dự án"*, không có nút Xóa; khi bấm gỡ thành viên có task, modal hiện cảnh báo số task sẽ bị hủy phân công; sau xác nhận, Reporter/PM nhận thông báo `TASK_UNASSIGNED`.<br>3. Gọi API trực tiếp bằng Employee trả `403 Forbidden`. |
| **QA-2** | Kéo thẳng sang `Done` không qua `Review` | 1. Trên Kanban, kéo 1 task từ cột **Cần làm (Todo)** hoặc **Đang làm (InProgress)** thả trực tiếp vào cột **Hoàn thành (Done)** (thử với cả tài khoản Admin và Employee).<br>2. Thử gọi API `PUT /api/v1/tasks/{id}/move` thẳng sang cột Done. | 1. FE chặn kéo thả và hiện thông báo yêu cầu đi qua cột **Kiểm duyệt (Review)**.<br>2. API trả `400 Bad Request` với mã `Task.MustPassReviewBeforeDone`. |
| **QA-3** | Tự tạo → tự giao → tự duyệt | 1. Đăng nhập tài khoản **Employee** (không phải PM/Admin).<br>2. Tạo 1 task, tự gán chính mình làm Assignee, kéo qua `InProgress` → `Review`.<br>3. Mở chi tiết task hoặc kéo từ `Review` sang `Done`.<br>4. Thử lại với tài khoản **PM** tự tạo và tự làm task. | 1–3. Employee không thấy nút *Phê duyệt*; nếu cố kéo sang `Done` hoặc gọi API `/review/approve` sẽ bị chặn `403 Forbidden` (`Task.SelfApprovalForbidden`).<br>4. PM tự duyệt được và lịch sử hoạt động (Activity) ghi rõ *"Tự duyệt hoàn thành công việc (Admin/PM)..."*. |
| **QA-4** | Dự án `OnHold` / `Completed` | 1. PM chuyển dự án sang **Tạm dừng (OnHold)** → mở Kanban và tab Thành viên.<br>2. PM thử bấm **Hoàn thành (Completed)** khi còn task chưa Done.<br>3. Hoàn thành hết task (hoặc gửi `force = true`) để dự án sang **Completed** → mở Kanban. | 1. Kanban hiện banner chỉ đọc, khóa tạo task, import, kéo thả, xóa; PM vẫn sửa được thông tin dự án & quản lý thành viên.<br>2. Bị chặn `Project.IncompleteTasksExist` nêu rõ số task chưa xong.<br>3. Khi `Completed`: khóa hoàn toàn cả task, thành viên và chỉnh sửa dự án cho đến khi Admin mở lại (`Reopen`). |
| **QA-5** | Bulk Import vượt WIP Limit | 1. Đặt `WipLimit = 2` cho cột **Todo** (đang có 1 task).<br>2. Import file CSV gồm 3 dòng công việc hợp lệ (có thêm cột thứ 8 là email của 1 thành viên dự án). | Dòng 1 import thành công (tổng cột = 2); dòng 2 và dòng 3 báo lỗi chi tiết mã `Task.WipLimitExceeded` trong bảng kết quả import; thành viên được gán chỉ nhận **đúng 1 thông báo gộp** `TASK_IMPORTED`. |
| **QA-6** | Đổi hạn chót task & phân quyền sửa | 1. Đăng nhập **Assignee** (không phải Reporter/PM) → mở chi tiết task → kiểm tra Tiêu đề, Mô tả, Ưu tiên, Ngày bắt đầu, Hạn chót.<br>2. Đăng nhập **Reporter/PM** → đổi đồng thời Độ ưu tiên và Hạn chót → Lưu. | 1. Toàn bộ 5 trường bị khóa chỉ đọc với Assignee; nếu gọi API `PUT /api/v1/tasks/{id}` sẽ nhận `403` (`Task.FieldUpdateForbidden`).<br>2. Lưu thành công; các thành viên liên quan nhận **đúng 1 thông báo** `TASK_UPDATED` (Priority `High`) ghi rõ giá trị cũ → mới theo giờ Việt Nam (không có `(UTC)`). |
| **QA-7** | Bật / tắt Web Push trên 2 trình duyệt | 1. Cấu hình cặp khóa VAPID vào User Secrets & khởi động BE.<br>2. Đăng nhập cùng 1 tài khoản trên **Chrome** và **Edge** → vào *Cài đặt → Thông báo* → bật **Thông báo đẩy trình duyệt** trên cả hai.<br>3. Kiểm tra bảng `PushSubscriptions` trong DB.<br>4. Tắt trên Chrome, giữ Edge bật; sau đó tắt nốt trên Edge. | 2–3. Bảng `PushSubscriptions` có 2 dòng `IsActive = true` với `Endpoint` khác nhau; giao diện báo số thiết bị đang hoạt động = 2.<br>4. Tắt Chrome chỉ vô hiệu endpoint Chrome (`PushNotificationEnabled` vẫn `true` vì còn Edge); tắt nốt Edge thì `PushNotificationEnabled` tự động chuyển về `false`. |
| **QA-8** | Đóng tab rồi giao việc để nhận Web Push | 1. Trên Chrome đã bật Push ở QA-7, **đóng toàn bộ tab** ứng dụng (giữ trình duyệt hoặc OS chạy nền).<br>2. Dùng tài khoản khác giao 1 công việc mới cho tài khoản đó (hoặc từ chối review).<br>3. Bấm vào thông báo nổi của hệ điều hành. | Trình duyệt hiển thị thông báo hệ điều hành có tiêu đề + nội dung task; khi click vào thông báo, trình duyệt tự mở đúng đường dẫn `/projects/{projectId}/kanban?boardId=...&taskId=...` tới công việc tương ứng. |
| **QA-9** | Từ chối kiểm duyệt (`Reject`) không trùng thông báo | 1. Mở 1 task đang ở cột **Review** bằng tài khoản PM/Reporter.<br>2. Nhập lý do 3 ký tự → bấm Xác nhận.<br>3. Nhập lý do ≥5 ký tự → bấm Xác nhận. | 2. Bị chặn yêu cầu tối thiểu 5 ký tự (`Task.RejectReasonTooShort`).<br>3. Task quay về cột **InProgress**; Assignee chỉ nhận **đúng 1 thông báo** `TASK_REJECTED` kèm lý do (không bị nhận thêm thông báo `TASK_MOVED` trùng). |
| **QA-10** | Vòng đời Web Push khi Đăng xuất / Đổi tài khoản trên cùng trình duyệt (4.6–4.9) | 1. Tài khoản **A** bật Web Push trên Chrome → bấm **Logout** (kiểm tra DevTools Network có gọi `POST /api/push/unsubscribe` với `preserveSetting: true` trước `/auth/logout`).<br>2. Giao 1 task mới cho **A** khi A đã logout.<br>3. Đăng nhập tài khoản **B** (đã bật Push) trên **cùng trình duyệt Chrome** → giao task cho **A** và giao task cho **B**.<br>4. Thử dùng token của **A** gọi `POST /api/push/unsubscribe` với `endpoint` hiện đang thuộc **B**.<br>5. Logout **B**, đăng nhập lại **A** trên cùng trình duyệt. | 1. Logout thành công (kể cả khi tắt mạng tạm thời cũng không bị kẹt logout); bảng `PushSubscriptions` của A có `IsActive = false`, nhưng `NotificationSettings.PushNotificationEnabled` của A vẫn `true`; trình duyệt giữ nguyên subscription.<br>2. **A không nhận push** trên Chrome.<br>3. Khi B đăng nhập, FE tự gọi `POST /api/push/subscribe` (không bật popup xin quyền); bảng `PushSubscriptions` chỉ còn **1 dòng** thuộc **B** (`IsActive = true`); **chỉ B nhận push**, A không nhận.<br>4. API trả **`403 Forbidden`** (`Push.UnsubscribeForbidden`), subscription của B vẫn `IsActive = true`.<br>5. A đăng nhập lại → FE tự động subscribe lại ngầm → A nhận lại push bình thường. |

---

## 11. Phụ lục (`git diff --stat` & danh sách file đã đọc)

### 11.1 `git diff --stat` từng giai đoạn

#### Backend (`D:\EnterpriseTaskManagement`)
- **Phase 1 (`6efc70b`)** — `20 files changed, 1433 insertions(+), 156 deletions(-)`
  - `PermissionAuthorizationPolicy.cs`, `ProjectAccessBehavior.cs`, `ProjectController.cs`, `CommentController.cs`, `TaskController.cs`, `Program.cs`, `IProjectAccessService.cs`, `AddProjectMemberCommandHandle.cs`, `RemoveProjectMemberCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `CreateTaskCommandHandler.cs`, `AddTaskDependencyCommandHandler.cs`, `RemoveTaskDependencyCommandHandler.cs`, `UpdateTaskCommandHandle.cs`, `CreateWorkLogCommandHandler.cs`, `TaskAssignmentEvents.cs`, `TaskAssignmentNotificationHandler.cs`, `CurrentUser.cs`, `PermissionChecker.cs`, `ProjectAccessService.cs`.
- **Phase 2 (`5030673`)** — `35 files changed, 5631 insertions(+), 270 deletions(-)` (gồm file Designer migration)
  - `ProjectGuard.cs`, `TaskStatusMapper.cs`, `IWipLimitChecker.cs`, `WipLimitChecker.cs`, `ITaskScheduleValidator.cs`, `TaskScheduleValidator.cs`, `TaskRulesOptions.cs`, `BulkImportResultDto.cs`, `Project.cs`, `ProjectMember.cs`, `ProjectPolicy.cs`, `TaskItemRepository.cs`, `ITaskItemRepository.cs`, `MoveTaskCommand(Handler)`, `CreateTaskCommand(Handler)`, `UpdateTaskCommandHandle`, `BulkImportTasksCommandHandler`, `AssignTaskCommandHandle`, `ApproveTaskReviewCommandHandler`, `RejectTaskReviewCommandHandler`, `Add/RemoveTaskDependencyCommandHandler`, `CreateProject/UpdateProject/ChangeProjectStatus/AddMember/RemoveMember`, `ProjectController.cs`, `Program.cs`, `20261124140335_EnsureProjectManagersInMembersAndSyncTaskStatus.cs`.
- **Phase 3 (`0ea6668`)** — `18 files changed, 568 insertions(+), 126 deletions(-)`
  - `NotificationSettingPolicy.cs`, `NotificationOptions.cs`, `ProjectNotificationEvents.cs`, `ProjectNotificationEventHandler.cs`, `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignedEventHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `CreateProjectCommandHandler.cs`, `UpdateProjectCommandHandler.cs`, `UpdateTaskCommandHandle.cs`, `BulkImportTasksCommandHandler.cs`, `Add/RemoveTaskDependencyCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`, `DeadlineNotificationService.cs`, `NotificationService.cs`, `Program.cs`.
- **Phase 4 (`30b1b1f`)** — `16 files changed, 5069 insertions(+), 14 deletions(-)` (gồm file Designer & ModelSnapshot migration)
  - `PushSubscription.cs`, `PushSubscriptionConfiguration.cs`, `20261124141647_AddPushSubscriptionsTable.cs`, `WebPushOptions.cs`, `IWebPushService.cs`, `WebPushClientTransport.cs`, `WebPushService.cs`, `NotificationService.cs`, `PushController.cs`, `NotificationsController.cs`, `ApplicationDbContext.cs`, `Program.cs`, `appsettings.json`, `EnterpriseTaskManagement.Infrastructure.csproj`.
- **Phase 6 (`b0b29b3`)** — `6 files changed, 1143 insertions(+)`
  - `EnterpriseTaskManagement.Tests.csproj`, `ProjectGuardAndLifecycleTests.cs`, `MoveTaskAndApprovalGateTests.cs`, `AuthorizationAndMemberTests.cs`, `ScheduleWipAndBulkImportTests.cs`, `NotificationsAndWebPushTests.cs`.

#### Frontend (`D:\FeManagement`)
- **Phase 4 (`4cd2f532`)** — `3 files changed, 470 insertions(+), 21 deletions(-)`
  - `public/sw.js`, `src/services/webPushService.ts`, `src/views/settings/Settings.tsx`.
- **Phase 5 (`bee223f6`)** — `7 files changed, 788 insertions(+), 109 deletions(-)`
  - `src/views/ProjectDetail/tabs/ProjectMembers.tsx`, `src/views/TaskDetail/components/TaskDetailModal.tsx`, `src/views/TaskDetail/components/TaskDetailOverview.tsx`, `src/views/kanban/KanbanBoard.tsx`, `src/views/kanban/components/KanbanColumnView.tsx`, `src/views/kanban/components/KanbanHeader.tsx`, `src/views/kanban/hooks/useKanban.ts`.

### 11.2 Danh sách nhóm file chính đã đọc & đối chiếu
- **Domain:** `Project.cs`, `ProjectMember.cs`, `ProjectPolicy.cs`, `ProjectGuard.cs`, `TaskItem.cs`, `TaskDependency.cs`, `KanbanBoard.cs`, `KanbanColumn.cs`, `Notification.cs`, `NotificationSetting.cs`, `PushSubscription.cs`, `TaskStatusMapper.cs`, `NotificationSettingPolicy.cs`, toàn bộ enum trong `Domain/Enums/`.
- **Application:** Tất cả Command/Handler trong `Handle/Project/Command/*` và `Handle/Tasks/Command/*`, `HandlerEvents/Projects/*`, `HandlerEvents/Tasks/*`, `Common/Services/*`, `Common/Settings/*`, `Abstractions/Authorization/*`, `Abstractions/Notifications/*`.
- **Infrastructure:** `ApplicationDbContext.cs`, `TaskItemRepository.cs`, `NotificationService.cs`, `WebPushService.cs`, `WebPushClientTransport.cs`, `DeadlineNotificationService.cs`, `CurrentUser.cs`, `PermissionChecker.cs`, `ProjectAccessService.cs`, `PushSubscriptionConfiguration.cs`, `Migrations/*`.
- **API:** `Program.cs`, `appsettings.json`, `ProjectAccessBehavior.cs`, `PermissionAuthorizationPolicy.cs`, `ProjectController.cs`, `TaskController.cs`, `CommentController.cs`, `NotificationsController.cs`, `PushController.cs`.
- **Frontend:** `public/sw.js`, `src/services/webPushService.ts`, `src/views/settings/Settings.tsx`, `src/views/kanban/*`, `src/views/TaskDetail/components/*`, `src/views/ProjectDetail/tabs/ProjectMembers.tsx`.
