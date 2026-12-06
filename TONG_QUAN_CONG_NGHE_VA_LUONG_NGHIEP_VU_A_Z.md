# TỔNG QUAN CÔNG NGHỆ & LUỒNG NGHIỆP VỤ HỆ THỐNG TỪ A - Z
**(Tài liệu Kiến trúc Tổng thể, Luồng Xử lý các Handle Nghiệp vụ & Trải nghiệm Vận hành Thực tế – Cập nhật mới nhất)**

---

## PHẦN 1: TỔNG QUAN KIẾN TRÚC & CÔNG NGHỆ SỬ DỤNG (TECH STACK)

### 1.1. Mô hình Kiến trúc Phần mềm
Hệ thống được xây dựng theo chuẩn **Clean Architecture (Kiến trúc Sạch 4 tầng)** kết hợp mẫu thiết kế **CQRS (Command Query Responsibility Segregation)** thông qua thư viện **MediatR** và **Domain-Driven Design (DDD)**:

* **Tầng Domain (`EnterpriseTaskManagement.Domain`):** Chứa các thực thể cốt lõi (*Entities, Aggregate Roots, Value Objects*), các quy tắc nghiệp vụ bất biến, sự kiện miền (*Domain Events*) và bộ mã lỗi chuẩn hóa (*Result & Error Pattern*). Hoàn toàn độc lập, không phụ thuộc vào bất kỳ thư viện hạ tầng nào.
* **Tầng Application (`EnterpriseTaskManagement.Application`):** Chứa toàn bộ các **Handlers** xử lý nghiệp vụ được chia tách rõ thành **Commands** (luồng Ghi/Thay đổi trạng thái) và **Queries** (luồng Đọc/Thống kê), các trình xử lý sự kiện thông báo (*Notification Event Handlers*), dịch vụ kiểm tra quy tắc dùng chung (`ChecklistTaskGuard`, `TaskScheduleValidator`, `WipLimitChecker`) kèm theo các chốt chặn tự động (**MediatR Pipeline Behaviors**).
* **Tầng Infrastructure (`EnterpriseTaskManagement.Infrastructure`):** Thực thi kết nối cơ sở dữ liệu (**EF Core 8 + PostgreSQL + `pgvector`**), bảo mật (**JWT + Stateful Session Check, PBKDF2 Hashing, Project & Department Access Scoping**), tích hợp đám mây (**Google Gemini AI, Cloudinary, MailKit SMTP, hạ tầng VAPID Web Push**) và các tiến trình chạy ngầm (**Background Workers**).
* **Tầng Giao tiếp API (`EnterpriseTaskManagement.API`):** Cung cấp hệ thống **RESTful API Controllers**, cổng kết nối thời gian thực **SignalR Hub (`/hubs/chat`)**, bộ giới hạn tần suất **3 tầng (`Rate Limiter`)**, chuẩn hóa phản hồi lỗi HTTP JSON và bộ lọc ngoại lệ toàn cục (**Global Exception Filter**).

---

### 1.2. Bảng Tổng hợp Công nghệ Sử dụng

| Nhóm chức năng | Công nghệ / Thư viện | Vai trò tổng quan trong hệ thống |
| :--- | :--- | :--- |
| **Nền tảng Backend** | **ASP.NET Core 8.0 Web API** | Xử lý trung tâm toàn bộ REST API, Middleware bảo mật, kiểm tra cấu hình bắt buộc lúc khởi động và Hosted Services. |
| **Điều phối Nghiệp vụ** | **MediatR (CQRS) + FluentValidation** | Phân tách từng nghiệp vụ thành các `CommandHandler` và `QueryHandler` độc lập; tự động kiểm tra dữ liệu đầu vào trước khi vào Handler. |
| **Cơ sở dữ liệu & ORM** | **EF Core 8 + PostgreSQL + `pgvector`** | Lưu trữ dữ liệu quan hệ (hơn 35 bảng), kiểm soát xung đột đồng thời qua cột hệ thống `xmin` (`409 Conflict`), tự động chạy Migration và lưu trữ Vector cho AI. |
| **Bảo mật & Xác thực** | **JWT (`ClockSkew = 0`) + Session DB + PBKDF2-SHA256** | Băm mật khẩu chuẩn OWASP (600.000 vòng lặp + Salt), kiểm tra phiên sống (`session_id`) trong CSDL ở mỗi request, xoay vòng Refresh Token (`HttpOnly` Cookie). |
| **Thời gian thực (Realtime)** | **ASP.NET Core SignalR (WebSockets)** | Đồng bộ tức thì bảng kéo thả Kanban giữa nhiều người xem (có cơ chế hoãn khi đang kéo thẻ), nhắn tin Chat 1-1/Nhóm, chấm đỏ hoạt động và đẩy chuông thông báo. |
| **Trí tuệ nhân tạo (AI)** | **Google Gemini API + Hybrid RAG + AI Engine** | Trợ lý ảo AI Chatbot (Dynamic Text-to-SQL qua Schema Whitelist + Vector Search), Phân rã công việc (Task Breakdown), Tóm tắt thảo luận (Summarizer), Dự báo rủi ro dự án. |
| **Xử lý Bất đồng bộ** | **Transactional Outbox + BackgroundService** | Ghi sự kiện vào bảng `OutboxMessages` cùng Transaction với nghiệp vụ chính; các Worker chạy ngầm quét gửi Email, thông báo và nhắc hạn công việc. |
| **Thông báo & PWA** | **In-App SignalR Notification + VAPID Web Push (Tùy chọn)** | Phân phối thông báo thời gian thực phân tách 2 tab (*Thông báo* / *Đề cập*) theo 3 công tắc cài đặt cá nhân; tích hợp sẵn hạ tầng PWA & VAPID Web Push có thể bật qua cấu hình. |
| **Lưu trữ File & Email** | **Cloudinary SDK + MailKit (Gmail SMTP)** | Lưu trữ ảnh đại diện, tệp đính kèm công việc/tin nhắn với cơ chế Blacklist/Whitelist, chống MIME-sniffing (`nosniff`), giới hạn 20MB/file & Quota 500MB/dự án; gửi email HTML tự động. |
| **Giao diện Frontend** | **React 19 + TypeScript + Vite + CoreUI + Redux** | Ứng dụng SPA tiếng Việt thống nhất, kéo thả Kanban (`@hello-pangea/dnd`), deep-link URL `?taskId=`, gợi ý `@mention`, biểu đồ `Chart.js`, chế độ Sáng/Tối/Tự động. |
| **Triển khai & DevOps** | **Docker Compose + GitHub Actions + Reverse Proxy** | Hỗ trợ `ForwardedHeaders` cho Nginx/Cloudflare/IIS, đóng gói container Backend & PostgreSQL, tự động kiểm tra `pgvector` và cập nhật Migration khi khởi động. |

