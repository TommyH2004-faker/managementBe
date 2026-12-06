# KẾ HOẠCH RÀ SOÁT LỖI & CHUẨN HÓA 5 VẤN ĐỀ NGHIỆP VỤ TRỌNG TÂM

> **Trạng thái:** Đề xuất phương án (Chờ bạn duyệt trước khi triển khai code)  
> **Mục tiêu:** Giải quyết triệt để các "chỗ lồi chỗ lõm" về phân quyền, trải nghiệm người dùng, tính toàn vẹn dữ liệu và đóng kín luồng thông báo/AI từ Backend đến Frontend.

---

## TỔNG QUAN 6 VẤN ĐỀ CẦN XỬ LÝ

| STT | Vấn đề bạn phản ánh | Kết luận rà soát mã nguồn | Mức độ |
|:---:|:---|:---|:---:|
| **1** | Dự án hết hạn trên Kanban Board (chặn tạo task nhưng trải nghiệm chưa ổn) | Đúng nguyên tắc quản trị nhưng UI chưa đồng bộ khóa nút & thiếu luồng gia hạn nhanh cho PM/Admin | Trung bình |
| **2** | Nhập Task từ CSV cho phép nhập trùng dữ liệu | `BulkImportTasksCommandHandler` hoàn toàn chưa kiểm tra trùng tiêu đề trong DB và trong cùng file CSV | Cao |
| **3** | Cơ chế Search của AI Risk Forecast, Chat AI & Trợ lý AI trong Task | Chat AI dùng Hybrid RAG; Risk Forecast & Task AI đọc trực tiếp theo ID nhưng **thiếu kiểm tra quyền `ProjectAccessService`** và thiếu dữ liệu task quá hạn | Cao |
| **4** | Chức năng "Đang theo dõi" (`TaskWatcher`) trong TaskDetail | Đã lưu DB & có `TaskNotificationRecipientResolver`, nhưng **bị rơi thông báo ở bước Duyệt/Hoàn thành (`Done`)** và gây nhiễu ActivityLog | Cao |
| **5** | Assignee cho phép ai cũng sửa đổi gán người được | `AssignTaskCommandHandle` & `TaskDetailModal` hoàn toàn không kiểm tra vai trò PM / Reporter / Admin | Nghiêm trọng |
| **6** | Lo ngại gửi Event cho Watchers bị **trùng lặp** với Project Members | Giải mã kiến trúc `TaskNotificationRecipientResolver` (đã có `HashSet` + `.Distinct()` chống trùng), chỉ cần sửa chỗ hụt event khi `Approve`/`Reject` Review | Cao |

---

## CHI TIẾT PHÂN TÍCH & PHƯƠNG ÁN CẢI THIỆN

### 1. Dự án đã hết hạn trên Kanban Board: Đã ổn chưa & Cần sửa gì?

#### 🔍 Hiện trạng trong mã nguồn
* **Backend** (`CreateTaskCommandHandler.cs` dòng 133, `BulkImportTasksCommandHandler.cs` dòng 68): Khi `project.EndDate < DateTime.UtcNow`, hệ thống chặn cứng tạo task mới (`Task.ProjectExpired`).
* **Frontend** (`KanbanHeader.tsx`, `KanbanBoard.tsx`):
  * Trên thanh tiêu đề Kanban Board **chưa có cảnh báo nổi bật** khi dự án đã quá hạn.
  * Các nút **"+ Thêm công việc"**, **"Nhập Excel / CSV"** và nút **"+"** trên từng cột vẫn sáng bình thường $\rightarrow$ Người dùng mất công nhập hết thông tin trong modal rồi bấm Lưu mới bị Backend trả lỗi.
  * PM/Admin muốn gia hạn dự án phải thoát khỏi Kanban, quay ra trang Chi tiết/Danh sách dự án để sửa `EndDate`.

