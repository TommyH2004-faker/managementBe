# BÁO CÁO TỔNG KẾT TOÀN DIỆN HỆ THỐNG VÀ CÁC HẠNG MỤC CẢI TIẾN CHUẨN DOANH NGHIỆP

---

## PHẦN 1: HỆ THỐNG HIỆN TẠI CÓ GÌ TỪ A - Z?

Hệ thống **Enterprise Task & Project Management** là nền tảng quản trị công việc, dự án và nguồn nhân lực quy mô doanh nghiệp theo kiến trúc Clean Architecture & CQRS kết hợp AI Trợ lý thông minh. Dưới đây là bức tranh toàn cảnh mọi phân hệ đang hoạt động trong hệ thống:

```
                                      KIẾN TRÚC TỔNG THỂ HỆ THỐNG
   
     [ Client Web (React 18 + TS + CoreUI) ]  <========> [ SignalR WebSocket (Real-time) ]
                         │
                         ▼ REST API (JWT + Cookie Anti-CSRF)
 ┌────────────────────────────────────────────────────────────────────────────────────────┐
 │ API & Gateway Layer: Rate Limiting, Audit Pipeline, ProjectAccessBehavior              │
 ├────────────────────────────────────────────────────────────────────────────────────────┤
 │ Application Core (CQRS with MediatR, FluentValidation, Domain Events)                  │
 ├────────────────────────────────────────────────────────────────────────────────────────┤
 │ Infrastructure Layer: EF Core 8 (PostgreSQL), Redis Cache, Outbox Pattern, Gemini LLM  │
 └────────────────────────────────────────────────────────────────────────────────────────┘
```

---

### 1. Phân hệ Xác thực & An ninh danh tính (Identity & Security)
- **Cơ chế xác thực đa lớp**: JWT Access Token ngắn hạn kết hợp Refresh Token lưu trong HttpOnly Cookie và Double Submit Anti-CSRF Cookie chống triệt để XSS và CSRF.
- **Quản lý phiên đa thiết bị (User Session Management)**: Theo dõi địa chỉ IP, User-Agent, thời gian tạo, gia hạn tự động qua Sliding Expiration, thu hồi phiên cá nhân hoặc thu hồi từ xa.
- **Phân quyền kết hợp RBAC & ABAC**: Hệ thống vai trò tĩnh/động kết hợp với bộ phân quyền chi tiết (Permissions Claim) và kiểm tra ngữ cảnh sở hữu dữ liệu (Data Scoping).
- **Bảo vệ chống tấn công (Rate Limiting & Brute Force)**: Áp dụng Rate Limiting phân cấp nghiêm ngặt cho các endpoint nhạy cảm (`auth-strict`, `auth-email`).

---

### 2. Phân hệ Tổ chức & Nhân sự (HRM & Organization)
- **Cơ cấu tổ chức đa cấp**: Quản lý phòng ban (Departments), quản lý phân cấp trực thuộc (`ParentDepartmentId`), chỉ định Trưởng phòng (`ManagerUserId`).
- **Hồ sơ nhân viên (Employee Profiles)**: Quản lý mã nhân viên (`EmployeeCode`), họ tên, chức danh (Positions), cấp bậc (Levels), thông tin liên hệ và trạng thái làm việc.
- **Quản lý chuyển phòng ban & bàn giao**: Hỗ trợ chuyển đổi phòng ban có ghi nhận lịch sử và ràng buộc an toàn vị trí lãnh đạo.

---

### 3. Phân hệ Quản trị Dự án (Enterprise Project Management)
- **Vòng đời dự án**: Thiết lập dự án theo mã định danh (Code), thời gian bắt đầu/kết thúc, ngân sách, chỉ định Quản lý dự án (Project Manager).
- **Thành viên & Vai trò trong dự án (Project Members)**: Phân quyền thành viên tham gia (`Owner`, `Manager`, `Leader`, `Member`, `Viewer`) với quyền hạn phân tầng rõ rệt.
- **Tiến độ thông minh (Weighted Progress)**: Tự động tính toán tiến độ hoàn thành của dự án dựa trên trung bình có trọng số Story Points của các task lá (Leaf Tasks), không phụ thuộc vào cập nhật thủ công.

---