---

### 1.3. Luồng Đi Của Một Request Qua Đường Ống (MediatR Pipeline)

Mọi thao tác của người dùng từ giao diện gửi xuống Backend đều đi qua một chuỗi chốt chặn tự động trước và sau khi vào **Handler nghiệp vụ**:

```mermaid
flowchart LR
    Client["Giao diện React 19 / SPA"] -->|HTTP Request + JWT| Security["Rate Limiter + JWT & Session DB Check"]
    Security --> Controller["API Controller"]
    Controller -->|MediatR.Send| B1["1. ValidationBehavior<br/>(Kiểm tra dữ liệu đầu vào)"]
    B1 --> B2["2. AuthorizationBehavior<br/>(Kiểm tra Role & Permission động)"]
    B2 --> B3["3. ProjectAccessBehavior<br/>(Chống IDOR + Kiểm tra Thành viên & Khóa Dự án)"]
    B3 --> Handler["4. Command / Query Handler<br/>(Xử lý nghiệp vụ lõi)"]
    Handler --> DB[("PostgreSQL<br/>+ OutboxMessages")]
    Handler --> B4["5. ProjectRealtimeBroadcastBehavior<br/>(Phát sóng SignalR đồng bộ màn hình)"]
    B4 -->|WebSocket| Client
```

1. **Tầng Cửa ngõ — `JWT + Stateful Session Validation` & `Rate Limiter`:** Không chỉ kiểm tra chữ ký và hạn sống JWT (`ClockSkew = TimeSpan.Zero`), mỗi request đều đối chiếu `session_id` trong bảng `UserSessions` (`!IsRevoked && !IsExpired`) để mọi lệnh thu hồi phiên có hiệu lực tức thì. Áp dụng giới hạn tần suất 3 lớp (`auth-strict`, `auth-email`, và Token Bucket toàn cục theo `userId`/`IP`).
2. **Chốt 1 — `ValidationBehavior`:** Tự động kích hoạt các bộ quy tắc `FluentValidation`. Nếu dữ liệu thiếu hoặc sai định dạng, chặn ngay và trả lỗi chi tiết mà không chạm vào CSDL.
3. **Chốt 2 — `AuthorizationBehavior`:** Kiểm tra quyền hạn hệ thống thông qua `PermissionChecker` (kết hợp quyền theo Role có bộ nhớ đệm 5 phút với quyền ngữ cảnh động của Trưởng phòng / Quản lý dự án / Thành viên dự án).
4. **Chốt 3 — `ProjectAccessBehavior`:** Tự động suy diễn `ProjectId` từ `ProjectId`, `TaskId`, `ChecklistId`, `ChecklistItemId`, `CommentId`, `AttachmentId`, `LabelId`, `DependencyId` hoặc `WorkLogId`:
   - Nếu người dùng không có quyền tiếp cận dự án, trả về `404 Project.NotFound` (chống dò quét ID / Anti-IDOR) và tự động ghi hành vi bị từ chối vào **Audit Log (`AuditAction.Reject`)**.
   - Với các lệnh thay đổi dữ liệu (`*Command`), bắt buộc người gọi phải là **Admin**, **Quản lý dự án** hoặc **Thành viên đang hoạt động của dự án** (`EnsureMemberOrManagerAsync`), đồng thời dự án phải đang ở trạng thái cho phép ghi (`Planning` hoặc `Active`).
5. **Bước 4 — `Handler`:** Thực thi logic nghiệp vụ, ghi `ActivityLog` / `AuditLog`, lưu CSDL và phát sự kiện miền / Outbox.
6. **Chốt 5 — `ProjectRealtimeBroadcastBehavior`:** Ngay sau khi một Command thay đổi Dự án/Kanban/Công việc thành công, tự động phát tín hiệu qua **SignalR** tới các thành viên đang mở dự án để đồng bộ giao diện tức thì.

---

## PHẦN 2: LUỒNG TỔNG QUÁT CỦA CÁC HANDLE NGHIỆP VỤ TỪ A - Z

### PHÂN HỆ A: XÁC THỰC, BẢO MẬT & QUẢN LÝ PHIÊN (AUTH & SESSIONS)

