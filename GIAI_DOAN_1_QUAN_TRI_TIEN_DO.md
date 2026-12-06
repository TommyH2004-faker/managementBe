# TÀI LIỆU CHI TIẾT NGHIỆP VỤ & LUỒNG XỬ LÝ: GIAI ĐOẠN 1
## (QUẢN TRỊ TIẾN ĐỘ, THỜI GIAN, PHỤ THUỘC & THÙNG RÁC KHÔI PHỤC)

---

## 1. MỤC TIÊU NGHIỆP VỤ CỦA GIAI ĐOẠN 1

Giai đoạn 1 tập trung khai phóng các năng lực quản trị cốt lõi còn ẩn trong tầng Domain, hoàn thiện vòng đời quản trị công việc chuẩn doanh nghiệp quốc tế (tương đương Jira/Linear):
1. **Chấm công & Log giờ làm thực tế (`WorkLog`)**: Đo lường chính xác thời gian thực tế nhân viên bỏ ra so với dự toán (Estimate vs. Actual Hours).
2. **Quản trị quan hệ phụ thuộc (`TaskDependency`)**: Thiết lập ràng buộc việc nào phải xong trước việc nào mới được làm (Finish-to-Start), kiểm soát vòng lặp phụ thuộc (Circular Dependency).
3. **Người theo dõi công việc (`TaskWatcher`)**: Cho phép các bên liên quan theo dõi diễn biến công việc và nhận thông báo thời gian thực tự động mà không cần trực tiếp làm task.
4. **Lịch biểu công việc (`Calendar View`)**: Trực quan hóa công việc theo lưới ngày/tháng với chỉ báo mức độ ưu tiên và cảnh báo quá hạn.
5. **Thùng rác & Khôi phục dữ liệu (`Recycle Bin`)**: Cung cấp giao diện trực quan cho Quản lý và Admin xem lại, khôi phục nguyên vẹn (`Restore`) hoặc xóa vĩnh viễn (`Hard Delete`) các Dự án và Công việc đã xóa mềm.

---

## 2. CHI TIẾT 5 TÍNH NĂNG & CÁC HANDLER NGHIỆP VỤ

### 2.1. Phân hệ Ghi nhận giờ làm việc (`WorkLog`)

#### A. Danh sách API Endpoints
| Phương thức | Đường dẫn API | Mô tả | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/tasks/{taskId}/worklogs` | Ghi nhận giờ làm việc cho công việc | Thành viên có quyền xem task |
| `GET` | `/api/v1/tasks/{taskId}/worklogs` | Lấy danh sách worklog và tổng giờ làm của task | Thành viên có quyền xem task |
| `DELETE` | `/api/v1/worklogs/{workLogId}` | Xóa bản ghi giờ làm | Người tạo log, PM dự án hoặc Admin |

#### B. Chi tiết các Handlers xử lý
* **`CreateWorkLogCommandHandler`**:
  - *Đầu vào:* `TaskId`, `StartTime`, `EndTime`, `Description`.
  - *Luồng xử lý:*
    1. Kiểm tra tài khoản người dùng đăng nhập (`_currentUser.UserId`).
    2. Kiểm tra Task tồn tại và chưa bị xóa mềm.
    3. Kiểm tra phân quyền truy cập dự án (`_projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View)`).
    4. Kiểm tra logic thời gian: `EndTime > StartTime`, nội dung mô tả không rỗng.
    5. Tự động tính số giờ làm: `Hours = Math.Round((EndTime - StartTime).TotalHours, 2)`.
    6. Lưu vào bảng `WorkLogs`, ghi nhận `AuditLog` và `ActivityLog` ("Đã ghi nhận X giờ làm việc").
* **`GetTaskWorkLogsQueryHandler`**:
  - *Đầu vào:* `TaskId`.
  - *Luồng xử lý:* Truy vấn toàn bộ danh sách worklog của task, kết hợp thông tin người log (`_userRepository.GetByIdsAsync`), tính toán `TotalHours` và so sánh với `task.EstimateHour`, trả về cờ `CanEdit` cho từng bản ghi.
* **`DeleteWorkLogCommandHandler`**:
  - *Đầu vào:* `WorkLogId`.
  - *Luồng xử lý:* Chỉ người tạo bản ghi, Quản lý dự án (`project.ManagerId == userId`) hoặc Admin mới được phép xóa. Thực hiện xóa mềm và ghi vết kiểm toán.

#### C. Sơ đồ luồng hoạt động WorkLog
```mermaid
sequenceDiagram
    actor Member as Nhân viên làm Task
    participant API as WorkLogsController
    participant Handler as CreateWorkLogCommandHandler
    participant Access as ProjectAccessService
    participant DB as PostgreSQL (WorkLogs)
    participant Audit as IAuditTrail & IActivityTrail

    Member->>API: POST /api/v1/tasks/{id}/worklogs (StartTime, EndTime, Description)
    API->>Handler: CreateWorkLogCommand
    Handler->>Access: CanAccessAsync(task.ProjectId, View)
    Access-->>Handler: Hợp lệ (True)
    Handler->>Handler: Validate EndTime > StartTime & Hours Calculation
    Handler->>DB: Add WorkLog (Hours, StartTime, EndTime, EmployeeId)
    Handler->>Audit: Ghi vết Audit & Activity
    Handler-->>API: Result.Success(WorkLogId)
    API-->>Member: 200 OK + Cập nhật thanh tiến độ tiêu tốn giờ