### 4. Phân hệ Quản trị Công việc (Task & Kanban Engine)
- **Bảng Kanban trực quan**: Tùy biến cột trạng thái (`TODO`, `IN_PROGRESS`, `IN_REVIEW`, `DONE`), hỗ trợ kéo thả thẻ công việc cập nhật trạng thái tức thời.
- **Cấu trúc công việc phân cấp**: Hỗ trợ công việc cha - con (`ParentTaskId`), chia nhỏ đầu việc lớn thành các sub-tasks.
- **Checklist công việc**: Thêm checklist và các đầu mục con đánh dấu hoàn thành theo tiến độ phần trăm.
- **Đính kèm tài liệu (Attachments)**: Tải lên, phân loại tệp tin, xem trước trực tiếp ảnh/PDF, tải về an toàn.
- **Trao đổi & Thảo luận (Comments & Mentions)**: Bình luận trao đổi theo thời gian thực tại chi tiết công việc.

---

### 5. Phân hệ Trợ lý Trí tuệ Nhân tạo (Enterprise AI Chat & Zero-Trust RAG)
- **Zero-Trust AI Data Scoping**: Chatbot tích hợp trực tiếp với Gemini 2.5 Flash thông qua semantic tool calling. AI **không bao giờ** nhìn thấy dữ liệu vượt quá quyền hạn của người đang hỏi.
- **Phân tách ngữ cảnh động theo vai trò**:
  - `Admin`: Truy vấn toàn bộ dữ liệu hệ thống, nhân sự, dự án, thống kê tài chính/tiến độ.
  - `Trưởng phòng`: Truy vấn toàn bộ dự án và nhân sự trong phòng ban mình quản lý.
  - `Quản lý dự án`: Truy vấn chi tiết tiến độ, thành viên, task trong các dự án mình phụ trách.
  - `Nhân viên`: Chỉ truy vấn các task được giao hoặc dự án mình tham gia.
- **Smart System Prompt & Filter Injection**: Mọi câu hỏi của người dùng đều đi qua `AIDataScopeResolver` để lọc dữ liệu trực tiếp từ Database trước khi đưa vào ngữ cảnh của AI.

---

### 6. Phân hệ Thời gian thực & Nhật ký kiểm toán (Realtime & Audit Trail)
- **SignalR Real-time Hub**: Phát tín hiệu tức thì khi có thay đổi trạng thái bảng Kanban, bình luận mới, hoặc có người đang cùng xem bảng dự án (`ProjectViewersChanged`).
- **Audit Logging tự động**: Ghi lại chi tiết mọi hành vi sửa, xóa, thu hồi session, thay đổi thành viên với giá trị cũ (OldValues) và giá trị mới (NewValues), IP và User Agent.

---

## PHẦN 2: CHI TIẾT CÁC HẠNG MỤC CẢI TIẾN ĐÃ HOÀN TẤT

Thực hiện đúng theo kế hoạch phê duyệt tại `plan_cai_tien_he_thong_chuan_doanh_nghiep.md` và `plan_xu_ly_qua_han_va_link_ve_du_an.md`, 7 nhóm cải tiến lớn đã được hiện thực hóa trọn vẹn trên toàn bộ mã nguồn:

```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                              DANH MỤC 7 NHÓM CẢI TIẾN                                 │
├────────────────────────────────────────────────────────────────────────────────────────┤
│  Nhóm 1: Triệt để Data Scoping & Bảo mật phiên làm việc (Backend)                      │
│  Nhóm 2: Đồng bộ quyền hạn Trưởng phòng ban (Department Manager Scope)                 │
│  Nhóm 3: Toàn vẹn dữ liệu & Ràng buộc nghiệp vụ (Safe Delete & Member Removal)         │
│  Nhóm 4: Trải nghiệm Toast thông báo đồng nhất & Bản địa hóa tiếng Việt (FE + BE)      │
│  Nhóm 5: Ràng buộc toàn vẹn thời gian Công việc & Dự án (Task Timeframe Bounds)       │
│  Nhóm 6: Xử lý Công việc & Dự án quá hạn chuẩn Enterprise (Jira/Linear Standard)      │
│  Nhóm 7: Nút điều hướng bảo mật "Về bảng Kanban" từ Chi tiết công việc (Task Detail)   │
└────────────────────────────────────────────────────────────────────────────────────────┘
```