#### 1. Luồng Tự đăng ký & Kích hoạt Email (`Register` & `VerifyEmail`)
* **Đầu vào:** Người dùng nhập Họ tên, Username, Email, Mật khẩu tại trang Đăng ký.
* **Luồng xử lý tại Handler:**
  1. Kiểm tra trùng lặp Username và Email trong hệ thống.
  2. Băm mật khẩu bằng thuật toán `PBKDF2-HMAC-SHA256` với 600.000 vòng lặp và Salt ngẫu nhiên.
  3. Khởi tạo tài khoản `User` ở trạng thái *Chờ kích hoạt (`PendingActivation`)*, chưa có hồ sơ nhân sự.
  4. Sinh mã xác thực lưu vào bảng `EmailVerifications` kèm thời hạn hết hạn và đẩy sự kiện vào `OutboxMessages`.
  5. Tiến trình chạy ngầm đọc Outbox và gửi Email chứa đường dẫn kích hoạt tới hộp thư người dùng.
  6. Khi người dùng bấm vào đường dẫn, `VerifyEmailCommandHandler` kiểm tra tính hợp lệ của mã, chuyển trạng thái tài khoản sang *Đang hoạt động (`Active`)* và đánh dấu đã xác thực email.

#### 2. Luồng Đăng nhập Đa lớp & Chống Dò mật khẩu (`LoginCommandHandler`)
* **Đầu vào:** Username/Email, Mật khẩu, thông tin thiết bị (`UserAgent`) và địa chỉ IP.
* **Luồng xử lý tại Handler:**
  1. Tìm tài khoản kèm danh sách Vai trò (`Roles`), Quyền hạn (`Permissions`) và Hồ sơ nhân sự (`EmployeeProfile`).
  2. Kiểm tra điều kiện đăng nhập: Tài khoản đã kích hoạt email chưa? Có đang bị khóa vĩnh viễn hoặc khóa tạm thời (`LockedUntil`) không?
  3. Xác thực mật khẩu với chuỗi băm. Nếu sai: tăng bộ đếm `FailedLoginCount`, ghi nhận lịch sử đăng nhập thất bại và Audit Log; nếu sai chạm mốc **5 lần liên tiếp**, tự động khóa tài khoản tạm thời.
  4. Nếu đúng mật khẩu: xóa bộ đếm lỗi, khởi tạo một phiên đăng nhập mới (`UserSession`) lưu thiết bị và IP (tự động thu hồi phiên cũ nhất nếu vượt quá số phiên tối đa cho phép).
  5. Sinh `AccessToken` (JWT chứa `sub`, `session_id`, Role, DepartmentId) và `RefreshToken` (lưu vào Cookie `HttpOnly` và CSDL).

#### 3. Luồng Làm mới Phiên tự động & Hàng đợi Chống Gọi Trùng (`RefreshCommandHandler` & `axiosClient`)
* **Tại Backend:** Kiểm tra phiên (`UserSession`) chưa bị thu hồi và `RefreshToken` còn hạn; nếu hợp lệ thì thu hồi token cũ và cấp cặp `AccessToken` + `RefreshToken` mới (*Token Rotation*).
* **Tại Frontend (`axiosClient.ts`):** Khi nhiều request cùng gặp `401`, hệ thống tự động xếp hàng (`failedQueue`), chỉ gọi `/auth/refresh` đúng 1 lần rồi phát lại toàn bộ request đang chờ; riêng lỗi `403` của thao tác ghi (`POST/PUT/DELETE`) chỉ hiển thị thông báo toast tại chỗ mà không chuyển trang, bảo vệ toàn vẹn dữ liệu người dùng đang nhập.

#### 4. Luồng Quên mật khẩu & Đổi mật khẩu bắt buộc (`ForgotPassword` & `ChangePassword`)
* **Luồng Quên mật khẩu:** Sinh **Mật khẩu tạm thời** ngẫu nhiên, bật cờ `PasswordMustChange = true`, thu hồi toàn bộ phiên đăng nhập hiện có và gửi mật khẩu tạm qua Email.
* **Luồng Đổi mật khẩu:** `ProtectedRoute` trên giao diện bắt buộc điều hướng sang `/change-password` khi `PasswordMustChange = true`. Sau khi đổi mật khẩu thành công, hệ thống tắt cờ này, thu hồi các phiên trên thiết bị khác và ghi Audit Log.

#### 5. Luồng Quản lý & Thu hồi Phiên thiết bị (`SessionManagement` Handlers)
* Giới hạn nghiêm ngặt chỉ dành cho Quản trị viên cấp cao (`SUPER_ADMIN`, `ADMINS`) ở cả tầng Handler lẫn Menu điều hướng.
* Hỗ trợ theo dõi IP, trình duyệt, trạng thái phiên và 3 cấp độ thu hồi từ xa: thu hồi 1 phiên lẻ (`RevokeSession`), thu hồi mọi phiên của 1 tài khoản (`RevokeAllUserSessions`), hoặc thu hồi khẩn cấp toàn hệ thống (`RevokeAllSessions`).

---

### PHÂN HỆ B: QUẢN TRỊ TỔ CHỨC & HỒ SƠ NHÂN SỰ (ORGANIZATION & HRM)

#### 1. Luồng Quản lý Phòng ban & Chức vụ
* **Phòng ban (`Department` Handlers):** Tạo, cập nhật, gán Trưởng phòng (`ManagerUserId`), quản lý thành viên phòng ban (hỗ trợ vai trò Trưởng phòng `Head` / Phó phòng `DeputyHead`) và xóa phòng ban an toàn.
* **Chức vụ (`Position` Handlers):** Tạo, cập nhật, bật/tắt hoạt động, chặn xóa chức vụ nếu đang có nhân sự đảm nhiệm.

