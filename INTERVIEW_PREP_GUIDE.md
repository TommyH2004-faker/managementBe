# Cẩm Nang Ôn Phỏng Vấn & Checklist Deploy — Dự Án MH Work

Tài liệu này tổng hợp **7 điểm kỹ thuật ăn tiền nhất** trong dự án **MH Work**, **10 câu hỏi kỹ thuật khó nhất** mà Tech Lead có thể hỏi xoáy, cách trả lời trung thực về việc dùng AI, và **checklist gọn trước khi deploy lên server thật**.

---

## Phần 1: 7 điểm kỹ thuật hay nhất trong dự án (cần đọc kỹ để giải thích trôi chảy)

### 1. Khóa dòng cột có thứ tự (`SELECT ... FOR UPDATE`) chống vượt giới hạn WIP
- **File cần mở đọc:** `EnterpriseTaskManagement.Infrastructure/Security/ColumnConcurrencyGuard.cs`
- **Bài toán thực tế:** Cột "Đang thực hiện" giới hạn tối đa 5 việc (`WipLimit = 5`), đang có 4 việc. Nếu 10 người bấm kéo hoặc tạo việc vào cột đó cùng 1 mili-giây, cả 10 luồng cùng đếm thấy `4 < 5` và cùng ghi vào DB → cột bị vọt lên 14 việc.
- **Cách hệ thống xử lý:**
  1. Mọi luồng đưa việc vào cột (`CreateTask`, `BulkImportTasks`, `MoveTask`, `RestoreTask`, `Approve/Reject`) đều đi qua `IColumnConcurrencyGuard.ExecuteWithColumnLocksAsync(...)`.
  2. Sắp xếp danh sách `columnIds` tăng dần (`OrderBy(id)`) trước khi khóa để **tránh deadlock** khi 2 người kéo việc ngược chiều nhau (A → B và B → A cùng lúc).
  3. Bọc transaction trong `_db.Database.CreateExecutionStrategy()` để an toàn khi bật `EnableRetryOnFailure`, và gọi `_db.ChangeTracker.Clear()` đầu mỗi lượt retry để không dùng dữ liệu bẩn.
  4. Chạy `SELECT 1 FROM "KanbanColumns" WHERE "Id" = {colId} FOR UPDATE` → các luồng đến sau buộc phải chờ luồng trước commit rồi mới đếm lại; nếu đủ giới hạn sẽ trả `409 Conflict` (`Task.WipLimitExceeded`).
- **Bằng chứng kiểm chứng:** Đã chạy test song song 20 vòng x 10 request trên PostgreSQL 15 thật (`PostgreSqlConcurrencyAndSecurityTests.cs`). Khi tạm tắt `FOR UPDATE`, TH2-Create fail ngay vòng 1 (`ok=10, wip409=0`); bật lại thì pass 100% (1 thành công, 9 nhận `409 Task.WipLimitExceeded`, DB đúng 5 task).

### 2. Kiểm tra phiên bản `xmin` (Optimistic Concurrency) + Giữ bản nháp trên Frontend
- **File cần mở đọc:**
  - `EnterpriseTaskManagement.Infrastructure/Configuration/TaskItemConfiguration.cs` (dòng 150–153)
  - `EnterpriseTaskManagement.Infrastructure/Repositories/TaskItemRepository.cs` (`SetOriginalVersion`, `GetCurrentVersion`)
  - `EnterpriseTaskManagement.API/Filters/GlobalExceptionFilter.cs` (dòng 69–90)
  - `FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx` (dòng 142–246)