### Nhóm 1: Triệt để Data Scoping & Bảo mật phiên làm việc
1. **Bịt lỗ hổng rò rỉ tệp đính kèm (`TaskAttachmentRepository.cs`)**:
   - *Trước khi sửa*: Endpoint `GET /api/v1/task-attachments` query trực tiếp toàn bộ attachments trên toàn hệ thống mà không kiểm tra người gọi có thuộc dự án hay không.
   - *Sau khi sửa*: Bổ sung scoping thông qua `_projectAccessService.ApplyScope(_dbContext.Projects)`. Chỉ những dự án người dùng được phép xem mới được lấy danh sách task và tệp đính kèm tương ứng.
2. **Bổ sung Pipeline Behavior cho các thực thể con (`ProjectAccessBehavior.cs` & `IProjectAccessService.cs`)**:
   - *Trước khi sửa*: Các lệnh thao tác với Attachment, ChecklistItem, Checklist, Comment, Label chỉ truyền `Id` dạng Guid nên pipeline bỏ qua việc kiểm tra quyền truy cập dự án.
   - *Sau khi sửa*: `ProjectAccessBehavior` tự động nhận diện và tra cứu ngược về `ProjectId` (thông qua `GetAttachmentProjectIdAsync`, `GetCommentProjectIdAsync`, `GetChecklistProjectIdAsync`, `GetChecklistItemProjectIdAsync`, `GetLabelProjectIdAsync`) và thực thi kiểm tra `CanWriteAsync` / `CanAccessAsync`.
3. **Phân quyền Quản lý phiên làm việc (`UserSessionRepository.cs` & Session Handlers)**:
   - `GetSessionManagementQueryHandler.cs`: Nhân viên bình thường chỉ xem được danh sách phiên và thống kê phiên của **chính mình**. Chỉ có `Admin` mới được xem toàn bộ phiên của người dùng khác trong hệ thống.
   - `RevokeSessionCommandHandler.cs`: Ngăn chặn việc nhân viên gọi API thu hồi phiên của tài khoản khác (trả về lỗi `CommonErrors.Forbidden`).
   - `RevokeAllUserSessionsCommandHandler.cs`: Nhân viên chỉ có thể thu hồi toàn bộ phiên của bản thân; Admin có thể thu hồi phiên của bất kỳ ai.
   - `RevokeAllSessionsCommandHandler.cs`: Khóa chặt, chỉ duy nhất `Admin` mới có quyền thu hồi tất cả phiên trên toàn hệ thống.

---

### Nhóm 2: Đồng bộ quyền hạn Trưởng phòng ban (Department Manager Scoping)
- *Trước khi sửa*: Trong khi bộ phân quyền AI (`AIDataScopeResolver`) cho phép Trưởng phòng truy cập dự án thuộc phòng ban mình quản lý, thì tầng dữ liệu Backend cơ sở (`ProjectAccessService.ApplyScope`) chỉ kiểm tra xem người dùng có phải là Quản lý dự án (`p.ManagerId == userId`) hoặc Thành viên dự án (`p.Members.Any(...)`) hay không. Dẫn đến việc Trưởng phòng không xem được các dự án thuộc phòng mình nếu chưa được add thủ công vào bảng thành viên.
- *Sau khi sửa*: Cập nhật `ProjectAccessService.ApplyScope`:
  ```csharp
  // Trưởng phòng ban quản lý phòng ban sở hữu dự án có toàn quyền xem các dự án này
  var managedDepartmentIds = await _db.Departments
      .Where(d => d.ManagerUserId == userId)
      .Select(d => d.Id)
      .ToListAsync(cancellationToken);

  query = query.Where(p => 
      p.ManagerId == userId || 
      p.Members.Any(m => m.EmployeeId == userId && m.IsActive) ||
      (p.DepartmentId.HasValue && managedDepartmentIds.Contains(p.DepartmentId.Value)));
  ```

---

