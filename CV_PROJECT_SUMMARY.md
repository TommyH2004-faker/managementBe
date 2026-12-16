# Mẫu Mô Tả Dự Án MH Work Cho CV & Phỏng Vấn

Tài liệu này cung cấp các phiên bản mô tả dự án **MH Work (Enterprise Project & Task Management System)** viết theo chuẩn **nhà tuyển dụng kỹ thuật & HR thích đọc**: ngắn gọn, có số liệu thật từ chính mã nguồn (100% kiểm chứng được khi phỏng vấn), tập trung vào **bài toán giải quyết → giải pháp kỹ thuật → kết quả đo lường được**.

---

## 1. Bảng số liệu thật của dự án (dùng làm căn cứ trong CV & khi trả lời phỏng vấn)

| Hạng mục | Số liệu thực tế trong hệ thống | Cách diễn đạt ăn điểm trong CV |
|---|---|---|
| Quy mô Backend | **33 REST API Controllers**, **198 CQRS Handlers**, **57 Domain Entities** (.NET 10, Clean Architecture) | *"Thiết kế & phát triển hệ thống Backend 33 REST Controllers, 198 CQRS Handlers theo Clean Architecture"* |
| Quy mô Frontend | **229 React/TypeScript Components**, **28 API Service Modules** | *"Xây dựng giao diện SPA 18 phân hệ nghiệp vụ với React, TypeScript & đồng bộ thời gian thực"* |
| Kiểm thử tự động | **193 Automated Tests pass** (183 Unit/API Tests + **10 Integration Tests trên PostgreSQL 15 thật**: đồng thời 20 vòng, SQLi, unique `23505` với `xUnit`, `WebApplicationFactory`, `Npgsql`) | *"Đảm bảo ổn định nghiệp vụ lõi với 193 bài kiểm thử tự động (0 lỗi), gồm 10 integration tests song song trên PostgreSQL ngăn vượt WIP, ghi đè dữ liệu, duyệt trùng và lỗi `23505`"* |
| Phân quyền & Bảo mật | **RBAC + Contextual Guard 5 cấp vai trò** (`TaskPermissionGuard`, `TaskAssignmentGuard`, `ProjectAccessService`), JWT + Session Revocation, Per-user Rate Limiting | *"Xây dựng phân quyền 2 lớp (RBAC + ngữ cảnh Phòng ban/Dự án) kiểm tra tập trung ở tầng Backend Guard và đồng bộ UI"* |
| Tối ưu AI & Chi phí | **5 tính năng AI** (Chatbot RAG + `pgvector`, Tạo việc nhanh, Phân rã Checklist, Dự báo rủi ro, Tổng hợp lịch) + Rate Limiting + Session Cache 30 phút | *"Tích hợp 5 công cụ AI (Gemini + pgvector) kèm per-user Rate Limiting và cache phiên 30 phút (`sessionStorage`) tránh gọi lặp API AI khi chuyển màn hình"* |
| Vận hành (DevOps) | Docker Compose, Nginx Reverse Proxy, GitHub Actions CI/CD, Serilog, `/health` DB Check, Script Backup/Restore | *"Đóng gói Docker Compose + Nginx, thiết lập GitHub Actions CI/CD (build, test, SSH deploy kèm `/health` check), Serilog và script backup/restore PostgreSQL"* |

> **Lưu ý quan trọng khi điền số % vào CV:** Chỉ ghi những con số bạn **giải thích được cách đo hoặc cơ sở tính** (ví dụ: *"193 automated tests phủ toàn bộ luồng phân quyền, đồng thời trên PostgreSQL và bảo mật lõi"*). Tránh bịa con số mơ hồ kiểu *"tăng 80% doanh thu"* khi chưa có khách hàng trả tiền đo lường — nhà tuyển dụng Senior/Tech Lead sẽ hỏi xoáy ngay chỗ đó.

---

## 2. Mẫu CV Tiếng Việt — Bản ngắn gọn (Khuyên dùng cho CV 1 trang)

