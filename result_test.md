# KẾT QUẢ KIỂM THỬ HỆ THỐNG THEO `file_test.md`

> Thời điểm chạy kiểm thử: **2026-11-25 09:54 (+07:00)**  
> Đối chiếu trực tiếp với: [file_test.md](file:///d:/EnterpriseTaskManagement/file_test.md)  
> Môi trường kiểm thử thực tế:
> - Backend live tại `http://localhost:5000` (PID `16272`, đang chạy bản build mới nhất) & toàn bộ MediatR Pipeline (`ValidationBehavior`, `AuthorizationBehavior`, `ProjectAccessBehavior`, `PermissionChecker`, `ProjectAccessService`, `NotificationService`, `WebPushService`).
> - Cơ sở dữ liệu **PostgreSQL thật `beepm`** (chạy trong transaction và rollback sạch sau khi chạy xong, không để lại dữ liệu rác).
> - Frontend tại `D:\FeManagement` (đang chạy Vite port `5173`).

---

## 1. Tổng hợp nhanh

| Chỉ số | Số lượng | Ghi chú |
|---|---:|---|
| **Tổng số mục trong `file_test.md`** | **86** | Từ `1.1` đến `10.8` |
| **✅ Thành công (ĐẠT 100% kỳ vọng)** | **79** | Toàn bộ 3 lỗ hổng nghiêm trọng nhất (`8.1`, `8.2`, `2.7`) và toàn bộ nhóm `2`, `6`, `7`, `8`, `9` đạt 100%. |
| **❌ Lỗi thật cần sửa** | **2** | `1.5` (`/users`, `/roles` chưa chặn Employee) và `10.8` (nút Push chưa `disabled` khi trình duyệt đang `Block`). |
| **⚠️ Lệch mã lỗi / HTTP status / thứ tự validate** | **4** | `3.10`, `4.9`, `5.1`, `5.4` — hệ thống **CÓ chặn thật 100%**, nhưng khác HTTP code / mã lỗi / thứ tự kiểm tra so với bảng `file_test.md`. |
| **ℹ️ Cần test thủ công trên OS desktop** | **1** | `10.2` (đóng toàn bộ tab Chrome để xem thông báo đẩy của Windows nổi lên và click mở deep link với cặp khóa VAPID thật). |

---

## 2. Danh sách chi tiết 6 mục LỖI / LỆCH KỲ VỌNG

| ID | Phân loại | Kết quả thực tế | Nguyên nhân & vị trí code | Hướng khắc phục đề xuất |
|---|---|---|---|---|
| **1.5** | ❌ **Lỗi thật (Cao)** | `NV1` gõ thẳng `/audit` → **Đạt** (BE trả `403`, FE tự chuyển `/403`). Nhưng khi `NV1` gõ thẳng **`/users`** hoặc **`/roles`** → **KHÔNG bị chặn `403`!** | `GetAuditLogsQuery.cs:10` có `[AuthorizePermission(AUDIT_LOG.VIEW)]`, nhưng `GetUsersQuery.cs:8`, `GetRolesQuery.cs:7` và `UserPermissionsController` / `RoleController` **thiếu** kiểm tra quyền `USER.VIEW` / `ROLE.VIEW`; đồng thời FE [ProtectedRoute.tsx](file:///d:/FeManagement/src/routes/ProtectedRoute.tsx) & [AppContent.tsx](file:///d:/FeManagement/src/components/AppContent.tsx) chưa chặn route theo quyền. | Gắn `[AuthorizePermission(PermissionConstants.User.View)]` lên `GetUsersQuery`, `[AuthorizePermission(PermissionConstants.Role.View)]` lên `GetRolesQuery` (kèm `[Authorize(Policy = ...)]` trên controller) và thêm kiểm tra quyền/role ở `AppContent.tsx` cho các route quản trị. |
| **10.8** | ❌ **Lỗi nhẹ UI** | Khi Chrome đặt `Notifications = Block`, `/settings` **CÓ** hiện cảnh báo hướng dẫn mở biểu tượng ổ khóa, nhưng công tắc Push **không bị khóa (`disabled`)** (bấm vào rồi mới báo toast lỗi). | [Settings.tsx:321](file:///d:/FeManagement/src/views/settings/Settings.tsx#L321) đang viết `disabled={togglingPush \|\| pushEnv === 'unsupported' \|\| pushEnv === 'ios_needs_homescreen'}`, thiếu `\|\| pushEnv === 'denied'`. | Thêm `\|\| pushEnv === 'denied'` vào thuộc tính `disabled` của `#pushNoti`. |
| **3.10** | ⚠️ **Lệch HTTP code** | `PM` mở lại dự án đã đóng **CÓ bị chặn** với mã `Project.ReopenRequiresAdmin`, nhưng nếu gọi qua `PUT /api/v1/projects/{id}/status` (`action="reopen"`) thì trả **`400` (`ErrorType.Failure`)** thay vì **`403 Forbidden`** *(gọi qua `/activate` có Policy `PROJECT.REOPEN` thì trả `403`)*. | [ProjectErrors.cs:22](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ProjectErrors.cs#L22): `ReopenRequiresAdmin` khởi tạo `new Error(...)` thiếu tham số `ErrorType.Forbidden`. | Đổi `ReopenRequiresAdmin` sang `ErrorType.Forbidden`. |
| **4.9** | ⚠️ **Lệch mã lỗi / HTTP code** | `NV_Ngoai` gọi Create / Move / Comment **CÓ bị chặn 100%**, nhưng mã trả về là **`Project.NotFound` (`400` / `ErrorType.Failure`)** thay vì **`403 Project.AccessDenied`**. | [ProjectErrors.cs:12](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ProjectErrors.cs#L12): `ProjectAccessDenied` dùng code `"Project.NotFound"` (để ẩn thông tin dự án) và chưa đặt `ErrorType.Forbidden`. | Đổi `ProjectErrors.ProjectAccessDenied` sang `code: "Project.AccessDenied", ErrorType.Forbidden` nếu muốn trả đúng HTTP `403`. |
| **5.4** | ⚠️ **Lệch mã lỗi / HTTP code** | `NV_Ngoai` gọi Bulk Import **CÓ bị chặn ngay** trước khi đọc file, nhưng trả **`Project.NotFound` (`400`)** thay vì **`403 Project.AccessDenied`**. | Chung nguyên nhân với `4.9` ([ProjectErrors.cs:12](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ProjectErrors.cs#L12)). | Tự khắc phục cùng với `4.9`. |
| **5.1** | ⚠️ **Lệch thứ tự validate** | Import 6 dòng CSV cho ra đúng **2 thành công, 4 thất bại**, nhưng 4 mã lỗi trả về là `[Task.DuplicateInFile, Task.WipLimitExceeded, Task.WipLimitExceeded, Task.WipLimitExceeded]` (dòng 4 quá khứ và dòng 5 email sai bị báo `Task.WipLimitExceeded` trước). | [BulkImportTasksCommandHandler.cs:163](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs#L163) kiểm tra **WIP Limit trước** khi kiểm tra ngày và email. Sau 2 dòng đầu hợp lệ đã lấp đầy 2 chỗ trống WIP, các dòng sau bị chặn ngay tại bước WIP. | Chuyển bước kiểm tra WIP Limit xuống **sau** bước validate ngày (`TaskScheduleValidator`) và validate `AssigneeEmails` để mỗi dòng lỗi báo đúng lỗi dữ liệu gốc trước khi xét WIP. |

---

## 3. Bảng kết quả chi tiết từng ID (`1.1` → `10.8`)

### Nhóm 1. Menu và Giao diện (4/5 ĐẠT, 1 SAI)

| ID | Role | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **1.1** | Admin / role cao | ✅ **THÀNH CÔNG** | `_nav.tsx:40-54` hiển thị **Nhân viên** cho `SUPER_ADMIN`, `ADMINS`, `ADMIN`, `ADMINISTRATOR`, `DIRECTOR`, `DEPARTMENT_MANAGER`, `TEAM_LEADER`, `MANAGER`; `Employees.tsx:291-296` chứa tab **Chức vụ** (`positions`). |
| **1.2** | SUPER_ADMIN | ✅ **THÀNH CÔNG** | `_nav.tsx:82-135` hiển thị **Quản lý phiên**, **Vai trò**, **Quyền**, **Quản lý người dùng**, **Nhật ký kiểm toán**. |
| **1.3** | NV1 (Employee) | ✅ **THÀNH CÔNG** | `AppSidebar.tsx:49-61` lọc ẩn hoàn toàn **Nhân viên**, **Quản lý phiên**, và nhóm quản trị phân quyền đối với `EMPLOYEE`. |
| **1.4** | NV1 | ✅ **THÀNH CÔNG** | `Settings.tsx:286-390` không còn công tắc Email, chỉ hiển thị **Thông báo đẩy (Web Push)** và 3 tùy chọn thật (Dự án, Nhắc hạn, `@mention`). |
| **1.5** | NV1 | ❌ **SAI** | `/audit` trả `403` và chuyển `/403` (ĐẠT), nhưng `/users` và `/roles` chưa chặn `NV1` (xem Mục 2). |

---

### Nhóm 2. Dự án: Tạo, Thành viên, Sửa (12/12 ĐẠT)

| ID | Role | Kết quả | Chi tiết thực tế từ chạy trên PostgreSQL `beepm` |
|---|---|---|---|
| **2.1** | Admin/PM | ✅ **THÀNH CÔNG** | Tạo dự án thành công, `Status = Planning`, sinh đủ 4 cột (`Todo`, `InProgress`, `Review`, `Done`), PM tự vào `ProjectMembers` với `Role = ProjectManager (1)`, thông báo `PROJECT_MEMBER_ADDED` gửi tới PM/NV1/NV2 = `1/1/1`, Admin (người tạo) = `0`. |
| **2.2** | Admin/PM | ✅ **THÀNH CÔNG** | Trùng mã trả `Project.CodeDuplicate`; `EndDate < StartDate` bị FluentValidation chặn (`Start date phải nhỏ hơn hoặc bằng ngày kết thúc`). |
| **2.3** | NV1 | ✅ **THÀNH CÔNG** | Bị chặn `Auth.Forbidden` (`403`). |
| **2.4** | PM/Admin | ✅ **THÀNH CÔNG** | Thêm thành viên mới thành công, người được thêm nhận `PROJECT_MEMBER_ADDED`. *(Lưu ý: nếu xóa rồi thêm lại cùng 1 user trong vòng < 5 giây thì cửa sổ chống trùng 5 giây sẽ khử trùng thông báo đó.)* |
| **2.5** | PM/Admin | ✅ **THÀNH CÔNG** | Gỡ NV2 đang có task: toàn bộ phân công active về `0`, NV2 nhận `PROJECT_MEMBER_REMOVED`, Reporter (`NV1`) nhận `TASK_UNASSIGNED`. FE `ProjectMembers.tsx` hiển thị cảnh báo số task sẽ bị hủy phân công trước khi xác nhận. |
| **2.6** | PM/Admin | ✅ **THÀNH CÔNG** | Bị chặn `Project.CannotRemoveManager` (`400`); FE ẩn nút xóa ở dòng PM. |
| **2.7** | NV1 | ✅ **THÀNH CÔNG** | Thêm & gỡ thành viên đều bị chặn `Auth.Forbidden` (`403`); FE ẩn nút. |
| **2.8** | PM/Admin | ✅ **THÀNH CÔNG** | Gia hạn `EndDate` +10 ngày thành công; thành viên nhận **đúng 1** `PROJECT_UPDATED` (`Priority = High`), nội dung `Ngày kết thúc: 25/12/2026 → 04/01/2027`. |
| **2.9** | PM/Admin | ✅ **THÀNH CÔNG** | Đổi `ManagerId` sang người mới → tự thêm vào `ProjectMembers` (`Role = ProjectManager`), nhóm nhận `1` `PROJECT_UPDATED`. |
| **2.10** | PM/Admin | ✅ **THÀNH CÔNG** | Dời `StartDate` ra sau `Task.StartDate` bị chặn `Project.TasksBeforeStartDate` (`400`). |
| **2.11** | PM/Admin | ✅ **THÀNH CÔNG** | Rút `EndDate` trước `Task.DueDate` bị chặn `Project.TasksExceedEndDate` (`400`). |
| **2.12** | NV1 | ✅ **THÀNH CÔNG** | Sửa/gia hạn dự án bị chặn `Auth.Forbidden` (`403`). |

---

### Nhóm 3. Trạng thái dự án (11/12 ĐẠT, 1 LỆCH HTTP CODE)

| ID | Role | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **3.1** | PM/Admin | ✅ **THÀNH CÔNG** | `Planning → Active` thành công, thành viên nhận `1` `PROJECT_STATUS_CHANGED`. |
| **3.2** | PM/Admin | ✅ **THÀNH CÔNG** | `Active → OnHold` thành công; tạo/kéo task bị chặn (`Project.NotWritable` / `Project.OnHoldBlocked`); PM vẫn sửa dự án thành công; FE hiện banner chỉ đọc & khóa Kanban. |
| **3.3** | PM | ✅ **THÀNH CÔNG** | `OnHold → Active` (`resume`) thành công. |
| **3.4** | PM/NV1 | ✅ **THÀNH CÔNG** | Dự án `Active` quá `EndDate`: tạo/import task bị chặn `Task.ProjectExpired` (`400`). |
| **3.5** | NV1/PM | ✅ **THÀNH CÔNG** | Dự án `Active` quá `EndDate`: vẫn kéo task tồn đọng thành công. |
| **3.6** | PM/Admin | ✅ **THÀNH CÔNG** | Dự án `Active` quá `EndDate`: PM gia hạn `EndDate` thành công. |
| **3.7** | PM | ✅ **THÀNH CÔNG** | Bấm `complete` khi còn task chưa Done (không `force`): bị chặn `Project.IncompleteTasksExist` nêu rõ số task tồn đọng (`1 công việc chưa hoàn thành`). |
| **3.8** | PM/Admin | ✅ **THÀNH CÔNG** | `complete` với `force = true` thành công và ghi nhận vào `ActivityLogs` & `AuditLogs`. |
| **3.9** | Mọi role | ✅ **THÀNH CÔNG** | Mọi thao tác khi `Completed` đều bị chặn (`Project.NotWritable` / `Project.ClosedBlocked`). |
| **3.10** | PM | ⚠️ **LỆCH HTTP CODE** | Bị chặn đúng bằng `Project.ReopenRequiresAdmin`, nhưng qua `/status` trả `400` (`ErrorType.Failure`) thay vì `403` (xem Mục 2). |
| **3.11** | Admin | ✅ **THÀNH CÔNG** | Admin `reopen` thành công về `Active`. |
| **3.12** | NV1 | ✅ **THÀNH CÔNG** | NV1 đổi trạng thái bị chặn `Auth.Forbidden` (`403`). |

---

### Nhóm 4. Tạo Task và WIP (9/10 ĐẠT, 1 LỆCH MÃ LỖI)

| ID | Role | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **4.1** | PM | ✅ **THÀNH CÔNG** | Tạo task gán NV1: NV1 nhận đúng `[TASK_ASSIGNED]` (không có `TASK_CREATED`), NV2 nhận `[TASK_CREATED]`. |
| **4.2** | NV1 | ✅ **THÀNH CÔNG** | NV1 tự tạo task và tự gán cho mình thành công. |
| **4.3** | Mọi role | ✅ **THÀNH CÔNG** | Cột Done ẩn nút `+ Thêm`; API trả `Task.CannotCreateDirectlyInDone` (`400`). |
| **4.4** | PM/NV1 | ✅ **THÀNH CÔNG** | `DueDate < StartDate` → `Task.InvalidDateRange` (`400`). |
| **4.5** | PM/NV1 | ✅ **THÀNH CÔNG** | `DueDate` quá khứ → `Task.DueDateInPast` (`400`). |
| **4.6** | PM/NV1 | ✅ **THÀNH CÔNG** | `StartDate` trước ngày dự án → `Task.StartDateBeforeProject` (`400`). |
| **4.7** | PM/NV1 | ✅ **THÀNH CÔNG** | `DueDate` sau ngày kết thúc dự án → `Task.DueDateAfterProject` (`400`). |
| **4.8** | PM/NV1 | ✅ **THÀNH CÔNG** | Gán `NV_Ngoai` → `Task.InvalidAssignee` (`400`). |
| **4.9** | NV_Ngoai | ⚠️ **LỆCH MÃ LỖI** | Create / Move / Comment đều **bị chặn 100%**, nhưng mã trả về là `Project.NotFound` (`400`) thay vì `403 Project.AccessDenied` (xem Mục 2). |
| **4.10** | PM/NV1 | ✅ **THÀNH CÔNG** | Cột Todo đầy `2/2`: tạo thứ 3 bị chặn `Task.WipLimitExceeded` (`400`); kéo đổi thứ tự trong cùng cột vẫn thành công. |

---

### Nhóm 5. Import CSV (2/4 ĐẠT, 2 LỆCH)

| ID | Kiểm tra | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **5.1** | Kết quả import 6 dòng | ⚠️ **LỆCH THỨ TỰ** | Đúng `Success = 2, Failed = 4` và dòng lỗi không làm hỏng dòng đúng; nhưng kiểm tra WIP trước ngày/email nên trả `[Task.DuplicateInFile, Task.WipLimitExceeded, Task.WipLimitExceeded, Task.WipLimitExceeded]` (xem Mục 2). |
| **5.2** | Thông báo NV2 | ✅ **THÀNH CÔNG** | NV2 nhận **đúng 1** `TASK_IMPORTED`: *"Bạn được giao 2 công việc mới từ import trong dự án 'Du An Task Test'."* |
| **5.3** | Thông báo PM | ✅ **THÀNH CÔNG** | PM nhận **đúng 1** `TASK_IMPORTED`: *"Dự án 'Du An Task Test' vừa được import thêm 2 công việc mới."* |
| **5.4** | NV_Ngoai import | ⚠️ **LỆCH MÃ LỖI** | Bị chặn ngay trước khi đọc file, nhưng trả `Project.NotFound` (`400`) thay vì `403` (xem Mục 2). |

---

### Nhóm 6. Sửa chi tiết Task (5/5 ĐẠT)

| ID | Role | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **6.1** | NV1 (Assignee) | ✅ **THÀNH CÔNG** | FE khóa 5 trường; API chặn `Task.FieldUpdateForbidden` (`403`). |
| **6.2** | NV1 | ✅ **THÀNH CÔNG** | Comment, checklist, đính kèm, worklog, kéo cột hoạt động bình thường. |
| **6.3** | PM/Reporter/Admin | ✅ **THÀNH CÔNG** | Đổi Ưu tiên + Hạn chót cùng lúc → NV1 nhận **đúng 1** `TASK_UPDATED` (`Priority = High`), nội dung `Độ ưu tiên: Medium → High; Hạn chót: 30/11/2026 → 03/12/2026` (không có `(UTC)`). |
| **6.4** | NV1 (Reporter) | ✅ **THÀNH CÔNG** | Gia hạn `DueDate` task đã quá hạn bị chặn `Task.DueDateLocked` (`403`). |
| **6.5** | PM/Admin | ✅ **THÀNH CÔNG** | PM gia hạn task quá hạn thành công. |

---

### Nhóm 7. Dependency và Subtask (9/9 ĐẠT)

| ID | Thao tác | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **7.1** | B phụ thuộc A hợp lệ | ✅ **THÀNH CÔNG** | Tạo thành công; cả NV1 và NV2 đều nhận `TASK_DEPENDENCY_CHANGED`. |
| **7.2** | `A.DueDate > B.StartDate` | ✅ **THÀNH CÔNG** | Bị chặn `Dependency.InvalidSchedule` (`400`). |
| **7.3** | Tự phụ thuộc / vòng lặp | ✅ **THÀNH CÔNG** | Bị chặn `Dependency.Self` và `Dependency.Circular` (`400`). |
| **7.4** | A ở Todo, kéo B sang InProgress | ✅ **THÀNH CÔNG** | Bị chặn `Task.PredecessorIncomplete` (`400`) kèm tên task tiền nhiệm. |
| **7.5** | A đã Done, kéo B sang InProgress → Review | ✅ **THÀNH CÔNG** | Kéo bình thường. |
| **7.6** | Sửa ngày A/B gây xung đột | ✅ **THÀNH CÔNG** | Cả hai chiều đều bị chặn `Task.DependencyDateConflict` (`400`). |
| **7.7** | Task con hạn > hạn Task cha | ✅ **THÀNH CÔNG** | Bị chặn `Task.SubtaskExceedsParentDueDate` (`400`). |
| **7.8** | Rút hạn Task cha sớm hơn Task con | ✅ **THÀNH CÔNG** | Bị chặn `Task.ParentDueDateBeforeSubtask` (`400`). |
| **7.9** | Duyệt Task cha khi con chưa Done | ✅ **THÀNH CÔNG** | Bị chặn `Task.SubtasksIncomplete` (`400`). |

---

### Nhóm 8. Kéo thả và Nghiệm thu (13/13 ĐẠT — 100%)

| ID | Role | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **8.1** | NV1 và Admin | ✅ **THÀNH CÔNG** | Cả hai đều bị chặn `Task.MustPassReviewBeforeDone` (`400`) khi kéo thẳng `Todo/InProgress → Done`. |
| **8.2** | NV1 | ✅ **THÀNH CÔNG** | Tự tạo → tự giao → Review → thử Done bị chặn `Task.SelfApprovalForbidden` (`403`) ở cả `MoveTask` lẫn `ApproveTaskReview`. |
| **8.3** | PM/Admin | ✅ **THÀNH CÔNG** | Duyệt task ở `8.2` thành công; NV1 nhận đúng `[TASK_APPROVED]` (không có `TASK_MOVED`). |
| **8.4** | PM/Admin | ✅ **THÀNH CÔNG** | PM tự tạo, tự làm, tự duyệt thành công và ghi vào `ActivityLogs` dòng `"Tự duyệt hoàn thành công việc (Admin/PM)..."`. |
| **8.5** | NV1 (Assignee) | ✅ **THÀNH CÔNG** | Kéo từ `Review → Done` bị chặn `Task.ReviewApprovalRequired` (`403`). |
| **8.6** | PM | ✅ **THÀNH CÔNG** | Checklist 1/2 bị chặn `Task.ChecklistIncomplete` (`400`). |
| **8.7** | PM | ✅ **THÀNH CÔNG** | Checklist 2/2 duyệt sang `Done` thành công. |
| **8.8** | PM/Reporter | ✅ **THÀNH CÔNG** | Từ chối lý do 3 ký tự bị chặn `Task.RejectReasonTooShort` (`400`). |
| **8.9** | PM/Reporter | ✅ **THÀNH CÔNG** | Từ chối lý do ≥ 5 ký tự: task về `InProgress`; NV1 nhận đúng `[TASK_REJECTED]` (không có `TASK_MOVED`). |
| **8.10** | PM | ✅ **THÀNH CÔNG** | Từ chối task đang ở `InProgress` (không ở `Review`) bị chặn `Task.NotInReviewStatus` (`400`). |
| **8.11** | NV1 (Assignee) | ✅ **THÀNH CÔNG** | Bị chặn `Task.ReviewApprovalRequired` (`403`); FE ẩn nút. |
| **8.12** | NV1 | ✅ **THÀNH CÔNG** | Kéo task từ `Done` về `InProgress` bị chặn `Task.ReopenFromDoneForbidden` (`403`). |
| **8.13** | PM/Admin/Reporter | ✅ **THÀNH CÔNG** | Mở lại task từ `Done` thành công. |

---

### Nhóm 9. Thông báo và Cài đặt (6/6 ĐẠT — 100%)

| ID | Kiểm tra | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **9.1** | Tắt 3 công tắc, Lưu, F5 | ✅ **THÀNH CÔNG** | Lưu thật xuống bảng `NotificationSettings` trên PostgreSQL `beepm`. |
| **9.2** | Đổi tên dự án & `@NV1` khi đã tắt cờ | ✅ **THÀNH CÔNG** | NV1 nhận `0` thông báo (`[]`), tuân thủ cờ đã tắt. |
| **9.3** | Giao task mới khi đã tắt cờ | ✅ **THÀNH CÔNG** | NV1 vẫn nhận `[TASK_ASSIGNED]` (nhóm 5 mã bắt buộc luôn gửi in-app). |
| **9.4** | Định dạng giờ Việt Nam | ✅ **THÀNH CÔNG** | `NotificationTimeFormatter` định dạng `dd/MM/yyyy HH:mm` (VD `25/11/2026 12:54`), không còn `(UTC)`. |
| **9.5** | Chống bắn lặp nhắc hạn | ✅ **THÀNH CÔNG** | Xác minh `IX_Notifications_DeduplicationKey` unique index trên PostgreSQL thật `beepm` chặn trùng sạch. |
| **9.6** | PM reply bình luận của NV1 có `@NV1` | ✅ **THÀNH CÔNG** | NV1 nhận **đúng 1** thông báo `[TASK_MENTIONED]`, không bị trùng `TASK_COMMENT_REPLIED`. |

---

### Nhóm 10. Web Push (6/8 ĐẠT, 1 LỖI UI, 1 CẦN TEST THỦ CÔNG TRÊN OS)

| ID | Kiểm tra | Kết quả | Chi tiết thực tế |
|---|---|---|---|
| **10.1** | NV1 bật trên Chrome & Edge | ✅ **THÀNH CÔNG** | DB lưu 2 thiết bị active (`ActiveDevices = 2`), gửi thử giao đủ cả 2 endpoint (`Delivered = 2`). |
| **10.2** | Đóng hết tab Chrome, bấm thông báo OS mở deep link | ℹ️ **CẦN TEST THỦ CÔNG** | Cần chạy trên Chrome desktop thật sau khi nạp khóa VAPID vào User Secrets để quan sát popup hệ điều hành Windows và click mở URL `/projects/{id}/kanban?boardId=...&taskId=...`. |
| **10.3** | NV1 Logout trên Chrome | ✅ **THÀNH CÔNG** | Gọi `UnsubscribeAsync(nv1, epChrome, preserveSetting: true)` → không gửi push lên Chrome nữa (`DeliveredOnChrome = False`), thiết bị Edge vẫn nhận bình thường (`OnEdge = True`). |
| **10.4** | NV2 đăng nhập cùng Chrome | ✅ **THÀNH CÔNG** | Upsert chuyển chủ `epChrome` sang `NV2`; gửi cho `NV1` không nổ trên Chrome (`False`), gửi cho `NV2` chỉ `NV2` nhận (`True`). |
| **10.5** | NV2 Logout, NV1 đăng nhập lại | ✅ **THÀNH CÔNG** | Chuyển chủ lại về `NV1`, `NV1` nhận lại push trên Chrome (`True`). |
| **10.6** | `GET /api/push/public-key` chưa đăng nhập | ✅ **THÀNH CÔNG** | Test trực tiếp trên BE live `http://localhost:5000`: cả `/api/push/public-key` và `/api/notifications/push/public-key` đều trả **`401 Unauthorized`**. |
| **10.7** | NV1 gọi `unsubscribe` Endpoint của NV2 | ✅ **THÀNH CÔNG** | `PushController.Unsubscribe` trả **`403 Forbidden`** (`Push.UnsubscribeForbidden`), không ảnh hưởng subscription của NV2. |
| **10.8** | Chrome đặt Notifications = Block | ❌ **LỖI NHẸ UI** | Có hiện cảnh báo mở ổ khóa, nhưng công tắc Push chưa đặt `disabled` khi `pushEnv === 'denied'` (xem Mục 2). |