### Nhóm 3: Toàn vẹn dữ liệu & Ràng buộc nghiệp vụ xoá/gỡ thành viên
1. **Chặn xóa nhân viên khi đang giữ trọng trách (`DeleteEmployeeCommandHandler.cs`)**:
   - Kiểm tra thông qua `_departmentRepository.CountAsync(d => d.ManagerUserId == employee.UserId)`: Nếu nhân viên đang là Trưởng phòng, từ chối xóa và thông báo: *"Không thể xóa nhân viên đang là trưởng phòng. Vui lòng bàn giao vị trí quản lý phòng ban trước."*
   - Kiểm tra thông qua `_projectRepository.HasProjectsManagedByUserAsync(employee.UserId)`: Nếu nhân viên đang là Quản lý dự án, từ chối xóa và thông báo: *"Không thể xóa nhân viên đang là quản lý dự án. Vui lòng bàn giao dự án trước."*
2. **Tự động thu hồi Task khi xóa thành viên khỏi dự án (`RemoveProjectMemberCommandHandler.cs`)**:
   - Khi xóa một thành viên khỏi dự án (`ProjectMember.Remove()`), hệ thống tự động tìm tất cả các `TaskAssignment` đang hoạt động (`IsActive == true`) của nhân viên đó trong dự án và thực hiện `assignment.Remove()` để đưa về trạng thái hủy phân công, tránh trường hợp thành viên đã bị gỡ khỏi dự án nhưng vẫn xuất hiện trong danh sách người làm task.

---

### Nhóm 4: Chuẩn hóa Toast thông báo & Bản địa hóa tiếng Việt
1. **Thống nhất vị trí và cơ chế hiển thị Toast (Frontend)**:
   - `D:\FeManagement\src\hooks\useNotificationConnection.ts`: Đã xóa ghi đè `position: 'top-right'`, giúp thông báo SignalR hiển thị đồng bộ tại vị trí tiêu chuẩn trung tâm dưới màn hình (`bottom-center`) theo cấu hình gốc của ứng dụng tại `App.tsx`.
   - `D:\FeManagement\src\views\pages\ProfilePage\ProfilePage.tsx`: Loại bỏ hoàn toàn việc quản lý state nội bộ và component `<CToaster>`/`<CToast>` của CoreUI; chuyển sang sử dụng trực tiếp `toast.success` và `toast.error` từ thư viện trung tâm `react-hot-toast`.
   - `D:\FeManagement\src\views\TaskDetail\components\AttachmentSection.tsx`: Thay thế component `<CToaster placement="top-end">` bằng `toast` của `react-hot-toast`.
   - `D:\FeManagement\src\views\projects\Projects.tsx`: Thay thế toàn bộ cụm `setActionMessage` + `<ToastAlert type="success" />` (vốn hiển thị sai màu thông báo lỗi thành màu xanh thành công) thành các lệnh gọi `toast.success(...)` và `toast.error(...)` tường minh.
2. **Bản địa hóa thông điệp phản hồi API (Backend)**:
   - `EnterpriseTaskManagement.API/Controllers/ApiController.cs`: Đổi phản hồi mặc định từ `"Success"` sang `"Thao tác thành công"`, hỗ trợ truyền thông điệp tiếng Việt tùy biến.
   - `EnterpriseTaskManagement.API/Controllers/Authentication/AuthController.cs`: Chuẩn hóa các thông báo thành công: `"Đăng nhập thành công."`, `"Đăng xuất thành công."`, `"Đã đăng xuất khỏi tất cả thiết bị thành công."`.

---

### Nhóm 5: Ràng buộc toàn vẹn thời gian Công việc & Dự án (Task Timeframe Bounds)
1. **Ràng buộc thời gian Task nằm trọn trong Dự án**:
   - Nghiêm cấm tình trạng ngày bắt đầu hoặc hạn chót của công việc nằm ngoài phạm vi hoạt động của dự án (`Project.StartDate <= Task.StartDate <= Task.DueDate <= Project.EndDate`).
   - `CreateTaskCommandHandler.cs`:
     - Chặn tạo task mới nếu dự án đã quá hạn kết thúc (`project.EndDate < now`).
     - Chặn `request.StartDate < project.StartDate`: *"Ngày bắt đầu công việc ({startDate}) không được sớm hơn ngày bắt đầu của dự án ({projectStartDate})."*
     - Chặn `request.DueDate > project.EndDate`: *"Hạn chót công việc ({dueDate}) không được vượt quá ngày kết thúc của dự án ({projectEndDate}). Công việc không thể kéo dài hơn dự án."*
   - `UpdateTaskCommandHandle.cs`: Bổ sung nạp `IProjectRepository` và áp dụng kiểm tra nghiêm ngặt tương tự khi chỉnh sửa thời gian công việc.