### **MH Work — Hệ thống Quản lý Dự án & Công việc Doanh nghiệp** *(Full-stack Developer / Solo Project)*
- **Công nghệ:** `.NET 10`, `ASP.NET Core`, `EF Core`, `PostgreSQL (pgvector)`, `SignalR`, `React`, `TypeScript`, `Docker`, `Nginx`, `GitHub Actions`, `Gemini API`.
- **Mô tả ngắn:** Nền tảng quản lý tổ chức, dự án, Kanban thời gian thực và trợ lý AI nội bộ cho doanh nghiệp vừa và nhỏ.
- **Thành tựu & Đóng góp chính:**
  - **Kiến trúc & Xử lý đồng thời:** Thiết kế hệ thống theo **Clean Architecture + CQRS (MediatR)** (**33 REST Controllers, 198 Handlers, 57 Domain Entities** ở Backend; **229 Components** ở Frontend); xử lý tranh chấp đồng thời bằng khóa dòng (`SELECT ... FOR UPDATE` theo thứ tự ID), kiểm tra phiên bản (`xmin`) và ánh xạ lỗi trùng lặp PostgreSQL `23505` sang `409 Conflict` để ngăn vượt giới hạn WIP, ghi đè dữ liệu và duyệt trùng, đã kiểm chứng bằng test song song trên PostgreSQL.
  - **Phân quyền & Bảo mật doanh nghiệp:** Xây dựng **Ma trận phân quyền 2 lớp (RBAC + ngữ cảnh Phòng ban/Dự án)** qua các Guard dùng chung (`TaskPermissionGuard`, `TaskAssignmentGuard`, `ProjectAccessService`), kết hợp **JWT Refresh Token + thu hồi phiên theo thiết bị**, **Audit Log so sánh Trước/Sau** và **Thùng rác khôi phục mềm**.
  - **Quy trình Kanban Realtime & Trợ lý AI:** Triển khai đồng bộ thời gian thực (**SignalR**, hỗ trợ tùy chọn Web Push VAPID) cho bảng Kanban có cổng kiểm duyệt bắt buộc; tích hợp **5 công cụ AI (Gemini + pgvector)** lọc dữ liệu theo quyền, áp dụng **Per-user Rate Limiting** và **Session Caching (30 phút)** giúp tránh gọi lặp API AI khi người dùng chuyển qua lại giữa modal và chi tiết công việc.
  - **Chất lượng & Triển khai:** Viết **193 kiểm thử tự động (183 Unit/API Tests + 10 PostgreSQL 15 Integration Tests song song 20 vòng, SQLi & `23505` bằng `xUnit`, `Moq`, `WebApplicationFactory`, `Npgsql`)** bảo vệ nghiệp vụ lõi và bảo mật (SQLi, Rate Limit 429); đóng gói **Docker Compose + Nginx, GitHub Actions CI/CD (kèm `/health` check), Serilog** và script sao lưu/khôi phục PostgreSQL.

---

## 3. Mẫu CV Tiếng Việt — Bản siêu gọn (3 gạch đầu dòng, dành cho CV nhiều dự án)

### **MH Work — Hệ thống Quản lý Dự án Doanh nghiệp** | `.NET 10, PostgreSQL (pgvector), SignalR, React, TypeScript, Docker`
- Thiết kế kiến trúc **Clean Architecture + CQRS** (**33 REST Controllers, 198 Handlers, 57 Entities**) tích hợp đồng bộ thời gian thực (**SignalR**) và bảng Kanban có cổng phê duyệt, giúp quản lý tập trung toàn bộ vòng đời dự án, công việc và báo cáo hiệu suất.
- Xây dựng hệ thống **phân quyền 2 lớp (RBAC + ngữ cảnh Dự án/Phòng ban)**, xử lý tranh chấp đồng thời bằng khóa dòng (`FOR UPDATE`), `xmin` và chuẩn hóa lỗi trùng `23505` → `409` (kiểm chứng bằng test song song trên PostgreSQL), quản lý/thu hồi phiên JWT và **193 bài kiểm thử tự động (0 lỗi)**.
- Tích hợp **5 trợ lý AI (Gemini + pgvector)** có kiểm soát phạm vi quyền, giới hạn tần suất theo người dùng (**Rate Limiting**) và **cache phiên 30 phút**, cùng cấu hình đóng gói & CI/CD (**Docker Compose, Nginx, GitHub Actions, Serilog, Backup/Restore**).

---

## 4. Mẫu CV Tiếng Anh (Dành cho công ty nước ngoài / Product / Outsourcing)

### **MH Work — Enterprise Project & Task Management Platform** *(Full-stack .NET & React)*
**Tech Stack:** `.NET 10`, `ASP.NET Core`, `EF Core`, `PostgreSQL (pgvector)`, `MediatR (CQRS)`, `SignalR`, `React`, `TypeScript`, `Vite`, `Docker`, `Nginx`, `GitHub Actions`, `Serilog`, `Google Gemini API`

- **Architecture & Concurrency Control:** Architected and built a full-stack enterprise platform using **Clean Architecture + CQRS/DDD** (**33 REST controllers, 198 CQRS handlers, 57 domain entities, 229 React/TypeScript components**); implemented ordered row-level locking (`SELECT ... FOR UPDATE`), `xmin` optimistic concurrency (`409 Conflict` with draft preservation on FE), and PostgreSQL `23505` unique-violation handling to prevent WIP limit overflow, silent overwrites, and duplicate approve/reject decisions—verified via parallel integration tests on PostgreSQL.
- **Enterprise Authorization & Security:** Implemented a unified **2-tier RBAC + Contextual Authorization engine** (Organization / Department / Project / Task level) backed by shared domain guards, JWT refresh-token session revocation, per-user rate limiting, and human-readable Audit Diff logging.
- **Realtime Collaboration & Scoped AI:** Delivered realtime Kanban boards, messaging, and notifications via **SignalR** (with optional Web Push VAPID); integrated **5 permission-scoped AI assistants** (RAG chatbot with `pgvector`, quick task drafting, checklist breakdown, risk forecasting, calendar executive summary) with per-user rate limiting and **30-min client session caching** to avoid duplicate LLM requests when navigating back and forth.
- **Testing & Production Readiness:** Achieved **193 passing automated tests** (**183 unit/API tests + 10 PostgreSQL 15 integration tests** covering 20-iteration concurrent race-condition suites, SQL injection safety, `23505` duplicate protection, and `429` rate-limiting using `xUnit`, `Moq`, `WebApplicationFactory`, `Npgsql`); prepared containerized deployment with **Docker Compose, Nginx reverse proxy, GitHub Actions CI/CD, Serilog, DB health checks**, and PostgreSQL backup/restore scripts.