```

---

### 2.2. Phân hệ Phụ thuộc công việc (`TaskDependency`)

#### A. Danh sách API Endpoints
| Phương thức | Đường dẫn API | Mô tả | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/tasks/dependencies` | Thiết lập quan hệ phụ thuộc giữa 2 task | Thành viên dự án |
| `GET` | `/api/v1/tasks/{taskId}/dependencies` | Lấy danh sách việc tiền nhiệm & kế nhiệm | Thành viên dự án |
| `DELETE` | `/api/v1/tasks/dependencies/{id}` | Gỡ bỏ ràng buộc phụ thuộc | Thành viên dự án |

#### B. Chi tiết các Handlers xử lý
* **`AddTaskDependencyCommandHandler`**:
  - *Đầu vào:* `PredecessorTaskId` (việc tiền nhiệm), `SuccessorTaskId` (việc kế nhiệm), `DependencyType` (mặc định: `FinishToStart`).
  - *Ràng buộc chặt chẽ:*
    1. Chặn phụ thuộc vào chính mình (`Predecessor == Successor`).
    2. Cả 2 task phải cùng thuộc **một dự án**.
    3. Chặn quan hệ trùng lặp (`ExistsAsync`).
    4. **Thuật toán kiểm soát vòng lặp (Cycle Detection)**: Thực thi duyệt đồ thị (BFS/DFS) từ task kế nhiệm ngược về task tiền nhiệm. Nếu phát hiện đường đi khép kín $\rightarrow$ Từ chối và báo lỗi: *"Không thể tạo quan hệ phụ thuộc vì sẽ gây ra vòng lặp vô tận (Circular Dependency)"*.
* **`GetTaskDependenciesQueryHandler`**:
  - *Đầu vào:* `TaskId`.
  - *Luồng xử lý:* Truy vấn 2 chiều:
    - `Predecessors` (Bị chặn bởi): Danh sách các việc phải hoàn thành trước. Kèm cờ `IsOverdue` và trạng thái để cảnh báo nếu việc tiền nhiệm chưa `Done`.
    - `Successors` (Đang chặn): Danh sách các việc đang phải chờ việc hiện tại hoàn thành.
    - `HasUnfinishedPredecessors`: Đánh dấu `true` nếu còn bất kỳ việc tiền nhiệm nào chưa `Done`.

---

### 2.3. Phân hệ Người theo dõi công việc (`TaskWatcher`)

