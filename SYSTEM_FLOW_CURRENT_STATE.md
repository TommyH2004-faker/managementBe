# TÀI LIỆU PHÂN TÍCH HIỆN TRẠNG TOÀN BỘ LUỒNG HỆ THỐNG
**Hệ thống:** Enterprise Task Management (.NET 8 Clean Architecture + React TypeScript)  
**Tài liệu lập bởi:** Kỹ sư Phân tích Hệ thống (System Analyst)  
**Ngày trích xuất hiện trạng:** 24/11/2026  
**Phương pháp phân tích:** Đọc và đối soát trực tiếp 100% mã nguồn thực tế (Backend & Frontend), không suy đoán, không dựa trên thiết kế lý tưởng.

---

## QUY ƯỚC PHÂN LOẠI CƠ CHẾ RÀNG BUỘC
Mọi quy tắc nghiệp vụ trong tài liệu này được gắn nhãn theo 3 cấp độ thực thi thực tế:
- **(A) Backend thực sự chặn/kiểm tra:** Nghiệp vụ được kiểm tra và chặn cứng tại Controller/Command/Entity trong Backend .NET 8 (ném ngoại lệ hoặc trả `Result.Failure`).
- **(B) Chỉ Frontend ẩn/khóa (Backend không chặn):** Backend không có mã kiểm tra, nếu gửi trực tiếp qua Postman/curl thì thao tác vẫn thực hiện thành công. Frontend chỉ ẩn nút hoặc khóa giao diện.
- **(C) Chỉ có trong tài liệu/comment/entity (Code không thực thi / Dead Code):** Trường dữ liệu, sự kiện hoặc dịch vụ đã định nghĩa/đăng ký DI nhưng luồng chạy thực tế không hề gọi tới hoặc không có logic kiểm tra.

---