#### 💡 Đánh giá & Phương án cải thiện
* **Về nguyên tắc chặn tạo task khi dự án hết hạn:** **Hoàn toàn đúng chuẩn doanh nghiệp** (tránh phát sinh đầu việc mới vào một dự án đã quá hạn kết thúc mà chưa được phê duyệt gia hạn).
* **Điểm cần nâng cấp để trải nghiệm chuẩn chỉ:**
  1. **Hiển thị Banner cảnh báo quá hạn trên đầu Kanban Board (`KanbanBoard.tsx`):** Ghi rõ số ngày đã quá hạn và thông báo *"Dự án đã quá hạn kết thúc — Tạm khóa chức năng tạo mới công việc cho tới khi được gia hạn"*.
  2. **Vô hiệu hóa nút tạo/import trên UI:** Khóa nút **"+ Thêm công việc"**, **"Nhập Excel / CSV"** và nút thêm nhanh trên các cột khi dự án đã quá hạn (kèm tooltip giải thích). Các task tồn đọng cũ vẫn cho phép xử lý kéo sang `Review` / `Done` để đóng dứt điểm dự án.
  3. **Nút "Gia hạn dự án nhanh" ngay trên Banner cho PM / Admin:** Cho phép PM hoặc Admin mở modal nhỏ chọn ngày kết thúc mới ngay tại Kanban Board để mở khóa tiếp tục làm việc mà không cần chuyển trang.

---

### 2. Nhập Task từ CSV đang cho phép nhập trùng dữ liệu

#### 🔍 Lỗi nằm ở đâu?
* Tại `BulkImportTasksCommandHandler.cs` (dòng 108–212):
  * Vòng lặp đọc từng dòng CSV chỉ kiểm tra tiêu đề rỗng và ràng buộc ngày tháng, sau đó gọi thẳng `TaskItem.Create(...)` và `_taskRepository.AddAsync(...)`.
  * **Thiếu 2 lớp kiểm tra trùng lặp:**
    1. Không kiểm tra xem tiêu đề công việc (`Title`) đã tồn tại trong danh sách các task hiện có (`!IsDeleted`) của dự án trong CSDL chưa.
    2. Không kiểm tra xem trong cùng 1 file CSV có 2 dòng trùng tiêu đề nhau hay không (hoặc trường hợp người dùng lỡ bấm Import lại cùng 1 file CSV lần thứ 2).

#### 💡 Phương án cải thiện
* Trước vòng lặp import tại `BulkImportTasksCommandHandler.cs`:
  1. Truy vấn danh sách tiêu đề các task hiện có (chưa xóa) của `project.Id` vào một `HashSet<string>(StringComparer.OrdinalIgnoreCase)` (chuẩn hóa `Trim()`).
  2. Khởi tạo thêm `seenTitlesInFile` (`HashSet<string>`).
  3. Với mỗi dòng CSV: nếu tiêu đề đã nằm trong DB hoặc đã xuất hiện ở dòng trước trong file CSV $\rightarrow$ Bỏ qua dòng đó và ghi nhận lỗi rõ ràng vào `BulkImportResultDto`:  
     *"Công việc '[Title]' đã tồn tại trong dự án hoặc bị trùng lặp trong file CSV."*
  4. Các dòng không trùng vẫn được tạo bình thường, cuối phiên hiển thị bảng thống kê rõ số dòng thành công / số dòng bị từ chối do trùng.

---

### 3. Cơ chế Search của AI Risk Forecast, Chat AI & Trợ lý AI trong Task

#### 🔍 Giải thích cơ chế đang hoạt động hiện tại

1. **Chat AI (`SendMessageCommandHandler.cs`):**
   * Sử dụng kiến trúc **Hybrid RAG** gồm 3 bước:
     * **Bước 1:** Gemini phân tích câu hỏi thành `QueryPlan` để chọn luồng (`sql`, `vector`, `hybrid`, `clarify`, `out_of_scope`).
     * **Bước 2 (Dynamic Text-to-SQL):** `_dynamicQueryService` sinh truy vấn số liệu trực tiếp trên CSDL (Projects, Tasks, Employees, Departments), được khóa phạm vi bởi `AIDataScopeResolver` (Zero-Trust).
     * **Bước 3 (Vector Semantic Search):** Dùng model `gemini-embedding-001` chuyển câu hỏi thành vector 768 chiều, tìm Top-5 đoạn tri thức liên quan nhất trong bảng `AIKnowledgeChunks` (`pgvector`) thuộc các `allowedProjectIds`.