#### 2. Luồng Onboarding Nhân viên 2 chiều (`CreateEmployee` & `GetPendingAccounts`)
* **Chiều 1 (Tạo mới):** HR/Quản trị nhập thông tin $\rightarrow$ Tự sinh tài khoản `User` + mật khẩu tạm + gán role `EMPLOYEE` + tạo `EmployeeProfile` + gán `DepartmentMember` + gửi email thông báo.
* **Chiều 2 (Duyệt tài khoản tự đăng ký):** Trên Dashboard, tài khoản chưa gắn hồ sơ nhận thông báo chờ duyệt; HR xem danh sách (`GetPendingAccountsQueryHandler`) và gán mã nhân viên, phòng ban, chức vụ chính thức.

#### 3. Luồng Nhập Hàng loạt Nhân sự từ Excel / CSV (`BulkImportEmployeesCommandHandler`)
* Đọc file mẫu `Template_NhanVien.csv`, kiểm tra hợp lệ từng dòng (Mã NV, Họ tên, Email, Mã phòng ban, Mã chức vụ) và trùng lặp tài khoản, tự động khởi tạo `User` + `EmployeeProfile` + `DepartmentMember`, trả về `BulkImportResultDto` thống kê chi tiết dòng thành công và lý do lỗi từng dòng.

---

### PHÂN HỆ C: PHÂN QUYỀN ĐỘNG ĐA TẦNG & BẢO MẬT PHẠM VI (RBAC & DATA SCOPING)

#### 1. Luồng Quản trị Vai trò & Quyền hạn Động (`Role`, `Permission`, `UserRole` Handlers)
* Quản lý phân nhóm mã quyền (`Module.Action`), cấu hình quyền hạn cho từng Role và gán Role cho Người dùng.
* Trên giao diện Sidebar (`_nav.tsx` & `AppSidebar.tsx`), menu tự động lọc gọn theo quyền và vai trò thực tế: tài khoản Nhân viên chỉ thấy các chức năng làm việc hàng ngày (*Dashboard*, *Phòng ban*, *Dự án*, *Công việc*, *Lịch công việc*, *Tệp*, *Hoạt động*, *Tin nhắn*, *Thông báo*, *Cài đặt*); các mục quản trị (*Nhân viên*, *Vai trò*, *Quyền*, *Người dùng*, *Quản lý phiên*, *Nhật ký kiểm toán*, *Báo cáo*, *Thùng rác*) tự động ẩn nếu không có quyền tương ứng.

#### 2. Luồng Phân quyền Phạm vi Dữ liệu Tập trung (`ProjectAccessService`)
* **Quản trị viên (`Admin` / `SUPER_ADMIN`):** Toàn quyền truy cập và giám sát tất cả dự án, công việc, phòng ban.
* **Trưởng phòng (`Department Manager`):** Được quyền xem các dự án trực thuộc phòng ban mình quản lý.
* **Quản lý dự án (`ManagerId`) & Thành viên dự án đang hoạt động (`ProjectMembers.IsActive`):** Nhìn thấy và thao tác trên đúng các dự án mình quản lý hoặc tham gia. Quy tắc này được áp dụng nhất quán trên Dự án, Bảng Kanban, Danh sách công việc, Lịch, Dashboard, Nhật ký hoạt động, Thông báo và Trợ lý AI.

---

### PHÂN HỆ D: QUẢN LÝ VÒNG ĐỜI DỰ ÁN (PROJECT LIFECYCLE MANAGEMENT)

#### 1. Luồng Khởi tạo & Vòng đời Dự án
* **Khởi tạo (`CreateProjectCommandHandler`):** Tự động đảm bảo Quản lý dự án và thành viên nằm trong `ProjectMembers`, đồng thời **tự động khởi tạo Bảng Kanban mặc định với 4 cột chuẩn**: `Todo`, `In Progress`, `Review`, `Done`.
* **Chuyển đổi trạng thái (`ChangeProjectStatusCommandHandler`):**
  - Chuyển đổi giữa `Planning`, `Active`, `OnHold`, `Completed`, `Cancelled` và phát thông báo dự án (`PROJECT_STATUS_CHANGED`) tới các thành viên đang hoạt động.
  - Khi đóng dự án sang `Completed`, nếu còn công việc chưa hoàn thành hệ thống cảnh báo chặn (`Project.IncompleteTasksExist`) và chỉ cho phép đóng khi PM/Admin xác nhận hoàn thành cưỡng bức (`Force = true`).
  - Khi dự án ở trạng thái `OnHold`, `Completed` hoặc `Cancelled`, toàn bộ bảng Kanban, Công việc và Checklist tự động chuyển sang chế độ **Chỉ đọc (Read-only)**.

#### 2. Luồng Kiểm soát Thời hạn & Gia hạn Nhanh Dự án Quá hạn
* Hệ thống kiểm tra lịch trình công việc qua `TaskScheduleValidator` (trả về cảnh báo mềm `warnings` hiển thị toast trực quan khi ngày công việc chạm/vượt ngưỡng cần lưu ý mà không làm đứt quãng luồng vận hành hợp lệ).
* Khi dự án đã quá `EndDate`, bảng Kanban hiển thị biểu ngữ cảnh báo số ngày quá hạn kèm nút **Gia hạn dự án nhanh** ngay tại đầu bảng giúp Quản lý dự án / Admin cập nhật hạn mới tức thì mà không phải rời màn hình làm việc.

---

### PHÂN HỆ E: QUẢN LÝ CÔNG VIỆC, KANBAN, CHECKLIST & KỶ LUẬT QUY TRÌNH (KANBAN & TASKS)

