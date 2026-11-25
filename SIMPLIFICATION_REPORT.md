# Báo cáo Đơn giản hóa Hệ thống Enterprise Task Management

> **Phạm vi:** Backend (.NET 8 — `D:\EnterpriseTaskManagement`) & Frontend (React + TypeScript + Vite — `D:\FeManagement`)  
> **Commits theo giai đoạn:**
> - **Giai đoạn 1 (S1–S8):** BE `26db457`, FE `5dddf6ff`
> - **Giai đoạn 2 (S9–S11):** BE `b4349f7`
> - **Giai đoạn 3 (S12–S16):** BE `5e6b018`, FE `657dccff`
> - **Giai đoạn 4 (Kiểm thử & Báo cáo):** BE `3535cf6`
> - **Đợt hoàn thiện mở rộng (Chốt S5, Đổi PM cho Admin, Ẩn Dependency/WorkLog, Vá Báo cáo & Nhóm C, Kiểm thử Live PostgreSQL):** commit `simplify-5`

## Mục lục
1. [Tóm tắt điều hành](#1-tóm-tắt-điều-hành)
2. [Bảng kiểm chứng Giai đoạn 0 (S1–S16)](#2-bảng-kiểm-chứng-giai-đoạn-0-s1s16)
3. [Chi tiết thay đổi từng hạng mục (S1–S16)](#3-chi-tiết-thay-đổi-từng-hạng-mục-s1s16)
4. [Bảng thay đổi phá vỡ hợp đồng (Mã lỗi, Thông báo, Endpoint, Tham số API)](#4-bảng-thay-đổi-phá-vỡ-hợp-đồng-mã-lỗi-thông-báo-endpoint-tham-số-api)
5. [Danh sách "Đã tắt, có thể xóa sau" (Web Push)](#5-danh-sách-đã-tắt-có-thể-xóa-sau-web-push)
6. [Kết quả kiểm thử tự động & Build](#6-kết-quả-kiểm-thử-tự-động--build)
7. [Cấu hình mới và thay đổi](#7-cấu-hình-mới-và-thay-đổi)
8. [Việc còn tồn đọng và rủi ro](#8-việc-còn-tồn-đọng-và-rủi-ro)
9. [Checklist kiểm thử thủ công](#9-checklist-kiểm-thử-thủ-công)

---

## 1. Tóm tắt điều hành

- **Đã nới lỏng quy tắc gây vướng (S1–S8):** Cho phép kéo task sang `InProgress` khi tiền nhiệm chưa xong (`BlockStartWhenPredecessorUnfinished = false`, vẫn chặn khi kéo sang `Done`); chuyển lệch ngày Dependency từ chặn sang cảnh báo (`warnings` toast vàng); bỏ ràng buộc ngày cha–con trên Subtask (giữ chống vòng lặp và chặn cha `Done` khi con chưa `Done`); cho Reporter gia hạn task quá hạn; cho phép tạo/import task trên dự án `Active` quá hạn kèm cảnh báo; làm rõ thông điệp khóa dự án đóng (hướng dẫn Admin Reopen); thay khái niệm `force` trên FE bằng hộp xác nhận số task tồn đọng; gom phân quyền trường Task về một nơi (`TaskFieldAuthorization`).
- **Đã làm gọn thông báo (S9–S11):** Ngừng phát và xóa hoàn toàn 4 event/handler phụ (`Label`, `Attachment`, `Checklist`, `Dependency`) cùng nhánh `TASK_COMPLETED` (`IsApproved = false`) trong khi giữ nguyên Audit/Activity; bỏ hash dedup 5 giây cho thao tác người dùng (`BuildUserActionKey`), giữ nguyên `DeduplicationKey` + PostgreSQL unique index cho job nhắc hạn; giữ nguyên 5 mã luôn gửi in-app trong `NotificationSettingPolicy`.
- **Đã gỡ/tắt tính năng ngoài yêu cầu và hoàn thiện các mục mở (S12–S16 + Follow-up):** Tắt Web Push toàn hệ thống bằng công tắc `WebPush:Enabled = false` (giữ bảng/migration DB, ẩn UI & hook FE, trả `404 WebPush.Disabled`); đưa Bulk Import CSV về 7 cột không tự gán người thực hiện; bỏ `ManagerId` khỏi `UpdateProject` và mở thao tác chuyển giao PM riêng chỉ cho Admin (`POST /api/v1/projects/{id}/change-manager`); ẩn `DependencySection` và `WorkLogSection` khỏi `TaskDetailModal` (mức B, giữ BE/DB); sửa Lịch công việc (`createdAt` + nạp cột/thành viên); sửa 4 lỗi số liệu `ReportRepository` và vá 2 điểm hở Nhóm C (`axiosClient` 403 trên dropdown phụ + khóa `SessionManagement` chỉ Admin).
- **Bảo toàn 100% PHẦN GIỮ NGUYÊN:** Cổng `Review → Done`, chống tự duyệt, Reject ≥ 5 ký tự, PM luôn là thành viên & không thể gỡ PM, khóa ghi `OnHold`/`Completed`/`Cancelled`, chỉ Admin Reopen, người ngoài dự án trả `404 Project.NotFound`, WIP Limit, không tạo trực tiếp ở `Done`, cascade gỡ thành viên, toàn bộ guard quản trị BE/FE, phân quyền theo trường, chống vòng lặp Dependency/Subtask và 20 mã thông báo cốt lõi.
- **Rủi ro lớn nhất:** Client/tích hợp bên ngoài đang đọc schema cũ của `UpdateProject` (có `managerId`), CSV 8 cột (`AssigneeEmails`), hoặc gọi `/api/push/*` sẽ bị thay đổi hợp đồng; khi dự án `Active` quá `EndDate`, task mới có `DueDate >= hôm nay` được phép kèm cảnh báo vàng (không chặn `Task.DueDateAfterProject`) nên PM vẫn cần gia hạn dự án để đồng bộ tiến độ.

---

## 2. Bảng kiểm chứng Giai đoạn 0 (S1–S16)

| ID | Kết quả kiểm chứng | File:Dòng xác nhận thực tế trước khi sửa | Tác động (Handler, Test, FE, Tài liệu) |
|---|---|---|---|
| **S1** | **XÁC NHẬN** | `TaskRulesOptions.cs:11` (`= true`), `appsettings.json:11`, `MoveTaskCommandHandler.cs:143-147` | Cấu hình `TaskRulesOptions`, `appsettings.json`, `MoveTaskAndApprovalGateTests.cs`, wording `DependencySection.tsx`, 2 file báo cáo |
| **S2** | **XÁC NHẬN** | `TaskScheduleValidator.cs:110-157` (`Task.DependencyDateConflict`, `Dependency.InvalidSchedule`), `AddTaskDependencyCommandHandler.cs:105`, `UpdateTaskCommandHandle.cs:130` | `ITaskScheduleValidator`, `TaskScheduleValidator`, `AddTaskDependencyCommandHandler`, `UpdateTaskCommandHandler`, `TaskController`, `TaskDependenciesController`, `ApiController`, FE warning toast, test |
| **S3** | **XÁC NHẬN** | `TaskScheduleValidator.cs:69-108` (`Task.SubtaskExceedsParentDueDate`, `Task.ParentDueDateBeforeSubtask`) | `TaskScheduleValidator`, `ScheduleWipAndBulkImportTests.cs`, báo cáo |
| **S4** | **XÁC NHẬN** | `UpdateTaskCommandHandle.cs:126-135` (chặn `Task.DueDateLocked` khi Reporter sửa `DueDate` task quá hạn) | `UpdateTaskCommandHandler`, `AuthorizationAndMemberTests.cs`, báo cáo |
| **S5** | **XÁC NHẬN** | `ProjectGuard.cs:50-65` (chặn `Task.ProjectExpired` khi `Active` quá `EndDate`); FE `KanbanBoard.tsx`, `KanbanHeader.tsx`, `KanbanColumnView.tsx` khóa nút tạo/import | `ProjectGuard`, `CreateTaskCommandHandler`, `BulkImportTasksCommandHandler`, `TaskCard`, `BulkImportResultDto`, `KanbanBoard`/`KanbanHeader`/`KanbanColumnView`, `useKanban`, `ImportTaskModal`, test |
| **S6** | **XÁC NHẬN** | `ProjectGuard.cs:81-88` (thông điệp `Project.ClosedBlocked` chưa hướng dẫn rõ Admin mở lại) | `ProjectGuard.cs`, `ProjectGuardAndLifecycleTests.cs`, báo cáo |
| **S7** | **XÁC NHẬN** | `ChangeProjectStatusCommandHandler.cs:82-89` (nhắc `"force = true"`); FE `projectService.ts`, `ProjectStatusModal.tsx` chặn sẵn khi `progress < 100` | `ChangeProjectStatusCommandHandler`, FE `projectService.ts`, `ProjectStatusModal.tsx`, `useProjectActions.ts`, `Projects.tsx`, test |
| **S8** | **XÁC NHẬN** | `UpdateTaskCommandHandle.cs:91-124` và `AssignTaskCommandHandle.cs` lặp lại logic kiểm tra quyền theo trường | Tạo `TaskFieldAuthorization.cs` (Domain/Services), tái sử dụng tại `UpdateTaskCommandHandler` và `AssignTaskCommandHandler` |
| **S9** | **XÁC NHẬN** | `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs:103`, `MoveTaskCommandHandler.cs:284`, 9 handler Attachment/Checklist/Label/Dependency | Xóa 4 event + handler nhánh phụ + nhánh `TASK_COMPLETED` (`IsApproved=false`), bỏ publish ở 9 handler (giữ Audit/Activity), cập nhật `NotificationsAndWebPushTests.cs` |
| **S10** | **XÁC NHẬN** | `NotificationOptions.cs` (`NotificationDeduplication.BuildUserActionKey`), các notification handler user-action dùng cửa sổ 5 giây; `DeadlineNotificationService.cs:153,210,256,293` dùng `DeduplicationKey` | Xóa `BuildUserActionKey` và bỏ tham số `deduplicationKey` ở các user-action handler; giữ nguyên `DeduplicationKey` ở `DeadlineNotificationService` + `NotificationService` + unique index PG |
| **S11** | **XÁC NHẬN** | `NotificationSettingPolicy.cs:12-19` (`AlwaysSendInAppCodes` chứa đúng 5 mã bắt buộc) | Giữ nguyên không đổi, xác nhận test pass |
| **S12** | **XÁC NHẬN** | BE: `WebPushOptions.cs`, `appsettings.json`, `NotificationService.cs:256`, `PushController.cs`, `NotificationsController.cs`; FE: `Settings.tsx`, `NotificationPage.tsx`, `DefaultLayout.tsx`, `Login.tsx`, `authStorage.ts`, `index.tsx` | Thêm `WebPush:Enabled = false`, trả `404 WebPush.Disabled` ở API push, bỏ trường push ở settings, ẩn UI & gỡ gọi push/SW ở FE, skip 7 test Web Push + thêm test tắt push |
| **S13** | **XÁC NHẬN** | `BulkImportTasksCommandHandler.cs:219`, `TaskChangeEvents.cs` (`TasksBulkImportedEvent`), `TaskChangeNotificationHandler.cs:68`, FE `ImportTaskModal.tsx` | Bỏ đọc cột 8 `AssigneeEmails`, đơn giản hóa `TasksBulkImportedEvent` chỉ gửi 1 thông báo cho PM, cập nhật hướng dẫn 7 cột FE & test |
| **S14** | **MỘT PHẦN** | BE có `ManagerId` ở `ProjectController.cs`, `UpdateProjectCommand.cs`, `UpdateProjectCommandHandler.cs`; FE `ProjectEditDrawer.tsx`, `useProjectForm.ts`, `types/ProjectType/project.ts` đã KHÔNG có `ManagerId` | Chỉ cần gỡ `ManagerId` ở 3 file BE, giữ `Project.ChangeManager` trong Domain và `EnsureManagerMember` ở `CreateProject` |
| **S15** | **XÁC NHẬN** | BE `ICalendarRepository.cs` & `CalendarRepository.cs:45,64-76` lọc task không ngày theo `CreatedAt` nhưng DTO không trả `CreatedAt`; FE `CalendarPage.tsx:138-146` không match ngày và truyền `columns={[]}`, `members={[]}` cho `TaskDetailModal` | Thêm `CreatedAt` vào `CalendarTaskDto` + `types/calendar.ts`; cập nhật `CalendarPage.tsx` (`getTasksForDay` + `handleOpenTask` nạp cột & thành viên); thêm test `CalendarRepository` |
| **S16** | **XÁC NHẬN** | 9 handler S9 còn dư trường/tham số `IPublisher _publisher` và `using HandlerEvents.Tasks`; `NotificationPage.tsx` còn thanh Web Push; `DependencySection.tsx` còn wording FS cũ | Dọn toàn bộ `IPublisher` dư thừa, thanh Web Push ở `NotificationPage.tsx`, wording cũ ở `DependencySection.tsx`, kiểm tra grep mã lỗi/event chết toàn repo |

---

## 3. Chi tiết thay đổi từng hạng mục (S1–S16)

| ID | Trạng thái | File đã sửa (BE & FE) | Hành vi TRƯỚC | Hành vi SAU |
|---|---|---|---|---|
| **S1** | **Xong** | BE: `TaskRulesOptions.cs`, `appsettings.json`, `MoveTaskAndApprovalGateTests.cs`<br>FE: `DependencySection.tsx` | `BlockStartWhenPredecessorUnfinished = true`: chặn kéo task kế nhiệm sang `InProgress`/`Review` lẫn `Done` khi tiền nhiệm chưa `Done`. | Mặc định `BlockStartWhenPredecessorUnfinished = false`: cho phép kéo sang `InProgress`/`Review` để làm song song; **vẫn chặn `Task.PredecessorIncomplete`** khi kéo sang `Done`. Giữ công tắc cấu hình. |
| **S2** | **Xong** | BE: `ITaskScheduleValidator.cs`, `TaskScheduleValidator.cs`, `AddTaskDependencyCommandHandler.cs`, `UpdateTaskCommand.cs`, `UpdateTaskCommandHandle.cs`, `CreateTaskCommandHandler.cs`, `ApiController.cs`, `TaskController.cs`, `TaskDependenciesController.cs`, `ProjectDtos.cs`<br>FE: `warningToast.ts`, `taskDependencyService.ts`, `DependencySection.tsx`, `taskService.ts`, `useTaskDetail.ts`, `useKanban.ts` | Add dependency hoặc cập nhật ngày khi `Predecessor.DueDate > Successor.StartDate` bị chặn bằng `Dependency.InvalidSchedule` / `Task.DependencyDateConflict`. | Thao tác thành công, trả kèm mảng `warnings` ở response; FE hiển thị toast cảnh báo màu vàng (`showWarningToasts`). Đã gỡ 2 mã lỗi chặn khỏi luồng. |
| **S3** | **Xong** | BE: `TaskScheduleValidator.cs`, `ScheduleWipAndBulkImportTests.cs` | Chặn Subtask có `DueDate > Parent.DueDate` (`Task.SubtaskExceedsParentDueDate`) và chặn rút `Parent.DueDate` sớm hơn subtask (`Task.ParentDueDateBeforeSubtask`). | Bỏ chặn lệch ngày cha–con. **Giữ nguyên:** cùng dự án (`Task.InvalidParent`), chống vòng lặp cha–con (`Task.ParentCycle`), chặn cha sang `Done` khi còn con chưa `Done` (`Task.SubtasksIncomplete`). |
| **S4** | **Xong** | BE: `UpdateTaskCommandHandle.cs`, `AuthorizationAndMemberTests.cs` | Task đã quá hạn bị khóa `DueDate` với Reporter (`Task.DueDateLocked`), chỉ Admin/PM mới được gia hạn. | Bỏ `Task.DueDateLocked`: Reporter cùng Admin/PM đều được gia hạn `DueDate` task quá hạn. Assignee vẫn bị chặn `Task.FieldUpdateForbidden`. |
| **S5** | **Xong (Đã chốt)** | BE: `ProjectGuard.cs`, `TaskScheduleValidator.cs`, `CreateTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `BulkImportResultDto.cs`, `ProjectDtos.cs`<br>FE: `KanbanBoard.tsx`, `KanbanHeader.tsx`, `KanbanColumnView.tsx`, `CreateTaskModal.tsx`, `TaskDetailModal.tsx`, `ImportTaskModal.tsx`, `useKanban.ts` | Dự án `Active` quá `EndDate` bị chặn tạo/import task (`Task.ProjectExpired`); FE khóa nút và datepicker `max`. | Cho phép tạo/import task kể cả đặt `DueDate >= hôm nay` (vượt `Project.EndDate` của dự án quá hạn) kèm cảnh báo vàng (`warnings`); FE mở khóa nút & datepicker `max` khi dự án quá hạn. `DueDate < hôm nay` vẫn chặn `Task.DueDateInPast`; dự án chưa quá hạn vẫn chặn `Task.DueDateAfterProject`. |
| **S6** | **Xong** | BE: `ProjectGuard.cs`, `ProjectGuardAndLifecycleTests.cs` | Thông điệp `Project.ClosedBlocked` chỉ báo bị khóa, chưa hướng dẫn Admin cách xử lý. | Giữ nguyên logic khóa mọi thao tác ghi ở `Completed`/`Cancelled` (kể cả Admin); cập nhật thông điệp rõ: *"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi."* |
| **S7** | **Xong** | BE: `ChangeProjectStatusCommandHandler.cs`<br>FE: `projectService.ts`, `ProjectStatusModal.tsx`, `useProjectActions.ts`, `Projects.tsx` | Thông báo BE nhắc tham số kỹ thuật `"force = true"`; FE tự chặn hoàn thành dự án khi `progress < 100%`. | Bỏ chặn FE-only theo `progress`; BE trả `Project.IncompleteTasksExist` bằng ngôn ngữ người dùng; FE mở hộp xác nhận *"Dự án '...' vẫn còn N công việc chưa hoàn thành. Bạn vẫn muốn hoàn thành dự án?"* → đồng ý thì gửi `force=true`. BE vẫn ghi Audit/Activity số task tồn đọng. |
| **S8** | **Xong** | BE: `TaskFieldAuthorization.cs` (mới), `UpdateTaskCommandHandle.cs`, `AssignTaskCommandHandle.cs` | Logic phân quyền sửa trường và phân công nằm rải rác trong từng handler. | Gom tập trung về `TaskFieldAuthorization` với 2 nhóm `ContentAndScheduleFields` (Admin/PM/Reporter) và `WorkExecutionActions` (mọi thành viên dự án) cùng hàm `CanManageContentAndSchedule`, `CanExecuteWork`, `GetForbiddenContentFields`. Không đổi hành vi. |
| **S9** | **Xong** | BE: `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `MoveTaskCommandHandler.cs`, 9 handler Attachment/Checklist/Label/Dependency, `NotificationsAndWebPushTests.cs` | Mỗi thay đổi Label, Attachment, Checklist, Dependency đều bắn thông báo; `TaskCompletedEvent` có nhánh `TASK_COMPLETED` (`IsApproved=false`). | Đã xóa 4 event/handler phụ và nhánh `TASK_COMPLETED` (`IsApproved=false`). Toàn bộ 9 handler vẫn ghi Audit/Activity đầy đủ. `MoveTask` sang `Done` chỉ đi qua `Review → Done` nên chỉ phát `TASK_APPROVED`. |
| **S10** | **Xong** | BE: `NotificationOptions.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `TaskAssignedEventHandler.cs`, `ProjectNotificationEventHandler.cs`, `RejectTaskReviewCommandHandler.cs` | Thao tác người dùng dùng `NotificationDeduplication.BuildUserActionKey` (SHA-256 + bucket 5 giây). | Đã gỡ `BuildUserActionKey` khỏi toàn bộ luồng user-action. Giữ nguyên `DeduplicationKey` + partial unique index `IX_Notifications_DeduplicationKey` cho job `DeadlineNotificationService`. Chống trùng thao tác kép được đảm bảo ở tầng luồng (`TaskMovedEventHandler` bỏ qua chuyển sang `Done`, `RejectTaskReview` truyền `SuppressMovedNotification=true`, `UpdateTask` gộp 1 `TaskUpdatedEvent`, `BulkImport` phát 1 `TasksBulkImportedEvent`). |
| **S11** | **Xong** | BE: `NotificationSettingPolicy.cs` (giữ nguyên, đã xác minh qua test) | 5 mã quan trọng luôn gửi in-app: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`. | Giữ nguyên tuyệt đối không thay đổi. |
| **S12** | **Xong** | BE: `WebPushOptions.cs`, `appsettings.json`, `NotificationService.cs`, `PushController.cs`, `NotificationsController.cs`, `NotificationsAndWebPushTests.cs`, `PostgreSqlUniqueConstraintTests.cs`<br>FE: `Settings.tsx`, `NotificationPage.tsx`, `DefaultLayout.tsx`, `Login.tsx`, `authStorage.ts`, `index.tsx` | Web Push chạy mặc định ở `NotificationService`, `/api/push/*`, `/api/notifications/push/*`, `/settings`, `/notifications`, login/logout và đăng ký `/sw.js`. | `WebPush:Enabled = false` mặc định: `NotificationService` không gọi `IWebPushService`; mọi endpoint push trả `404 WebPush.Disabled`; `GET/PUT /api/notifications/settings` bỏ các trường push; FE ẩn hoàn toàn UI push, không đăng ký `/sw.js`, không gọi push khi login/logout. Giữ nguyên bảng DB, migration, code service và 7 test được đánh dấu `Skip`. |
| **S13** | **Xong** | BE: `BulkImportTasksCommandHandler.cs`, `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `ScheduleWipAndBulkImportTests.cs`, `NotificationsAndWebPushTests.cs`<br>FE: `ImportTaskModal.tsx` | Import CSV đọc 8 cột (cột 8 `AssigneeEmails`), tự gán assignee và bắn `TASK_IMPORTED` riêng cho từng assignee + PM. | Import CSV chỉ đọc 7 cột (bỏ qua cột 8 nếu có), tạo task chưa giao; giữ nguyên thứ tự validate: tiêu đề → trùng → parse ngày → `TaskScheduleValidator` → WIP (chỉ cộng dồn dòng hợp lệ). Chỉ gửi đúng 1 `TASK_IMPORTED` tổng hợp cho PM nếu người import khác PM. |
| **S14** | **Xong (Đã chốt)** | BE: `ProjectController.cs`, `UpdateProjectCommand.cs`, `UpdateProjectCommandHandler.cs`, `ChangeProjectManagerCommand.cs` (mới), `FollowUpDecisionsAndReportTests.cs`<br>FE: `projectService.ts`, `ProjectMembers.tsx` | `PUT /api/projects/{id}` nhận `ManagerId` để đổi PM trực tiếp trong form cập nhật. | Gỡ `ManagerId` khỏi `UpdateProject`; tách thành thao tác riêng **chỉ dành cho Admin**: `POST /api/v1/projects/{id}/change-manager` + nút *"Đổi Quản lý dự án"* tại tab Thành viên (tự thêm PM mới với vai trò `ProjectManager`, giữ PM cũ làm `Developer`, ghi Audit/Activity & phát `PROJECT_UPDATED`). |
| **S15** | **Xong** | BE: `ICalendarRepository.cs`, `CalendarRepository.cs`, `ScheduleWipAndBulkImportTests.cs`<br>FE: `types/calendar.ts`, `CalendarPage.tsx` | (a) BE trả task không ngày theo `CreatedAt` nhưng DTO thiếu `CreatedAt` nên FE không vẽ được lên ô lịch; (b) `CalendarPage` mở `TaskDetailModal` với `columns={[]}`, `members={[]}`. | (a) `CalendarTaskDto` trả thêm `CreatedAt`, FE fallback về `createdAt` khi thiếu cả `startDate` và `dueDate`; (b) `handleOpenTask` nạp song song `getTaskDetail`, `getProjectMembers`, `getBoards`/`getBoard` và truyền `columns` + `members` thật vào `TaskDetailModal`. |
| **S16** | **Xong** | BE: 9 handler Attachment/Checklist/Label/Dependency (`CreateAttachmentHandler`, `DeleteAttachmentHandler`, `CreateChecklistHandler`, `CompleteChecklistHandler`, `DeleteChecklistHandler`, `AssignTaskLabelHandler`, `RemoveTaskLabelHandler`, `AddTaskDependencyCommandHandler`, `RemoveTaskDependencyCommandHandler`)<br>FE: `NotificationPage.tsx`, `DependencySection.tsx` | Còn `IPublisher _publisher` và `using` dư thừa ở 9 handler sau S9; `NotificationPage.tsx` còn thanh Web Push; `DependencySection.tsx` còn text FS cũ. | Đã xóa toàn bộ `IPublisher` dư thừa, biến `predecessor` không dùng ở `RemoveTaskDependencyCommandHandler`, thanh Web Push ở `NotificationPage.tsx`, cập nhật text FS ở `DependencySection.tsx`. Grep toàn repo xác nhận không còn mã lỗi/event chết. |
| **Mở rộng 1** | **Xong (Mức B)** | FE: `TaskDetailModal.tsx` | `TaskDetailModal` luôn hiển thị 2 khối `DependencySection` và `WorkLogSection` (Giờ làm). | Ẩn `DependencySection` và `WorkLogSection` khỏi `TaskDetailModal` (cả Kanban, TaskList, Calendar, `/tasks/:taskId`); giữ nguyên component, BE và DB để không vỡ dữ liệu cũ. |
| **Mở rộng 2** | **Xong** | BE: `ReportRepository.cs`, `FollowUpDecisionsAndReportTests.cs` | Báo cáo `/reports` lộ nhân sự/phòng ban toàn công ty cho non-Admin; dự án `Cancelled` quá hạn bị đếm vào `Behind`; hoàn thành trễ hạn vẫn xếp `"Xuất sắc"`; lọc `ToDate` bất đối xứng với `FromDate`. | Đã vá cả 4 lỗi số liệu: lọc `Departments`/`Employees` theo `scopedProjects` khi non-Admin; tách `Cancelled` khỏi `Behind`; kiểm tra `CompletedDate > DueDate` không xếp `"Xuất sắc"` và hiển thị số việc hoàn thành trễ; đồng bộ điều kiện `ToDate` với `FromDate`. |
| **Mở rộng 3 (Nhóm C)** | **Xong** | BE: `SessionManagementController.cs`, `GetSessionManagementQueryHandler.cs`, `LiveChecklistAndGroupCVerificationTests.cs`<br>FE: `axiosClient.ts`, `employeeService.ts`, `departmentService.ts`, `Projects.tsx`, `TaskListPage.tsx`, `useTaskDetail.ts`, `useEmployees.ts`, `ProjectMembers.tsx` | `axiosClient` tự động đá về `/403` khi bất kỳ `GET` phụ (dropdown nhân viên/phòng ban/chức vụ) trả `403`; `useTaskDetail` gọi `getEmployees()` toàn công ty; `GET /api/v1/auth/sessions` chỉ kiểm tra `AUTH.VIEW_ACTIVE_SESSION` (mà `EMPLOYEE` đang có trong DB `beepm`). | Hỗ trợ `skipAuthRedirect403` cho các lời gọi dropdown phụ trên màn dùng chung; `useTaskDetail` chỉ nạp thành viên dự án (`getProjectMembers`); khóa `GET /api/v1/auth/sessions` chỉ Admin ở cả Controller (`[Authorize(Roles=...)]`) và Handler (`403 Session.AdminRequired`). |

---

## 4. Bảng thay đổi phá vỡ hợp đồng (Mã lỗi, Thông báo, Endpoint, Tham số API)

| Loại | Đối tượng | Thay đổi | Mức ảnh hưởng / Ghi chú tương thích |
|---|---|---|---|
| **Mã lỗi đã gỡ** | `Dependency.InvalidSchedule`, `Task.DependencyDateConflict` | Bỏ khỏi luồng chặn; chuyển thành cảnh báo trong `warnings: string[]` | Client trước đây bắt 2 mã lỗi này không còn gặp `400`; cần hiển thị `response.warnings` (FE đã xử lý bằng toast vàng). |
| **Mã lỗi đã gỡ** | `Task.SubtaskExceedsParentDueDate`, `Task.ParentDueDateBeforeSubtask` | Bỏ hoàn toàn khỏi `TaskScheduleValidator` | Cho phép subtask có hạn chót độc lập với task cha. |
| **Mã lỗi đã gỡ** | `Task.DueDateLocked` | Bỏ hoàn toàn khỏi `UpdateTaskCommandHandler` | Reporter được gia hạn task quá hạn; Assignee vẫn nhận `403 Task.FieldUpdateForbidden`. |
| **Mã lỗi đã gỡ** | `Task.ProjectExpired` | Bỏ khỏi luồng chặn ở `ProjectGuard`; chuyển thành cảnh báo trong `warnings: string[]` | Tạo/import task vào dự án `Active` quá hạn trả `200/201` + `warnings`; vẫn chặn `Task.DueDateAfterProject` nếu `DueDate > Project.EndDate`. |
| **Mã lỗi đã gỡ** | `Task.InvalidAssignee` (trong `BulkImport` CSV) | Không còn phát sinh khi import CSV vì bỏ cột 8 `AssigneeEmails` | **Lưu ý:** `Task.InvalidAssignee` vẫn tồn tại ở `CreateTask` và `AssignTask`. |
| **Mã lỗi mới (khi tắt push)** | `WebPush.Disabled` (`404 NotFound`) | Trả về từ tất cả endpoint push khi `WebPush:Enabled = false` | Client không nên gọi các endpoint push khi tính năng đang tắt. |
| **Thông báo đã gỡ** | `TASK_LABEL_ADDED`, `TASK_LABEL_REMOVED`, `TASK_ATTACHMENT_ADDED`, `TASK_ATTACHMENT_DELETED`, `TASK_CHECKLIST_CHANGED`, `TASK_DEPENDENCY_CHANGED`, `TASK_COMPLETED` (nhánh `IsApproved=false`) | Đã xóa event và ngừng phát | Lịch sử vẫn được ghi đầy đủ vào `ActivityLogs` / `AuditLogs`. |
| **Payload response mở rộng** | `POST /api/tasks`, `PUT /api/tasks/{id}`, `POST /api/tasks/import/{projectId}`, `POST /api/task-dependencies` | Trả thêm trường `warnings: string[]` (tương thích ngược) | FE đọc `warnings` và hiển thị toast vàng nếu không rỗng. |
| **Endpoint tạm tắt (`404`)** | `GET /api/push/public-key`, `GET /api/push/status`, `POST /api/push/subscribe`, `POST /api/push/unsubscribe`, `GET /api/notifications/push/public-key`, `POST /api/notifications/push/subscribe`, `POST /api/notifications/push/test` | Trả `404 WebPush.Disabled` khi `WebPush:Enabled = false` | Có thể kích hoạt lại chỉ bằng cấu hình `WebPush:Enabled = true` + khóa VAPID. |
| **Schema response/request đổi** | `GET /api/notifications/settings`, `PUT /api/notifications/settings` | Khi `WebPush:Enabled = false`: response bỏ toàn bộ trường `push*` (`pushNotificationEnabled`, `pushPreferenceEnabled`, `hasActivePushSubscription`, `activePushSubscriptions`, `webPushConfigured`); request cho phép `pushNotificationEnabled` là `null`/bỏ qua | FE `Settings.tsx` chỉ gửi và đọc 3 cờ: `taskReminderEnabled`, `projectNotificationEnabled`, `mentionNotificationEnabled`. |
| **Tham số API đã gỡ** | `PUT /api/projects/{id}` → bỏ trường `managerId` | Không còn nhận/cập nhật `ManagerId` khi sửa dự án | Nếu client gửi thừa trường `managerId` trong JSON, ASP.NET Core tự bỏ qua (không lỗi deserialization) nhưng không đổi PM. |
| **Định dạng file CSV đổi** | `POST /api/tasks/import/{projectId}` | Chuẩn mới **7 cột**: `Title, Description, Priority, StartDate, DueDate, StoryPoint, EstimateHour` | Nếu file cũ có cột thứ 8 (`AssigneeEmails`), backend tự bỏ qua và tạo task chưa phân công. |
| **DTO mở rộng** | `GET /api/calendar` (`CalendarTaskDto`) | Thêm trường `createdAt` (`DateTime`) | Tương thích ngược; giúp FE hiển thị task không có `startDate`/`dueDate`. |

---

## 5. Danh sách "Đã tắt, có thể xóa sau" (Web Push)

Toàn bộ hạ tầng Web Push được giữ nguyên ở mức B (tắt bằng `WebPush:Enabled = false`, không xóa bảng DB và không xóa migration) để có thể bật lại hoặc dọn bỏ hoàn toàn về sau:

### 5.1. Backend files (`D:\EnterpriseTaskManagement`)
- `EnterpriseTaskManagement.API/Controllers/NotificationChatController/PushController.cs` (4 endpoints `/api/push/*`)
- Các action legacy trong `EnterpriseTaskManagement.API/Controllers/NotificationChatController/NotificationsController.cs`: `SubscribePush`, `GetVapidPublicKey`, `SendTestPush` và nhánh `if (_webPushOptions.Enabled)` trong `GetSettings`/`UpdateSettings`
- `EnterpriseTaskManagement.Application/Abstractions/Notifications/IWebPushService.cs`
- `EnterpriseTaskManagement.Application/Common/Settings/WebPushOptions.cs`
- `EnterpriseTaskManagement.Domain/Entities/Notification/PushSubscription.cs`
- `EnterpriseTaskManagement.Infrastructure/Configuration/PushSubscriptionConfiguration.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/WebPushService.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/WebPushClientTransport.cs`
- Nhánh `if (_webPushOptions.Enabled && ...)` trong `EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs:257-283`
- Khối cấu hình `"WebPush"` trong `EnterpriseTaskManagement.API/appsettings.json:16-34`

### 5.2. Frontend files (`D:\FeManagement`)
- `src/services/webPushService.ts` (không còn nơi nào import)
- `public/sw.js` (không còn được đăng ký tại `src/index.tsx`)

### 5.3. Cơ sở dữ liệu & Migration (KHÔNG xóa ở đợt này)
- Bảng PostgreSQL: `PushSubscriptions` (cùng unique index `IX_PushSubscriptions_Endpoint`)
- Cột `PushNotificationEnabled` trong bảng `NotificationSettings`
- Migration:
  - `EnterpriseTaskManagement.Infrastructure/Migrations/20261124141647_AddPushSubscriptionsTable.cs`
  - `EnterpriseTaskManagement.Infrastructure/Migrations/20261124141647_AddPushSubscriptionsTable.Designer.cs`

### 5.4. Unit / Integration Tests đã đánh dấu `Skip` (KHÔNG xóa)
- `EnterpriseTaskManagement.Tests/NotificationsAndWebPushTests.cs` (6 test):
  1. `WebPushService_Upsert_Deliver_DeactivateOn410_AndNeverThrowOnError`
  2. `NotificationService_PushException_DoesNotFailNotificationPersistence_AndExcludesSender`
  3. `WebPushLifecycle_UserALogout_StopsReceivingPush_WhilePreservingSetting`
  4. `WebPushLifecycle_UserBLogsInSameBrowser_OnlyUserBReceivesPush_AndSingleRecordOwnedByB`
  5. `WebPushLifecycle_TwoUsersSubscribeSameEndpointWithoutLogout_TransfersOwnershipToLatestUser`
  6. `WebPushLifecycle_UnsubscribeAnotherUsersEndpoint_IsRejectedWith403Forbidden`
- `EnterpriseTaskManagement.Tests/PostgreSqlUniqueConstraintTests.cs` (1 test):
  7. `PostgreSql_PushSubscriptions_UniqueEndpointIndex_BlocksDuplicateInsert_AndUpsertTransfersOwner`

---

## 6. Kết quả kiểm thử tự động & Build

### 6.1. Tổng hợp kết quả chạy mới nhất (Đợt hoàn thiện `simplify-5`)
- **Backend (`dotnet test EnterpriseTaskManagement.Tests -c Release`):**
  - **Passed:** `71` | **Failed:** `0` | **Skipped:** `7` (chỉ 7 test Web Push ở mục 5.4) | **Total:** `78` | **Thời gian:** ~2 giây
  - Bao gồm **3 integration tests chạy trực tiếp trên PostgreSQL thật `beepm`** (transaction rollback sạch):
    1. `PostgreSql_Notifications_UniqueDeduplicationKeyIndex_BlocksDuplicateNonNull_AllowsNull_AndServiceHandlesGracefully` (**PASS**)
    2. `GroupC_LivePostgres_EmployeeSharedScreensAllowed_AndAllAdminScreensBlocked403` (**PASS**)
    3. `Checklist91_92_LivePostgres_S5_S7_S15_AndOutsider404_InRolledBackTransaction` (**PASS**)
- **Frontend (`npm run build` tại `D:\FeManagement`):**
  - **Kết quả:** Thành công (`✓ built in 5.42s`, 0 lỗi TypeScript/Vite).

### 6.2. Danh sách test đã sửa / xóa / thêm / skip và lý do

| File test | Tên test | Hành động | Lý do |
|---|---|---|---|
| `MoveTaskAndApprovalGateTests.cs` | `MoveTask_DefaultConfig_AllowsInProgressWhenPredecessorUnfinished_AndBlocksDone` | **Sửa** | Cập nhật theo S1: mặc định cho phép kéo sang `InProgress`, vẫn chặn `Done`, và kiểm chứng công tắc `BlockStartWhenPredecessorUnfinished = true`. |
| `MoveTaskAndApprovalGateTests.cs` | `RejectTaskReview_RequiresMin5Chars_SuppressesMovedNotification_AndSendsSingleTaskRejected` | **Thêm mới** | Chứng minh Reject < 5 ký tự bị chặn, Reject hợp lệ gọi `MoveTaskCommand(SuppressMovedNotification: true)` và chỉ bắn đúng 1 `TASK_REJECTED`. |
| `ScheduleWipAndBulkImportTests.cs` | `TaskScheduleValidator_BlocksProjectBound_AllowsSubtaskDateFreedom_AndWarnsOnDependencyConflict` | **Sửa** | Cập nhật theo S2 & S3: subtask không bị chặn hạn con > hạn cha; lệch ngày dependency trả warning thay vì lỗi. |
| `ScheduleWipAndBulkImportTests.cs` | `CreateTask_OnExpiredActiveProject_SucceedsWithWarning_AndStillBlocksDueDateAfterProjectEnd` | **Thêm mới** | Chứng minh S5 trên `CreateTaskCommandHandler`: dự án `Active` quá hạn vẫn tạo được kèm warning, nhưng `DueDate > Project.EndDate` vẫn bị `Task.DueDateAfterProject`. |
| `ScheduleWipAndBulkImportTests.cs` | `BulkImportTasks_Validates7ColumnsInOrder_DuplicateThenDateThenWip_AndIgnoresColumn8` | **Sửa** | Cập nhật theo S13: kiểm tra 7 cột, đúng thứ tự validate, bỏ qua cột 8 (`Assignees` rỗng). |
| `ScheduleWipAndBulkImportTests.cs` | `AddTaskDependency_And_UpdateTask_WithDateConflict_SucceedWithWarnings` | **Thêm mới** | Chứng minh S2 ở tầng Handler: cả `AddTaskDependencyCommandHandler` và `UpdateTaskCommandHandler` đều thành công và trả `Warnings` khi lệch ngày FS. |
| `ScheduleWipAndBulkImportTests.cs` | `BulkImportTasks_OnExpiredActiveProject_SucceedsWithWarning_AndBlocksRowPastProjectEnd` | **Thêm mới** | Chứng minh S5 trên `BulkImportTasksCommandHandler`: import thành công dòng hợp lệ kèm warning dự án quá hạn và chặn dòng vượt `Project.EndDate`. |
| `ScheduleWipAndBulkImportTests.cs` | `CalendarRepository_ReturnsUndatedTaskWithCreatedAt_AndAppliesProjectScope` | **Thêm mới** | Chứng minh S15(a): `CalendarRepository` trả đúng task không ngày trong khoảng `CreatedAt` kèm trường `CreatedAt`, loại bỏ ngoài khoảng và tôn trọng `ApplyScope`. |
| `AuthorizationAndMemberTests.cs` | `UpdateTask_AssigneeCannotChangeTitleOrDueDate_ReporterCan` | **Sửa** | Bổ sung case S4: Reporter gia hạn task quá hạn thành công; Assignee vẫn bị `Task.FieldUpdateForbidden`. |
| `ProjectGuardAndLifecycleTests.cs` | `ProjectGuard_ActiveAndExpired_AllowsCreateImportWithWarning_AndClosedMessageGuidesAdminReopen` | **Sửa** | Cập nhật theo S5 & S6: kiểm tra warning quá hạn và kiểm tra thông điệp hướng dẫn Admin Mở lại (Reopen) ở cả `Completed` và `Cancelled`. |
| `ProjectGuardAndLifecycleTests.cs` | `UpdateProject_ChangingManagerId_AutomaticallyAddsNewManagerAsProjectMember` | **Xóa** | Đã gỡ `ManagerId` khỏi `UpdateProject` theo S14 (`CreateProject_AutomaticallyAddsManagerToProjectMembers_AndNotifiesMembers` vẫn giữ nguyên và pass). |
| `NotificationsAndWebPushTests.cs` | `TaskCompletedEvent_OnlySendsTaskApproved_AndSkipsNonApprovedBranch` | **Thêm mới** | Chứng minh S9: `IsApproved = false` không phát `TASK_COMPLETED`; `IsApproved = true` phát đúng 1 `TASK_APPROVED`. |
| `NotificationsAndWebPushTests.cs` | `BulkImportedEvent_SendsSingleSummaryNotificationToPm_WhenActorIsNotPm` | **Sửa** | Cập nhật theo S13: chỉ gửi 1 `TASK_IMPORTED` cho PM khi actor ≠ PM; không gửi khi PM tự import. |
| `NotificationsAndWebPushTests.cs` | `WebPush_WhenDisabledByConfig_DoesNotCallPushService_AndPushEndpointsReturn404` | **Thêm mới** | Chứng minh S12: `NotificationService` không gọi `IWebPushService`, tất cả endpoint `/api/push/*` & `/api/notifications/push/*` trả `404`, `GET/PUT /api/notifications/settings` bỏ các trường push. |
| `NotificationsAndWebPushTests.cs` & `PostgreSqlUniqueConstraintTests.cs` | 7 test Web Push (mục 5.4) | **Đánh dấu `Skip`** | Tắt Web Push mặc định theo S12; giữ test nguyên vẹn để bật lại nếu cần. |
| `FollowUpDecisionsAndReportTests.cs` | `ChangeProjectManager_OnlyAdminAllowed_PromotesNewPm_KeepsOldPmAsMember_AndAudits` | **Thêm mới** | Chứng minh quyết định S14: non-Admin bị `403 Project.ChangeManagerRequiresAdmin`; Admin đổi PM thành công, giữ PM cũ là `Developer`, thêm PM mới là `ProjectManager`, ghi Audit/Activity & phát event. |
| `FollowUpDecisionsAndReportTests.cs` | `ReportRepository_FixesScope_CancelledHealth_LateCompletion_AndToDateSymmetry` | **Thêm mới** | Chứng minh đã vá cả 4 lỗi Báo cáo hiệu suất (scope non-Admin, `Cancelled` không vào `Behind`, hoàn thành trễ không đạt `"Xuất sắc"`, `ToDate` đối xứng). |
| `FollowUpDecisionsAndReportTests.cs` | `SessionManagement_BlocksNonAdmin_AtBothHandlerAndController` | **Thêm mới** | Chứng minh `GET /api/v1/auth/sessions` chặn non-Admin (`403 Session.AdminRequired`) ở cả Controller và Handler. |
| `LiveChecklistAndGroupCVerificationTests.cs` | `GroupC_LivePostgres_EmployeeSharedScreensAllowed_AndAllAdminScreensBlocked403` & `Checklist91_92_LivePostgres_S5_S7_S15_AndOutsider404_InRolledBackTransaction` | **Thêm mới** | Kiểm thử tích hợp trực tiếp trên PostgreSQL thật `beepm` cho Nhóm C (màn dùng chung vs quản trị) và Checklist 9.1/9.2 (S5, S7, S12, S15, người ngoài 404). |

---

## 7. Cấu hình mới và thay đổi

Tập tin: `EnterpriseTaskManagement.API/appsettings.json`

| Khóa cấu hình | Giá trị TRƯỚC | Giá trị SAU | Ý nghĩa & File binding |
|---|---|---|---|
| `TaskRules:BlockStartWhenPredecessorUnfinished` | `true` | **`false`** | Khi `false`, chỉ chặn kéo task sang `Done` nếu tiền nhiệm chưa `Done`; cho phép kéo sang `InProgress`/`Review`. Đặt lại `true` để khôi phục chặn sớm (`TaskRulesOptions.cs:11`). |
| `WebPush:Enabled` | *(chưa có, mặc định luôn chạy)* | **`false`** | Công tắc tổng tắt/bật Web Push toàn hệ thống. Khi `false`, bỏ qua `IWebPushService`, trả `404 WebPush.Disabled` ở API push và ẩn trường push trong settings (`WebPushOptions.cs:8`). |
| `Notification:UserActionDedupWindowSeconds` | `5` (cùng `NotificationDeduplication.BuildUserActionKey`) | *(đã gỡ)* | Không còn dedup theo hash 5 giây cho thao tác người dùng (`NotificationOptions.cs`). Chỉ giữ `Notification:DisplayTimeZone = "Asia/Ho_Chi_Minh"`. |

---

## 8. Việc còn tồn đọng và rủi ro

1. **Đã chốt S5 & S14:**
   - **S5:** Đã cho phép đặt `DueDate >= hôm nay` trên dự án `Active` đã quá hạn kèm cảnh báo vàng (`TaskScheduleValidator.cs:60-78`) và mở `max` trên datepicker FE (`CreateTaskModal.tsx`, `TaskDetailModal.tsx`); dự án chưa quá hạn vẫn chặn `Task.DueDateAfterProject`.
   - **S14:** Đã tách thao tác chuyển giao PM chuyên biệt **chỉ Admin** (`POST /api/v1/projects/{id}/change-manager` + nút tại `ProjectMembers.tsx`).
2. **Ẩn Dependency & WorkLog ở mức B:** `DependencySection.tsx`, `WorkLogSection.tsx`, các controller/table BE vẫn được giữ nguyên (chỉ không render trên `TaskDetailModal.tsx`). Nếu muốn bỏ hẳn về sau, có thể gỡ theo danh sách tương tự mục 5.
3. **Kiểm thử giao diện trực quan trên trình duyệt (E2E UI):** Toàn bộ logic BE, quyền thực tế trên DB `beepm` và build FE đã có bằng chứng tự động (71/71 pass); riêng các tương tác chuột/visual (toast vàng, hộp xác nhận complete, mở modal từ Lịch) vẫn nên mở trình duyệt kiểm tra nhanh theo bảng Mục 9.
4. **Dọn dẹp Web Push hoàn toàn (nếu xác nhận không dùng lâu dài):** Trong tương lai, nếu tổ chức quyết định bỏ hẳn Web Push, cần xóa danh sách file ở Mục 5 và tạo migration `DropTable("PushSubscriptions")`.

---

## 9. Checklist kiểm thử (Kèm bằng chứng chạy thực tế)

### 9.1. Kiểm thử các hạng mục đơn giản hóa & quyết định chốt

| Mã | Kịch bản kiểm thử | Kết quả & Bằng chứng chạy thực tế | Đạt |
|---|---|---|---|
| **S1** | Tạo 2 task A → B (Finish-to-Start), A ở `Todo`. Kéo B sang `InProgress`, sau đó đưa B qua `Review` và thử kéo B sang `Done`. | **PASS (BE test):** `MoveTask_DefaultConfig_AllowsInProgressWhenPredecessorUnfinished_AndBlocksDone` xác nhận kéo `InProgress` thành công, kéo `Done` chặn `Task.PredecessorIncomplete`. | ☑ |
| **S2** | Tạo task A (`DueDate = 20/12`) và task B (`StartDate = 15/12`). Thêm phụ thuộc A → B; sửa ngày lệch. | **PASS (BE test + FE build):** `AddTaskDependency_And_UpdateTask_WithDateConflict_SucceedWithWarnings` xác nhận trả `IsSuccess` + `Warnings`; FE nối `showWarningToasts`. *(Lưu ý: khối Dependency trên TaskDetailModal đã được ẩn theo quyết định Mức B).* | ☑ |
| **S3** | Tạo task cha (`DueDate = 15/12`) và subtask con (`DueDate = 20/12`). Kéo cha sang `Done` khi con chưa `Done`. | **PASS (BE test):** `TaskScheduleValidator_...` xác nhận hạn con > hạn cha hợp lệ; `MoveTask_ParentToDone_WhenSubtaskIncomplete_IsBlocked` chặn `Task.SubtasksIncomplete`. | ☑ |
| **S4** | Task quá hạn (`DueDate < hôm nay`): Reporter gia hạn `DueDate`; Assignee thử gia hạn. | **PASS (BE test):** `UpdateTask_AssigneeCannotChangeTitleOrDueDate_ReporterCan` xác nhận Reporter thành công, Assignee bị `403 Task.FieldUpdateForbidden`. | ☑ |
| **S5** | Dự án `Active` có `EndDate < hôm nay`: tạo/import task có `DueDate >= hôm nay` (vượt `EndDate`) và thử `DueDate < hôm nay`; đối chiếu dự án chưa quá hạn. | **PASS (Live PostgreSQL `beepm` + Unit test):** `Checklist91_92_LivePostgres_S5_S7_S15_AndOutsider404_InRolledBackTransaction` & `CreateTask_OnExpiredActiveProject_...` & `BulkImportTasks_OnExpiredActiveProject_...` xác nhận `DueDate >= hôm nay` thành công + `Warnings`, `DueDate < hôm nay` chặn `Task.DueDateInPast`, dự án chưa quá hạn chặn `Task.DueDateAfterProject`; FE đã bỏ `max` khi dự án quá hạn. | ☑ |
| **S6** | Admin thao tác ghi trên dự án `Completed` / `Cancelled`. | **PASS (BE test):** `ProjectGuard_ActiveAndExpired_...` xác nhận cả `Completed` & `Cancelled` trả `Project.ClosedBlocked` kèm *"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi"*. | ☑ |
| **S7** | Dự án `Active` còn task chưa `Done`: bấm Hoàn thành (`force=false` → hộp xác nhận → `force=true`). | **PASS (Live PostgreSQL `beepm` + Unit test + FE build):** `Checklist91_92_LivePostgres_...` & `ChangeProjectStatus_Complete_...` xác nhận chặn `Project.IncompleteTasksExist` khi `force=false`, thành công + ghi Audit/Activity khi `force=true`; FE `Projects.tsx` mở hộp xác nhận không lộ từ "force". | ☑ |
| **S9** | Gán/gỡ Label, Attachment, Checklist, Dependency không bắn thông báo phụ; giữ Audit/Activity. | **PASS (BE test + grep 0 orphan):** `TaskCompletedEvent_OnlySendsTaskApproved_AndSkipsNonApprovedBranch` + 9 handler đã gỡ hoàn toàn `IPublisher`. | ☑ |
| **S12** | `WebPush:Enabled=false`: không gọi push, `/api/push/*` & `/api/notifications/push/*` trả `404`, `/api/notifications/settings` chỉ trả 3 cờ, FE ẩn UI & SW. | **PASS (Live PostgreSQL `beepm` + Unit test + FE build):** `GroupC_LivePostgres_...` & `WebPush_WhenDisabledByConfig_...` xác nhận `404 WebPush.Disabled` & settings không có trường push; FE đã ẩn UI ở `Settings.tsx` & `NotificationPage.tsx`, gỡ đăng ký `/sw.js` và hook login/logout. | ☑ |
| **S13** | Import CSV 7 cột đúng thứ tự validate; bỏ qua cột 8 `AssigneeEmails`; PM nhận 1 `TASK_IMPORTED`. | **PASS (BE test):** `BulkImportTasks_Validates7ColumnsInOrder_...` & `BulkImportedEvent_SendsSingleSummaryNotificationToPm_...` xác nhận task import không có assignee, đúng thứ tự lỗi & 1 thông báo cho PM. | ☑ |
| **S14** | Đổi PM chỉ cho Admin qua API/nút riêng (không qua `UpdateProject`). | **PASS (BE test + FE build):** `ChangeProjectManager_OnlyAdminAllowed_...` xác nhận PM thường bị `403 Project.ChangeManagerRequiresAdmin`; Admin đổi thành công, PM cũ giữ làm `Developer`, PM mới thành `ProjectManager`, ghi Audit & phát `PROJECT_UPDATED`. | ☑ |
| **S15** | Lịch công việc: task không ngày hiển thị theo `createdAt`; mở `TaskDetailModal` từ Lịch có đủ cột và thành viên. | **PASS (Live PostgreSQL `beepm` + Unit test + FE build):** `Checklist91_92_LivePostgres_...` & `CalendarRepository_ReturnsUndatedTaskWithCreatedAt_...` xác nhận `CreatedAt` trả đúng; `CalendarPage.tsx` fallback `createdAt` và nạp song song `columns` + `members`. | ☑ |

### 9.2. Kiểm thử hồi quy 5 mục GIỮ NGUYÊN quan trọng nhất

| Hạng mục giữ nguyên | Kịch bản kiểm thử | Kết quả & Bằng chứng chạy thực tế | Đạt |
|---|---|---|---|
| **1. Cổng Review → Done** | Admin/PM/Employee kéo trực tiếp `Todo`/`InProgress → Done`. | **PASS:** `MoveTask_DirectToDone_WithoutReview_IsAlwaysBlocked` (3 inline cases kể cả `isAdmin=true`) chặn `Task.MustPassReviewBeforeDone`. | ☑ |
| **2. Chống tự duyệt** | Reporter kiêm Assignee (non-Admin/PM) kéo `Review → Done`; Admin/PM tự duyệt ghi vết. | **PASS:** `MoveTask_ReviewToDone_ReporterSelfApproval_IsBlockedWithSelfApprovalForbidden` (`403 Task.SelfApprovalForbidden`) & `MoveTask_ReviewToDone_AdminOrPmSelfApproval_SucceedsAndRecordsActivityTrail`. | ☑ |
| **3. Người ngoài dự án** | Employee ngoài dự án truy cập/thao tác dự án X. | **PASS (Live PostgreSQL `beepm`):** `Checklist91_92_LivePostgres_...` & `ChangeProjectStatus_ReopenByPm_...` xác nhận `ApplyScope` ẩn dự án và `ProjectAccessDenied` trả `404 Project.NotFound`. | ☑ |
| **4. Gỡ thành viên khỏi dự án** | Cấm gỡ PM; gỡ thành viên thường tự hủy phân công + bắn `TASK_UNASSIGNED` cho PM/Reporter. | **PASS:** `RemoveProjectMember_TargetIsManager_ReturnsCannotRemoveManager` & `RemoveProjectMember_WithActiveTasks_UnassignsAndPublishesTaskUnassignedEvent`. | ☑ |
| **5. Quyền quản trị** | Employee truy cập `/users`, `/roles`, `/permissions`, `/audit`, `/reports`, `/positionuser`, `/sessions`. | **PASS (Live PostgreSQL `beepm` + Unit test):** `GroupC_LivePostgres_...`, `AdminQueriesCommandsAndControllers_EnforcePermissionAttributesAndPolicies`, `AuthorizationBehavior_BlocksEmployee_OnGetUsersAndGetRolesQueries`, `SessionManagement_BlocksNonAdmin_AtBothHandlerAndController`. | ☑ |

### 9.3. Bằng chứng kiểm thử Nhóm C (Màn dùng chung sau khi siết quyền quản trị)

Kiểm chứng trực tiếp trên dữ liệu phân quyền thật trong PostgreSQL `beepm` (`GroupC_LivePostgres_EmployeeSharedScreensAllowed_AndAllAdminScreensBlocked403`) và mã nguồn FE:

| Màn hình / Nhóm chức năng | Tài khoản `EMPLOYEE` (thật trong `beepm`) | Bảo vệ bổ sung ở FE/BE | Kết quả |
|---|---|---|---|
| `/dashboard`, `/projects`, `/projects/:id/kanban`, `/tasks`, `/calendar`, `/departments`, `/notifications`, `/settings` | Có đủ quyền nền (`PROJECT.VIEW`, `TASK.*`, `DEPARTMENT.VIEW`, `EMPLOYEE.VIEW`, `CHAT.VIEW`) → truy vấn `ApplyScope`, `CalendarRepository`, `NotificationsController.GetSettings` trả `200 OK` sạch | `axiosClient.ts` hỗ trợ `skipAuthRedirect403` cho các lời gọi dropdown phụ ở `Projects.tsx`, `TaskListPage.tsx`, `useEmployees.ts`, `ProjectMembers.tsx` nên dù role bị thu quyền phụ vẫn không bị đá văng sang `/403` | ☑ **ĐẠT** |
| `TaskDetailModal` (mở từ Kanban, TaskList, Calendar, `/tasks/:taskId`) | Chỉ nạp `projectService.getProjectMembers(projectId)` (đã bỏ lời gọi `employeeService.getEmployees()` toàn công ty trong `useTaskDetail.ts`) | Đã ẩn `DependencySection` và `WorkLogSection` ở mức B | ☑ **ĐẠT** |
| `/users`, `/roles`, `/permissions`, `/audit`, `/reports`, `/positionuser`, `/sessions` | Không có quyền quản trị trong `RolePermissions`; riêng `/sessions` đã khóa cứng chỉ Admin ở cả `SessionManagementController` và `GetSessionManagementQueryHandler` (`403 Session.AdminRequired`) | FE `RouteAccessGuard` chặn trước khi render và chuyển `/403` nêu rõ quyền bị thiếu | ☑ **ĐẠT** |