2. **Dự báo rủi ro dự án (`ForecastProjectRiskQueryHandler.cs`):**
   * **Không dùng Vector Search.** Handler gọi `_projectRepository.GetStatisticsAsync(ProjectId)` để lấy 4 con số tổng hợp (`TotalTasks`, `CompletedTasks`, `StartDate`, `EndDate`).
   * Tính độ lệch tiến độ theo công thức (`lag = expectedProgress - progress`) để ra điểm rủi ro `0 - 100`, rồi gửi 4 con số này cho Gemini viết nhận xét & khuyến nghị.
3. **Trợ lý AI trong Task (`BreakdownTaskCommandHandler.cs` & `SummarizeTaskCommandHandler.cs`):**
   * **Không search toàn cục**, mà đọc **trực tiếp theo `TaskId`**:
     * *Breakdown:* Đọc `task.Title` + `task.Description` $\rightarrow$ Gửi Gemini sinh 3–6 checklist items.
     * *Summarize:* Đọc `task.Title` + toàn bộ `TaskComments` của task đó $\rightarrow$ Gửi Gemini tóm tắt.

#### ⚠️ Lỗ hổng phát hiện & Phương án cải thiện
1. **Lỗ hổng bảo mật Zero-Trust:** Cả 3 handler (`ForecastProjectRiskQueryHandler`, `BreakdownTaskCommandHandler`, `SummarizeTaskCommandHandler`) hiện **chưa gọi `IProjectAccessService.CanAccessAsync`**! Nếu một nhân viên không thuộc dự án biết `ProjectId` hoặc `TaskId` vẫn có thể gọi trực tiếp API AI để đọc thông tin/tóm tắt bình luận. $\rightarrow$ **Bổ sung kiểm tra `CanAccessAsync` (trả `403 Forbidden` nếu không có quyền).**
2. **Nâng cấp chiều sâu cho Dự báo rủi ro (`ForecastProjectRiskQueryHandler`):** Hiện AI chỉ thấy số tổng (`TotalTasks`, `CompletedTasks`), chưa biết task nào đang trễ hạn hay nghẽn ở cột `Review`. $\rightarrow$ **Truy vấn thêm số lượng & tên Top-5 task đang quá hạn (`IsOverdue`) / task đang kẹt ở `Review`** để AI chẩn đoán trúng điểm nghẽn thực tế của dự án.

---

### 4. Chức năng "Đang theo dõi" (`TaskWatcher`) ở TaskDetail

#### 🔍 Hiện trạng trong mã nguồn
* **UI (`TaskWatcherSection.tsx`) & API (`ToggleTaskWatcherCommandHandler`, `GetTaskWatchersQueryHandler`):**
  * Cho phép người dùng bấm nút **"Theo dõi" / "Đang theo dõi"** để thêm/xóa bản ghi vào bảng `TaskWatchers` và hiển thị danh sách avatar người theo dõi.
* **Cơ chế gửi thông báo hiện có (`TaskNotificationRecipientResolver.cs`):**
  * Hệ thống đã truy vấn trực tiếp `_db.TaskWatchers` (cùng với Reporter, Project Manager, Assignees) trong `TaskNotificationRecipientResolver.ResolveAsync` cho các sự kiện `TaskMoved`, `TaskUpdated`, `TaskPriorityChanged`, `TaskDueDateChanged`, `TaskCommentAdded`...
* **Lỗ hổng thực tế còn sót:**
  1. **Rơi thông báo khi `Done` / `Approve` / `Reject` Review:** Khi kéo sang `Done` hoặc bấm Phê duyệt hoàn thành, `TaskMovedEventHandler` (dòng 34) chủ động bỏ qua vì chờ `TaskCompletedEvent`, nhưng không có handler nào phát `TaskCompletedEvent` — dẫn tới Watchers và Assignees bị mất thông báo lúc nghiệm thu!
  2. **Nhiễu nhật ký hoạt động:** `ToggleTaskWatcherCommandHandler` đang ghi vào `ActivityLogs` mỗi lần bấm Theo dõi / Bỏ theo dõi.

#### 💡 Phương án cải thiện
* Đóng kín gửi thông báo qua `ITaskNotificationRecipientResolver` cho 2 luồng `ApproveTaskReview` và `RejectTaskReview` (xem chi tiết cơ chế chống trùng tại **Mục 6** bên dưới).
* Loại bỏ việc ghi `ActivityLog` thừa khi bấm nút Theo dõi / Bỏ theo dõi.

---

### 5. Assignee (Gán người thực hiện) đang cho phép ai cũng sửa đổi được

