# Báo cáo Đơn giản hóa Hệ thống Enterprise Task Management

> **Phạm vi:** Backend (.NET 8 — `D:\EnterpriseTaskManagement`) & Frontend (React + TypeScript + Vite — `D:\FeManagement`)  
> **Commits theo giai đoạn:**
> - **Giai đoạn 1 (S1–S8):** BE `26db457`, FE `5dddf6ff`
> - **Giai đoạn 2 (S9–S11):** BE `b4349f7`
> - **Giai đoạn 3 (S12–S16):** BE `5e6b018`, FE `657dccff`
> - **Giai đoạn 4 (Kiểm thử & Báo cáo):** commit `simplify-4`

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
- **Đã gỡ/tắt tính năng ngoài yêu cầu và sửa lỗi Lịch (S12–S16):** Tắt Web Push toàn hệ thống bằng công tắc `WebPush:Enabled = false` (giữ bảng/migration DB, ẩn UI & hook FE, trả `404 WebPush.Disabled` ở API); đưa Bulk Import CSV về 7 cột không tự gán người thực hiện; bỏ `ManagerId` khỏi `UpdateProject`; sửa Lịch công việc hiển thị task không ngày theo `createdAt` và nạp đầy đủ cột + thành viên khi mở `TaskDetailModal`; dọn sạch mã chết và `IPublisher` dư thừa.
- **Bảo toàn 100% PHẦN GIỮ NGUYÊN:** Cổng `Review → Done`, chống tự duyệt, Reject ≥ 5 ký tự, PM luôn là thành viên & không thể gỡ PM, khóa ghi `OnHold`/`Completed`/`Cancelled`, chỉ Admin Reopen, người ngoài dự án trả `404 Project.NotFound`, WIP Limit, không tạo trực tiếp ở `Done`, cascade gỡ thành viên, toàn bộ guard quản trị BE/FE, phân quyền theo trường, chống vòng lặp Dependency/Subtask và 20 mã thông báo cốt lõi.
- **Rủi ro lớn nhất:** (1) Client/tích hợp bên ngoài đang đọc schema cũ của `UpdateProject` (có `managerId`), CSV 8 cột (`AssigneeEmails`), hoặc gọi `/api/push/*` sẽ bị thay đổi hợp đồng; (2) Dự án `Active` quá `EndDate` đã mở tạo/import task nhưng task đặt `DueDate > Project.EndDate` vẫn bị chặn `Task.DueDateAfterProject`, nên PM vẫn cần gia hạn dự án nếu muốn giao hạn mới vượt mốc cũ.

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
| **S5** | **Xong** | BE: `ProjectGuard.cs`, `CreateTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`, `BulkImportResultDto.cs`, `ProjectDtos.cs`<br>FE: `KanbanBoard.tsx`, `KanbanHeader.tsx`, `KanbanColumnView.tsx`, `ImportTaskModal.tsx`, `useKanban.ts` | Dự án `Active` quá `EndDate` bị chặn tạo/import task (`Task.ProjectExpired`); FE khóa nút tạo/import. | Cho phép tạo/import task và trả kèm `warnings` ("Dự án đã quá hạn kết thúc..."); FE mở khóa nút, chỉ hiện banner + toast cảnh báo. **Lưu ý:** Task có `DueDate > Project.EndDate` vẫn bị chặn `Task.DueDateAfterProject` (PM cần gia hạn dự án nếu muốn đặt hạn muộn hơn). |
| **S6** | **Xong** | BE: `ProjectGuard.cs`, `ProjectGuardAndLifecycleTests.cs` | Thông điệp `Project.ClosedBlocked` chỉ báo bị khóa, chưa hướng dẫn Admin cách xử lý. | Giữ nguyên logic khóa mọi thao tác ghi ở `Completed`/`Cancelled` (kể cả Admin); cập nhật thông điệp rõ: *"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi."* |
| **S7** | **Xong** | BE: `ChangeProjectStatusCommandHandler.cs`<br>FE: `projectService.ts`, `ProjectStatusModal.tsx`, `useProjectActions.ts`, `Projects.tsx` | Thông báo BE nhắc tham số kỹ thuật `"force = true"`; FE tự chặn hoàn thành dự án khi `progress < 100%`. | Bỏ chặn FE-only theo `progress`; BE trả `Project.IncompleteTasksExist` bằng ngôn ngữ người dùng; FE mở hộp xác nhận *"Dự án '...' vẫn còn N công việc chưa hoàn thành. Bạn vẫn muốn hoàn thành dự án?"* → đồng ý thì gửi `force=true`. BE vẫn ghi Audit/Activity số task tồn đọng. |
| **S8** | **Xong** | BE: `TaskFieldAuthorization.cs` (mới), `UpdateTaskCommandHandle.cs`, `AssignTaskCommandHandle.cs` | Logic phân quyền sửa trường và phân công nằm rải rác trong từng handler. | Gom tập trung về `TaskFieldAuthorization` với 2 nhóm `ContentAndScheduleFields` (Admin/PM/Reporter) và `WorkExecutionActions` (mọi thành viên dự án) cùng hàm `CanManageContentAndSchedule`, `CanExecuteWork`, `GetForbiddenContentFields`. Không đổi hành vi. |
| **S9** | **Xong** | BE: `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `MoveTaskCommandHandler.cs`, 9 handler Attachment/Checklist/Label/Dependency, `NotificationsAndWebPushTests.cs` | Mỗi thay đổi Label, Attachment, Checklist, Dependency đều bắn thông báo; `TaskCompletedEvent` có nhánh `TASK_COMPLETED` (`IsApproved=false`). | Đã xóa 4 event/handler phụ và nhánh `TASK_COMPLETED` (`IsApproved=false`). Toàn bộ 9 handler vẫn ghi Audit/Activity đầy đủ. `MoveTask` sang `Done` chỉ đi qua `Review → Done` nên chỉ phát `TASK_APPROVED`. |
| **S10** | **Xong** | BE: `NotificationOptions.cs`, `TaskChangeNotificationHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `TaskAssignedEventHandler.cs`, `ProjectNotificationEventHandler.cs`, `RejectTaskReviewCommandHandler.cs` | Thao tác người dùng dùng `NotificationDeduplication.BuildUserActionKey` (SHA-256 + bucket 5 giây). | Đã gỡ `BuildUserActionKey` khỏi toàn bộ luồng user-action. Giữ nguyên `DeduplicationKey` + partial unique index `IX_Notifications_DeduplicationKey` cho job `DeadlineNotificationService`. Chống trùng thao tác kép được đảm bảo ở tầng luồng (`TaskMovedEventHandler` bỏ qua chuyển sang `Done`, `RejectTaskReview` truyền `SuppressMovedNotification=true`, `UpdateTask` gộp 1 `TaskUpdatedEvent`, `BulkImport` phát 1 `TasksBulkImportedEvent`). |
| **S11** | **Xong** | BE: `NotificationSettingPolicy.cs` (giữ nguyên, đã xác minh qua test) | 5 mã quan trọng luôn gửi in-app: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`. | Giữ nguyên tuyệt đối không thay đổi. |
| **S12** | **Xong** | BE: `WebPushOptions.cs`, `appsettings.json`, `NotificationService.cs`, `PushController.cs`, `NotificationsController.cs`, `NotificationsAndWebPushTests.cs`, `PostgreSqlUniqueConstraintTests.cs`<br>FE: `Settings.tsx`, `NotificationPage.tsx`, `DefaultLayout.tsx`, `Login.tsx`, `authStorage.ts`, `index.tsx` | Web Push chạy mặc định ở `NotificationService`, `/api/push/*`, `/api/notifications/push/*`, `/settings`, `/notifications`, login/logout và đăng ký `/sw.js`. | `WebPush:Enabled = false` mặc định: `NotificationService` không gọi `IWebPushService`; mọi endpoint push trả `404 WebPush.Disabled`; `GET/PUT /api/notifications/settings` bỏ các trường push; FE ẩn hoàn toàn UI push, không đăng ký `/sw.js`, không gọi push khi login/logout. Giữ nguyên bảng DB, migration, code service và 7 test được đánh dấu `Skip`. |
| **S13** | **Xong** | BE: `BulkImportTasksCommandHandler.cs`, `TaskChangeEvents.cs`, `TaskChangeNotificationHandler.cs`, `ScheduleWipAndBulkImportTests.cs`, `NotificationsAndWebPushTests.cs`<br>FE: `ImportTaskModal.tsx` | Import CSV đọc 8 cột (cột 8 `AssigneeEmails`), tự gán assignee và bắn `TASK_IMPORTED` riêng cho từng assignee + PM. | Import CSV chỉ đọc 7 cột (bỏ qua cột 8 nếu có), tạo task chưa giao; giữ nguyên thứ tự validate: tiêu đề → trùng → parse ngày → `TaskScheduleValidator` → WIP (chỉ cộng dồn dòng hợp lệ). Chỉ gửi đúng 1 `TASK_IMPORTED` tổng hợp cho PM nếu người import khác PM. |
| **S14** | **Xong (BE; FE đã sạch)** | BE: `ProjectController.cs`, `UpdateProjectCommand.cs`, `UpdateProjectCommandHandler.cs`, `ProjectGuardAndLifecycleTests.cs` | `PUT /api/projects/{id}` nhận `ManagerId` để đổi PM trực tiếp trong form cập nhật. | Gỡ `ManagerId` khỏi `UpdateProjectRequest`, `UpdateProjectCommand` và `UpdateProjectCommandHandler`. Giữ `Project.ChangeManager` trong Domain (không gọi) và giữ `EnsureManagerMember` ở `CreateProject`. |
| **S15** | **Xong** | BE: `ICalendarRepository.cs`, `CalendarRepository.cs`, `ScheduleWipAndBulkImportTests.cs`<br>FE: `types/calendar.ts`, `CalendarPage.tsx` | (a) BE trả task không ngày theo `CreatedAt` nhưng DTO thiếu `CreatedAt` nên FE không vẽ được lên ô lịch; (b) `CalendarPage` mở `TaskDetailModal` với `columns={[]}`, `members={[]}`. | (a) `CalendarTaskDto` trả thêm `CreatedAt`, FE fallback về `createdAt` khi thiếu cả `startDate` và `dueDate`; (b) `handleOpenTask` nạp song song `getTaskDetail`, `getProjectMembers`, `getBoards`/`getBoard` và truyền `columns` + `members` thật vào `TaskDetailModal`. |
| **S16** | **Xong** | BE: 9 handler Attachment/Checklist/Label/Dependency (`CreateAttachmentHandler`, `DeleteAttachmentHandler`, `CreateChecklistHandler`, `CompleteChecklistHandler`, `DeleteChecklistHandler`, `AssignTaskLabelHandler`, `RemoveTaskLabelHandler`, `AddTaskDependencyCommandHandler`, `RemoveTaskDependencyCommandHandler`)<br>FE: `NotificationPage.tsx`, `DependencySection.tsx` | Còn `IPublisher _publisher` và `using` dư thừa ở 9 handler sau S9; `NotificationPage.tsx` còn thanh Web Push; `DependencySection.tsx` còn text FS cũ. | Đã xóa toàn bộ `IPublisher` dư thừa, biến `predecessor` không dùng ở `RemoveTaskDependencyCommandHandler`, thanh Web Push ở `NotificationPage.tsx`, cập nhật text FS ở `DependencySection.tsx`. Grep toàn repo xác nhận không còn mã lỗi/event chết. |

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

### 6.1. Tổng hợp kết quả chạy mới nhất (Giai đoạn 4)
- **Backend (`dotnet test EnterpriseTaskManagement.Tests -c Release`):**
  - **Passed:** `66` | **Failed:** `0` | **Skipped:** `7` (chỉ 7 test Web Push ở mục 5.4) | **Total:** `73` | **Thời gian:** ~2 giây
  - Bao gồm test tích hợp trực tiếp trên PostgreSQL thật `PostgreSql_Notifications_UniqueDeduplicationKeyIndex_BlocksDuplicateNonNull_AllowsNull_AndServiceHandlesGracefully` (**PASS**).
- **Frontend (`npm run build` tại `D:\FeManagement`):**
  - **Kết quả:** Thành công (`✓ built in 5.34s`, 0 lỗi TypeScript/Vite).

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

1. **Hành vi `DueDate > Project.EndDate` trên dự án `Active` quá hạn (S5):** Người dùng tạo/import task **không điền DueDate** hoặc có `DueDate <= Project.EndDate` sẽ thành công kèm cảnh báo. Nếu đặt `DueDate` trong tương lai (lớn hơn `Project.EndDate` đã qua), hệ thống vẫn chặn `Task.DueDateAfterProject` để giữ nhất quán dữ liệu tiến độ — PM cần gia hạn `Project.EndDate` trước.
2. **Đổi Quản lý dự án (S14):** Do đã bỏ `ManagerId` khỏi `PUT /api/projects/{id}`, hiện không có luồng UI để đổi PM sau khi tạo dự án (method domain `Project.ChangeManager` vẫn được giữ lại nếu cần mở API chuyên biệt sau này).
3. **Không có test tự động cho Frontend (Vitest/Playwright):** FE hiện được kiểm chứng bằng biên dịch TypeScript/Vite (`npm run build` sạch 0 lỗi) và cần chạy checklist thủ công ở Mục 9 cho các luồng UI (toast vàng, hộp xác nhận complete, Lịch công việc, ẩn Web Push).
4. **Dọn dẹp Web Push hoàn toàn (nếu xác nhận không dùng lâu dài):** Trong tương lai, nếu tổ chức quyết định bỏ hẳn Web Push, cần xóa danh sách file ở Mục 5 và tạo migration `DropTable("PushSubscriptions")`.

---

## 9. Checklist kiểm thử thủ công

### 9.1. Kiểm thử các hạng mục đơn giản hóa

| Mã | Kịch bản kiểm thử thủ công | Kết quả mong đợi | Đạt |
|---|---|---|---|
| **S1** | Tạo 2 task A → B (Finish-to-Start), A ở `Todo`. Kéo B sang `InProgress`, sau đó đưa B qua `Review` và thử kéo B sang `Done`. | Kéo B sang `InProgress` **thành công**; kéo B sang `Done` **bị chặn** `Task.PredecessorIncomplete`. | ☐ |
| **S2** | Tạo task A (`DueDate = 20/12`) và task B (`StartDate = 15/12`). Thêm phụ thuộc A → B; sau đó sửa ngày A muộn hơn B. | Cả 2 thao tác **thành công**, FE hiện **toast cảnh báo màu vàng** nêu rõ ngày lệch. | ☐ |
| **S3** | Tạo task cha (`DueDate = 15/12`) và subtask con (`DueDate = 20/12`). Sau đó đưa cha qua `Review` và thử kéo cha sang `Done` khi con chưa `Done`. | Tạo/cập nhật subtask hạn > cha **thành công**; kéo cha sang `Done` khi con chưa `Done` **bị chặn** `Task.SubtasksIncomplete`. | ☐ |
| **S4** | Chọn 1 task đã quá hạn (`DueDate < hôm nay`). Đăng nhập bằng **Reporter** gia hạn `DueDate`; thử lại bằng **Assignee** (không phải Reporter/PM/Admin). | Reporter gia hạn **thành công**; Assignee bị chặn `403 Task.FieldUpdateForbidden`. | ☐ |
| **S5** | Trên dự án `Active` có `EndDate < hôm nay`: tạo task không đặt `DueDate` (và thử import CSV 1 dòng không có `DueDate`); sau đó thử tạo task có `DueDate = ngày mai`. | Tạo/import không vượt `EndDate` **thành công + banner/toast cảnh báo quá hạn**; task có `DueDate > Project.EndDate` **bị chặn** `Task.DueDateAfterProject`. | ☐ |
| **S6** | Đăng nhập bằng **Admin**, mở dự án ở trạng thái `Completed` hoặc `Cancelled`, thử cập nhật dự án hoặc tạo task. | Bị chặn `Project.ClosedBlocked` với thông điệp hướng dẫn rõ **"Admin vui lòng Mở lại (Reopen) dự án trước nếu cần thay đổi"**. | ☐ |
| **S7** | Mở dự án `Active` còn ít nhất 1 task chưa `Done`, bấm "Hoàn thành dự án". Kiểm tra hộp thoại, bấm xác nhận rồi xem Activity/Audit log. | Hiện hộp xác nhận **"Dự án '...' vẫn còn N công việc chưa hoàn thành. Bạn vẫn muốn hoàn thành dự án?"** (không nhắc từ "force"); bấm Đồng ý → dự án sang `Completed` và Audit/Activity ghi nhận số task tồn đọng. | ☐ |
| **S9** | Thực hiện gán/gỡ Label, tải/xóa Attachment, thêm/tick/xóa Checklist, thêm/xóa Dependency trên task có người khác tham gia. | Không có thông báo in-app nào gửi tới người kia; `ActivityLog` của task vẫn ghi đầy đủ lịch sử. | ☐ |
| **S12** | Mở `/settings` và `/notifications`; đăng nhập/đăng xuất; kiểm tra DevTools Network & Application → Service Workers; gọi thử `GET /api/push/public-key`. | Không có công tắc/thanh Web Push trên UI; không đăng ký `/sw.js`; login/logout không gọi `/api/push/*`; gọi API push trả `404 WebPush.Disabled`; `GET /api/notifications/settings` chỉ trả 3 cờ in-app. | ☐ |
| **S13** | Tải/xem hướng dẫn Import CSV trên Kanban; import file CSV 7 cột (và thử file có thêm cột 8 email). | Hướng dẫn hiển thị đúng 7 cột; task import tạo thành công ở trạng thái **chưa phân công** (cột 8 bị bỏ qua); PM nhận đúng 1 thông báo `TASK_IMPORTED` (nếu người import ≠ PM). | ☐ |
| **S15** | Tạo 1 task không nhập `StartDate`/`DueDate`, mở `/calendar`. Bấm vào task đó trên Lịch để mở `TaskDetailModal`. | Task không ngày hiển thị đúng tại ô ngày tạo (`createdAt`); `TaskDetailModal` hiển thị đầy đủ dropdown **cột Kanban** và danh sách **thành viên dự án** (không rỗng). | ☐ |

### 9.2. Kiểm thử hồi quy 5 mục GIỮ NGUYÊN quan trọng nhất

| Hạng mục giữ nguyên | Kịch bản kiểm thử thủ công | Kết quả mong đợi | Đạt |
|---|---|---|---|
| **1. Cổng Review → Done** | Đăng nhập bằng **Admin** (và PM/Employee), thử kéo task trực tiếp từ `Todo` hoặc `InProgress` sang `Done`. | Mọi vai trò (kể cả Admin) đều **bị chặn** `Task.MustPassReviewBeforeDone`. | ☐ |
| **2. Chống tự duyệt** | Employee A tự tạo task (Reporter = A) và tự gán cho mình (Assignee = A), kéo sang `Review` rồi kéo sang `Done`. Lặp lại với PM/Admin tự gán cho mình. | Employee A **bị chặn** `403 Task.SelfApprovalForbidden`; PM/Admin tự duyệt **được phép** và Activity/Audit ghi rõ *"Tự duyệt hoàn thành công việc (Admin/PM)"*. | ☐ |
| **3. Người ngoài dự án** | Đăng nhập bằng Employee không thuộc dự án X, truy cập trực tiếp `/projects/{X}` hoặc gọi API `GET /api/projects/{X}`. | BE trả `404 Project.NotFound` (ẩn sự tồn tại dự án); FE hiển thị trang lỗi 404 kèm nút về Dashboard. | ☐ |
| **4. Gỡ thành viên khỏi dự án** | PM gỡ thành viên B đang giữ task ở dự án; thử gỡ chính PM khỏi dự án. | Gỡ PM bị chặn `Project.CannotRemoveManager`; gỡ thành viên B thành công, tự động hủy phân công task của B và bắn `TASK_UNASSIGNED` cho Reporter/PM. | ☐ |
| **5. Quyền quản trị** | Đăng nhập bằng tài khoản Employee thường, gõ trực tiếp URL `/users`, `/roles`, `/permissions`, `/audit`, `/sessions` và gọi API `GET /api/users`, `GET /api/roles`. | FE `RouteAccessGuard` chuyển hướng `/403` nêu rõ quyền bị thiếu; gọi API trực tiếp trả `403 Forbidden`. | ☐ |