2. **Chặn rút ngắn ngày kết thúc của Dự án khi còn Task vượt khung thời gian**:
   - `UpdateProjectCommandHandler.cs` kết hợp phương thức mới `ITaskItemRepository.CountTasksExceedingEndDateAsync`:
     - Nếu Quản lý dự án cập nhật rút ngắn `EndDate`, hệ thống tự động kiểm tra tất cả các task chưa hoàn thành (`Status != Done`).
     - Nếu tồn tại bất kỳ task nào có `DueDate > newEndDate`, từ chối cập nhật dự án và báo lỗi rõ ràng: *"Không thể rút ngắn ngày kết thúc dự án về {newEndDate}. Hiện còn {count} công việc chưa hoàn thành có hạn chót sau thời điểm này. Vui lòng điều chỉnh hạn chót các công việc trước."*
3. **Chốt chặn giao diện người dùng (Frontend Constraints)**:
   - `CreateTaskModal.tsx` & `TaskDetailModal.tsx`: Truyền thông tin `projectStartDate` và `projectEndDate` vào thuộc tính `min` / `max` của thẻ HTML `<input type="date">`, đồng thời kiểm tra xác thực trước khi gửi request lên máy chủ, ngăn chặn thao tác nhập liệu sai ngay từ phía người dùng.

---

### Nhóm 6: Xử lý Công việc & Dự án quá hạn chuẩn Enterprise (Jira/Linear Standard)
1. **Mô hình trạng thái quá hạn tự tính (Computed Properties)**:
   - `TaskItem.cs`:
     - `IsOverdue`: Tự động tính `true` khi `Status != Done` và `DueDate.HasValue && DueDate.Value < DateTime.UtcNow`.
     - `DaysOverdue`: Trả về số ngày quá hạn thực tế tính đến thời điểm hiện tại.
     - `IsCompletedLate`: Đánh dấu `true` khi công việc đã `Done` nhưng `CompletedAt > DueDate`.
     - `DaysLate`: Trả về số ngày hoàn thành trễ hạn để phục vụ đánh giá KPI nhân sự.
   - `Project.cs`:
     - `IsOverdue`: Đánh dấu `true` khi `Status == Active`, tiến độ (`Progress < 100`) và `EndDate.HasValue && EndDate.Value < DateTime.UtcNow`.
2. **Sửa lỗi nghiêm trọng & Chuẩn hóa dịch vụ nền thông báo quá hạn (`DeadlineNotificationService.cs`)**:
   - **Sửa bug ngầm tra cứu Quản lý dự án**: Trước đây dịch vụ gọi `_context.EmployeeProfiles.Where(x => x.Id == project.ManagerId)` - luôn trả về rỗng vì `project.ManagerId` thực chất lưu `User.Id` (Guid), khiến hệ thống không bao giờ gửi được thông báo quá hạn cho Quản lý dự án. Đã sửa trực tiếp thành `managerUserId = project.ManagerId`.
   - **Xóa bỏ cơ chế tự động chuyển dự án sang Hoàn thành**: Trước đây hàm `CompleteExpiredProjectsAsync` tự động ép dự án hết hạn sang `Completed`, điều này sai lệch chuẩn quản trị doanh nghiệp (dự án chưa hoàn thành không thể coi là xong). Đã thay thế hoàn toàn bằng `ProcessOverdueProjectsAsync`: Giữ nguyên trạng thái `Active`, tự động gửi thông báo cảnh báo quá hạn `PROJECT_OVERDUE` định kỳ mỗi ngày 1 lần cho Quản lý dự án (kèm khóa deduplication key chống spam).
3. **Cơ chế Khóa sửa hạn chót (Soft-lock Overdue Task Due Date)**:
   - Tại `UpdateTaskCommandHandle.cs`: Nếu công việc đã rơi vào trạng thái quá hạn (`task.IsOverdue`), thành viên thực hiện (Assignee / Member) **bị khóa quyền tự ý thay đổi hạn chót** để lùi ngày.
   - Chỉ duy nhất Quản lý dự án (`project.ManagerId == userId`) hoặc `Admin` mới có quyền gia hạn (`Task.DueDateLocked`).