#### 🔍 Lỗi nằm ở đâu?
* **Backend (`AssignTaskCommandHandle.cs` dòng 45–72):**
  * Chỉ kiểm tra người dùng đã đăng nhập (`_currentUser.UserId`) và `task != null`.
  * **Không hề kiểm tra** người dùng có phải Admin, Quản lý dự án (`project.ManagerId`), hay Người giao việc (`task.ReporterId`) — thậm chí chưa kiểm tra người gọi có nằm trong dự án hay không!
* **Frontend (`TaskDetailModal.tsx` dòng 492–501 & `TaskAssigneesSection`):**
  * Luôn cho phép mọi người dùng mở được modal đều có thể tích chọn / bỏ chọn người thực hiện và bấm Lưu.

#### 💡 Phương án chuẩn hóa phân quyền doanh nghiệp
1. **Backend (`AssignTaskCommandHandle.cs`):**
   * Kiểm tra quyền thao tác: Chỉ **Admin (`_currentUser.IsAdmin`)**, **Quản lý dự án (`project.ManagerId == currentUserId`)**, hoặc **Người tạo/giao việc (`task.ReporterId == currentUserId`)** mới được phép thay đổi danh sách Assignee. Nếu nhân viên thường gọi API $\rightarrow$ Trả về `403 Forbidden` (*"Chỉ Quản lý dự án, Người giao việc hoặc Quản trị viên mới có quyền phân công người thực hiện."*).
   * Kiểm tra dữ liệu đầu vào: Đảm bảo các `EmployeeIds` được gán phải thuộc thành viên hợp lệ của dự án đó (tránh gán nhầm người ngoài dự án qua API).
2. **Frontend (`TaskDetailModal.tsx` & `TaskAssigneesSection`):**
   * Tính toán cờ quyền hạn `canEditAssignees` (dựa trên thông tin role Admin, `project.ManagerId`, hoặc `task.reporterId === currentUser.id`).
   * Nếu không có quyền: hiển thị danh sách người thực hiện ở chế độ **chỉ đọc (Read-only)**, ẩn các nút tích chọn/lưu và hiển thị chú thích nhỏ rõ ràng.

---

### 6. Lo ngại gửi Event cho Watchers bị trùng lặp với Project Members — Nguyên nhân & Giải pháp chuẩn

#### 🔍 Kiểm chứng cơ chế thực tế trong mã nguồn (`TaskNotificationRecipientResolver.cs`)
1. **Hệ thống KHÔNG gửi mọi event task cho toàn bộ Project Members:**
   * Chỉ duy nhất sự kiện **Tạo task mới (`TaskCreatedEvent`)** mới gửi cho toàn bộ thành viên active của dự án (`IProjectNotificationRecipientResolver.ResolveActiveMembersAsync`, và cũng đã chủ động loại trừ những người vừa được gán làm Assignee vì họ có thông báo `TASK_ASSIGNED` riêng).
   * Toàn bộ các sự kiện biến động trên Task (`TaskMoved`, `TaskUpdated`, `TaskPriorityChanged`, `TaskDueDateChanged`, `TaskAttachmentChanged`, `TaskChecklistChanged`, `TaskLabelChanged`, `TaskCommentAdded`) đều đi qua một bộ giải mã tập trung duy nhất là **`TaskNotificationRecipientResolver.ResolveAsync`**.
2. **Cách `TaskNotificationRecipientResolver` đang chống trùng:**
   * Bộ giải mã này gom 4 nhóm người vào cùng một tập **`HashSet<Guid> candidateIds`**:
     1. `ReporterId` (Người tạo task)
     2. `Project.ManagerId` (Quản lý dự án)
     3. `TaskAssignments` (Người được giao việc)
     4. **`TaskWatchers` (`Where(x => x.TaskId == taskId && x.IsActive)`)** (Người đang theo dõi task)
   * Sau đó hệ thống quy đổi tất cả sang `UserId`, lọc bỏ `actorUserId` (người vừa thao tác), và chạy **`.Distinct()`**.
   * **Kết luận:** Nếu một thành viên dự án bấm "Theo dõi" task (hoặc vừa là Assignee/PM vừa là Watcher), họ **chỉ nhận đúng 1 thông báo duy nhất**, hoàn toàn không bị bắn 2 lần!