---

## 5. 5 câu hỏi phỏng vấn Tech Lead hay hỏi về dự án này & Cách trả lời ăn điểm

1. **"Vì sao em dùng Clean Architecture + CQRS (MediatR) cho dự án này?"**
   - *Trả lời:* Hệ thống có 198 luồng nghiệp vụ và rất nhiều quy tắc liên kết chéo (phân quyền, trạng thái dự án, WIP limit, cổng duyệt, audit/activity log). Tách Command/Query theo CQRS giúp mỗi handler chỉ làm 1 việc rõ ràng, dễ gắn Pipeline Behavior kiểm tra quyền truy cập dự án tập trung và dễ viết **193 unit/integration test độc lập**.
2. **"Em xử lý phân quyền thế nào để tránh lỗi người ngoài cuộc gọi thẳng API sửa việc người khác?"**
   - *Trả lời:* Em không chỉ ẩn nút trên Frontend mà gom toàn bộ luật về 1 nguồn chân lý duy nhất ở Backend (`TaskPermissionGuard`, `TaskAssignmentGuard`, `ProjectAccessService`). Mỗi API (`Assign`, `Move`, `Checklist`, `Label`, `Attachment`, `Comment`) đều đánh giá 5 cấp vai trò (Admin / Trưởng phòng chủ quản / PM / Người tạo việc / Người được giao / Đồng nghiệp ngoài cuộc / Chỉ xem) trước khi ghi DB.
3. **"Tích hợp AI vào hệ thống doanh nghiệp thì em giải quyết bài toán bảo mật dữ liệu và chi phí token ra sao?"**
   - *Trả lời:* Có 3 lớp bảo vệ: (1) Mọi truy vấn dữ liệu đưa vào AI (kể cả `pgvector`) đều lọc theo đúng phạm vi dự án người dùng có quyền xem; (2) Bật **Per-user Rate Limiting** trên endpoint gửi tin nhắn AI để chống spam; (3) Cache kết quả phân tích AI theo phiên (`sessionStorage` 30 phút) để người dùng xem chi tiết công việc rồi quay lại không bị gọi lặp AI gây tốn token.
4. **"Nếu 2 người cùng kéo/sửa hoặc cùng duyệt/từ chối 1 công việc trên Kanban cùng lúc thì hệ thống xử lý thế nào?"**
   - *Trả lời:* Em tách thành 3 cơ chế phối hợp: (1) **Sửa đồng thời (TH1):** API bắt buộc gửi `version` ánh xạ tới `xmin` của PostgreSQL; nếu lệch phiên bản server trả `409 Conflict`, Frontend giữ nguyên bản nháp đang gõ và hỏi người dùng trước khi tải lại (không để SignalR âm thầm ghi đè bản nháp); (2) **Vượt giới hạn WIP (TH2):** Mọi luồng đưa việc vào cột (`Create`, `BulkImport`, `Move`, `Restore`, `Approve/Reject`) đều đi qua `IColumnConcurrencyGuard` khóa dòng cột đích theo thứ tự ID tăng dần (`SELECT ... FOR UPDATE` trong `CreateExecutionStrategy` kèm `ChangeTracker.Clear()`) trước khi đếm và lưu, trả `409 Task.WipLimitExceeded` nếu đầy; (3) **Duyệt và từ chối cùng lúc (TH3):** Gộp toàn bộ chuyển cột + ghi Audit/Activity vào 1 transaction duy nhất qua `ITaskColumnTransitionService`, kiểm tra trạng thái `Review` + `xmin` để chỉ đúng 1 quyết định thắng và chỉ phát SignalR/Notification sau khi commit. Toàn bộ được kiểm chứng bằng bộ test song song 20 vòng trên **PostgreSQL 15 thật** (kèm thí nghiệm tắt `FOR UPDATE` để xác nhận TH2 fail do vượt WIP rồi bật lại pass 100%).
5. **"Dự án này đã sẵn sàng deploy thật chưa hay mới chạy local?"**
   - *Trả lời:* Đã chuẩn hóa sẵn cho môi trường production: tách sạch biến môi trường bí mật (`.env.example`), cấu hình **Docker Compose + Nginx Reverse Proxy + GitHub Actions CI/CD**, ghi log cấu trúc bằng **Serilog**, có `/health` kiểm tra kết nối PostgreSQL, khóa tự đăng ký công khai và có sẵn script PowerShell sao lưu/khôi phục DB & tệp đính kèm.