#### 1. Luồng Tạo, Cập nhật, Danh sách & Nhập Hàng loạt Công việc
* **Tạo công việc (`CreateTaskCommandHandler`):** Gán người thực hiện, nhãn màu (hỗ trợ tạo nhãn mới ngay trong popup tạo việc), độ ưu tiên, hạn bắt đầu/kết thúc. Thông báo `TASK_CREATED` chỉ gửi gọn cho Quản lý dự án (nếu người tạo khác PM và PM chưa nằm trong danh sách nhận `TASK_ASSIGNED`), tránh spam toàn dự án.
* **Cập nhật công việc (`UpdateTaskCommandHandle`):** Ghi nhận đầy đủ `ActivityLog`, nhưng **chỉ phát thông báo `TASK_UPDATED`** khi có thay đổi thực sự trên 3 trường trọng yếu: **Tiêu đề**, **Mức độ ưu tiên**, hoặc **Ngày hạn chót** (so sánh chuẩn theo ngày `.Date`, xử lý an toàn giá trị `null`; nếu chỉ sửa Mô tả, sửa `StartDate` hoặc chỉ lệch phần giờ trong cùng ngày thì không gây nhiễu thông báo).
* **Nhập hàng loạt công việc (`BulkImportTasksCommandHandler`):** Phân tích file CSV mẫu, tạo các công việc vào bảng Kanban và chỉ gửi **đúng 1 thông báo tổng hợp (`TASK_IMPORTED`)** cho PM.
* **Danh sách công việc thống nhất (`TaskListPage`):** Sử dụng chung API phân trang `GET /api/v1/getalltasks` cho cả trang *Tất cả công việc* (`/tasks`) và tab *Công việc của dự án* (`/projects/:id/tasks`), tự reset về trang 1 khi chuyển dự án, hiển thị đầy đủ Người thực hiện, Nhãn, Trạng thái, Ưu tiên, Tiến độ, số lượng bình luận/tệp đính kèm và bộ lọc.

#### 2. Luồng Kéo thả Thẻ, Deep-link Kanban & Quy tắc Chuyển trạng thái (`MoveTaskCommandHandler`)
* **Trải nghiệm trên Bảng Kanban (`KanbanBoard.tsx`):**
  - Đồng bộ thời gian thực qua SignalR nhưng tự động **tạm hoãn cập nhật khi người dùng đang giữ chuột kéo thẻ** (`isBusy: isDragging`) để chống giật thẻ.
  - Tự động gắn **deep-link `?taskId={id}`** lên thanh địa chỉ khi mở Modal công việc: hỗ trợ copy link gửi đồng nghiệp mở thẳng đúng thẻ (nếu thẻ không tồn tại hoặc không có quyền `404`/`403` sẽ tự dọn URL và báo toast nhẹ, không làm văng trang) và hỗ trợ bấm nút **Back của trình duyệt** để đóng Modal mà không thoát khỏi bảng Kanban.