#### ⚠️ Lỗi thực tế phát hiện được khi kiểm tra luồng Event
1. **Mất thông báo hoàn toàn khi task chuyển sang `Done` hoặc `Approve` Review:**
   * Trong `TaskMovedEventHandler.cs` (dòng 34–38): Khi `NewStatus == Done`, handler chủ động `return;` bỏ qua vì giả định đã có `TaskCompletedEvent` gửi thông báo riêng. Tuy nhiên `MoveTaskCommandHandler` và `ApproveTaskReviewCommandHandler` lại **chưa hề publish `TaskCompletedEvent`**!
   * Hệ quả: Khi PM bấm **"Phê duyệt Hoàn thành"**, cả Assignee lẫn Watcher **không nhận được bất kỳ thông báo nào**.
2. **Mất thông báo chuyên biệt khi `Reject` Review:**
   * Khi PM bấm **"Yêu cầu sửa lại"** (`RejectTaskReviewCommandHandler`), chỉ có `TaskMovedEvent` chung chung (*"đã được chuyển sang cột In Progress"*) chứ chưa gửi nội dung lý do từ chối tới Assignee và Watcher.
3. **Nhiễu ActivityLog khi Toggle Watcher:**
   * `ToggleTaskWatcherCommandHandler` hiện ghi `ActivityLog` (*"Đã bắt đầu/ngừng theo dõi"*) vào dòng thời gian tiến độ task.

#### 💡 Phương án sửa chữa chuẩn chỉ
1. **Giữ nguyên kiến trúc gom tập người nhận duy nhất (`ITaskNotificationRecipientResolver`):** Đảm bảo 100% nguyên tắc *1 sự kiện = tối đa 1 thông báo / 1 người dùng*, không bao giờ trùng lặp dù người đó đóng nhiều vai trò (Member + Assignee + Watcher + PM).
2. **Đóng kín event cho `ApproveTaskReviewCommandHandler` & `RejectTaskReviewCommandHandler`:**
   * Bổ sung gửi thông báo trực tiếp qua `_taskRecipients.ResolveAsync(...)` + `INotificationService.SendToUsersAsync(...)`:
     * **Khi Approve:** Thông báo *"Công việc '[Title]' đã được phê duyệt hoàn thành"* tới Assignee, Reporter và Watchers.
     * **Khi Reject:** Thông báo *"Công việc '[Title]' cần chỉnh sửa lại: [Lý do]"* tới Assignee và Watchers.
   * (Vẫn giữ cơ chế loại trừ `actorUserId` và chống trùng nếu cùng lúc có `TaskCommentAddedEvent` / `Mention`).
3. **Làm sạch nhật ký Task:** Bỏ ghi `ActivityLog` khi người dùng chỉ bấm nút Theo dõi / Bỏ theo dõi trên giao diện.

---

## TRÌNH TỰ TRIỂN KHAI ĐỀ XUẤT (KHI BẠN DUYỆT)

1. **Bước 1 (Bảo mật & Phân quyền Backend):** Siết quyền `AssignTaskCommandHandle`, bổ sung `IProjectAccessService` cho 3 AI Handlers (`ForecastProjectRisk`, `BreakdownTask`, `SummarizeTask`).
2. **Bước 2 (Toàn vẹn Dữ liệu & Event Watchers):** Thêm kiểm tra trùng lặp cho `BulkImportTasksCommandHandler`; bổ sung thông báo cho `ApproveTaskReview` / `RejectTaskReview` qua `ITaskNotificationRecipientResolver` (đảm bảo không trùng lặp); bỏ ghi ActivityLog thừa ở `ToggleTaskWatcher`.
3. **Bước 3 (Nâng cấp AI Risk Forecast):** Bổ sung danh sách task quá hạn & task nghẽn ở `Review` vào prompt phân tích của AI.
4. **Bước 4 (Đồng bộ Frontend):** Khóa chỉnh sửa Assignee cho nhân viên thường trên `TaskDetailModal`; bổ sung Banner cảnh báo quá hạn, khóa nút tạo/import và thêm nút Gia hạn dự án nhanh trên `KanbanBoard`.
5. **Bước 5 (Kiểm thử & Build):** Chạy `dotnet build` và `npm run build`, cập nhật lại file tài liệu kiểm thử nếu cần.