- **Bài toán thực tế:** Người A và người B cùng mở 1 công việc. Người B sửa và lưu trước; 5 giây sau người A bấm lưu → nếu không kiểm tra phiên bản, người A sẽ âm thầm ghi đè mất dữ liệu của người B.
- **Cách hệ thống xử lý:**
  - **Backend:** Dùng cột hệ thống `xmin` của PostgreSQL làm shadow property `.IsRowVersion()` (không đè lên `AggregateRoot.Version` và không cần migration mới). API `PUT /api/v1/tasks/{id}` bắt buộc gửi `version > 0` (thiếu trả `400 Task.VersionRequired`). Trước `SaveChangesAsync`, gán `OriginalValue = expectedVersion` → EF Core tự thêm `AND xmin = @p` vào câu `UPDATE`. Nếu lệch, EF ném `DbUpdateConcurrencyException` → `GlobalExceptionFilter` trả `409 Conflict` (`CONCURRENCY_CONFLICT`).
  - **Frontend:** Tách `loadedVersionRef` và `isDraftDirtyRef`. Nếu người dùng đang gõ dở (`isDraftDirtyRef === true`) mà SignalR đẩy sự kiện cập nhật về, Frontend **không ghi đè bản nháp** và **không đổi `loadedVersionRef`**. Khi lưu gặp `409`, Frontend giữ nguyên chữ người dùng đang sửa và bật hộp xác nhận hỏi có muốn tải lại bản mới hay giữ bản nháp để sao chép.

### 3. Gộp chuyển cột + Duyệt/Từ chối vào 1 Transaction duy nhất & phát SignalR sau commit
- **File cần mở đọc:**
  - `EnterpriseTaskManagement.Application/Common/Services/TaskColumnTransitionService.cs`
  - `EnterpriseTaskManagement.Application/Handle/Tasks/Command/ReviewApproval/ApproveTaskReview/ApproveTaskReviewCommandHandler.cs`
  - `EnterpriseTaskManagement.Application/Handle/Tasks/Command/ReviewApproval/RejectTaskReview/RejectTaskReviewCommandHandler.cs`
- **Bài toán thực tế:** PM bấm "Phê duyệt" và Admin bấm "Từ chối" trên cùng 1 công việc đang `Chờ duyệt` cùng lúc → nếu không gộp transaction và kiểm tra trạng thái/phiên bản, lịch sử hoạt động có thể ghi cả 2 dòng mâu thuẫn nhau.
- **Cách hệ thống xử lý:**
  - Không gọi lồng `MoveTaskCommand` từ `Approve`/`Reject`. Tất cả dùng chung `ITaskColumnTransitionService`.
  - Trong **1 transaction, 1 lần `SaveChangesAsync`**: khóa cột nguồn & đích → đọc lại task → kiểm tra cột nguồn không bị người khác kéo đi (`409 Task.ColumnChanged`) → kiểm tra trạng thái vẫn là `Review` (`409 Task.AlreadyReviewed`) → kiểm tra `xmin` & WIP → ghi `AuditLog` + `ActivityLog` trong cùng lần save.
  - SignalR và Notification **chỉ được phát sau khi transaction đã commit** để tránh gửi thông báo giả nếu rollback và tránh giữ lock DB trong lúc gọi mạng.

### 4. Phân quyền 2 lớp (RBAC + Ngữ cảnh Dự án/Phòng ban) tập trung ở Backend
- **File cần mở đọc:**
  - `EnterpriseTaskManagement.Application/Common/Services/TaskPermissionGuard.cs`
  - `EnterpriseTaskManagement.Infrastructure/Security/TaskAssignmentGuard.cs`
  - `EnterpriseTaskManagement.API/Common/Authorization/ProjectAccessBehavior.cs`
- **Bài toán thực tế:** Cùng là vai trò hệ thống `Employee`, nhưng ở dự án A họ là PM, ở dự án B họ là người được giao việc, ở dự án C họ chỉ là Viewer hoặc đồng nghiệp ngoài cuộc. Nếu chỉ ẩn nút ở UI thì người dùng vẫn gọi thẳng API sửa việc người khác được.
- **Cách hệ thống xử lý:** Gom toàn bộ luật phân quyền về Backend qua MediatR Pipeline Behavior + các Guard dùng chung (`TaskPermissionGuard`, `TaskAssignmentGuard`, `ProjectGuard`). Ví dụ: Employee chỉ được giao việc cho chính mình hoặc đồng nghiệp ngang cấp, bị chặn giao cho PM/Trưởng phòng/Admin, bị chặn tự gán mình vào việc người khác, và Viewer bị chặn ghi 100% ở mọi endpoint.