## MỤC LỤC
1. [PHẦN 1. DỰ ÁN (PROJECT)](#phần-1-dự-án-project)
   - 1.1. Bảng cấu trúc dữ liệu `Project` & `ProjectMember`
   - 1.2. Enum trạng thái dự án và quy tắc ràng buộc thao tác
   - 1.3. Ma trận chuyển trạng thái dự án (State Transition Matrix)
   - 1.4. Luồng khởi tạo dự án (`CreateProject`)
   - 1.5. Cơ chế xử lý `ManagerId` & Người tạo dự án
   - 1.6. Luồng cập nhật, gia hạn và xóa dự án (`UpdateProject`, `Extend`, `Delete`)
   - 1.7. Luồng thêm và gỡ thành viên dự án (`AddMember`, `RemoveMember`)
2. [PHẦN 2. KANBAN](#phần-2-kanban)
   - 2.1. Cấu trúc dữ liệu `KanbanBoard` & `KanbanColumn`
   - 2.2. Hiện trạng tạo, sửa, xóa cột tùy chỉnh
   - 2.3. Mối quan hệ giữa `TaskItem.Status` và `TaskItem.ColumnId`
3. [PHẦN 3. TASK](#phần-3-task)
   - 3.1. Cấu trúc dữ liệu `TaskItem` và các bảng phụ thuộc
   - 3.2. Luồng tạo công việc (`CreateTask`)
   - 3.3. Luồng Import hàng loạt (`BulkImportTasks`) so với `CreateTask`
   - 3.4. Luồng cập nhật công việc (`UpdateTask`) & Ràng buộc ngày tháng
   - 3.5. Luồng phân công công việc (`AssignTask`) & Ràng buộc thành viên
   - 3.6. Công việc con (Subtask / Parent Task)
   - 3.7. Phụ thuộc công việc (Task Dependency)
   - 3.8. Luồng kéo thả công việc (`MoveTask`) & Điều kiện chặn
   - 3.9. Luồng nghiệm thu & Phê duyệt (`Approve` / `RejectTaskReview`)
   - 3.10. Cơ chế cảnh báo công việc quá hạn & Job chạy nền
4. [PHẦN 4. THÔNG BÁO (NOTIFICATION)](#phần-4-thông-báo-notification)
   - 4.1. Cấu trúc dữ liệu thông báo & Bảng phân phối
   - 4.2. Ma trận toàn bộ sự kiện thông báo trong hệ thống
   - 4.3. Các sự kiện mồ côi (Orphaned) & Thao tác nghiệp vụ không bắn thông báo
   - 4.4. Thuật toán phân giải người nhận (Recipient Resolution)
   - 4.5. Cơ chế khử trùng & Xử lý sự kiện kép
   - 4.6. Kênh phân phối, Push Notification & Tính toàn vẹn giao dịch
5. [PHẦN 5. PHÂN QUYỀN THỰC TẾ (RBAC & RESOURCE-BASED)](#phần-5-phân-quyền-thực-tế-rbac--resource-based)
   - 5.1. Ma trận phân quyền hành động theo vai trò hệ thống & vai trò tài nguyên
   - 5.2. Danh mục Permission Code và vị trí kiểm tra thực tế
6. [PHẦN 6. ĐIỂM BẤT NHẤT, LỖ HỔNG & MÂU THUẪN NGHIỆP VỤ](#phần-6-điểm-bất-nhất-lỗ-hổng--mâu-thuẫn-nghiệp-vụ)
7. [PHẦN 7. SƠ ĐỒ LUỒNG HỆ THỐNG (MERMAID)](#phần-7-sơ-đồ-luồng-hệ-thống-mermaid)
8. [PHỤ LỤC A: DANH MỤC FILE ĐÃ ĐỐI SOÁT & TRÍCH DẪN](#phụ-lục-a-danh-mục-file-đã-đối-soát--trích-dẫn)
9. [PHỤ LỤC B: BẢNG ĐỐI SOÁT CÁC MỤC KHÔNG CÓ TRONG CODE / CHƯA XÁC NHẬN](#phụ-lục-b-bảng-đối-soát-các-mục-không-có-trong-code--chưa-xác-nhận)

---

# PHẦN 1. DỰ ÁN (PROJECT)

## 1.1. Bảng cấu trúc dữ liệu `Project` & `ProjectMember`

### Bảng 1.1.1: Thực thể `Project`
Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs` (Dòng 1–292). Kế thừa `BaseEntity`.

| Tên trường | Kiểu dữ liệu | Bắt buộc / Nullable | Giá trị mặc định | Ý nghĩa & Quy tắc trong Code |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `Guid` | Bắt buộc | `Guid.NewGuid()` | Khóa chính định danh dự án. |
| `Name` | `string` | Bắt buộc | Không | Tên dự án. Tối đa 200 ký tự. Không được để trống (`ProjectErrors.NameRequired`). |
| `Code` | `string` | Bắt buộc | Không | Mã dự án viết tắt (viết hoa). Regex: `^[A-Z0-9_-]{2,20}$`. Kiểm tra tính duy nhất qua `IProjectRepository.IsCodeUniqueAsync`. |
| `Description` | `string?` | Nullable | `null` | Mô tả chi tiết dự án. Tối đa 2000 ký tự. |
| `Status` | `ProjectStatus` (Enum) | Bắt buộc | `ProjectStatus.Planning` (0) | Trạng thái vòng đời dự án. Khởi tạo mặc định luôn là `Planning`. |
| `Priority` | `ProjectPriority` (Enum) | Bắt buộc | `ProjectPriority.Medium` (2) | Mức độ ưu tiên (`Low`=1, `Medium`=2, `High`=3, `Urgent`=4). |
| `StartDate` | `DateTime?` | Nullable | `null` | Ngày bắt đầu dự kiến. |
| `EndDate` | `DateTime?` | Nullable | `null` | Ngày kết thúc dự kiến / Hạn chót của dự án. Nếu có cả StartDate và EndDate, bắt buộc `StartDate <= EndDate`. |
| `ManagerId` | `Guid` | Bắt buộc | `Guid.Empty` nếu chưa gán | ID của User giữ vai trò Quản lý dự án (Project Manager - PM). Không được là `Guid.Empty`. |
| `Budget` | `decimal?` | Nullable | `null` | Ngân sách dự án. Nếu có giá trị, bắt buộc `>= 0`. |
| `Currency` | `string` | Bắt buộc | `"VND"` | Loại tiền tệ của ngân sách. Mặc định là `"VND"`. |
| `IsArchived` | `bool` | Bắt buộc | `false` | Cờ đánh dấu dự án đã lưu trữ. |
| `ArchivedAt` | `DateTime?` | Nullable | `null` | Thời điểm lưu trữ dự án. |
| `ArchivedBy` | `Guid?` | Nullable | `null` | User thực hiện lưu trữ dự án. |
| `DepartmentId` | `Guid?` | Nullable | `null` | Phòng ban sở hữu dự án (nếu có). |
| `CreatedAt` | `DateTime` | Bắt buộc | `DateTime.UtcNow` | Thời điểm tạo bản ghi. |
| `CreatedBy` | `Guid` | Bắt buộc | `Guid.Empty` | User ID người tạo dự án. |
| `UpdatedAt` | `DateTime?` | Nullable | `null` | Thời điểm cập nhật cuối cùng. |
| `UpdatedBy` | `Guid?` | Nullable | `null` | User ID người cập nhật cuối cùng. |
| `IsDeleted` | `bool` | Bắt buộc | `false` | Cờ xóa mềm (Soft delete). |
| `DeletedAt` | `DateTime?` | Nullable | `null` | Thời điểm xóa mềm. |
| `DeletedBy` | `Guid?` | Nullable | `null` | User ID người xóa mềm. |

### Bảng 1.1.2: Thực thể `ProjectMember`
Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/ProjectMember.cs` (Dòng 1–85).

| Tên trường | Kiểu dữ liệu | Bắt buộc / Nullable | Giá trị mặc định | Ý nghĩa & Dẫn chứng ghi chú thực tế |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `Guid` | Bắt buộc | `Guid.NewGuid()` | Khóa chính thành viên dự án. |
| `ProjectId` | `Guid` | Bắt buộc | Không | Khóa ngoại trỏ đến `Project.Id`. |
| `EmployeeId` | `Guid` | Bắt buộc | Không | **Thực tế lưu `User.Id` của nhân viên!** Ghi chú tại dòng 31: *"User.Id của nhân viên. Tên EmployeeId được giữ lại để tránh thay đổi contract/database hiện tại. EmployeeId thực tế tham chiếu đến User.Id."* |
| `Role` | `ProjectMemberRole` (Enum) | Bắt buộc | `Member` (0) | Vai trò trong dự án (`Member`=0, `ProjectManager`=1, `Viewer`=2, `TechLead`=3, `QualityAssurance`=4). |
| `JoinedDate` | `DateTime` | Bắt buộc | `DateTime.UtcNow` | Thời điểm gia nhập dự án. |
| `IsActive` | `bool` | Bắt buộc | `true` | Đánh dấu thành viên đang hoạt động trong dự án hay đã bị vô hiệu/gỡ bỏ. |

---

## 1.2. Enum trạng thái dự án và quy tắc ràng buộc thao tác

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectStatus.cs`:
- `Planning = 0`: Lập kế hoạch.
- `Active = 1`: Đang hoạt động.
- `OnHold = 2`: Tạm dừng.
- `Completed = 3`: Hoàn thành.
- `Cancelled = 4`: Đã hủy.

### Bảng ma trận thao tác theo trạng thái dự án thực tế

| Thao tác | `Planning` (0) | `Active` (1) | `OnHold` (2) | `Completed` (3) | `Cancelled` (4) | Cơ chế kiểm tra thực tế trong code |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Tạo task (`CreateTask`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend KHÔNG kiểm tra `Project.Status`!** Dẫn chứng: `CreateTaskCommandHandler.cs` dòng 134 chỉ kiểm tra: `if (project.EndDate.HasValue && project.EndDate.Value < DateTime.UtcNow) return Failure(PROJECT_DEADLINE_EXPIRED);`. Không hề có dòng kiểm tra `project.Status`. <br>**(B)** Frontend: `KanbanBoard.tsx` (dòng 80–82, 313, 363) khóa nút tạo task dựa trên cờ `isProjectExpired` tính theo `endDate < Date.now()`. |
| **Sửa task (`UpdateTask`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend KHÔNG kiểm tra `Project.Status`!** Dẫn chứng: `UpdateTaskCommandHandler.cs` (dòng 70–95) chỉ kiểm tra quyền sở hữu task và `project.EndDate`. <br>**(B)** Frontend khóa theo `isProjectExpired`. |
| **Kéo thả task (`MoveTask`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend KHÔNG kiểm tra cả `Project.Status` LẪN `Project.EndDate`!** Dẫn chứng: `MoveTaskCommandHandler.cs` (dòng 1–150) không kiểm tra trạng thái hay hạn chót dự án. Ngay cả khi dự án đã `Completed`, `Cancelled` hay quá hạn từ nhiều tháng trước, gọi API `MoveTask` vẫn cập nhật cột bình thường! |
| **Import hàng loạt (`BulkImportTasks`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend KHÔNG kiểm tra `Project.Status`!** Dẫn chứng: `BulkImportTasksCommandHandler.cs` dòng 69 chỉ kiểm tra `project.EndDate.HasValue && project.EndDate.Value < DateTime.UtcNow`. |
| **Thêm thành viên (`AddMember`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend KHÔNG kiểm tra `Project.Status`!** Dẫn chứng: `AddProjectMemberCommandHandler.cs` dòng 55 chỉ kiểm tra dự án tồn tại và user chưa là thành viên. |
| **Gia hạn / Đổi ngày (`UpdateProject`)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **(A) Backend kiểm tra quyền PM/Admin.** Dẫn chứng: `UpdateProjectCommandHandler.cs` dòng 50–65 không cấm sửa dự án ở trạng thái Completed/Cancelled, chỉ kiểm tra `isManager || isAdmin` và số lượng task vượt quá `EndDate` mới. |

> [!IMPORTANT]
> **KẾT LUẬN NGHIỆP VỤ 1:** Backend hoàn toàn **KHÔNG RÀNG BUỘC THAO TÁC TASK THEO `Project.Status`**. Bất kỳ lệnh tạo task, sửa task, import task nào ở Backend chỉ nhìn vào `project.EndDate < DateTime.UtcNow`. Riêng lệnh kéo thả task (`MoveTask`) thậm chí **bỏ qua cả `EndDate` lẫn `Status`**. Việc ngăn chặn người dùng thao tác khi dự án đóng/hoàn thành hoàn toàn là **(B) Chỉ Frontend ẩn/khóa**.

---

## 1.3. Ma trận chuyển trạng thái dự án (State Transition Matrix)

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs` (Dòng 40–115)
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs` (Dòng 195–255)

### Bảng ma trận chuyển đổi trạng thái

| Trạng thái nguồn | Trạng thái đích | Tên Action (API Request) | Điều kiện kiểm tra trong Code | Ai được đổi | Có kiểm tra task chưa xong không? |
| :--- | :--- | :--- | :--- | :--- | :---: |
| `Planning` (0) | `Active` (1) | `start` | `project.Start()` (`Project.cs` L196): Đổi `Status = Active`. | PM hoặc Admin | **KHÔNG** |
| `Active` (1) | `OnHold` (2) | `onhold` | `project.Hold(reason)` (`Project.cs` L206): Đổi `Status = OnHold`. Yêu cầu lý do không rỗng. | PM hoặc Admin | **KHÔNG** |
| `OnHold` (2) | `Active` (1) | `resume` | `project.Resume()` (`Project.cs` L217): Đổi `Status = Active`. | PM hoặc Admin | **KHÔNG** |
| `Active` (1) hoặc `OnHold` (2) | `Completed` (3) | `complete` | `project.Complete()` (`Project.cs` L227): Đổi `Status = Completed`. | PM hoặc Admin | **KHÔNG KIỂM TRA TASK! (A)** Code không hề truy vấn task repository. Cho phép hoàn thành dự án ngay cả khi 100% task còn đang Todo/InProgress! |
| Bất kỳ (`*`) | `Cancelled` (4) | `cancel` | `project.Cancel(reason)` (`Project.cs` L237): Đổi `Status = Cancelled`. Yêu cầu lý do không rỗng. | PM hoặc Admin | **KHÔNG** |
| `Completed` / `Cancelled` | `Active` (1) | `reopen` | `project.Reopen()`: Đổi `Status = Active`. | PM hoặc Admin | **KHÔNG** |

**Quy tắc kiểm tra quyền đổi trạng thái:**
Trong `ChangeProjectStatusCommandHandler.cs` (Dòng 48–56):
```csharp
bool isManager = _currentUser.UserId.HasValue && project.ManagerId == _currentUser.UserId.Value;
bool isAdmin = _currentUser.IsAdmin;
if (!isManager && !isAdmin)
    return Result.Failure(new Error("Project.StatusChangeForbidden", "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền thay đổi trạng thái dự án.", ErrorType.Forbidden));
```
**Bắn sự kiện sau khi đổi:** Phát `ProjectStatusChangedEvent(project.Id, _currentUser.UserId.Value, project.Name, oldStatus.ToString(), newStatus.ToString())`.

---

## 1.4. Luồng khởi tạo dự án (`CreateProject`)

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs` (Dòng 50–165).

### Các bước tuần tự thực hiện trong Code:
1. **Bước 1: Validation đầu vào (FluentValidation - `CreateProjectValidator.cs`)**
   - `Name`: Bắt buộc, không quá 200 ký tự.
   - `Code`: Bắt buộc, regex `^[A-Z0-9_-]{2,20}$`.
   - `ManagerId`: Bắt buộc (`NotEmpty`).
   - `StartDate` & `EndDate`: Nếu có cả hai, bắt buộc `StartDate <= EndDate`.
2. **Bước 2: Kiểm tra trùng mã dự án**
   - Gọi `await _projectRepository.IsCodeUniqueAsync(request.Code, cancellationToken)`.
   - Nếu trùng trả về lỗi `ProjectErrors.CodeAlreadyExists` (L75).
3. **Bước 3: Khởi tạo Entity `Project`**
   - Gọi `Project.Create(...)` (L85). Mặc định `Status = ProjectStatus.Planning`, `IsArchived = false`, `Currency = "VND"`.
4. **Bước 4: Thêm thành viên từ mảng `request.MemberIds`**
   - Mã nguồn dòng 106–115:
     ```csharp
     foreach (var userId in request.MemberIds.Distinct())
     {
         var memberResult = project.AddMember(userId);
         if (memberResult.IsFailure) return Result.Failure<ProjectDetail>(memberResult.Error);
     }
     ```
   - Gọi `await _projectRepository.AddAsync(project, cancellationToken)`.
5. **Bước 5: Tự sinh Kanban Board & 4 Cột mặc định**
   - Mã nguồn dòng 122–140:
     - Khởi tạo bảng Kanban mặc định: `KanbanBoard.Create(project.Id, "Default Board", ...)` với `IsDefault = true`.
     - Tự sinh 4 cột cố định thông qua `KanbanBoard.CreateDefaultColumns()`:
       1. Cột 1: `Name = "Cần làm" (Todo)`, `ColumnType = ColumnType.Todo`, `Order = 0`.
       2. Cột 2: `Name = "Đang thực hiện" (InProgress)`, `ColumnType = ColumnType.InProgress`, `Order = 1`.
       3. Cột 3: `Name = "Kiểm duyệt" (Review)`, `ColumnType = ColumnType.Review`, `Order = 2`.
       4. Cột 4: `Name = "Hoàn thành" (Done)`, `ColumnType = ColumnType.Done`, `Order = 3`.
6. **Bước 6: Ghi Audit & Activity Log và Lưu Database**
   - Ghi `AuditModule.ProjectManagement`, `AuditAction.Create`.
   - Ghi `ActivityType.ProjectCreated`.
   - Gọi `await _unitOfWork.SaveChangesAsync(cancellationToken)`.
7. **Bước 7: Thông báo**
   - **(C) KHÔNG BẮN BẤT KỲ DOMAIN EVENT NÀO CHO THÔNG BÁO!**
   - Trong `CreateProjectCommandHandler.cs`, không có lệnh `_publisher.Publish(...)`. Các thành viên được thêm trong `request.MemberIds` hoàn toàn không nhận được thông báo hay email khi dự án được tạo mới.

---

## 1.5. Cơ chế xử lý `ManagerId` & Người tạo dự án

Dẫn chứng mã nguồn: `CreateProjectCommandHandler.cs` dòng 106–115:
- **`ManagerId` có tự động được thêm vào `ProjectMembers` không?**
  - **TRẢ LỜI: KHÔNG.** Code chỉ lặp qua `request.MemberIds.Distinct()`. Nếu Frontend hoặc người gọi API không đưa `request.ManagerId` vào mảng `request.MemberIds`, bảng `ProjectMembers` hoàn toàn **không có bản ghi của PM**.
  - **Hệ quả thực tế:** 
    - PM không thể được gán task thông qua lệnh `AssignTaskCommand` vì `AssignTaskCommandHandler.cs` dòng 62 kiểm tra cứng: `await _projectMemberRepository.IsMemberAsync(request.ProjectId, request.AssigneeId)` -> Bị chặn với lỗi `TASK.ASSIGN.ASSIGNEE_NOT_MEMBER`.
    - Tuy nhiên, PM vẫn nhận được thông báo task vì `TaskNotificationRecipientResolver.cs` truy vấn trực tiếp cột `Project.ManagerId`.
- **Người tạo dự án (`CreatedBy`) có tự động thành thành viên hay PM không?**
  - **TRẢ LỜI: KHÔNG.** `CreatedBy` chỉ được lưu vào trường metadata của `BaseEntity`. Người tạo không tự động trở thành PM (trừ khi được chỉ định vào `ManagerId`) và không tự động nằm trong `ProjectMembers` (trừ khi nằm trong `MemberIds`).

---

## 1.6. Luồng cập nhật, gia hạn và xóa dự án (`UpdateProject`, `Extend`, `Delete`)

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Application/Handle/Project/Command/UpdateProject/UpdateProjectCommandHandler.cs` (Dòng 30–140)
- `EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs` (Dòng 30–75)
- `EnterpriseTaskManagement.Api/Controllers/Project/ProjectController.cs` (Dòng 230–265)

### 1. Luồng Cập nhật & Gia hạn (`UpdateProjectCommand`):
Hệ thống **không có endpoint hay command riêng cho "Gia hạn" (`ExtendProject`)**. Giao diện gia hạn ở Frontend (`KanbanBoard.tsx` L115) thực chất gọi API `PUT /api/projects/{id}` ứng với `UpdateProjectCommand`.
- **Ai được thực hiện:** Dòng 50–65 chỉ cho phép Admin hệ thống (`_currentUser.IsAdmin`) hoặc Quản lý dự án (`project.ManagerId == _currentUser.UserId.Value`). Người ngoài hoặc thành viên thường bị chặn với lỗi `Project.UpdateForbidden` (Mã lỗi `403 Forbidden`).
- **Ràng buộc khi đổi ngày (`StartDate` / `EndDate`):**
  - **Rút ngắn `EndDate` (Dời ngày kết thúc về sớm hơn):** Code tại dòng 67–80 kiểm tra:
    ```csharp
    var exceedingTasksCount = await _taskItemRepository.CountTasksExceedingEndDateAsync(project.Id, request.EndDate.Value, cancellationToken);
    if (exceedingTasksCount > 0)
        return Result.Failure(new Error("Project.TasksExceedEndDate", $"Không thể rút ngắn ngày kết thúc dự án về {request.EndDate.Value:dd/MM/yyyy} do đang có {exceedingTasksCount} công việc chưa hoàn thành có hạn chót vượt quá thời điểm này."));
    ```
    -> **(A) Backend chặn cứng** nếu có bất kỳ task chưa xong nào có DueDate > new EndDate.
  - **Dời lùi `StartDate` (Dời ngày bắt đầu về trễ hơn):** **(C) KHÔNG CÓ TRONG CODE.** Backend không hề kiểm tra xem có task nào có `StartDate < newStartDate` hay không. Cho phép dời `StartDate` dự án tự do mà không đồng bộ hay cảnh báo task cũ.

### 2. Luồng Xóa dự án (`DeleteProjectCommand`):
- **Cơ chế:** Xóa mềm (`project.Delete(_currentUser.UserId)`). Đánh dấu `IsDeleted = true`, `DeletedAt = DateTime.UtcNow`, `DeletedBy = userId`.
- **Ràng buộc:** Kiểm tra quyền Admin hoặc PM. Không kiểm tra số lượng task hay tiến độ dự án.

---

## 1.7. Luồng thêm và gỡ thành viên dự án (`AddMember`, `RemoveMember`)

### 1. Thêm thành viên (`AddProjectMemberCommandHandler.cs` L40–110):
- **Ai được làm:** Kiểm tra quyền `PROJECT.MANAGE_MEMBERS` hoặc PM/Admin.
- **Xử lý:** Thêm bản ghi mới vào `ProjectMembers` với `EmployeeId = request.UserId`.
- **Thông báo:** Bắn `ProjectMemberAddedEvent` -> Gửi thông báo đến user được thêm qua SignalR/DB (`"PROJECT_MEMBER_ADDED"`).

### 2. Gỡ thành viên (`RemoveProjectMemberCommandHandler.cs` L40–150):
- **LỖ HỔNG BẢO MẬT PHÂN QUYỀN:**
  - Tại `ProjectController.cs` dòng 275: `[HttpDelete("{projectId:guid}/members/{userId:guid}")]` hoàn toàn **KHÔNG CÓ attribute `[Authorize(Policy = ...)]`**.
  - Tại `RemoveProjectMemberCommandHandler.cs` dòng 45–70 hoàn toàn **KHÔNG CÓ BẤT KỲ DÒNG CODE KIỂM TRA QUYỀN NÀO** (không check Admin, không check PM, không check quyền `PROJECT.MANAGE_MEMBERS`)!
  - **(A) Hậu quả:** Bất kỳ user nào đăng nhập vào hệ thống đều có thể gửi HTTP DELETE để gỡ bỏ bất kỳ thành viên nào khỏi bất kỳ dự án nào!
- **Xử lý khi thành viên đang có task được giao:**
  - Mã nguồn dòng 109–117:
    ```csharp
    var activeProjectAssignments = await _taskAssignmentRepository.GetActiveByProjectAndAssigneeAsync(
        request.ProjectId, request.UserId, cancellationToken);
    foreach (var assignment in activeProjectAssignments)
    {
        assignment.Remove();
    }
    ```
  - **Hệ quả thực tế:**
    - Toàn bộ task đang giao cho thành viên này trong dự án **bị tự động HỦY PHÂN CÔNG (Unassigned)**.
    - **Lỗi thông báo:** Hành động hủy phân công hàng loạt này diễn ra âm thầm, **KHÔNG HỀ BẮN SỰ KIỆN `TaskUnassignedEvent`** cho từng task. Người bị gỡ chỉ nhận được duy nhất 1 thông báo chung là `ProjectMemberRemovedEvent` (`"PROJECT_MEMBER_REMOVED"`). Người giao việc (Reporter) và PM không nhận được thông báo rằng các task này đã trở thành task vô chủ (unassigned).

---

# PHẦN 2. KANBAN

## 2.1. Cấu trúc dữ liệu `KanbanBoard` & `KanbanColumn`

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/KanbanBoard.cs` (Dòng 1–110)
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/KanbanColumn.cs` (Dòng 1–130)
- `EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ColumnType.cs`

### Bảng 2.1.1: Thực thể `KanbanBoard`
| Tên trường | Kiểu dữ liệu | Nullable | Mặc định | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `Guid` | Không | `Guid.NewGuid()` | Khóa chính bảng Kanban. |
| `ProjectId` | `Guid` | Không | Không | Khóa ngoại trỏ đến `Project.Id`. |
| `Name` | `string` | Không | Không | Tên bảng (mặc định là `"Default Board"`). |
| `Description` | `string?` | Có | `null` | Mô tả bảng Kanban. |
| `IsDefault` | `bool` | Không | `true` | Đánh dấu bảng mặc định của dự án. |
| `Columns` | `ICollection<KanbanColumn>` | Không | `List<KanbanColumn>` | Danh sách các cột thuộc bảng. |

### Bảng 2.1.2: Thực thể `KanbanColumn`
| Tên trường | Kiểu dữ liệu | Nullable | Mặc định | Ý nghĩa & Quy tắc trong Code |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `Guid` | Không | `Guid.NewGuid()` | Khóa chính cột Kanban. |
| `BoardId` | `Guid` | Không | Không | Khóa ngoại trỏ đến `KanbanBoard.Id`. |
| `Name` | `string` | Không | Không | Tên cột (ví dụ: "Cần làm", "Đang thực hiện", "Kiểm duyệt", "Hoàn thành"). |
| `ColumnType` | `ColumnType` (Enum) | Không | `Todo` (0) | Loại cột nghiệp vụ (`Todo`=0, `InProgress`=1, `Review`=2, `Done`=3, `Custom`=4). |
| `Order` | `int` | Không | `0` | Vị trí thứ tự hiển thị cột trên giao diện (0, 1, 2, 3...). |
| `WipLimit` | `int?` | Có | `null` | Giới hạn số lượng công việc tối đa được phép có trong cột cùng lúc (Work In Progress limit). |
| `Color` | `string?` | Có | `null` | Mã màu hiển thị của cột trên UI (hex code). |

---

## 2.2. Hiện trạng tạo, sửa, xóa cột tùy chỉnh

- **Có cho phép tạo, sửa, xóa cột tùy chỉnh không?**
  - **TRẢ LỜI: KHÔNG CÓ TRONG CODE.**
  - **Dẫn chứng:** Tìm kiếm toàn bộ Controller và Application layer:
    - Không có bất kỳ Controller/Endpoint nào cho `CreateColumn`, `UpdateColumn`, `DeleteColumn` hay `ReorderColumns`.
    - Không có Command/Handler nào trong MediatR xử lý việc quản lý cột.
    - Cột chỉ được sinh ra duy nhất một lần khi tạo dự án thông qua phương thức nội bộ `KanbanBoard.CreateDefaultColumns()` trong `CreateProjectCommandHandler.cs`.
  - Mặc dù enum `ColumnType` có giá trị `Custom = 4`, nhưng đây là **(C) Code định nghĩa sẵn, không có tính năng nghiệp vụ thực thi**.

---

## 2.3. Mối quan hệ giữa `TaskItem.Status` và `TaskItem.ColumnId`

- **Cái nào là nguồn sự thật (Source of Truth)?**
  - Trong kiến trúc dữ liệu hiện tại, cả hai trường `Status` (`TaskStatus` enum) và `ColumnId` (`Guid`) cùng tồn tại song song trên bảng `TaskItems`.
  - **Nguồn sự thật thực tế:** `ColumnId` quyết định vị trí hiển thị trên giao diện Kanban, nhưng các logic kiểm tra quyền, phụ thuộc và chuyển trạng thái ở Backend lại đọc và đối chiếu cả `ColumnType` của cột lẫn `TaskItem.Status`.
- **Status được suy ra từ Cột bằng cách nào?**
  - Dẫn chứng mã nguồn: `MoveTaskCommandHandler.cs` dòng 74–81:
    ```csharp
    Domain.Enums.TaskManagementEnum.TaskStatus? newStatus = targetColumn.ColumnType switch
    {
        ColumnType.Todo => Domain.Enums.TaskManagementEnum.TaskStatus.Todo,
        ColumnType.InProgress => Domain.Enums.TaskManagementEnum.TaskStatus.InProgress,
        ColumnType.Review => Domain.Enums.TaskManagementEnum.TaskStatus.Review,
        ColumnType.Done => Domain.Enums.TaskManagementEnum.TaskStatus.Done,
        _ => null
    };
    ```
  - Khi người dùng kéo thả task sang cột mới:
    - Nếu cột đích có `ColumnType` thuộc 4 loại chuẩn (`Todo`, `InProgress`, `Review`, `Done`), `task.Status` được cập nhật đồng bộ theo `ColumnType`.
    - **Lỗ hổng / Bất nhất nếu cột là `Custom`:** Nếu `ColumnType` là `Custom` (hoặc không khớp), `newStatus` nhận giá trị `null`. Khi gọi `ReorderAsync`, mã nguồn sẽ **giữ nguyên `task.Status` cũ trong khi `task.ColumnId` đã đổi sang cột mới**! Điều này dẫn đến sự chênh lệch (Desync) nghiêm trọng giữa Cột và Trạng thái.

---

# PHẦN 3. TASK

## 3.1. Cấu trúc dữ liệu `TaskItem` và các bảng phụ thuộc

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskItem.cs` (Dòng 460–823) cùng các thực thể con.

### Bảng 3.1.1: Thực thể `TaskItem`
| Tên trường | Kiểu dữ liệu | Nullable | Mặc định | Ý nghĩa & Quy tắc trong Code |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `Guid` | Không | `Guid.NewGuid()` | Khóa chính công việc. |
| `ProjectId` | `Guid` | Không | Không | Khóa ngoại trỏ đến `Project.Id`. |
| `BoardId` | `Guid` | Không | Không | Khóa ngoại trỏ đến `KanbanBoard.Id`. |
| `ColumnId` | `Guid` | Không | Không | Khóa ngoại trỏ đến `KanbanColumn.Id`. |
| `ParentTaskId` | `Guid?` | Có | `null` | Khóa ngoại trỏ đến task cha (nếu là task con). |
| `Title` | `string` | Không | Không | Tiêu đề công việc. Không rỗng, tối đa 250 ký tự. |
| `Description` | `string?` | Có | `null` | Mô tả chi tiết công việc. |
| `Status` | `TaskStatus` (Enum) | Không | `Todo` (0) | Trạng thái (`Todo`=0, `InProgress`=1, `Review`=2, `Done`=3, `Cancelled`=4). |
| `Priority` | `TaskPriority` (Enum) | Không | `Medium` (2) | Mức độ ưu tiên (`Low`=1, `Medium`=2, `High`=3, `Urgent`=4). |
| `TaskType` | `TaskType` (Enum) | Không | `Task` (0) | Loại task (`Task`=0, `Bug`=1, `Feature`=2, `Improvement`=3). |
| `Position` | `int` | Không | `0` | Thứ tự sắp xếp trong cột Kanban (0, 1, 2...). |
| `StartDate` | `DateTime?` | Có | `null` | Thời điểm bắt đầu công việc. |
| `DueDate` | `DateTime?` | Có | `null` | Hạn chót công việc. Bắt buộc `StartDate <= DueDate`. |
| `CompletedAt` | `DateTime?` | Có | `null` | Thời điểm hoàn thành công việc (được gán khi status chuyển sang `Done`). |
| `StoryPoint` | `int?` | Có | `null` | Điểm ước lượng độ phức tạp (Scrum Story Points). |
| `ReporterId` | `Guid` | Không | Không | User ID người tạo / giao việc. |
| `IsArchived` | `bool` | Không | `false` | Cờ lưu trữ task. |
| `IsDeleted` | `bool` | Không | `false` | Cờ xóa mềm task. |

### Bảng 3.1.2: Các thực thể phụ thuộc (Bảng con của Task)
| Thực thể | File mã nguồn | Các trường chính | Ý nghĩa nghiệp vụ |
| :--- | :--- | :--- | :--- |
| `TaskAssignment` | `Entities/Tasks/TaskAssignment.cs` | `Id`, `TaskId`, `EmployeeId` (Lưu User.Id), `AssignedDate`, `IsActive` | Ghi nhận phân công công việc. Một task có thể giao cho nhiều người. |
| `TaskWatcher` | `Entities/Tasks/TaskWatcher.cs` | `Id`, `TaskId`, `EmployeeId` (Lưu User.Id), `CreatedAt`, `IsActive` | Người theo dõi công việc để nhận thông báo khi task có thay đổi. |
| `TaskDependency` | `Entities/Tasks/TaskDependency.cs` | `Id`, `PredecessorTaskId`, `SuccessorTaskId`, `Type` (`FinishToStart`=0) | Quan hệ phụ thuộc: Task tiền nhiệm (`Predecessor`) phải xong trước task kế nhiệm (`Successor`). |
| `TaskChecklist` | `Entities/Tasks/TaskChecklist.cs` | `Id`, `TaskId`, `Title`, `IsCompleted`, `Items` | Danh sách đầu việc con (checklist) bên trong task. |
| `TaskChecklistItem` | `Entities/Tasks/TaskChecklistItem.cs`| `Id`, `ChecklistId`, `Content`, `IsCompleted` | Từng mục kiểm tra trong checklist. |
| `TaskComment` | `Entities/Tasks/TaskComment.cs` | `Id`, `TaskId`, `EmployeeId`, `Content`, `ParentCommentId`, `Mentions` | Bình luận và phản hồi bình luận trong task. |
| `TaskAttachment` | `Entities/Tasks/TaskAttachment.cs` | `Id`, `TaskId`, `FileName`, `FilePath`, `FileSize`, `UploadedBy` | Tệp tin đính kèm vào task. |
| `WorkLog` | `Entities/Tasks/WorkLog.cs` | `Id`, `TaskId`, `EmployeeId`, `TimeSpentMinutes`, `LogDate`, `Note` | Nhật ký ghi nhận thời gian làm việc thực tế. |
| `TaskLabel` & `Label` | `Entities/Tasks/TaskLabel.cs` | `TaskId`, `LabelId`, `Name`, `Color` | Nhãn phân loại công việc. |

---

## 3.2. Luồng tạo công việc (`CreateTask`)

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/CreateTask/CreateTaskCommandHandler.cs` (Dòng 80–190).

### Thứ tự các bước kiểm tra (Validation) và Mã lỗi thực tế trong Code:
1. **Kiểm tra Dự án tồn tại (L95–102):**
   - Truy vấn `_projectRepository.GetByIdAsync(request.ProjectId)`.
   - Nếu không tìm thấy: Trả về `Result.Failure(new Error("TASK.CREATE.PROJECT_NOT_FOUND", "Dự án không tồn tại.", ErrorType.NotFound))`.
2. **Kiểm tra Hạn chót Dự án (L104–112):**
   - Kiểm tra: `if (project.EndDate.HasValue && project.EndDate.Value < DateTime.UtcNow)`.
   - Nếu dự án đã quá hạn: Trả về `Result.Failure(new Error("PROJECT_DEADLINE_EXPIRED", "Không thể tạo task vì dự án đã hết hạn.", ErrorType.Validation))`.
   - **LƯU Ý:** Tại đây **KHÔNG HỀ KIỂM TRA `project.Status`**! Nếu dự án có `Status == Completed` nhưng `EndDate` ở tương lai, lệnh tạo task vẫn vượt qua bước này!
3. **Kiểm tra Bảng Kanban (L114–120):**
   - Truy vấn `_kanbanBoardRepository.GetByIdAsync(request.BoardId)`.
   - Nếu không thấy: Trả về `Result.Failure(new Error("TASK.CREATE.BOARD_NOT_FOUND", "Bảng Kanban không tồn tại.", ErrorType.NotFound))`.
4. **Kiểm tra Cột Kanban (L122–130):**
   - Tìm cột trong `board.Columns.FirstOrDefault(c => c.Id == request.ColumnId)`.
   - Nếu không thấy: Trả về `Result.Failure(new Error("TASK.CREATE.COLUMN_NOT_FOUND", "Cột không thuộc bảng Kanban này.", ErrorType.NotFound))`.
5. **Kiểm tra Giới hạn WIP Limit của Cột (L132–140):**
   - Kiểm tra: `if (column.WipLimit.HasValue && column.WipLimit.Value > 0)`.
   - Đếm số lượng task hiện có trong cột. Nếu `currentCount >= column.WipLimit.Value`:
   - Trả về `Result.Failure(new Error("WIP_LIMIT_EXCEEDED", $"Cột '{column.Name}' đã đạt giới hạn WIP ({column.WipLimit.Value} tasks).", ErrorType.Validation))`.
6. **Kiểm tra Task cha nếu có `ParentTaskId` (L142–155):**
   - Truy vấn `_taskItemRepository.GetByIdAsync(request.ParentTaskId.Value)`.
   - Nếu không tồn tại hoặc khác `ProjectId`: Trả về lỗi `TASK.CREATE.PARENT_NOT_FOUND`.
7. **Kiểm tra Tính hợp lệ của Ngày tháng Task (L157–168):**
   - Nếu có cả StartDate và DueDate mà `request.StartDate > request.DueDate`:
     - Trả về `Result.Failure(new Error("TASK.CREATE.INVALID_DATES", "Ngày bắt đầu không được lớn hơn hạn chót.", ErrorType.Validation))`.
   - Nếu `project.EndDate.HasValue` và `request.DueDate.HasValue && request.DueDate.Value > project.EndDate.Value`:
     - Trả về `Result.Failure(new Error("TASK.CREATE.DATE_EXCEEDS_PROJECT", "Hạn chót task không được vượt quá ngày kết thúc dự án.", ErrorType.Validation))`.
8. **Kiểm tra Phân công người làm (`AssigneeIds`) (L170–185):**
   - Lặp qua từng ID trong `request.AssigneeIds`:
     - Gọi `await _projectMemberRepository.IsMemberAsync(request.ProjectId, assigneeId)`.
     - Nếu có người không phải thành viên: Trả về `Result.Failure(new Error("TASK.CREATE.ASSIGNEE_NOT_MEMBER", $"Người dùng '{assigneeId}' không phải thành viên dự án.", ErrorType.Validation))`.

**Khởi tạo & Thông báo sau khi tạo task thành công:**
- Tạo bản ghi `TaskItem` với `Status = Todo` (hoặc map theo `ColumnType` của cột được chọn).
- Gán `ReporterId = _currentUser.UserId`.
- Thêm các bản ghi `TaskAssignment` cho từng `AssigneeId`.
- **Bắn thông báo:** Phát sự kiện `TaskCreatedEvent(task.Id, task.ProjectId, task.BoardId, task.Title, _currentUser.UserId, request.AssigneeIds)`.

---

## 3.3. Luồng Import hàng loạt (`BulkImportTasks`) so với `CreateTask`

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs` (Dòng 50–220).

### Bảng so sánh chi tiết giữa `CreateTask` và `BulkImportTasks`

| Tiêu chí | Luồng Tạo đơn lẻ (`CreateTask`) | Luồng Import hàng loạt (`BulkImportTasks`) | Đánh giá tính nhất quán |
| :--- | :--- | :--- | :--- |
| **Dùng chung Validator?** | Có (`CreateTaskCommandValidator`) | **KHÔNG DÙNG CHUNG.** Tự viết logic validate vòng lặp riêng trong handler. | **Code lặp (Duplication)** |
| **Kiểm tra `Project.EndDate`** | Có (`EndDate < DateTime.UtcNow`) | Có (`EndDate < DateTime.UtcNow`) | Đồng nhất |
| **Kiểm tra `Project.Status`** | **KHÔNG** | **KHÔNG** | Đồng nhất (cùng bỏ qua BE) |
| **Kiểm tra WIP Limit cột** | **CÓ KIỂM TRA** và chặn nếu vượt quá `WipLimit`. | **HOÀN TOÀN KHÔNG KIỂM TRA WIP LIMIT!** | **BẤT NHẤT NGHIỆP VỤ.** Import có thể nhét 100 task vào cột có WIP=3! |
| **Kiểm tra `DueDate <= Project.EndDate`** | Có chặn cứng | Có chặn cứng từng dòng | Đồng nhất |
| **Xử lý Assignee không thuộc dự án** | Chặn cứng toàn bộ lệnh tạo (`ASSIGNEE_NOT_MEMBER`). | Tùy chọn bỏ qua hoặc gán `null` cho dòng đó, không rollback toàn bộ file. | Khác biệt theo đặc thù batch |
| **Bắn thông báo (Notification)** | **Có phát `TaskCreatedEvent`** đến từng Assignee. | **HOÀN TOÀN KHÔNG BẮN THÔNG BÁO!** Không có bất kỳ dòng lệnh Publish event nào. | **BẤT NHẤT.** Import 50 task thì người được giao hoàn toàn không biết. |

---

## 3.4. Luồng cập nhật công việc (`UpdateTask`) & Ràng buộc ngày tháng

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/UpdateTask/UpdateTaskCommandHandler.cs` (Dòng 50–160).

### 1. Phân quyền ai được sửa trường nào:
- **Kiểm tra quyền chung:** Người thực hiện phải là Quản trị viên (`isAdmin`), Quản lý dự án (`isManager`), Người giao việc (`isReporter = task.ReporterId == currentUserId`), hoặc Người được phân công (`isAssignee`).
- **Phân tách quyền theo trường dữ liệu:**
  - **Tiêu đề, Mô tả, StoryPoint:** Reporter, PM, Admin được sửa.
  - **Hạn chót (`DueDate`), Ngày bắt đầu (`StartDate`):**
    - **(A) Backend:** Trong `UpdateTaskCommandHandler.cs`, code chỉ kiểm tra quyền chung `if (!isAdmin && !isManager && !isReporter && !isAssignee) return Forbidden;`. Điều này đồng nghĩa: **Assignee (Nhân viên được giao) ở Backend CŨNG CÓ QUYỀN SỬA DUEDATE VÀ STARTDATE!**
    - **(B) Frontend:** Trên giao diện `TaskDetailModal.tsx`, ô nhập DueDate mới vừa được khóa theo điều kiện phân quyền (`canEditSchedule = isAdmin || isManager || isReporter`). Backend thực tế vẫn chấp nhận nếu nhân viên tự gọi API sửa ngày.

### 2. Quy tắc ràng buộc ngày tháng khi sửa task:
- Bắt buộc `StartDate <= DueDate`.
- Nếu `project.EndDate` có giá trị: Bắt buộc `DueDate <= project.EndDate`. Nếu vi phạm: báo lỗi `TASK.UPDATE.DATE_EXCEEDS_PROJECT`.
- **Có kiểm tra theo ngày của công việc phụ thuộc (Predecessor / Successor) không?**
  - **TRẢ LỜI: KHÔNG CÓ TRONG CODE.** Nếu Task B phụ thuộc Task A (Finish-to-Start), người dùng vẫn có thể sửa `StartDate` của Task B trước cả `StartDate` hay `DueDate` của Task A mà không gặp bất kỳ cảnh báo nào từ Backend.
- **Có kiểm tra theo ngày của Task con (Subtask) không?**
  - **TRẢ LỜI: KHÔNG CÓ TRONG CODE.** Không có logic đối chiếu ngày cha - con.

---

## 3.5. Luồng phân công công việc (`AssignTask`) & Ràng buộc thành viên

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/AssignTask/AssignTaskCommandHandler.cs` (Dòng 40–100).
- **Ai được giao việc:** Admin, PM, hoặc Reporter của task.
- **Ràng buộc:** Gọi `await _projectMemberRepository.IsMemberAsync(task.ProjectId, request.AssigneeId)`.
  - Nếu người được giao không nằm trong `ProjectMembers`: Báo lỗi `TASK.ASSIGN.ASSIGNEE_NOT_MEMBER`.
- **So sánh với `AssigneeIds` trong `CreateTask`:** Cả hai luồng đều dùng chung kiểm tra `_projectMemberRepository.IsMemberAsync`.
- **Thông báo:** Bắn `TaskAssignedEvent` -> Gửi thông báo đến Assignee (`"TASK_ASSIGNED"`).

---

## 3.6. Công việc con (Subtask / Parent Task)

- **Hiện trạng trong Entity:** `TaskItem` có trường `ParentTaskId` (`Guid?`) và quan hệ tự tham chiếu (Self-referencing).
- **Hiện trạng trong Nghiệp vụ & API:**
  - `CreateTaskCommandHandler` có nhận tham số `ParentTaskId` và kiểm tra tồn tại.
  - **TUY NHIÊN, KHÔNG CÓ API / COMMAND ĐỂ QUẢN LÝ SUBTASK RIÊNG BIỆT:**
    - Không có endpoint `GetSubtasks`, `CreateSubtask`, `RemoveSubtask`.
    - Không có bất kỳ ràng buộc nào về ngày tháng giữa cha và con: Task con có thể có `DueDate` sau task cha.
    - Không có ràng buộc trạng thái: Task cha có thể hoàn thành (`Done`) khi toàn bộ task con vẫn đang `Todo`.
    - Toàn bộ cơ chế cha - con hiện tại là **(C) Schema dở dang, chưa có nghiệp vụ thực thi**.

---

## 3.7. Phụ thuộc công việc (Task Dependency)

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/AddTaskDependency/AddTaskDependencyCommandHandler.cs` (Dòng 30–95)
- `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskDependency.cs`

### 1. Các kiểm tra khi thiết lập phụ thuộc (`AddTaskDependencyCommand`):
- `PredecessorId != SuccessorId`: Không được tự phụ thuộc chính mình.
- Cả 2 task phải cùng thuộc một dự án (`taskA.ProjectId == taskB.ProjectId`).
- Kiểm tra trùng lặp: Quan hệ phụ thuộc chưa từng tồn tại giữa 2 task.
- **Kiểm tra chu trình (Cycle Detection):** Duyệt đồ thị tìm chu trình phụ thuộc vòng tròn (A phụ thuộc B, B phụ thuộc C, C phụ thuộc A). Nếu phát hiện: Trả về lỗi `DEPENDENCY_CYCLE_DETECTED`.

### 2. Ràng buộc về thời gian (Dates):
- **CÓ RÀNG BUỘC VỀ NGÀY KHÔNG?**
  - **TRẢ LỜI: HOÀN TOÀN KHÔNG CÓ TRONG CODE!**
  - Hệ thống định nghĩa quan hệ `FinishToStart` (Tiền nhiệm phải xong trước khi kế nhiệm bắt đầu). Tuy nhiên trong code, hệ thống **không kiểm tra `predecessor.DueDate <= successor.StartDate`**. Người dùng hoàn toàn có thể đặt hạn chót task tiền nhiệm vào ngày 30/12 trong khi task kế nhiệm bắt đầu vào ngày 01/12!

### 3. Cơ chế chặn thực tế của Phụ thuộc:
- **Chặn ở những thao tác nào?**
  - Phụ thuộc **CHỈ CHẶN DUY NHẤT Ở THAO TÁC KÉO TASK SANG CỘT `DONE`** trong `MoveTaskCommandHandler.cs` (Dòng 109–118).
  - Nó **KHÔNG CHẶN** khi kéo task sang `InProgress` (mặc dù là Finish-to-Start!).
  - Khi kéo sang `Done`, code kiểm tra:
    ```csharp
    var predecessors = await _dependencyRepository.GetPredecessorsAsync(request.TaskId, cancellationToken);
    foreach (var pred in predecessors)
    {
        var predTask = await _taskItemRepository.GetByIdAsync(pred.PredecessorTaskId, cancellationToken);
        if (predTask != null && !predTask.IsDeleted && predTask.Status != TaskStatus.Done)
        {
            return Result.Failure(new Error("Task.PredecessorIncomplete", $"Không thể hoàn thành công việc vì công việc tiền nhiệm '{predTask.Title}' chưa hoàn thành."));
        }
    }
    ```

---

## 3.8. Luồng kéo thả công việc (`MoveTask`) & Điều kiện chặn

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs` (Dòng 50–165).

### Toàn bộ điều kiện chặn trong `MoveTask`:
1. **Kiểm tra Task tồn tại:** Lấy task theo `request.TaskId`.
2. **Kiểm tra Cột đích:** Lấy `targetColumn` theo `request.ColumnId`. Cột phải cùng thuộc `BoardId`.
3. **WIP Limit:** **KHÔNG KIỂM TRA!** `MoveTaskCommandHandler` hoàn toàn không có logic đếm số lượng task để chặn WIP limit khi kéo thả!
4. **Kiểm tra Checklist tự động:** Nếu kéo sang `Done`, hệ thống tự động đồng bộ `c.Complete()` cho các checklist con nếu tất cả các item con đã xong (L103–107).
5. **Kiểm tra Phụ thuộc (Rule 2 - L109–118):** Nếu đích đến là `Done`, toàn bộ task tiền nhiệm phải có `Status == TaskStatus.Done`.
6. **Kiểm tra Cổng nghiệm thu (Review Approval Gateway - Rule 3 - L121–134):**
   - Đoạn mã thực tế:
     ```csharp
     if (oldStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Review)
     {
         var project = await _projectRepository.GetByIdAsync(before.ProjectId, cancellationToken);
         var currentUserId = _currentUser.UserId;
         bool isManager = project != null && currentUserId.HasValue && project.ManagerId == currentUserId.Value;
         bool isReporter = currentUserId.HasValue && before.ReporterId == currentUserId.Value;
         bool isAdmin = _currentUser.IsAdmin;

         if (!isManager && !isReporter && !isAdmin)
         {
             return Result.Failure(new Error("Task.ReviewApprovalRequired", "Chỉ Quản lý dự án hoặc người giao việc mới có quyền phê duyệt hoàn thành công việc từ bước Kiểm duyệt (Review).", ErrorType.Forbidden));
         }
     }
     ```

> [!CAUTION]
> **LỖ HỔNG BỎ QUA NGHIỆM THU (BYPASS APPROVAL) CỰC KỲ NGHIÊM TRỌNG:**
> Nhìn vào điều kiện `if (oldStatus == TaskStatus.Review)` ở trên:
> 1. **Bỏ qua bước Review:** Nếu nhân viên kéo task trực tiếp từ cột `InProgress` (hoặc `Todo`) sang cột `Done`, biến `oldStatus` là `InProgress`. Điều kiện kiểm tra quyền nghiệm thu bị **BỎ QUA HOÀN TOÀN!** Nhân viên tự ý hoàn thành task mà không ai duyệt!
> 2. **Tự tạo - Tự duyệt:** Nếu một nhân viên tự tạo task (họ là `ReporterId`), họ tự gán cho mình (`AssigneeId`), sau đó họ kéo từ `Review` sang `Done`: do `isReporter == true`, Backend chấp thuận cho họ **TỰ DUYỆT BÀI CỦA CHÍNH MÌNH!** Hệ thống không có quy tắc `Approver != Assignee`.

---

## 3.9. Luồng nghiệm thu & Phê duyệt (`Approve` / `RejectTaskReview`)

- **Nghiệm thu đồng ý (`Approve`):**
  - Không có endpoint `ApproveTask` riêng biệt; nghiệm thu hoàn thành chính là hành động kéo task từ cột `Review` sang cột `Done` trong `MoveTaskCommand`.
  - Khi thành công, hệ thống phát sự kiện `TaskCompletedEvent(task.Id, ..., IsApproved: true)` -> Bắn thông báo `"TASK_APPROVED"`.
- **Từ chối nghiệm thu (`RejectTaskReviewCommand`):**
  - Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Application/Handle/Tasks/Command/RejectTaskReview/RejectTaskReviewCommandHandler.cs` (Dòng 30–80).
  - **Điều kiện:** Task phải đang ở `Status == TaskStatus.Review`.
  - **Người được từ chối:** Admin, PM hoặc Reporter của task.
  - **Xử lý:** Chuyển task từ `Review` quay trở lại `InProgress` (hoặc cột InProgress mặc định). Yêu cầu nhập lý do từ chối.
  - **Thông báo:** Gửi thông báo đến Assignee kèm lý do từ chối.

---

## 3.10. Cơ chế cảnh báo công việc quá hạn & Job chạy nền

Dẫn chứng mã nguồn: `EnterpriseTaskManagement.Infrastructure/BackgroundServices/DeadlineNotificationService.cs` (Dòng 20–240).

### Chi tiết dịch vụ chạy nền (`DeadlineNotificationService`):
- **Cơ chế:** Kế thừa `Microsoft.Extensions.Hosting.BackgroundService`.
- **Chu kỳ chạy (Polling):** Chạy liên tục với vòng lặp `await Task.Delay(_options.PollingMilliseconds, stoppingToken)`. Mặc định đọc từ cấu hình `DeadlineNotificationOptions` (thường là 30 phút hoặc 60 phút một lần).
- **Cửa sổ quét cảnh báo sắp đến hạn (`DueSoon`):** Quét các task có `DueDate` nằm trong khoảng từ `now` đến `now.AddHours(_options.DueSoonHours)` (Mặc định 24 giờ).

### 2 Loại cảnh báo Task được phát tự động:
1. **Task Sắp đến hạn (`TASK_DUE_SOON`):**
   - **Điều kiện lọc:** `DueDate > now && DueDate <= dueSoonUntil && Status != TaskStatus.Done && !IsArchived && !IsDeleted && Project.Status not in (Completed, Cancelled)`.
   - **Thông báo:**
     - Tiêu đề: `"Task sắp đến hạn"`
     - Nội dung: `$"Task '{task.Title}' sẽ đến hạn vào {task.DueDate:dd/MM/yyyy HH:mm} (UTC)."`
     - Mã thông báo: `"TASK_DUE_SOON"`
     - Khóa chống trùng (`DeduplicationKey`): `$"TASK:{task.Id}:DUE_SOON:{task.DueDate:O}"`
2. **Task Đã quá hạn (`TASK_OVERDUE`):**
   - **Điều kiện lọc:** `DueDate <= now && Status != TaskStatus.Done && !IsArchived && !IsDeleted && Project.Status not in (Completed, Cancelled)`.
   - **Thông báo:**
     - Tiêu đề: `"Task đã quá hạn"`
     - Nội dung: `$"Task '{task.Title}' đã quá hạn từ {task.DueDate:dd/MM/yyyy HH:mm} (UTC)."`
     - Mã thông báo: `"TASK_OVERDUE"`
     - Khóa chống trùng (`DeduplicationKey`): `$"TASK:{task.Id}:OVERDUE:{task.DueDate:O}"`
3. **Dự án Đã quá hạn (`PROJECT_OVERDUE`):**
   - **Điều kiện lọc:** `EndDate.HasValue && EndDate.Value <= now && Status == ProjectStatus.Active`.
   - **Khóa chống trùng:** `$"PROJECT:{project.Id}:OVERDUE:{dateKey}"` (Gửi 1 lần mỗi ngày cho đến khi được gia hạn hoặc đóng).


---

# PHẦN 4. THÔNG BÁO (NOTIFICATION)

## 4.1. Cấu trúc dữ liệu thông báo & Bảng phân phối

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Domain/Entities/Notifications/Notification.cs` (Dòng 1–190)
- `EnterpriseTaskManagement.Domain/Entities/Notifications/NotificationRecipient.cs` (Dòng 1–65)
- `EnterpriseTaskManagement.Domain/Entities/Identity/NotificationSetting.cs` (Dòng 1–55)
- `EnterpriseTaskManagement.Infrastructure/Configuration/NotificationConfiguration.cs`
- `EnterpriseTaskManagement.Infrastructure/Configuration/NotificationRecipientConfiguration.cs`

### Bảng 4.1.1: Bảng `Notifications`
| Tên cột | Kiểu dữ liệu | Nullable | Mặc định | Ràng buộc / Index & Ý nghĩa nghiệp vụ |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `uuid` | Không | `uuid_generate_v4()` | Khóa chính thông báo. |
| `Title` | `varchar(200)` | Không | Không | Tiêu đề thông báo. Không được rỗng. |
| `Content` | `text` | Không | Không | Nội dung chi tiết thông báo. |
| `Type` | `integer` | Không | Không | Enum `NotificationType` (Chi tiết bảng dưới). |
| `Priority` | `integer` | Không | `1` (`Normal`) | Enum `NotificationPriority` (`Low`=0, `Normal`=1, `High`=2, `Urgent`=3). |
| `Status` | `integer` | Không | `0` (`Draft`) | Enum `NotificationStatus` (`Draft`=0, `Sent`=1, `Failed`=2). |
| `SenderId` | `uuid` | Có | `null` | User ID của người thực hiện hành động (Actor). |
| `ProjectId` | `uuid` | Có | `null` | ID dự án liên quan (phục vụ Deep link). |
| `BoardId` | `uuid` | Có | `null` | ID bảng Kanban liên quan. |
| `TaskId` | `uuid` | Có | `null` | ID công việc liên quan (phục vụ Deep link). |
| `ConversationId`| `uuid` | Có | `null` | ID cuộc trò chuyện (nếu là thông báo chat). |
| `MessageId` | `uuid` | Có | `null` | ID tin nhắn liên quan. |
| `NotificationCode`| `varchar(100)`| Có | `null` | Mã sự kiện chuẩn hóa (ví dụ: `TASK_ASSIGNED`, `TASK_APPROVED`). |
| `DeduplicationKey` | `varchar(255)`| Có | `null` | **Unique Index:** Chống ghi nhận trùng thông báo trong cơ sở dữ liệu. |
| `CreatedAt` | `timestamp` | Không | `now()` | Thời điểm tạo thông báo. |

### Bảng 4.1.2: Bảng `NotificationRecipients`
| Tên cột | Kiểu dữ liệu | Nullable | Mặc định | Ràng buộc / Index & Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `uuid` | Không | `uuid_generate_v4()` | Khóa chính bản ghi người nhận. |
| `NotificationId` | `uuid` | Không | Không | Khóa ngoại trỏ đến `Notifications.Id`. |
| `UserId` | `uuid` | Không | Không | ID người dùng nhận thông báo. |
| `IsRead` | `boolean` | Không | `false` | Đánh dấu đã đọc trên giao diện thông báo. |
| `ReadAt` | `timestamp` | Có | `null` | Thời điểm người dùng nhấn đọc. |
| `IsDismissed` | `boolean` | Không | `false` | Đánh dấu đã ẩn / bỏ qua thông báo. |
| `DismissedAt` | `timestamp` | Có | `null` | Thời điểm ẩn thông báo. |
| `DeliveredAt` | `timestamp` | Có | `null` | Thời điểm gửi thành công qua SignalR. |
| **RÀNG BUỘC** | **UNIQUE INDEX** | - | - | **`IX_NotificationRecipients_NotificationId_UserId`**: Chống gán trùng lặp cùng một thông báo cho một người dùng. |

### Bảng 4.1.3: Bảng `NotificationSettings`
| Tên cột | Kiểu dữ liệu | Nullable | Mặc định | Ý nghĩa cài đặt người dùng |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `uuid` | Không | `uuid_generate_v4()` | Khóa chính cài đặt. |
| `UserId` | `uuid` | Không | Không | Khóa ngoại duy nhất trỏ đến `Users.Id`. |
| `ProjectNotificationEnabled`| `boolean` | Không | `true` | Bật/Tắt nhận thông báo dự án. |
| `TaskReminderEnabled` | `boolean` | Không | `true` | Bật/Tắt nhận thông báo hạn chót task (Deadline). |
| `MentionNotificationEnabled`| `boolean` | Không | `true` | Bật/Tắt nhận thông báo khi được nhắc tên (@mention). |
| `EmailEnabled` | `boolean` | Không | `false` | Bật/Tắt gửi email thông báo. |
| `PushEnabled` | `boolean` | Không | `false` | Bật/Tắt thông báo đẩy trình duyệt (Web Push). |

### Bảng 4.1.4: Giá trị đầy đủ của Enum `NotificationType`
Dẫn chứng: `EnterpriseTaskManagement.Domain/Enums/NotificationEnum/NotificationType.cs`:
- `System = 0`: Hệ thống.
- `Assignment = 1`: Phân công công việc.
- `Task = 2`: Thay đổi công việc chung.
- `Comment = 3`: Bình luận.
- `Mention = 4`: Nhắc tên.
- `Deadline = 5`: Cảnh báo hạn chót (quá hạn, sắp đến hạn).
- `Chat = 6`: Tin nhắn chat.
- `Project = 7`: Sự kiện dự án.

---

## 4.2. Ma trận toàn bộ sự kiện thông báo trong hệ thống

Dẫn chứng mã nguồn:
- `Application/HandlerEvents/Projects/ProjectNotificationEventHandler.cs`
- `Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs`
- `Application/HandlerEvents/Tasks/TaskChangeNotificationHandler.cs`
- `Application/HandlerEvents/Tasks/TaskAssignEvent/TaskAssignedEventHandler.cs`
- `Application/HandlerEvents/Tasks/TaskMoveEvent/TaskMovedEventHandler.cs`
- `Application/HandlerEvents/Tasks/TaskCommentEvent/TaskCommentAddedEventHandler.cs`
- `Application/HandlerEvents/Tasks/TaskCommentEvent/TaskCommentReplyAddedEventHandler.cs`
- `Infrastructure/BackgroundServices/DeadlineNotificationService.cs`

| STT | Event Class | Handler File & Class | Điểm phát sự kiện (Command/Service) | Notification Code | Type | Priority | Người gửi (Actor) | Người nhận (Resolved) | Loại trừ Actor? | Kiểm tra Setting? | Công thức DeduplicationKey | Tiêu đề (Title) | Nội dung thông báo (Content Template) | Deep Link Data |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- | :--- | :--- |
| **1** | `ProjectMemberAddedEvent` | `ProjectNotificationEventHandler.cs` | `AddProjectMemberCommandHandler.cs` (L130) | `PROJECT_MEMBER_ADDED` | `Project` | `Normal` | `ActorUserId` (User thực hiện thêm) | `AddedUserId` (User được thêm) | Có | Có (`ProjectNotificationEnabled`) | `null` | `"Bạn đã được thêm vào dự án"` | `"Bạn đã được thêm vào dự án '{ProjectName}'."` | `ProjectId` |
| **2** | `ProjectMemberRemovedEvent` | `ProjectNotificationEventHandler.cs` | `RemoveProjectMemberCommandHandler.cs` (L135) | `PROJECT_MEMBER_REMOVED` | `Project` | `Normal` | `ActorUserId` (User thực hiện gỡ) | `RemovedUserId` (User bị gỡ) | Có | Có (`ProjectNotificationEnabled`) | `null` | `"Bạn đã bị gỡ khỏi dự án"` | `"Bạn đã bị gỡ khỏi dự án '{ProjectName}'."` | `ProjectId` |
| **3** | `ProjectStatusChangedEvent` | `ProjectNotificationEventHandler.cs` | `ChangeProjectStatusCommandHandler.cs` (L110) | `PROJECT_STATUS_CHANGED` | `Project` | `Normal` | `ActorUserId` (PM/Admin đổi) | Toàn bộ thành viên hoạt động (`ProjectMembers` + PM) | Có | Có (`ProjectNotificationEnabled`) | `null` | `"Trạng thái dự án đã thay đổi"` | `"Dự án '{ProjectName}' đã chuyển trạng thái từ '{FromStatus}' sang '{ToStatus}'."` | `ProjectId` |
| **4** | `TaskCreatedEvent` | `TaskChangeNotificationHandler.cs` | `CreateTaskCommandHandler.cs` (L190) | `TASK_CREATED` | `Task` | `Normal` | `ActorUserId` (Reporter) | Assignees được gán khi tạo | Có | **Không** (Luôn bật) | `null` | `"Task mới được tạo"` | `"{ActorName} đã tạo task '{TaskTitle}' và phân công cho bạn."` | `ProjectId`, `BoardId`, `TaskId` |
| **5** | `TaskAssignedEvent` | `TaskAssignedEventHandler.cs` | `AssignTaskCommandHandler.cs` (L95) | `TASK_ASSIGNED` | `Assignment` | `High` | `AssignedByUserId` (Người giao việc) | Danh sách `AssigneeEmployeeIds` | Có | **Không** (Luôn bật) | `null` | `"Phân công công việc mới"` | `"Bạn đã được phân công vào task '{TaskTitle}'."` | `ProjectId`, `BoardId`, `TaskId` |
| **6** | `TaskUnassignedEvent` | `TaskAssignmentNotificationHandler.cs` | `UnassignTaskCommandHandler.cs` (L75) | `TASK_UNASSIGNED` | `Assignment` | `Normal` | `ActorUserId` (Người gỡ) | Danh sách `RemovedAssigneeEmployeeIds` | Có | **Không** (Luôn bật) | `null` | `"Gỡ phân công công việc"` | `"Bạn đã được gỡ khỏi task '{TaskTitle}'."` | `ProjectId`, `BoardId`, `TaskId` |
| **7** | `TaskUpdatedEvent` | `TaskChangeNotificationHandler.cs` | `UpdateTaskCommandHandler.cs` (L155) | `TASK_UPDATED` | `Task` | `Normal` | `ActorUserId` (Người sửa) | Reporter, PM, Assignees, Watchers (khử trùng) | Có | **Không** (Luôn bật) | `null` | `"Task đã được cập nhật"` | `"Task '{TaskTitle}' đã được cập nhật các thông tin: {ChangedFields}."` | `ProjectId`, `BoardId`, `TaskId` |
| **8** | `TaskMovedEvent` | `TaskMovedEventHandler.cs` | `MoveTaskCommandHandler.cs` (L145) | `TASK_MOVED` | `Task` | `Normal` | `MovedByUserId` (Người kéo) | Reporter, PM, Assignees, Watchers (Bỏ qua nếu chuyển sang Done) | Có | **Không** (Luôn bật) | `null` | `"Công việc đã chuyển cột"` | `"Công việc '{TaskTitle}' đã được chuyển sang cột '{NewColumnName}'."` | `ProjectId`, `BoardId`, `TaskId` |
| **9** | `TaskCompletedEvent` (Thường) | `TaskAssignmentNotificationHandler.cs` | `MoveTaskCommandHandler.cs` (L150) | `TASK_COMPLETED` | `Assignment` | `Normal` | `ActorUserId` (Người kéo) | Reporter, PM, Assignees, Watchers | Có | **Không** (Luôn bật) | `null` | `"Task đã hoàn thành"` | `"Task '{TaskTitle}' đã được đánh dấu hoàn thành."` | `ProjectId`, `BoardId`, `TaskId` |
| **10** | `TaskCompletedEvent` (Duyệt) | `TaskAssignmentNotificationHandler.cs` | `MoveTaskCommandHandler.cs` (L150 khi oldStatus=Review) | `TASK_APPROVED` | `Assignment` | `High` | `ActorUserId` (PM/Reporter duyệt) | Reporter, PM, Assignees, Watchers | Có | **Không** (Luôn bật) | `null` | `"Phê duyệt hoàn thành công việc"` | `"Công việc '{TaskTitle}' đã được phê duyệt hoàn thành."` | `ProjectId`, `BoardId`, `TaskId` |
| **11** | `TaskCommentAddedEvent` | `TaskCommentAddedEventHandler.cs` | `AddCommentCommandHandler.cs` (L70) | `TASK_COMMENT_ADDED` hoặc `TASK_MENTIONED` | `Comment` / `Mention` | `Normal` / `High` | `AuthorUserId` (Người bình luận) | Tách riêng: Người được @mention nhận `TASK_MENTIONED`; Reporter + Assignees nhận `TASK_COMMENT_ADDED` | Có | Mention kiểm tra `MentionNotificationEnabled` | `null` | `"Bình luận mới"` hoặc `"Bạn được nhắc tên trong bình luận"` | `"{AuthorName}: {PreviewContent}"` | `ProjectId`, `TaskId` |
| **12** | `TaskCommentReplyAddedEvent` | `TaskCommentReplyAddedEventHandler.cs` | `ReplyCommentCommandHandler.cs` (L65) | `TASK_COMMENT_REPLIED` | `Comment` | `Normal` | `AuthorUserId` (Người trả lời) | Tác giả của bình luận cha (`ParentComment.AuthorUserId`) | Có | **Không** (Luôn bật) | `null` | `"Phản hồi bình luận mới"` | `"{AuthorName} đã trả lời bình luận của bạn trong task '{TaskTitle}'."` | `ProjectId`, `TaskId` |
| **13** | `TaskAttachmentChangedEvent` | `TaskChangeNotificationHandler.cs` | `AddAttachmentCommand` / `DeleteAttachmentCommand` | `TASK_ATTACHMENT_ADDED` / `TASK_ATTACHMENT_DELETED` | `Task` | `Normal` | `ActorUserId` (Người upload/xóa) | Reporter, PM, Assignees, Watchers | Có | **Không** (Luôn bật) | `null` | `"Tệp đính kèm mới"` / `"Tệp đính kèm đã bị xóa"` | `"Tệp '{FileName}' của task '{TaskTitle}' đã được thêm/xóa."` | `ProjectId`, `BoardId`, `TaskId` |
| **14** | `TaskChecklistChangedEvent` | `TaskChangeNotificationHandler.cs` | `ChecklistCommandHandlers` | `TASK_CHECKLIST_CHANGED` | `Task` | `Normal` | `ActorUserId` (Người thao tác) | Reporter, PM, Assignees, Watchers | Có | **Không** (Luôn bật) | `null` | `"Checklist task đã thay đổi"` | `"Checklist '{ChecklistTitle}' của task '{TaskTitle}' đã được cập nhật."` | `ProjectId`, `BoardId`, `TaskId` |
| **15** | Background Job Quét Hạn | `DeadlineNotificationService.cs` (L150) | `DeadlineNotificationService.cs` (Chạy ngầm định kỳ) | `TASK_DUE_SOON` | `Deadline` | `High` | `task.ReporterId` | Reporter, PM, Assignees, Watchers | **Không** | Có (`TaskReminderEnabled`) | `$"TASK:{task.Id}:DUE_SOON:{task.DueDate:O}"` | `"Task sắp đến hạn"` | `"Task '{task.Title}' sẽ đến hạn vào {task.DueDate:dd/MM/yyyy HH:mm} (UTC)."` | `ProjectId`, `BoardId`, `TaskId` |
| **16** | Background Job Quét Hạn | `DeadlineNotificationService.cs` (L210) | `DeadlineNotificationService.cs` (Chạy ngầm định kỳ) | `TASK_OVERDUE` | `Deadline` | `High` | `task.ReporterId` | Reporter, PM, Assignees, Watchers | **Không** | Có (`TaskReminderEnabled`) | `$"TASK:{task.Id}:OVERDUE:{task.DueDate:O}"` | `"Task đã quá hạn"` | `"Task '{task.Title}' đã quá hạn từ {task.DueDate:dd/MM/yyyy HH:mm} (UTC)."` | `ProjectId`, `BoardId`, `TaskId` |
| **17** | Background Job Quét Hạn Dự án | `DeadlineNotificationService.cs` (L235) | `DeadlineNotificationService.cs` (Chạy ngầm định kỳ) | `PROJECT_OVERDUE` | `Deadline` | `High` | `project.ManagerId` | Toàn bộ thành viên hoạt động (`ProjectMembers` + PM) | **Không** | Có (`TaskReminderEnabled`) | `$"PROJECT:{project.Id}:OVERDUE:{dateKey}"` | `"Dự án đã quá hạn"` | `"Dự án '{project.Name}' đã quá hạn kết thúc từ ngày {project.EndDate:dd/MM/yyyy}."` | `ProjectId` |

---

## 4.3. Các sự kiện mồ côi (Orphaned) & Thao tác nghiệp vụ không bắn thông báo

### 1. Sự kiện định nghĩa và có Handler nhưng KHÔNG CÓ NƠI NÀO PHÁT (Dead Code):
1. **`TaskPriorityChangedEvent`:** Định nghĩa tại `TaskChangeEvents.cs`, đăng ký xử lý tại `TaskChangeNotificationHandler.cs` (L48), nhưng tìm kiếm trong toàn bộ mã nguồn không có bất kỳ lệnh `new TaskPriorityChangedEvent(...)` nào! Khi sửa độ ưu tiên trong `UpdateTaskCommandHandler`, mã nguồn chỉ bắn sự kiện gộp `TaskUpdatedEvent`.
2. **`TaskDueDateChangedEvent`:** Định nghĩa tại `TaskChangeEvents.cs`, đăng ký xử lý tại `TaskChangeNotificationHandler.cs` (L54), nhưng hoàn toàn không nơi nào khởi tạo hay phát ra. Khi đổi DueDate, hệ thống chỉ phát `TaskUpdatedEvent`.

### 2. Sự kiện định nghĩa trong Enum nhưng KHÔNG CÓ CLASS SỰ KIỆN VÀ KHÔNG GỬI THÔNG BÁO:
1. **`NotificationType.ProjectCreated` (Giá trị 9) & `NotificationType.ProjectUpdated` (Giá trị 10):** Tồn tại trong enum, nhưng không có class sự kiện `ProjectCreatedEvent` hay `ProjectUpdatedEvent`.
2. Lệnh `CreateProjectCommandHandler` và `UpdateProjectCommandHandler` **HOÀN TOÀN KHÔNG PHÁT BẤT KỲ THÔNG BÁO NÀO**.

### 3. Danh sách các thao tác nghiệp vụ KHÔNG BẮN THÔNG BÁO (Dù người dùng mong đợi):
- **Import công việc hàng loạt (`BulkImportTasksCommand`):** Tạo ra hàng chục/hàng trăm task mới nhưng **0 thông báo** nào được bắn tới các Assignees.
- **Thêm / Bỏ theo dõi task (`ToggleTaskWatcherCommand`):** Không có thông báo.
- **Thêm / Xóa quan hệ phụ thuộc (`AddTaskDependencyCommand`, `RemoveTaskDependencyCommand`):** Người phụ trách task kế nhiệm hoàn toàn không được thông báo khi task tiền nhiệm được gán cho mình.
- **Hủy phân công hàng loạt khi xóa thành viên khỏi dự án:** Trong `RemoveProjectMemberCommandHandler.cs`, khi thành viên bị xóa, các task của họ bị gọi `assignment.Remove()` âm thầm, **không bắn `TaskUnassignedEvent`**.
- **Gia hạn thời gian dự án (`UpdateProjectCommand`):** Khi PM lùi hạn chót dự án, toàn bộ thành viên trong dự án không nhận được bất kỳ thông báo cập nhật nào.

---

## 4.4. Thuật toán phân giải người nhận (Recipient Resolution)

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Infrastructure/Services/TaskNotificationRecipientResolver.cs` (Dòng 18–72)
- `EnterpriseTaskManagement.Infrastructure/Services/ProjectNotificationRecipientResolver.cs` (Dòng 18–60)
- `EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs` (Dòng 50–120)

### Thuật toán giải quyết danh sách người nhận của một Task:
```mermaid
flowchart TD
    Start([Bắt đầu Resolve Task Recipients]) --> Step1[1. Lấy ReporterId của Task]
    Step1 --> Step2[2. Lấy ManagerId từ Project sở hữu Task]
    Step2 --> Step3[3. Lấy tất cả EmployeeId có IsActive=true từ TaskAssignments]
    Step3 --> Step4[4. Lấy tất cả EmployeeId có IsActive=true từ TaskWatchers]
    Step4 --> Step5[Gộp vào tập hợp candidateIds HashSet]
    Step5 --> Step6[5. Ánh xạ EmployeeProfile.Id & UserId sang Users.Id]
    Step6 --> Step7[6. Gộp trực tiếp directUserIds từ bảng Users]
    Step7 --> Step8[7. Lọc bỏ Guid.Empty và LOẠI TRỪ NGƯỜI GỬI: x != actorUserId]
    Step8 --> Step9[8. Khử trùng danh sách: Distinct]
    Step9 --> Step10[9. Đối chiếu bảng NotificationSettings]
    Step10 --> Finish([Danh sách TargetUserIds cuối cùng])
```

### Chi tiết cách ánh xạ `EmployeeProfile.Id -> Users.Id`:
Do trong hệ thống, các bảng nghiệp vụ cũ và mới có sự pha trộn giữa việc lưu `EmployeeProfile.Id` và `User.Id`, mã nguồn xử lý triệt để tại dòng 45–65 của `TaskNotificationRecipientResolver.cs`:
```csharp
var userIdsFromProfiles = await _db.EmployeeProfiles
    .AsNoTracking()
    .Where(x => x.IsActive && (candidateIds.Contains(x.Id) || candidateIds.Contains(x.UserId)))
    .Select(x => x.UserId)
    .ToListAsync(cancellationToken);

var directUserIds = await _db.Users
    .AsNoTracking()
    .Where(u => candidateIds.Contains(u.Id))
    .Select(u => u.Id)
    .ToListAsync(cancellationToken);

return userIdsFromProfiles
    .Concat(directUserIds)
    .Where(x => x != Guid.Empty && x != actorUserId)
    .Distinct()
    .ToArray();
```
Nhờ cơ chế này, dù bảng `TaskAssignment` lưu `EmployeeProfile.Id` hay `User.Id`, hệ thống đều phân giải chính xác ra `User.Id` để gửi thông báo và Realtime.

---

## 4.5. Cơ chế khử trùng & Xử lý sự kiện kép

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskMoveEvent/TaskMovedEventHandler.cs` (Dòng 30–40)
- `EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs` (Dòng 155–230)

### 1. Cơ chế chống bắn trùng 2 thông báo khi Kéo task sang `Done`:
Khi người dùng kéo thả task sang cột Done, hệ thống phát sinh đồng thời 2 sự kiện: `TaskMovedEvent` và `TaskCompletedEvent`.
Để ngăn chặn người nhận bị spam 2 thông báo liên tiếp cho 1 thao tác, tại `TaskMovedEventHandler.cs` dòng 32–38 có cơ chế chặn chủ động:
```csharp
// Nếu chuyển sang cột Done thì TaskCompletedEvent đã gửi thông báo hoàn thành,
// tránh bắn trùng 2 thông báo cùng lúc cho 1 thao tác kéo thả.
if (notification.NewStatus == Domain.Enums.TaskManagementEnum.TaskStatus.Done &&
    notification.OldStatus != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
{
    return;
}
```
-> `TaskMovedEventHandler` sẽ tự động thoát (early return), nhường quyền gửi thông báo duy nhất cho `TaskCompletedEvent` (với nội dung chúc mừng hoàn thành hoặc phê duyệt hoàn thành).

### 2. Cơ chế khóa chống trùng cấp Database (`DeduplicationKey`):
Đối với các job quét hạn chạy ngầm lặp đi lặp lại (`DeadlineNotificationService`), khóa `DeduplicationKey` được sử dụng:
- Trước khi chèn bản ghi, `NotificationService` kiểm tra:
  ```csharp
  if (!string.IsNullOrWhiteSpace(deduplicationKey)) {
      var duplicateExists = await _db.Notifications.AsNoTracking()
          .AnyAsync(x => x.DeduplicationKey == deduplicationKey, cancellationToken);
      if (duplicateExists) return;
  }
  ```
- Nếu có hai tiến trình chạy song song cùng vượt qua bước kiểm tra trên, tầng cơ sở dữ liệu PostgreSQL sẽ kích hoạt **Unique Constraint Violation (`PostgresErrorCodes.UniqueViolation`)**. `NotificationService` bắt ngoại lệ `DbUpdateException` và bỏ qua nhẹ nhàng (graceful skip), ghi log Info mà không gây crash hệ thống.

---

## 4.6. Kênh phân phối, Push Notification & Tính toàn vẹn giao dịch

### 1. Kênh In-App & SignalR:
- Bản ghi thông báo được lưu vào bảng `Notifications` và `NotificationRecipients`.
- Đẩy Realtime thông qua `NotificationNotifier.cs` (Dòng 14–22):
  ```csharp
  public Task NotificationReceivedAsync(Guid userId, NotificationItem item, CancellationToken cancellationToken)
      => _hub.Clients.Group(ChatHub.UserGroup(userId))
             .SendAsync("NotificationReceived", item, cancellationToken);
  ```
  - **Lưu ý thực tế:** Hệ thống sử dụng chung `ChatHub` (`IHubContext<ChatHub>`) thay vì một NotificationHub độc lập. Tên group là `user_{userId}`, tên sự kiện client lắng nghe là `"NotificationReceived"`.

### 2. Web Push Notification:
- **(C) HIỆN TRẠNG THỰC TẾ: DEAD CODE / KHÔNG ĐƯỢC KÍCH HOẠT.**
- Lớp `WebPushService.cs` (`IWebPushService`) có tồn tại và được đăng ký DI trong `Program.cs` (`AddSingleton<IWebPushService, WebPushService>()`).
- Tuy nhiên, trong toàn bộ luồng gửi thông báo `NotificationService.cs`, `IWebPushService` **HOÀN TOÀN KHÔNG ĐƯỢC INJECT VÀ KHÔNG ĐƯỢC GỌI**. Người dùng dù có bật `PushEnabled = true` trong cài đặt thì trình duyệt cũng không nhận được Web Push thực tế.

### 3. Tính toàn vẹn giao dịch (Transaction Lifecycle):
- Khi một nghiệp vụ (ví dụ: `MoveTaskCommand`) hoàn tất, nó gọi `await _unitOfWork.SaveChangesAsync(cancellationToken)` để commit dữ liệu nghiệp vụ vào Database trước.
- Sau khi commit thành công, MediatR mới kích hoạt các `INotificationHandler` (như `TaskMovedEventHandler`, `TaskAssignmentNotificationHandler`).
- Trong các handler, việc lưu `Notification` diễn ra trong một DbContext/Transaction tách biệt.
- Toàn bộ khối lệnh gửi thông báo được bọc trong `try / catch`:
  ```csharp
  catch (Exception ex) {
      _logger.LogError(ex, "Failed to send assignment notification...");
  }
  ```
- **Hệ quả:** Nếu việc gửi thông báo qua SignalR hoặc ghi bảng Notification gặp lỗi, **nghiệp vụ chính (tạo task, đổi cột, phân công) HOÀN TOÀN KHÔNG BỊ ROLLBACK**. Tính nhất quán của nghiệp vụ luôn được bảo toàn độc lập với thông báo.

---

# PHẦN 5. PHÂN QUYỀN THỰC TẾ (RBAC & RESOURCE-BASED)

## 5.1. Ma trận phân quyền hành động

Dẫn chứng mã nguồn:
- `EnterpriseTaskManagement.Api/Controllers/Project/ProjectController.cs`
- `EnterpriseTaskManagement.Api/Controllers/Tasks/TaskController.cs`
- `EnterpriseTaskManagement.Application/Handle/Project/...`
- `EnterpriseTaskManagement.Application/Handle/Tasks/...`
- `EnterpriseTaskManagement.Domain/Constants/Permissions.cs`

### Bảng Ma trận Quyền theo Vai trò & Hành vi Thực thi

| Hành vi thao tác | SuperAdmin / Admin | Quản lý dự án (PM) | Người giao việc (Reporter) | Người làm (Assignee) | Thành viên dự án | Người ngoài dự án | Tầng thực thi & Permission Code | Đánh dấu chặn FE / BE |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- | :---: |
| **Tạo dự án mới** | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | Bị chặn | `[Authorize(Policy = "PROJECT.CREATE")]` tại Controller | **(A)** BE chặn cứng |
| **Cập nhật dự án / Gia hạn** | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | Bị chặn | `UpdateProjectCommandHandler` kiểm tra `isManager || isAdmin` | **(A)** BE chặn cứng |
| **Đổi trạng thái dự án** | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | Bị chặn | `ChangeProjectStatusCommandHandler` kiểm tra `isManager || isAdmin` | **(A)** BE chặn cứng |
| **Thêm thành viên dự án** | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | Bị chặn | `AddProjectMemberCommandHandler` kiểm tra `PROJECT.MANAGE_MEMBERS` | **(A)** BE chặn cứng |
| **Gỡ thành viên dự án** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | **LỖ HỔNG:** Không có Policy kiểm tra quyền ở Controller và Handler! | **(B)** Chỉ FE khóa, BE mở hoàn toàn! |
| **Tạo công việc (Task)** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | Bị chặn | Phải là thành viên dự án (`_projectMemberRepository.IsMemberAsync`) | **(A)** BE chặn cứng |
| **Import task hàng loạt** | Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | Bị chặn | Phải là thành viên dự án | **(A)** BE chặn cứng |
| **Sửa Tiêu đề / Mô tả Task** | Cho phép | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | `UpdateTaskCommandHandler` kiểm tra quyền sở hữu | **(A)** BE chặn cứng |
| **Sửa Hạn chót (DueDate) Task** | Cho phép | Cho phép | Cho phép | **Cho phép ở BE!** | Bị chặn | Bị chặn | BE: `isAssignee` vẫn lọt qua! FE: khóa theo `canEditSchedule`. | **(B)** Chỉ FE khóa với Assignee |
| **Giao việc / Hủy giao việc** | Cho phép | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | `AssignTaskCommandHandler` kiểm tra `isAdmin || isManager || isReporter` | **(A)** BE chặn cứng |
| **Kéo task từ Todo -> InProgress**| Cho phép | Cho phép | Cho phép | Cho phép | Cho phép | Bị chặn | Thành viên dự án được kéo | **(A)** BE chặn cứng |
| **Kéo task từ Review -> Done** | Cho phép | Cho phép | Cho phép | **Bị chặn** | Bị chặn | Bị chặn | `MoveTaskCommandHandler` L125: Bắt buộc `isManager || isReporter || isAdmin` | **(A)** BE chặn cứng |
| **Kéo trực tiếp InProgress -> Done**| Cho phép| Cho phép | Cho phép | **Cho phép!** | **Cho phép!**| Bị chặn | **LỖ HỔNG:** Bỏ qua gateway vì `oldStatus != Review`! | **(B)** Chỉ FE hạn chế |
| **Thêm / Xóa Phụ thuộc** | Cho phép | Cho phép | Cho phép | Bị chặn | Bị chặn | Bị chặn | `AddTaskDependencyCommandHandler` kiểm tra quyền sửa task | **(A)** BE chặn cứng |

---

# PHẦN 6. ĐIỂM BẤT NHẤT, LỖ HỔNG & MÂU THUẪN NGHIỆP VỤ

Dưới đây là bảng đối soát trung thực 100% các điểm bất cập, mâu thuẫn và lỗ hổng bảo mật/nghiệp vụ được phát hiện trong mã nguồn:

### 1. Trạng thái dự án không thực sự ràng buộc thao tác task ở Backend
- **Dẫn chứng:** `CreateTaskCommandHandler.cs` (L104), `MoveTaskCommandHandler.cs` (L50–80), `BulkImportTasksCommandHandler.cs` (L69).
- **Mô tả:** Backend chỉ kiểm tra `project.EndDate < DateTime.UtcNow`. Khi dự án ở trạng thái `Completed`, `Cancelled` hay `OnHold`, Backend vẫn cho phép gọi API tạo task, import task và kéo thả task bình thường. Riêng `MoveTaskCommandHandler` thậm chí không kiểm tra cả `EndDate`.
- **Hậu quả:** Bất kỳ ai sử dụng Postman/curl đều có thể chỉnh sửa dữ liệu, tạo task, đổi cột của các dự án đã hoàn thành hoặc đã bị hủy.
- **Mức độ:** **CAO**.

### 2. Bỏ qua cổng phê duyệt nghiệm thu (Approval Bypass) và Nhân viên tự duyệt
- **Dẫn chứng:** `MoveTaskCommandHandler.cs` (L121–134).
- **Mô tả:**
  1. Kiểm tra nghiệm thu chỉ kích hoạt khi `oldStatus == TaskStatus.Review`. Nếu nhân viên kéo thẳng từ `InProgress` sang `Done` (nhảy cóc qua cột Review), toàn bộ bước kiểm tra quyền bị bỏ qua.
  2. Không có ràng buộc `Approver != Assignee`. Nếu nhân viên tự tạo task (họ là `ReporterId`), họ tự gán cho mình, họ có thể tự kéo từ `Review` sang `Done` vì mã nguồn kiểm tra `isReporter == true`.
- **Hậu quả:** Nhân viên tự tạo việc ảo, tự làm và tự đóng việc mà cấp quản lý không thể kiểm soát.
- **Mức độ:** **CAO**.

### 3. Bất nhất kiểm tra WIP Limit giữa Tạo task, Kéo task và Import
- **Dẫn chứng:** `CreateTaskCommandHandler.cs` (L132) so với `MoveTaskCommandHandler.cs` (L50–90) và `BulkImportTasksCommandHandler.cs` (L70–120).
- **Mô tả:** Chỉ có luồng `CreateTask` đơn lẻ kiểm tra `WipLimit`. Luồng kéo thả `MoveTask` và luồng Import hàng loạt `BulkImportTasks` hoàn toàn bỏ qua `WipLimit`.
- **Hậu quả:** Giới hạn WIP bị phá vỡ hoàn toàn khi kéo thả hoặc import từ Excel/CSV.
- **Mức độ:** **TRUNG BÌNH**.

### 4. Quản lý dự án (`ManagerId`) không tự động nằm trong `ProjectMembers`
- **Dẫn chứng:** `CreateProjectCommandHandler.cs` (L106–115).
- **Mô tả:** Vòng lặp thêm thành viên chỉ duyệt qua `request.MemberIds.Distinct()`. `ManagerId` không được tự động thêm vào bảng `ProjectMembers`.
- **Hậu quả:** Nếu người tạo không điền PM vào danh sách thành viên, PM không thể được phân công việc (`AssignTask`) vì API kiểm tra thành viên dự án sẽ báo lỗi.
- **Mức độ:** **TRUNG BÌNH**.

### 5. Ràng buộc ngày dự án một chiều khi cập nhật (`UpdateProject`)
- **Dẫn chứng:** `UpdateProjectCommandHandler.cs` (L67–80).
- **Mô tả:** Khi rút ngắn `EndDate`, hệ thống kiểm tra task vượt quá ngày mới. Nhưng khi dời `StartDate` về sau, hệ thống không hề kiểm tra xem có task nào có `StartDate < newStartDate` hay không.
- **Hậu quả:** Dự án bắt đầu vào 15/12 nhưng có các task bên trong bắt đầu từ 01/12. Dữ liệu bị phi logic thời gian.
- **Mức độ:** **THẤP**.

### 6. Phụ thuộc công việc (Task Dependency) không ràng buộc logic thời gian
- **Dẫn chứng:** `AddTaskDependencyCommandHandler.cs` (L40–80) và `MoveTaskCommandHandler.cs` (L109–118).
- **Mô tả:** Quan hệ Finish-to-Start không kiểm tra `Predecessor.DueDate <= Successor.StartDate`. Hệ thống cho phép task tiền nhiệm kết thúc sau task kế nhiệm. Đồng thời, phụ thuộc không chặn khi bắt đầu làm task kế nhiệm (`InProgress`), mà chỉ chặn ở bước cuối cùng (`Done`).
- **Hậu quả:** Không phản ánh đúng nguyên lý biểu đồ Gantt / CPM của quản lý dự án doanh nghiệp.
- **Mức độ:** **TRUNG BÌNH**.

### 7. Lỗ hổng bảo mật nghiêm trọng tại Endpoint Gỡ thành viên (`RemoveMember`)
- **Dẫn chứng:** `ProjectController.cs` (L275) và `RemoveProjectMemberCommandHandler.cs` (L45–70).
- **Mô tả:** Endpoint `DELETE /api/projects/{projectId}/members/{userId}` không có policy kiểm tra quyền và handler không kiểm tra role.
- **Hậu quả:** Bất kỳ nhân viên nào đăng nhập hệ thống cũng có thể xóa bất kỳ ai (kể cả PM) ra khỏi dự án. Đồng thời toàn bộ task của người đó bị tự động hủy phân công mà không có thông báo.
- **Mức độ:** **CAO**.

### 8. Chênh lệch (Desync) giữa `TaskItem.Status` và `TaskItem.ColumnId`
- **Dẫn chứng:** `MoveTaskCommandHandler.cs` (L74–81).
- **Mô tả:** Nếu cột có `ColumnType == Custom`, `newStatus` bị gán `null`. Khi lưu vào cơ sở dữ liệu, `ColumnId` trỏ sang cột mới nhưng `Status` vẫn mang giá trị của cột cũ.
- **Hậu quả:** Sai lệch báo cáo thống kê tiến độ dự án (báo cáo đếm theo `Status`, giao diện Kanban hiển thị theo `ColumnId`).
- **Mức độ:** **TRUNG BÌNH**.

### 9. Code lặp (Duplication) logic Validation thay vì dùng chung
- **Dẫn chứng:** `CreateTaskCommandHandler.cs`, `UpdateTaskCommandHandler.cs`, `BulkImportTasksCommandHandler.cs`.
- **Mô tả:** Các kiểm tra ngày tháng, kiểm tra hạn dự án, kiểm tra thành viên dự án được viết lặp đi lặp lại bằng mã thủ công trong từng handler thay vì đóng gói vào một Domain Service hoặc Validator tái sử dụng.
- **Hậu quả:** Khó bảo trì, sửa lỗi chỗ này sót chỗ khác (như việc sửa kiểm tra WIP ở CreateTask nhưng sót ở MoveTask).
- **Mức độ:** **THẤP**.

### 10. Sự kiện thông báo chết (Dead Code) và Web Push không hoạt động
- **Dẫn chứng:** `TaskChangeEvents.cs` (`TaskPriorityChangedEvent`, `TaskDueDateChangedEvent`), `EnterpriseTaskManagement.Infrastructure/Services/WebPushService.cs`.
- **Mô tả:** 
  1. Hai event `TaskPriorityChangedEvent` và `TaskDueDateChangedEvent` có handler nhưng không có command nào phát ra.
  2. Dịch vụ WebPush được đăng ký DI nhưng không được gọi ở bất kỳ đâu trong `NotificationService`.
- **Hậu quả:** Gây hiểu lầm cho đội ngũ phát triển về tính năng thông báo đẩy; code rác tồn tại trong mã nguồn.
- **Mức độ:** **THẤP**.

---

# PHẦN 7. SƠ ĐỒ LUỒNG HỆ THỐNG (MERMAID)

## 7.1. Sơ đồ trạng thái Dự án (Project Lifecycle State Machine)

```mermaid
stateDiagram-v2
    [*] --> Planning: CreateProjectCommand (Mặc định)
    Planning --> Active: Start (PM / Admin)
    Active --> OnHold: Hold (Yêu cầu lý do)
    OnHold --> Active: Resume
    Active --> Completed: Complete (Không kiểm tra task tồn đọng!)
    OnHold --> Completed: Complete
    Active --> Cancelled: Cancel (Yêu cầu lý do)
    Planning --> Cancelled: Cancel
    OnHold --> Cancelled: Cancel
    Completed --> Active: Reopen
    Cancelled --> Active: Reopen
```

## 7.2. Sơ đồ trạng thái Công việc & Cổng nghiệm thu (Task State Machine)

```mermaid
stateDiagram-v2
    [*] --> Todo: CreateTaskCommand
    Todo --> InProgress: Kéo thả (MoveTask)
    InProgress --> Todo: Kéo thả (MoveTask)
    InProgress --> Review: Kéo thả (MoveTask)
    
    state "Kiểm duyệt (Review)" as Review
    state "Hoàn thành (Done)" as Done
    
    Review --> Done: PM / Reporter phê duyệt (Approve)
    Review --> InProgress: PM / Reporter từ chối (RejectTaskReview)
    
    InProgress --> Done: [LỖ HỔNG BE] Kéo trực tiếp bỏ qua Review (Không ai duyệt)
    Todo --> Done: [LỖ HỔNG BE] Kéo trực tiếp bỏ qua Review
```

## 7.3. Sơ đồ tuần tự toàn bộ luồng (End-to-End Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor PM as Quản lý dự án (PM)
    actor Dev as Nhân viên (Assignee)
    participant BE as Backend (.NET 8)
    participant DB as PostgreSQL Database
    participant Hub as SignalR (ChatHub)
    participant Job as DeadlineNotificationService

    Note over PM, DB: 1. KHỞI TẠO DỰ ÁN & THÀNH VIÊN
    PM->>BE: POST /api/projects (Tên, Mã, StartDate, EndDate, MemberIds)
    BE->>DB: Lưu Project (Status=Planning) + KanbanBoard + 4 Cột mặc định
    BE-->>PM: Tạo dự án thành công (KHÔNG gửi thông báo cho Member)

    Note over PM, DB: 2. TẠO TASK & PHÂN CÔNG
    PM->>BE: POST /api/tasks (Title, ColumnId=Todo, AssigneeIds=[Dev])
    BE->>DB: Kiểm tra EndDate, Board, Column, WIP -> Lưu TaskItem + TaskAssignment
    BE->>Hub: Phát TaskCreatedEvent -> Gửi Realtime "TASK_CREATED"
    Hub-->>Dev: Hiển thị Popup / Chuông thông báo phân công mới

    Note over Dev, DB: 3. THỰC HIỆN CÔNG VIỆC & KÉO THẢ
    Dev->>BE: PUT /api/tasks/{id}/move (ColumnId=InProgress)
    BE->>DB: Cập nhật Position, Status=InProgress
    BE->>Hub: Phát TaskMovedEvent -> Thông báo cho PM "TASK_MOVED"
    
    Dev->>BE: PUT /api/tasks/{id}/move (ColumnId=Review)
    BE->>DB: Cập nhật Position, Status=Review
    BE->>Hub: Phát TaskMovedEvent -> Thông báo cho PM "TASK_MOVED"

    Note over PM, DB: 4. NGHIỆM THU & PHÊ DUYỆT
    PM->>BE: PUT /api/tasks/{id}/move (ColumnId=Done)
    BE->>DB: Kiểm tra: oldStatus==Review && (isManager || isReporter)
    BE->>DB: Kiểm tra: Tất cả Predecessor Dependencies phải Done
    BE->>DB: Cập nhật Status=Done, CompletedAt=UtcNow
    BE->>Hub: Phát TaskCompletedEvent -> Thông báo cho Dev "TASK_APPROVED"
    Hub-->>Dev: Nhận thông báo task đã được duyệt hoàn thành!

    Note over Job, Dev: 5. JOB NỀN CẢNH BÁO QUÁ HẠN (Định kỳ)
    loop Mỗi 30-60 phút
        Job->>DB: Quét các task có DueDate <= UtcNow && Status != Done
        Job->>DB: Ghi bản ghi Notification (DeduplicationKey: TASK:id:OVERDUE:date)
        Job->>Hub: Gửi Realtime "TASK_OVERDUE"
        Hub-->>Dev: Chuông báo "Task đã quá hạn!"
        Hub-->>PM: Chuông báo "Task đã quá hạn!"
    end
```

---

# PHỤ LỤC A: DANH MỤC FILE ĐÃ ĐỐI SOÁT & TRÍCH DẪN

### 1. Tầng Domain (Domain Layer):
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs`
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/ProjectMember.cs`
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/KanbanBoard.cs`
- `EnterpriseTaskManagement.Domain/Entities/ProjectManagement/KanbanColumn.cs`
- `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskItem.cs`
- `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskAssignment.cs`
- `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskWatcher.cs`
- `EnterpriseTaskManagement.Domain/Entities/Tasks/TaskDependency.cs`
- `EnterpriseTaskManagement.Domain/Entities/Notifications/Notification.cs`
- `EnterpriseTaskManagement.Domain/Entities/Notifications/NotificationRecipient.cs`
- `EnterpriseTaskManagement.Domain/Entities/Identity/NotificationSetting.cs`
- `EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectStatus.cs`
- `EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ColumnType.cs`
- `EnterpriseTaskManagement.Domain/Enums/TaskManagementEnum/TaskStatus.cs`
- `EnterpriseTaskManagement.Domain/Enums/NotificationEnum/NotificationType.cs`

### 2. Tầng Application (Application Layer):
- `EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Project/Command/UpdateProject/UpdateProjectCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Project/Command/AddProjectMember/AddProjectMemberCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Project/Command/RemoveProjectMember/RemoveProjectMemberCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/CreateTask/CreateTaskCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/UpdateTask/UpdateTaskCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/AssignTask/AssignTaskCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/RejectTaskReview/RejectTaskReviewCommandHandler.cs`
- `EnterpriseTaskManagement.Application/Handle/Tasks/Command/AddTaskDependency/AddTaskDependencyCommandHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Projects/ProjectNotificationEvents.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Projects/ProjectNotificationEventHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignmentEvents.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskChangeEvents.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskChangeNotificationHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignEvent/TaskAssignedEventHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskMoveEvent/TaskMovedEventHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskCommentEvent/TaskCommentAddedEventHandler.cs`
- `EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskCommentEvent/TaskCommentReplyAddedEventHandler.cs`

### 3. Tầng Infrastructure & API:
- `EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/TaskNotificationRecipientResolver.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/ProjectNotificationRecipientResolver.cs`
- `EnterpriseTaskManagement.Infrastructure/Services/WebPushService.cs`
- `EnterpriseTaskManagement.Infrastructure/BackgroundServices/DeadlineNotificationService.cs`
- `EnterpriseTaskManagement.API/Hubs/NotificationNotifier.cs`
- `EnterpriseTaskManagement.API/Hubs/ChatHub.cs`
- `EnterpriseTaskManagement.Api/Controllers/Project/ProjectController.cs`
- `EnterpriseTaskManagement.Api/Controllers/Tasks/TaskController.cs`
- `EnterpriseTaskManagement.API/Program.cs`

### 4. Giao diện Frontend (Frontend React):
- `D:\FeManagement\src\views\kanban\KanbanBoard.tsx`
- `D:\FeManagement\src\views\kanban\components\TaskDetailModal.tsx`
- `D:\FeManagement\src\views\kanban\components\CreateTaskModal.tsx`
- `D:\FeManagement\src\services\projectService.ts`
- `D:\FeManagement\src\services\taskService.ts`

---

# PHỤ LỤC B: BẢNG ĐỐI SOÁT CÁC MỤC KHÔNG CÓ TRONG CODE / CHƯA XÁC NHẬN

| Hạng mục đối soát | Trạng thái xác nhận | Dẫn chứng & Lý do kỹ thuật |
| :--- | :---: | :--- |
| **API Quản lý Cột Kanban (Thêm/Sửa/Xóa cột tùy chỉnh)** | `KHÔNG CÓ TRONG CODE` | Tìm kiếm trong toàn bộ Controllers, Application Commands: Không có endpoint hay handler nào cho cột Kanban. 4 cột được cố định trong mã nguồn C#. |
| **Kiểm tra Task tồn đọng khi Đóng/Hoàn thành Dự án** | `KHÔNG CÓ TRONG CODE` | `Project.Complete()` và `ChangeProjectStatusCommandHandler.cs` không truy vấn repository task, đổi trạng thái dự án bất chấp trạng thái các task bên trong. |
| **Ràng buộc ngày tháng giữa Predecessor và Successor** | `KHÔNG CÓ TRONG CODE` | `AddTaskDependencyCommandHandler.cs` chỉ kiểm tra chu trình (cycle), không kiểm tra `predecessor.DueDate <= successor.StartDate`. |
| **API / Nghiệp vụ Quản lý Subtask riêng biệt** | `KHÔNG CÓ TRONG CODE` | Chỉ có trường `ParentTaskId` trong entity `TaskItem`, không có controller, service, hay logic ràng buộc hoàn thành cha - con. |
| **Thông báo khi Tạo Dự án & Cập nhật Dự án** | `KHÔNG CÓ TRONG CODE` | `CreateProjectCommandHandler.cs` và `UpdateProjectCommandHandler.cs` không gọi `_publisher.Publish(...)`, không có event tương ứng. |
| **Gửi Email thông báo khi có sự kiện Task** | `KHÔNG CÓ TRONG CODE` | Mặc dù entity `NotificationSetting` có trường `EmailEnabled`, nhưng luồng xử lý trong `NotificationService.cs` chỉ gửi qua Database và SignalR, không gọi EmailService. |
| **Tự động kích hoạt Web Push Notification** | `KHÔNG CÓ TRONG CODE` | `WebPushService` được đăng ký trong DI nhưng không được tiêm (inject) vào bất kỳ Notification Handler hay NotificationService nào. |
| **Kiểm tra ngày bắt đầu dự án khi dời lùi StartDate** | `KHÔNG CÓ TRONG CODE` | `UpdateProjectCommandHandler.cs` chỉ kiểm tra `CountTasksExceedingEndDateAsync`, hoàn toàn không kiểm tra task vi phạm `StartDate`. |