* **Các quy tắc kiểm soát chuyển trạng thái tại `MoveTaskCommandHandler`:**
  1. **Giới hạn WIP (`Task.WipLimitExceeded`):** Chặn kéo thẻ vào cột đích nếu vượt giới hạn số lượng công việc tối đa đang xử lý của cột đó.
  2. **Quan hệ tiền nhiệm (`Task.PredecessorIncomplete`):** Luôn chặn chuyển sang `Done` nếu công việc tiền nhiệm (`FinishToStart`) chưa hoàn thành; chặn bắt đầu làm tùy theo cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished`.
  3. **Công việc con (`Task.SubtasksIncomplete`):** Chặn hoàn thành công việc cha khi vẫn còn công việc con chưa `Done`.
  4. **Bắt buộc qua cổng Kiểm duyệt (`Task.MustPassReviewBeforeDone`):** Mọi vai trò (kể cả Admin) đều phải đưa công việc qua cột `Review` trước khi sang `Done`, không cho phép kéo tắt từ `Todo`/`InProgress` thẳng sang `Done`.
  5. **Không ép 100% Checklist khi duyệt `Review → Done`:** Cho phép nghiệm thu hoàn thành cả với công việc không có Checklist, Checklist rỗng hoặc còn mục kiểm tra chưa tick. Hệ thống **giữ nguyên trạng thái thực tế của từng CheckItem** (không tự động tick hộ, không tự đánh dấu Checklist hoàn thành, không phát `TASK_CHECKLIST_COMPLETED` giả) và ghi chú rõ số mục checklist chưa hoàn thành vào `ActivityLog`.
  6. **Quyền phê duyệt & Chống tự duyệt (`Review Authorization & Anti-Self-Approval`):** Chỉ Admin, PM hoặc Reporter mới được duyệt `Review → Done` (`Task.ReviewApprovalRequired`). Nếu người thực hiện (`Assignee`) đồng thời là Reporter (không phải Admin/PM), hệ thống chặn tự nghiệm thu công việc của chính mình (`Task.SelfApprovalForbidden`); nếu Admin hoặc PM tự duyệt thì hệ thống cho phép và đóng dấu rõ `"Tự duyệt hoàn thành công việc (Admin/PM)"` vào `AuditLog` và `ActivityLog`.
  7. **Khóa mở lại từ `Done` (`Task.ReopenFromDoneForbidden`):** Chỉ Admin, PM hoặc Reporter mới có quyền kéo mở lại công việc đã hoàn thành.

#### 3. Cổng Kiểm duyệt Nghiệm thu Chuyên biệt (Review Approval Gateway)
Khi công việc ở trạng thái `Review`, đầu cửa sổ chi tiết hiển thị biểu ngữ nghiệm thu:
* **Phê duyệt (`ApproveTaskReviewCommandHandler`):** Admin/PM/Reporter hợp lệ bấm *"Phê duyệt Hoàn thành"*, công việc chuyển sang `Done`, ghi `ActivityType.TaskApproved` và phát thông báo `TASK_APPROVED`.
* **Yêu cầu sửa lại (`RejectTaskReviewCommandHandler`):** Bắt buộc nhập lý do tối thiểu **5 ký tự** (`Task.RejectReasonTooShort`), chuyển công việc về `InProgress` kèm cờ `SuppressMovedNotification = true` để chỉ gửi **đúng 1 thông báo `TASK_REJECTED`** duy nhất thay vì bắn trùng với `TASK_MOVED`.

#### 4. Luồng Checklist Thông minh & Khóa Chỉnh sửa khi Công việc Hoàn thành (`Checklist` & `ChecklistItem` Handlers)
* **Khóa toàn diện khi `Task.Status == Done` (`ChecklistTaskGuard`):** Toàn bộ 11 Command Handler thao tác trên `Checklist` và `ChecklistItem` (tạo, đổi tên, xóa, hoàn thành, mở lại, thêm/sửa/xóa/tick/đổi thứ tự mục kiểm tra) đều chặn ngay ở Backend với mã lỗi `Task.ChecklistLockedWhenDone` khi công việc đã `Done`. Khi công việc được mở lại (Reopen), mọi thao tác hoạt động bình thường trở lại với nguyên trạng dữ liệu cũ.
* **Thông báo theo trạng thái tổng thể (Phương án 1A):**
  - Mọi thao tác tick, bỏ tick, thêm, sửa, xóa từng mục kiểm tra đều ghi nhận đầy đủ vào `ActivityLog` nhưng **không phát thông báo lẻ gây spam**.
  - Chỉ phát `TASK_CHECKLIST_COMPLETED` khi toàn bộ danh sách kiểm tra chuyển từ `Incomplete → Completed` (100% mục hoàn thành), và chỉ phát `TASK_CHECKLIST_REOPENED` khi danh sách đang hoàn thành 100% bị mở lại (`Completed → Incomplete`).
* **Trải nghiệm nhập liệu mượt tiếng Việt (`ChecklistSection.tsx`):** Sửa nội dung mục kiểm tra bằng state cục bộ, xử lý an toàn bộ gõ tiếng Việt IME (`isComposing`), chỉ gọi API cập nhật đúng 1 lần khi `onBlur` hoặc nhấn `Enter` (nếu nội dung thực sự thay đổi và không rỗng), nhấn `Escape` để hoàn tác, không ghi đè ô đang focus khi có đồng bộ SignalR; hỗ trợ nhấp trực tiếp vào tiêu đề nhóm Checklist để đổi tên tại chỗ.

#### 5. Luồng Bình luận Phân nhánh & Gợi ý `@mention` (`Comment` Handlers & `CommentSection`)
* Hỗ trợ bình luận gốc và trả lời theo luồng cho tất cả bình luận (bao gồm cả việc người viết tự trả lời nối tiếp dưới bình luận của chính mình, giữ tách biệt an toàn với quyền *Sửa / Xóa* của tác giả).
* Khi gõ `@` trong ô bình luận chính hoặc ô trả lời, giao diện gợi ý danh sách thành viên đang hoạt động của dự án (loại trừ bản thân, hỗ trợ tìm không dấu tiếng Việt, chọn bằng phím mũi tên + `Enter` an toàn IME hoặc chuột, đóng bằng `Escape`).
* Khi gửi bình luận, chỉ trích xuất ID của những thành viên thực sự còn xuất hiện dưới dạng `@Tên` trong nội dung cuối cùng (`mentionedEmployeeIds`) và làm nổi bật nhẹ `@Tên` khi hiển thị. Backend gửi `TASK_MENTIONED` vào tab *Đề cập* cho người được tag (thuộc dự án) và tự động loại trừ họ khỏi danh sách nhận `TASK_COMMENTED` để không bị trùng thông báo.

#### 6. Luồng Người theo dõi Công việc (`TaskWatcher` Handlers)
* Hỗ trợ chủ động **Theo dõi (Watch)** hoặc **Bỏ theo dõi mềm (Soft-Unwatch, `IsActive = false`)** để hệ thống ghi nhận dứt điểm ý muốn ngừng nhận thông báo của người dùng mà không tự động thêm lại ngoài ý muốn.
* Mọi thông báo phát tới người theo dõi qua `TaskNotificationRecipientResolver` đều kiểm tra lại tư cách thành viên dự án đang hoạt động (`Active Project Membership`), ngăn rò rỉ thông báo cho nhân sự đã rời dự án.

#### 7. Luồng Bảo mật Tệp đính kèm, Quan hệ Phụ thuộc & Giờ làm việc
* **Tệp đính kèm (`TaskAttachmentController`):** Giới hạn kích thước tải lên 20MB/tệp và hạn mức 500MB/dự án; áp dụng Blacklist chặn tuyệt đối file thực thi/kịch bản nguy hiểm (`.exe`, `.bat`, `.cmd`, `.sh`, `.php`, `.js`...) và Whitelist tài liệu/ảnh an toàn. Khi tải/xem tệp, Backend không tin `Content-Type` từ client mà gắn cứng `X-Content-Type-Options: nosniff`, chỉ hiển thị inline PDF/ảnh và ép tải về (`attachment`) với các loại tệp khác; phát thông báo `TASK_ATTACHMENT_ADDED` khi đính kèm thành công.
* **Quan hệ Phụ thuộc (`TaskDependency`) & Giờ làm việc (`WorkLog`):** Đầy đủ tầng Domain/Application (kiểm tra chu trình vòng lặp bằng thuật toán **DFS**, theo dõi thời gian thực tế); trên `TaskDetailModal` hiện giữ giao diện tinh gọn (ẩn khung nhập Dependency/WorkLog nâng cao) trong khi vẫn duy trì kiểm tra ràng buộc tiền nhiệm ở Backend.

---

### PHÂN HỆ F: CHẾ ĐỘ XEM LỊCH & THÙNG RÁC HỆ THỐNG (CALENDAR & RECYCLE BIN)

#### 1. Chế độ xem Lịch Công việc Tập trung (`Calendar` Handlers)
* API `GET /api/v1/calendar/tasks` tra cứu công việc theo khoảng thời gian, hỗ trợ lọc theo dự án và chế độ *"Chỉ việc của tôi"* (`onlyMine`), bao gồm cả việc hiển thị hợp lý các công việc chưa gắn hạn dựa trên ngày tạo (`CreatedAt`). Bấm vào công việc trên Lịch mở trực tiếp `TaskDetailModal` với đầy đủ cột và thành viên dự án.

#### 2. Thùng rác & Phục hồi Dữ liệu Doanh nghiệp (`RecycleBin` Handlers)
* Quản lý tập trung các **Dự án** và **Công việc** đã bị xóa mềm (`IsDeleted = true`) theo phạm vi quản trị (Admin xem toàn hệ thống, Quản lý dự án xem các mục thuộc dự án mình quản lý; trên Menu trái mục *Thùng rác* được ẩn gọn đối với tài khoản Nhân viên thông thường).
* **Khôi phục (`Restore`):** Khôi phục lại trạng thái hoạt động (`IsDeleted = false`); chặn khôi phục công việc lẻ nếu dự án cha đang nằm trong Thùng rác (`RecycleBin.ProjectIsDeleted`).
* **Xóa vĩnh viễn (`Hard Delete`):** Dọn sạch toàn bộ bản ghi con liên kết (Checklist, Comment, Attachment, Assignment, Watcher, Dependency, WorkLog) trước khi xóa gốc và bắt buộc ghi vết vào **Audit Log**.

---

### PHÂN HỆ G: GIAO TIẾP NỘI BỘ THỜI GIAN THỰC (REALTIME CHAT & PRESENCE)

* **Chat Cá nhân (1-1) & Chat Nhóm:** Truy cập nhanh từ cả mục **Tin nhắn (`/messages`)** trên thanh Menu trái lẫn biểu tượng trên Header (kèm badge số tin chưa đọc). Hỗ trợ nhắn văn bản, gửi ảnh/tài liệu, trả lời trích dẫn, thả biểu cảm, chỉnh sửa/thu hồi tin nhắn.
* **Chat `@mention` đồng bộ Trung tâm Thông báo:** Khi nhắc tên thành viên trong cuộc trò chuyện, `SendMessageCommandHandler` định tuyến qua `NotificationService` với mã `CHAT_MENTIONED`, hiển thị trực tiếp trong tab **Đề cập** và điều hướng chính xác về hội thoại qua `conversationId`.
* **Presence & Project Viewers:** Đồng bộ trạng thái Online/Offline và hiển thị danh sách thành viên đang cùng mở bảng Kanban theo thời gian thực qua SignalR.

---

### PHÂN HỆ H: ĐỘNG CƠ THÔNG BÁO THÔNG MINH, 2 TAB PHÂN LOẠI & CÀI ĐẶT CÁ NHÂN

#### 1. Tiến trình Nền & Chống Trùng lặp (`OutboxProcessorService` & `DeadlineNotificationService`)
* `OutboxProcessorService`: Xử lý bất đồng bộ gửi thông báo SignalR và Email qua MailKit.
* `DeadlineNotificationService`: Quét định kỳ phát cảnh báo sắp đến hạn (`TASK_DUE_SOON`) và quá hạn (`TASK_OVERDUE`), khử trùng lặp chặt chẽ bằng khóa `DeduplicationKey`.

#### 2. Phân loại 2 Tab, Bộ lọc Ngữ cảnh & Chính sách 3 Công tắc (`NotificationSettingPolicy`)
* **Hai tab tách biệt trên trang Thông báo:**
  - Tab **Thông báo:** Hiển thị thông báo công việc, dự án, bình luận/trả lời (`TASK_COMMENTED`, `TASK_COMMENT_REPLIED`), hoàn thành/mở lại Checklist, tệp đính kèm, nhắc hạn (ẩn bộ lọc Mention không liên quan).
  - Tab **Đề cập (`Mention`):** Chỉ hiển thị các lần được nhắc tên trực tiếp (`TASK_MENTIONED`, `COMMENT_MENTIONED`, `CHAT_MENTIONED`) cùng bộ lọc rút gọn đúng ngữ cảnh.
* **Ba công tắc cài đặt thông báo cá nhân (Phương án A):**
  1. `TaskReminderEnabled`: Bật/tắt 4 loại thông báo nhắc hạn công việc.
  2. `ProjectNotificationEnabled`: Bật/tắt thông báo cập nhật thông tin & đổi trạng thái dự án (`PROJECT_UPDATED`, `PROJECT_STATUS_CHANGED`).
  3. `MentionNotificationEnabled`: Bật/tắt 3 loại thông báo nhắc tên `@mention`.
  - Các thông báo nghiệp vụ cốt lõi (giao/gỡ việc `TASK_ASSIGNED`/`TASK_UNASSIGNED`, thêm/gỡ thành viên dự án, duyệt/từ chối nghiệm thu, bình luận, Checklist hoàn thành...) luôn được chuyển tới đúng người liên quan đang còn quyền trong dự án.
* **Điều hướng an toàn & Đồng bộ Badge tức thì:**
  - Khi bấm vào thông báo `TASK_DELETED` (công việc đã xóa) hoặc `PROJECT_MEMBER_REMOVED` (vừa bị gỡ khỏi dự án), hệ thống không điều hướng vào đường dẫn lỗi mà đưa về bảng Kanban dự án (nếu còn quyền) hoặc giữ an toàn tại trang Thông báo.
  - Thao tác *Đánh dấu đã đọc* / *Đánh dấu tất cả đã đọc* đồng bộ tức thì số chấm đỏ trên chuông Header; kết nối lại SignalR hoặc polling không làm nhảy trùng số đếm.
* **Tùy chỉnh Giao diện (`Settings.tsx`):** Tab **Giao diện** cho phép chuyển đổi chế độ **Sáng (Light) / Tối (Dark) / Tự động (Auto)** đồng bộ ngay với thanh Header (phần chọn ngôn ngữ cục bộ được tạm ẩn trong code để đảm bảo toàn hệ thống hiển thị nhất quán 100% tiếng Việt).

---

### PHÂN HỆ I: TRỢ LÝ ẢO AI ĐA TÁC TỬ & BẢO MẬT ZERO-TRUST (AI ECOSYSTEM)

#### 1. Trợ lý AI Chatbot Hybrid RAG (`SendMessageCommandHandler`)
* Kết hợp **Dynamic Text-to-SQL** (AI sinh `AIQueryPlan` JSON $\rightarrow$ `AIDynamicSqlGenerator` kiểm tra qua danh sách trắng bảng/cột `AISchemaProvider`, chặn cột nhạy cảm `IsSensitive`, parameter hóa 100% giá trị lọc, khóa `LIMIT <= 100` và timeout `15s`) cùng **Vector Semantic Search** trên `pgvector`.
* Bảo mật **Zero-Trust**: Phạm vi dữ liệu (`AIDataScope`) luôn được Backend tự xác định từ CSDL theo tài khoản đăng nhập hiện tại (`AIDataScopeResolver`), tuyệt đối không nhận quyền từ Frontend hay LLM; tập dự án được phép rỗng sẽ tự động khóa truy vấn (`1 = 0`) tránh rò rỉ dữ liệu.

#### 2. Tác tử Phân rã Công việc Thông minh (`BreakdownTaskCommandHandler`)
* **Endpoint:** `POST /api/v1/ai/tasks/{taskId}/breakdown` (tùy chọn `autoApply: true/false`).
* Phân tích tiêu đề và mô tả công việc để đề xuất 3 - 6 đầu việc con chuẩn Agile/Scrum (có cơ chế fallback thông minh nếu kết nối Gemini gián đoạn) và tự động tạo Checklist/CheckItem khi chọn áp dụng.
* **Chốt chặn bảo vệ trạng thái `Done`:** Khi công việc đã ở trạng thái `Done`, cả Backend (`Task.ChecklistLockedWhenDone`) lẫn giao diện `TaskAIAssistantModal` đều **khóa thao tác phân rã và thêm Checklist bằng AI** (không tự động mở lại công việc), yêu cầu người dùng mở lại công việc trước nếu muốn chỉnh sửa Checklist.

#### 3. Tác tử Tóm tắt Thảo luận Công việc (`SummarizeTaskCommandHandler`)
* **Endpoint:** `POST /api/v1/ai/tasks/{taskId}/summarize`.
* Tổng hợp toàn bộ chuỗi bình luận thành bản tóm tắt ngắn gọn (ý chính, thống nhất quan trọng, hành động tiếp theo). Vẫn mở để người dùng tra cứu ngay cả khi công việc đã hoàn thành (`Done`).

#### 4. Tác tử Dự báo Rủi ro & Tiến độ Dự án (`ForecastProjectRiskQueryHandler`)
* **Endpoint:** `GET /api/v1/ai/projects/{projectId}/risk-forecast`.
* Phân tích tỷ lệ hoàn thành, số công việc quá hạn và độ lệch tiến độ theo thời gian thực để chấm điểm mức độ rủi ro (**Thấp / Trung bình / Cao**) kèm các khuyến nghị điều phối cụ thể ngay trên bảng Kanban.

---

### PHÂN HỆ K: DASHBOARD ĐIỀU HÀNH, BÁO CÁO & NHẬT KÝ HỆ THỐNG (ANALYTICS & AUDIT)

* **Dashboard Đa vai trò (`Dashboard.tsx`):** Mở cho mọi tài khoản (từ Nhân viên đến Quản lý, Admin), tự động co phạm vi thống kê KPI, biểu đồ trạng thái/ưu tiên, xu hướng tiến độ tuần, hoạt động gần đây và thông báo theo đúng dự án/công việc của từng người dùng.
* **Báo cáo Chuyên sâu & Xuất Dữ liệu (`Reports`):** Dành cho tài khoản có quyền `REPORT.VIEW`, phân tích tiến độ dự án, khối lượng công việc nhân sự (Workload), phòng ban và hỗ trợ xuất file báo cáo.
* **Nhật ký Hoạt động (`ActivityLogs`):** Ghi vết toàn bộ diễn biến nghiệp vụ trên dự án và công việc theo phạm vi thành viên tham gia, kèm **chấm đỏ đếm số hoạt động mới chưa xem** trên thanh Header.
* **Nhật ký Kiểm toán (`AuditLogs`):** Dành cho tài khoản có quyền `AUDIT_LOG.VIEW`, ghi vết bất biến các thao tác bảo mật nhạy cảm, thay đổi trạng thái quan trọng (`OldValues` $\rightarrow$ `NewValues`), thông tin thiết bị/IP và các truy cập trái phép bị hệ thống từ chối.