### 5. JWT Stateless nhưng thu hồi phiên đăng nhập tức thì
- **File cần mở đọc:** `EnterpriseTaskManagement.API/Program.cs` (dòng 176–203)
- **Bài toán thực tế:** JWT thông thường là stateless, khi đăng xuất từ xa hoặc khóa tài khoản, token cũ vẫn dùng được đến hết hạn.
- **Cách hệ thống xử lý:** Mỗi lần đăng nhập tạo 1 `UserSession` trong DB và nhúng `session_id` vào JWT. Trong `JwtBearerEvents.OnTokenValidated`, mỗi request đều kiểm tra `session.IsActive` (`!IsRevoked && !IsExpired`) trong DB → nếu phiên đã bị thu hồi thì trả `401` ngay lập tức.

### 6. Chống thông báo trùng lặp bằng Partial Unique Index & bắt lỗi `23505`
- **File cần mở đọc:**
  - `EnterpriseTaskManagement.Infrastructure/Configuration/NotificationConfiguration.cs` (dòng 100–102)
  - `EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs` (dòng 185–228)
  - `EnterpriseTaskManagement.Tests/PostgreSqlUniqueConstraintTests.cs`
- **Bài toán thực tế:** Worker quét nhắc hạn (`DeadlineNotificationService`) chạy định kỳ mỗi phút; nếu chạy lặp sẽ spam hàng loạt thông báo giống nhau.
- **Cách hệ thống xử lý:** Tạo khóa `DeduplicationKey` theo mẫu `TASK:{id}:OVERDUE:{dueDate}` kết hợp Partial Unique Index (`WHERE "DeduplicationKey" IS NOT NULL`). Nếu 2 luồng cùng chèn đụng mã PostgreSQL `23505` (`UniqueViolation`), `NotificationService` bắt và bỏ qua êm ái.

### 7. Kiểm soát bảo mật & chi phí cho AI (Scope + Rate Limit + Session Cache)
- **File cần mở đọc:**
  - `EnterpriseTaskManagement.API/Controllers/AIChatController/AIChatController.cs` (dòng 86–105)
  - `EnterpriseTaskManagement.API/Controllers/AIChatController/AIAssistantController.cs` (dòng 25)
  - `EnterpriseTaskManagement.Infrastructure/AI/DataQuery/AIDynamicSqlExecutor.cs`
  - `FeManagement/src/utils/aiResultCache.ts`
- **Cách hệ thống xử lý:** 3 lớp bảo vệ:
  1. **Lọc quyền ở tầng truy vấn:** `IAIDataScopeResolver` xác định `allowedProjectIds` từ JWT + DB rồi lọc cứng trong câu SQL / `pgvector` (không dựa vào prompt); `AIDynamicSqlExecutor` parameter hóa toàn bộ tham số, timeout 15 giây, giới hạn tối đa 100 dòng.
  2. **Chống spam đốt token:** Áp dụng `[EnableRateLimiting("ai-user")]` trả `429 Too Many Requests` khi vượt ngưỡng theo từng user.
  3. **Cache phiên 30 phút:** Lưu kết quả 4 modal AI vào `sessionStorage` để khi người dùng bấm xem chi tiết công việc rồi quay lại không bị gọi lại Gemini.

---

## Phần 2: 10 câu hỏi kỹ thuật khó nhất khi phỏng vấn & Cách trả lời