4. **Hiển thị trực quan trên giao diện người dùng**:
   - **Thẻ Kanban (`KanbanTaskCard.tsx`)**: Đổi màu hạn chót sang chữ đỏ in đậm kèm biểu tượng cảnh báo `cilWarning` khi task bị quá hạn.
   - **Danh sách công việc (`TaskListPage.tsx`)**: Bổ sung badge đỏ `Quá hạn X ngày` ngay tại cột Hạn chót.
   - **Chi tiết công việc (`TaskDetailModal.tsx`)**:
     - Hiển thị badge đỏ `Quá hạn X ngày` nếu đang trễ hạn.
     - Hiển thị badge vàng `Hoàn thành trễ X ngày` nếu đã xong nhưng vượt deadline.
     - Đổi màu đỏ cảnh báo tại trường thông tin ngày hạn chót.
   - **Quản lý dự án (`ProjectCard.tsx`, `ProjectList.tsx`, `ProjectDetailHeader.tsx`)**: Hiển thị badge đỏ `Quá hạn` khi dự án đã quá hạn kết thúc mà chưa đạt 100% tiến độ.

---

### Nhóm 7: Nút điều hướng bảo mật "Về bảng Kanban" từ Chi tiết công việc (Task Detail)
1. **Kiểm tra phân quyền dự án phía máy chủ (`GetTaskDetailQueryHandler.cs`)**:
   - Bổ sung `IProjectAccessService` vào handler truy vấn chi tiết công việc.
   - Gọi `_projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken)` để xác thực chính xác người dùng hiện tại có thuộc dự án (là Quản lý, Thành viên, hoặc Trưởng phòng sở hữu) hay không.
   - Trả về cờ `CanAccessProject: boolean` trong `TaskDetailResponse` (đồng bộ với kiểu `src/types/task.ts`).
2. **Điều hướng an toàn chống lỗi 403 Forbidden (`TaskDetailModal.tsx`)**:
   - Tại tiêu đề modal, hiển thị tên dự án kèm biểu tượng thư mục (`cilFolder`).
   - **Nếu `canAccessProject === true`**: Hiển thị nút bấm nổi bật **`Về bảng Kanban`**. Khi người dùng click, modal sẽ tự động đóng và điều hướng mượt mà đến URL bảng Kanban của dự án (`/projects/${task.projectId}/kanban`).
   - **Nếu `canAccessProject === false`**: Tự động ẩn nút điều hướng và hiển thị badge thông báo trung lập `"Chỉ xem công việc"`.
   - **Ý nghĩa thực tế**: Ngăn chặn triệt để trường hợp người dùng nhận thông báo giao việc qua chuông thông báo (Notification) mở chi tiết task rồi bấm link về dự án mà mình không có quyền xem, tránh phát sinh lỗi trắng trang hoặc mã lỗi `403 Forbidden`.

---

## PHẦN 3: KẾT QUẢ KIỂM THỬ VÀ BIÊN DỊCH

- **Backend Solution (`EnterpriseTaskManagement.API`)**:
  - Biên dịch: `dotnet build EnterpriseTaskManagement.API`
  - Kết quả: **Thành công (0 Errors, 0 Warnings)**. Toàn bộ các interface, repository, handler, logic tính toán thời gian và pipeline behavior khớp 100%.
- **Frontend Application (`D:\FeManagement`)**:
  - Biên dịch: `npm run build` (Vite 8.1.5 + Rolldown)
  - Kết quả: **Thành công (3387 modules transformed, build hoàn tất trong 4.69s)**. 100% Typescript và JSX hợp lệ, không phát sinh lỗi biên dịch.

---

## PHẦN 4: BẢNG ĐỐI CHIẾU TRƯỚC VÀ SAU CẢI TIẾN