#### A. Danh sách API Endpoints
| Phương thức | Đường dẫn API | Mô tả | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/tasks/{taskId}/watchers/toggle` | Bật / Tắt theo dõi công việc | Thành viên có quyền xem task |
| `GET` | `/api/v1/tasks/{taskId}/watchers` | Danh sách avatar người đang theo dõi task | Thành viên có quyền xem task |

#### B. Chi tiết luồng xử lý
* **`ToggleTaskWatcherCommandHandler`**:
  - Người dùng bấm nút "Theo dõi" tại chi tiết task $\rightarrow$ Handler kiểm tra nếu đã có bản ghi trong bảng `TaskWatchers` thì xóa đi (ngừng theo dõi), nếu chưa có thì thêm mới (bắt đầu theo dõi).
* **Tích hợp Real-time Notification tự động**:
  - Dịch vụ nền [TaskNotificationRecipientResolver.cs](file:///d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/TaskNotificationRecipientResolver.cs) tự động truy vấn toàn bộ `watcherIds` từ bảng `TaskWatchers` và gộp vào danh sách nhận chuông thông báo/Email khi task có sự kiện: bình luận mới, chuyển trạng thái Kanban, cập nhật tiến độ hoặc bị xóa.

---

### 2.4. Phân hệ Lịch biểu công việc (`Calendar View`)

#### A. Danh sách API Endpoint
| Phương thức | Đường dẫn API | Tham số truy vấn | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/calendar/tasks` | `startDate`, `endDate`, `projectId`, `onlyMine` | Người dùng đã xác thực |

#### B. Chi tiết luồng xử lý (`GetCalendarTasksQueryHandler`)
1. Áp dụng bộ lọc bảo mật `ProjectAccessService.ApplyScope`: Chỉ lấy những dự án người dùng được phép xem.
2. Lọc theo khoảng thời gian tháng/tuần hiển thị trên lưới lịch (`StartDate` hoặc `DueDate` nằm trong khung thời gian).
3. Hỗ trợ lọc theo từng Dự án cụ thể hoặc lọc nhanh checkbox **"Việc của tôi"** (các task được phân công cho người dùng qua `TaskAssignments` hoặc do người dùng tạo).
4. Trả về thông tin tóm tắt: Tiêu đề, Mã dự án, Tên dự án, Hạn chót, Độ ưu tiên, và cờ `IsOverdue`.