| # | Câu hỏi Tech Lead hay hỏi | Câu trả lời yếu (tránh nói) | Ý chính câu trả lời tốt (dựa trên code thật) |
|---|---|---|---|
| 1 | **Tại sao trong `ColumnConcurrencyGuard` lại `OrderBy(id)` trước khi chạy `SELECT ... FOR UPDATE`?** | "Để truy vấn cho gọn / dễ đọc." | Tránh **deadlock**: nếu luồng 1 kéo A → B và luồng 2 kéo B → A cùng lúc, khóa theo cùng 1 thứ tự ID tăng dần sẽ phá vỡ vòng chờ (circular wait). |
| 2 | **Tại sao dùng `CreateExecutionStrategy()` và `ChangeTracker.Clear()` khi bật `EnableRetryOnFailure`?** | "EF Core bắt viết vậy." | EF Core không cho mở transaction thủ công ngoài `ExecutionStrategy` khi bật retry. `ChangeTracker.Clear()` xóa entity cũ/bẩn trước mỗi lượt retry để đọc lại dữ liệu mới nhất từ DB. |
| 3 | **Task đã có `xmin` rồi, sao TH2 (vượt WIP) vẫn phải dùng `FOR UPDATE` trên bảng `KanbanColumns`?** | "Để khóa 2 lớp cho chắc." | `xmin` chỉ bắt xung đột khi 2 luồng sửa **cùng 1 dòng** `TaskItem`. Khi 10 người tạo 10 task mới (hoặc kéo 10 task khác nhau) vào cùng 1 cột, mỗi luồng chạm 1 dòng khác nhau nên `xmin` không chặn được phantom count. Khóa dòng cột đích ép các luồng xếp hàng tuần tự khi đếm và chèn. |
| 4 | **Tại sao phát SignalR và Notification sau `CommitAsync`, không phát trong transaction?** | "Để tách hàm cho đẹp." | (1) Nếu phát trước commit mà transaction rollback/retry thì client nhận thông báo giả/trùng; (2) Gọi mạng trong lúc đang giữ `FOR UPDATE` làm kéo dài thời gian khóa dòng, gây nghẽn cột Kanban. |
| 5 | **Khi người A đang sửa dở task mà SignalR báo người B vừa lưu, Frontend xử lý thế nào?** | "Reload lại modal ngay." (Mất sạch chữ đang gõ!) | `TaskDetailModal` kiểm tra `isDraftDirtyRef`: nếu form đang sửa dở thì `silentRefresh` không ghi đè `draft` và không đổi `loadedVersionRef`. Khi người A bấm lưu gửi version cũ → nhận `409` → giữ nguyên bản nháp và hiện hộp hỏi có muốn tải lại bản mới không. |
| 6 | **Tại sao dùng shadow property `xmin` thay vì thêm `public new uint Version` vào `TaskItem`?** | "Vì Npgsql không hỗ trợ." | `TaskItem` kế thừa `AggregateRoot` vốn đã có cột `int Version`. Thêm `new uint Version` sẽ ẩn property cha và làm lệch EF Model Snapshot (`has-pending-model-changes` báo lỗi). Dùng shadow property `"xmin"` vừa khớp 100% snapshot không cần migration, vừa đọc/gán `OriginalValue` được qua `ChangeTracker`. |
| 7 | **Khi tắt `FOR UPDATE`, vì sao `TH2_Create` ra `ok=10` còn `TH2_Move` lại ra 9 `CONCURRENCY_CONFLICT`?** | "Do DB chạy ngẫu nhiên." | `MoveTask` gọi `ReorderAsync` chèn vào `position = 0` nên 10 luồng cùng `UPDATE` đẩy `Position` của các task đang có sẵn trong cột đích → đụng `xmin` của nhau (`CONCURRENCY_CONFLICT`) thay vì bị chặn đúng ngay bước WIP (`Task.WipLimitExceeded`). |
| 8 | **JWT là stateless, làm sao thu hồi phiên đăng nhập (logout thiết bị khác) có hiệu lực ngay?** | "Xóa token ở localStorage." | Kiểm tra `UserSession.IsActive` trong `JwtBearerEvents.OnTokenValidated` trên từng request. Đánh đổi 1 truy vấn nhẹ để thu hồi tức thì; nếu tải cao có thể cache session status trên Redis với TTL ngắn. |
| 9 | **Nếu 2 người cùng tạo Dự án trùng `Code` (hoặc Nhãn trùng tên) vào cùng 1 mili-giây thì sao?** | "Có `AnyAsync` kiểm tra rồi nên không trùng." | Cả 2 cùng vượt qua `AnyAsync`, PostgreSQL Unique Index chặn request thứ 2 bằng mã `23505` (`UniqueViolation`). `GlobalExceptionFilter` bắt `DbUpdateException` có `SqlState == "23505"` và trả **`409 Conflict` (`DUPLICATE_RECORD`)** thay vì `500` (đã test song song 10 vòng x 5 request trên PostgreSQL 15 thật). |
| 10 | **Làm sao đảm bảo Chatbot AI không đọc nhầm dữ liệu dự án mật của phòng ban khác?** | "Viết prompt cấm AI trả lời." | Không dựa vào prompt (dễ bị prompt injection). Hệ thống lấy `allowedProjectIds` từ JWT + DB qua `IAIDataScopeResolver`, rồi lọc cứng bằng `WHERE` ngay trong truy vấn PostgreSQL / `pgvector` trước khi gửi context cho Gemini. |