| STT | Vấn đề / Tính năng | Trước khi sửa | Sau khi cải tiến |
| :--- | :--- | :--- | :--- |
| **1** | **Tra cứu tệp đính kèm Task** | Bất kỳ ai cũng xem được toàn bộ attachments của tất cả dự án qua API. | Chỉ xem được đính kèm của các Task trong dự án mình có quyền tham gia. |
| **2** | **Bảo vệ quyền sửa/xóa tệp, comment** | Chỉ kiểm tra `Id`, bỏ sót kiểm tra phân quyền dự án trên pipeline. | Pipeline tự truy vấn ra `ProjectId` tương ứng và thực thi kiểm tra bảo mật nghiêm ngặt. |
| **3** | **Quản lý phiên đăng nhập** | Người dùng thường có thể thấy danh sách và thu hồi phiên của người khác. | Phân quyền triệt để: User thường chỉ quản lý phiên cá nhân, Admin quản lý toàn hệ thống. |
| **4** | **Quyền hạn Trưởng phòng** | Trưởng phòng bị chặn xem dự án thuộc phòng ban mình nếu chưa được thêm vào làm member. | Trưởng phòng tự động có quyền xem và giám sát toàn bộ dự án thuộc quyền quản lý của phòng. |
| **5** | **Ràng buộc khi xóa nhân sự** | Xóa trực tiếp dẫn đến lỗi Database Crash 500 do vướng Foreign Key hoặc mồ côi dự án. | Kiểm tra an toàn: Yêu cầu bàn giao chức vụ Trưởng phòng và Quản lý dự án trước khi xóa. |
| **6** | **Ràng buộc khi gỡ thành viên dự án** | Thành viên bị xóa khỏi dự án vẫn còn giữ nguyên việc phân công làm Task. | Tự động hủy phân công (`Remove()`) toàn bộ Task trong dự án đó cho thành viên bị gỡ. |
| **7** | **Đồng nhất thông báo Toast (FE)** | Toast nhảy lộn xộn ở góc trên bên phải (`top-right`), góc trên bên phải lệch (`top-end`) và dưới màn hình; lỗi bị hiển thị màu xanh thành công. | Đồng nhất 100% vị trí hiển thị chuẩn (`bottom-center`) qua `react-hot-toast`, hiển thị đúng màu trạng thái xanh/đỏ. |
| **8** | **Ngôn ngữ phản hồi hệ thống** | Các thông báo hệ thống và API trả về lẫn lộn tiếng Anh `"Success"`, `"Logged out successfully"`. | Đồng bộ tiếng Việt chuẩn mực, thân thiện với người dùng doanh nghiệp Việt Nam. |
| **9** | **Khung thời gian Công việc vs Dự án** | Task có thể tạo với thời gian bắt đầu trước dự án hoặc hạn chót kéo dài vượt xa ngày kết thúc của dự án. | Chặn tuyệt đối từ BE đến FE: `Project.StartDate <= Task.StartDate <= Task.DueDate <= Project.EndDate`. Chặn tạo task trong dự án đã quá hạn. |
| **10** | **Rút ngắn hạn chót Dự án** | Cho phép rút ngắn ngày kết thúc dự án tùy tiện dù bên trong còn hàng loạt task có hạn chót dài hơn. | Chặn rút ngắn nếu còn task chưa hoàn thành có `DueDate > newEndDate`, yêu cầu điều chỉnh task trước. |
| **11** | **Xử lý Dự án quá hạn** | Tự động chuyển dự án hết hạn sang `Completed` (sai bản chất quản trị); service thông báo bị lỗi bug không gửi được cho PM. | Sửa dứt điểm bug gửi thông báo; giữ nguyên trạng thái `Active`, gắn cờ `IsOverdue` và gửi cảnh báo định kỳ 1 ngày/lần. |
| **12** | **Xử lý Task quá hạn** | Không có trạng thái quá hạn rõ ràng, thành viên tự ý dời hạn chót để né phạt. | Hiển thị badge đỏ `Quá hạn X ngày`, badge vàng `Hoàn thành trễ X ngày`. Khóa sửa hạn chót (Soft-lock) chỉ PM/Admin mới được gia hạn. |
| **13** | **Cảnh báo trực quan quá hạn (UI)** | Không phân biệt task đúng hạn hay quá hạn trên Kanban và danh sách. | Nổi bật màu đỏ + biểu tượng cảnh báo `cilWarning` trên Kanban, Task List, Project List và Detail Modal. |
| **14** | **Điều hướng từ Chi tiết Task về Dự án** | Không có nút về Kanban từ modal task; nếu người không thuộc dự án click link dễ gặp lỗi 403 Forbidden. | Bổ sung nút **`Về bảng Kanban`** (`/projects/:id/kanban`) kèm chốt chặn `canAccessProject`: Người không có quyền xem dự án sẽ thấy badge `"Chỉ xem công việc"`, không bị lỗi 403. |