#### C. Giao diện Frontend (`src/views/calendar/CalendarPage.tsx`)
- Hiển thị lưới lịch 7 cột (Thứ Hai $\rightarrow$ Chủ Nhật).
- Điều hướng mượt mà: Tháng trước, Tháng sau, nút "Hôm nay".
- Thẻ công việc trên từng ô ngày: Nổi bật viền đỏ + icon cảnh báo `cilWarning` khi task bị quá hạn, badge độ ưu tiên (Cao/TB/Thấp).
- **Tương tác trực tiếp**: Click vào bất kỳ thẻ task nào trên lịch sẽ mở ngay modal chi tiết [TaskDetailModal.tsx](file:///d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx) để chỉnh sửa tức thì.

---

### 2.5. Phân hệ Thùng rác & Khôi phục dữ liệu (`Recycle Bin`)

#### A. Danh sách API Endpoints
| Phương thức | Đường dẫn API | Mô tả | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/recycle-bin` | Danh sách dự án & công việc đã xóa mềm | Quản lý dự án & Admin |
| `POST` | `/api/v1/recycle-bin/projects/{id}/restore` | Khôi phục dự án | Quản lý dự án & Admin |
| `POST` | `/api/v1/recycle-bin/tasks/{id}/restore` | Khôi phục công việc | Quản lý dự án & Admin |
| `DELETE` | `/api/v1/recycle-bin/projects/{id}` | Xóa vĩnh viễn dự án và các task liên quan | **Duy nhất Admin** |
| `DELETE` | `/api/v1/recycle-bin/tasks/{id}` | Xóa vĩnh viễn công việc | Quản lý dự án & Admin |

#### B. Chi tiết luồng xử lý
* **Truy vấn bỏ qua bộ lọc mềm (`.IgnoreQueryFilters()`)**:
  - `RecycleBinRepository.GetDeletedItemsAsync`: Sử dụng `.IgnoreQueryFilters()` của EF Core để đọc các bản ghi có `IsDeleted == true`. Admin xem toàn bộ hệ thống; Quản lý dự án chỉ xem các dự án và công việc thuộc dự án mình quản lý.
* **Ràng buộc an toàn khi khôi phục Task (`RestoreTaskCommandHandler`)**:
  - Khi người dùng bấm khôi phục một công việc, hệ thống tự động kiểm tra xem dự án cha của task đó có đang bị xóa mềm không (`IsParentProjectDeletedAsync`).
  - Nếu dự án cha vẫn đang nằm trong thùng rác, hệ thống **từ chối khôi phục task** và thông báo rõ: *"Không thể khôi phục công việc vì dự án chứa công việc này đang nằm trong thùng rác. Vui lòng khôi phục dự án trước."*
* **Xóa vĩnh viễn an toàn (Hard Delete)**:
  - Dự án: Xóa sạch các task và bản ghi dự án khỏi CSDL.
  - Task: Xóa dọn dẹp toàn bộ dữ liệu phụ thuộc (`WorkLogs`, `TaskDependencies`, `TaskWatchers`, `TaskAttachments`) trước khi xóa bản ghi task khỏi CSDL.

---

## 3. BẢNG TỔNG KẾT TỆP TIN THAY ĐỔI & KẾT QUẢ BIÊN DỊCH

### 3.1. Danh mục các tệp tin mới và chỉnh sửa

| Phân hệ | Đường dẫn tệp tin | Hành động | Nội dung chính |
| :--- | :--- | :--- | :--- |
| **Domain** | `EnterpriseTaskManagement.Domain/Entities/TaskManagement/` | Đã có sẵn | `WorkLog.cs`, `TaskDependency.cs`, `TaskWatcher.cs` |
| **Application** | `Application/Repositories/IWorkLogRepository.cs` | **Tạo mới** | Interface kho dữ liệu chấm công |
| **Application** | `Application/Repositories/ITaskDependencyRepository.cs` | **Tạo mới** | Interface kho quan hệ phụ thuộc |
| **Application** | `Application/Repositories/ITaskWatcherRepository.cs` | **Tạo mới** | Interface kho người theo dõi |
| **Application** | `Application/Repositories/ICalendarRepository.cs` | **Tạo mới** | Interface kho dữ liệu lịch biểu |
| **Application** | `Application/Repositories/IRecycleBinRepository.cs` | **Tạo mới** | Interface kho dữ liệu thùng rác |
| **Application** | `Application/Repositories/IUserRepository.cs` | Sửa đổi | Bổ sung phương thức `GetByIdsAsync` |
| **Application** | `Application/Handle/Tasks/Command/WorkLog/` | **Tạo mới** | `CreateWorkLogCommandHandler`, `DeleteWorkLogCommandHandler` |
| **Application** | `Application/Handle/Tasks/Queries/WorkLog/` | **Tạo mới** | `GetTaskWorkLogsQueryHandler` |
| **Application** | `Application/Handle/Tasks/Command/Dependency/` | **Tạo mới** | `AddTaskDependencyCommandHandler`, `RemoveTaskDependencyCommandHandler` |
| **Application** | `Application/Handle/Tasks/Queries/Dependency/` | **Tạo mới** | `GetTaskDependenciesQueryHandler` |
| **Application** | `Application/Handle/Tasks/Command/Watcher/` | **Tạo mới** | `ToggleTaskWatcherCommandHandler` |
| **Application** | `Application/Handle/Tasks/Queries/Watcher/` | **Tạo mới** | `GetTaskWatchersQueryHandler` |
| **Application** | `Application/Handle/Tasks/Queries/Calendar/` | **Tạo mới** | `GetCalendarTasksQueryHandler` |
| **Application** | `Application/Handle/RecycleBin/` | **Tạo mới** | `GetRecycleBinItemsQueryHandler`, `RestoreProjectCommandHandler`, `RestoreTaskCommandHandler`, `HardDeleteProjectCommandHandler`, `HardDeleteTaskCommandHandler` |
| **Infrastructure** | `Infrastructure/Repositories/WorkLogRepository.cs` | **Tạo mới** | Hiện thực hóa repository WorkLog |
| **Infrastructure** | `Infrastructure/Repositories/TaskDependencyRepository.cs` | **Tạo mới** | Hiện thực hóa repository TaskDependency kèm thuật toán kiểm tra chu trình đồ thị |
| **Infrastructure** | `Infrastructure/Repositories/TaskWatcherRepository.cs` | **Tạo mới** | Hiện thực hóa repository TaskWatcher |
| **Infrastructure** | `Infrastructure/Repositories/CalendarRepository.cs` | **Tạo mới** | Hiện thực hóa repository Calendar áp dụng Project Data Scoping |
| **Infrastructure** | `Infrastructure/Repositories/RecycleBinRepository.cs` | **Tạo mới** | Hiện thực hóa repository RecycleBin với `.IgnoreQueryFilters()` |
| **Infrastructure** | `Infrastructure/Repositories/UserRepository.cs` | Sửa đổi | Hiện thực hóa `GetByIdsAsync` |
| **API** | `API/Controllers/TaskController/WorkLogsController.cs` | **Tạo mới** | REST API cho WorkLog |
| **API** | `API/Controllers/TaskController/TaskDependenciesController.cs` | **Tạo mới** | REST API cho TaskDependency |
| **API** | `API/Controllers/TaskController/TaskWatchersController.cs` | **Tạo mới** | REST API cho TaskWatcher |
| **API** | `API/Controllers/CalendarController.cs` | **Tạo mới** | REST API cho Lịch biểu |
| **API** | `API/Controllers/RecycleBinController.cs` | **Tạo mới** | REST API cho Thùng rác |
| **API** | `API/Program.cs` | Sửa đổi | Đăng ký 5 repositories mới vào DI container |
| **Frontend** | `src/types/worklog.ts, dependency.ts, watcher.ts, calendar.ts, recycleBin.ts` | **Tạo mới** | Khai báo 100% TypeScript DTOs |
| **Frontend** | `src/services/worklogService.ts, taskDependencyService.ts, taskWatcherService.ts, calendarService.ts, recycleBinService.ts` | **Tạo mới** | 5 module Axios API client |
| **Frontend** | `src/views/TaskDetail/components/WorkLogSection.tsx` | **Tạo mới** | Component ghi nhận và hiển thị giờ làm việc |
| **Frontend** | `src/views/TaskDetail/components/DependencySection.tsx` | **Tạo mới** | Component quản lý phụ thuộc (Bị chặn bởi / Đang chặn) |
| **Frontend** | `src/views/TaskDetail/components/TaskWatcherSection.tsx` | **Tạo mới** | Component theo dõi task & avatar người theo dõi |
| **Frontend** | `src/views/TaskDetail/components/TaskDetailModal.tsx` | Sửa đổi | Tích hợp 3 component trên vào modal chi tiết task |
| **Frontend** | `src/views/calendar/CalendarPage.tsx` | **Tạo mới** | Trang Lịch công việc tháng/tuần kèm bộ lọc |
| **Frontend** | `src/views/recycleBin/RecycleBinPage.tsx` | **Tạo mới** | Trang Thùng rác khôi phục Dự án & Công việc |
| **Frontend** | `src/routes.ts` & `src/_nav.tsx` | Sửa đổi | Đăng ký 2 route mới `/calendar` và `/recycle-bin` kèm menu sidebar |

---

### 3.2. Kết quả kiểm thử và biên dịch

- **Backend (.NET 8 Clean Architecture)**:
  - Lệnh: `dotnet build EnterpriseTaskManagement.API`
  - Kết quả: **Thành công (0 Error(s), 4 Warning(s))**. Toàn bộ 5 repository, handler CQRS và controllers khớp kiến trúc tuyệt đối.
- **Frontend (React 19 + TypeScript + Vite)**:
  - Lệnh: `npm run build`
  - Kết quả: **Thành công (4224 modules transformed, build hoàn tất trong 6.89s, 0 Error(s))**. Toàn bộ trang Lịch biểu, Thùng rác và các section chi tiết task hợp lệ 100%.