---

## Phần 3: Cách trả lời trung thực khi bị hỏi *"Em có dùng AI để code dự án này không?"*

Không nên phủ nhận (vì Tech Lead nhìn quy mô 33 controllers, ~198 handlers, ~229 file `.tsx` là đoán được ngay). Cách trả lời tạo thiện cảm tốt nhất:

> *"Em có sử dụng AI như công cụ hỗ trợ tăng tốc phần boilerplate, UI lặp lại và tài liệu. Còn phần thiết kế luồng nghiệp vụ lõi, ma trận phân quyền 2 lớp, cơ chế xử lý đồng thời trên PostgreSQL (`FOR UPDATE`, `xmin`, giữ bản nháp `409` trên React) và kiểm chứng bằng bộ test song song (tự tắt khóa để chắc chắn test bắt được lỗi thật) là em chủ động định hướng, review và kiểm thử lại toàn bộ."*

---

## Phần 4: Đánh giá triển khai & Checklist trước khi lên Server thật

### Hiện trạng hạ tầng: **ĐÃ ĐỦ ĐIỀU KIỆN DEPLOY LÊN VPS THẬT**
- `Dockerfile` multi-stage (.NET 10 SDK → ASP.NET 10 runtime).
- `docker-compose.yml` dùng `pgvector/pgvector:pg16`, khóa cổng DB (`127.0.0.1:5432`) và API (`127.0.0.1:5000`) chỉ đi qua Nginx, mọi secret đọc từ `.env`, có `/health` check.
- Lịch sử Migration đã được kiểm chứng chạy thông suốt 100% lên DB PostgreSQL mới tinh (`has-pending-model-changes = 0`).

### Checklist 3 việc nhỏ nên làm trước khi bấm Deploy (khoảng 20–30 phút)
- [x] **1. Sửa `Readme.md` & `CV_PROJECT_SUMMARY.md`:** *(Đã hoàn thành — đồng bộ 193 tests, 33 REST Controllers, 198 Handlers, 229 Components, xóa 3 link chết và gọt các cụm từ tuyệt đối)*
- [x] **2. Bắt lỗi PostgreSQL `23505` (`UniqueViolation`) → `409 Conflict` trong `GlobalExceptionFilter.cs`:** *(Đã hoàn thành & kiểm chứng bằng test song song 10 vòng x 5 request trên PostgreSQL 15 thật)*
- [ ] **3. Sau khi deploy xong lên VPS:**
  - Tạo sẵn 2 tài khoản demo (1 Admin, 1 Nhân viên) + 1 dự án mẫu có vài công việc trên Kanban.
  - Gắn **Link Demo** (hoặc video quay màn hình 3 phút demo Kanban + 2 tab test `409` + AI Chat) ngay đầu `Readme.md` và CV.
