# MH Work — Hệ thống Quản lý Dự án & Công việc Doanh nghiệp

**MH Work** là nền tảng quản lý tổ chức, dự án, công việc và phối hợp nội bộ dành cho doanh nghiệp vừa và nhỏ (SME). Hệ thống được xây dựng theo kiến trúc **Clean Architecture + CQRS (MediatR) + DDD** ở Backend (.NET 10) kết hợp **React + TypeScript + Vite** ở Frontend, tích hợp **Realtime (SignalR + Web Push)** và **Trợ lý AI (Gemini + pgvector)** có kiểm soát chặt chẽ theo phân quyền dữ liệu.

---

## 1. Quy mô & Chỉ số kỹ thuật thực tế

| Thành phần | Công nghệ & Quy mô hiện tại |
|---|---|
| **Backend API** | .NET 10, ASP.NET Core Web API, Clean Architecture (Domain / Application / Infrastructure / API), CQRS với MediatR, **33 REST Controllers**, **198 Command/Query Handlers**, **57 Domain Entities** |
| **Frontend Web** | React, TypeScript, Vite, CoreUI, Redux, `@hello-pangea/dnd`, **229 Views/Components**, **28 Service Modules** |
| **Cơ sở dữ liệu** | PostgreSQL + EF Core (Global Soft-Delete Filters, khóa dòng `SELECT ... FOR UPDATE`, Optimistic Concurrency `xmin`), **pgvector** cho tìm kiếm ngữ nghĩa AI |
| **Thời gian thực** | SignalR (đồng bộ Kanban, Tin nhắn, Thông báo tức thì); hỗ trợ Web Push (VAPID, tắt mặc định qua cấu hình) |
| **AI & Tự động hóa** | Google Gemini API (Chatbot RAG theo quyền, Tạo việc nhanh, Phân rã Checklist, Tóm tắt thảo luận, Dự báo rủi ro dự án, Tổng hợp lịch biểu) + Rate Limiting theo người dùng + Bộ nhớ đệm phiên |
| **Kiểm thử tự động** | xUnit + Moq + `WebApplicationFactory` + `Npgsql` — **193 bài kiểm thử tự động pass** (**183 Unit/API tests** + **10 PostgreSQL 15 integration tests** cho đồng thời, SQLi và unique `23505`) |
| **Vận hành & Triển khai** | Serilog (structured logging), `/health` Database Health Check, Docker + Docker Compose, Nginx Reverse Proxy, GitHub Actions CI/CD, Script sao lưu/khôi phục PostgreSQL |

---

## 2. Các phân hệ chức năng chính

### 2.1. Tổ chức, Nhân sự & Phân quyền (RBAC + Ngữ cảnh)
- Quản lý **Phòng ban**, **Chức vụ**, **Hồ sơ nhân viên** (hỗ trợ nhập hàng loạt từ CSV kèm tệp mẫu bàn giao), **Tài khoản**, **Vai trò & Quyền chức năng**.
- Xác thực **JWT Access/Refresh Token**, xác thực email, quên/đặt lại mật khẩu an toàn, **Quản lý & thu hồi phiên đăng nhập** theo từng thiết bị/IP.
- **Khóa tự đăng ký công khai** theo mặc định (chỉ Admin cấp tài khoản hoặc chủ động bật lại qua cấu hình).
- **Phân quyền hợp nhất 2 lớp (RBAC + Ngữ cảnh Dự án/Phòng ban):**
  - **Admin:** Quản trị toàn hệ thống, tổ chức, phân quyền, nhật ký kiểm toán và phiên đăng nhập.
  - **Trưởng phòng chủ quản:** Khởi tạo dự án của phòng ban, giám sát dự án trong phòng, chỉ định hoặc **chuyển giao Quản lý dự án (PM)** (hỗ trợ cả thành viên chính thức liên phòng ban đang tham gia dự án).
  - **Quản lý dự án (PM):** Điều hành dự án, quản lý thành viên, phân công, phê duyệt/từ chối nghiệm thu, mở lại hoặc xóa mềm công việc.
  - **Nhân viên (Member):** Tạo công việc, tạo nhãn mới, phân công đồng nghiệp ngang cấp cho công việc mình tạo, thực thi công việc được giao (kéo cột, Checklist, Nhãn, Tệp đính kèm), bình luận trao đổi. **Bị chặn hoàn toàn** thao tác tự gán, kéo cột, sửa Checklist/Nhãn/Tệp trên công việc của người khác.
  - **Chỉ xem (Viewer):** Chế độ chỉ đọc 100% ở cả giao diện lẫn API.

### 2.2. Quản lý Dự án & Bảng công việc Kanban
- **Khởi tạo dự án chạy ngay (Phương án A):** Dự án sau khi tạo đi thẳng vào trạng thái **Đang hoạt động** với bảng Kanban chuẩn 4 cột (`Cần làm → Đang thực hiện → Chờ duyệt → Hoàn thành`).
- Vòng đời dự án đầy đủ: *Đang lên kế hoạch, Đang hoạt động, Tạm dừng, Đã hoàn thành, Đã hủy* — đi kèm **ProjectGuard** tự động khóa ghi khi dự án ở chế độ chỉ đọc.
- **Bảng Kanban thời gian thực:** Kéo thả mượt mà, giới hạn WIP mỗi cột, bộ lọc **"Việc của tôi"**, chuyển cột nhanh trên điện thoại, hiển thị nhãn màu (tối đa 3 nhãn + `+N`), cảnh báo quá hạn.
- **Cổng kiểm duyệt nghiêm ngặt:** Công việc bắt buộc đi qua `Chờ duyệt` trước khi `Hoàn thành`; chỉ Admin/Trưởng phòng/PM mới có quyền phê duyệt hoặc yêu cầu chỉnh sửa (bắt buộc nhập lý do); việc `Hoàn thành` tự động khóa chỉnh sửa để bảo toàn KPI.
- **Quản lý thành viên an toàn:** Kiểm tra và chuyển giao/bỏ gán công việc chưa xong trước khi gỡ thành viên khỏi dự án.

### 2.3. Lịch biểu, Trao đổi, Tệp & Thùng rác
- **Lịch biểu đa chế độ:** Xem theo Tháng, Tuần, Danh sách ngày (Agenda) và **Phân bổ tải nhân sự (Workload)**, kéo thả dời hạn, gửi nhắc hạn trực tiếp.
- **Trao đổi & Thông báo:** Bình luận đa cấp có `@mention`, nhắn tin nội bộ realtime, trung tâm thông báo phân loại và thông báo đẩy trình duyệt.
- **Quản lý tệp đính kèm:** Kiểm soát định dạng an toàn, giới hạn kích thước (25MB/tệp, 500MB/dự án), tích hợp lưu trữ Cloudinary/Local.
- **Thùng rác (Recycle Bin):** Xóa mềm và **Khôi phục / Xóa vĩnh viễn** Dự án và Công việc an toàn theo đúng phạm vi quyền.

### 2.4. Dashboard, Báo cáo & Nhật ký Kiểm toán
- **Dashboard phân vai trò:** 4 chỉ số KPI trọng tâm theo đúng phạm vi quyền (nhân viên xem việc cá nhân; quản lý/Admin xem tổng quan dự án), kèm biểu đồ trạng thái, độ ưu tiên, hoạt động gần đây và Checklist khởi tạo cho Admin.
- **Báo cáo 3 góc nhìn trọng tâm:** *Tiến độ dự án*, *Hiệu suất nhân viên*, *Tổng hợp phòng ban* (hỗ trợ lọc và xuất báo cáo).
- **Nhật ký kiểm toán (Audit Log) & Hoạt động (Activity Log):** Giao diện so sánh **Trước thay đổi → Sau thay đổi** dễ đọc cho người không chuyên (ẩn dữ liệu JSON kỹ thuật trong mục mở rộng cho IT).

### 2.5. Bộ Trợ lý AI tích hợp (Gemini + pgvector)
- **Chatbot AI nội bộ:** Trả lời câu hỏi và tra cứu theo đúng phạm vi dự án/công việc người dùng có quyền xem; áp dụng **Rate Limiting theo người dùng** chống spam và kiểm soát chi phí token.
- **4 công cụ AI năng suất:**
  1. *AI Tạo việc nhanh* (điền sẵn tiêu đề, mô tả, ưu tiên, hạn chót, checklist từ câu lệnh tự nhiên).
  2. *AI Trợ lý công việc* (phân rã đầu việc thành Checklist và tóm tắt bình luận thảo luận).
  3. *AI Dự báo rủi ro dự án* (chấm điểm rủi ro 0–100, chẩn đoán và khuyến nghị hành động).
  4. *AI Tổng hợp lịch công việc* (đối chiếu số liệu thật từ DB, liệt kê việc cần xử lý/quá hạn).
- **Bộ nhớ đệm kết quả AI theo phiên (`sessionStorage`):** Lưu giữ kết quả phân tích 30 phút và tự quay lại màn hình phân tích sau khi bấm xem chi tiết công việc, tránh mất dữ liệu và tiết kiệm chi phí gọi lại AI.

---

## 3. Tài liệu liên quan

- Kiến trúc & danh mục thư viện: [TECHNOLOGIES.md](./TECHNOLOGIES.md)
- Tài liệu đặc tả nghiệp vụ: [TAI_LIEU_NGHIEP_VU.md](./TAI_LIEU_NGHIEP_VU.md)
- Hướng dẫn triển khai Docker / VPS / Nginx / GitHub Actions: [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md)
- Mẫu mô tả dự án cho CV & phỏng vấn: [CV_PROJECT_SUMMARY.md](./CV_PROJECT_SUMMARY.md)
- Cẩm nang ôn phỏng vấn kỹ thuật: [INTERVIEW_PREP_GUIDE.md](./INTERVIEW_PREP_GUIDE.md)

---

## 4. Lệnh chạy nhanh cho lập trình viên

### Chạy kiểm thử tự động (Backend)
```powershell
dotnet test EnterpriseTaskManagement.Tests/EnterpriseTaskManagement.Tests.csproj -c Release --filter "FullyQualifiedName!~LivePostgres&FullyQualifiedName!~PostgreSql"
```

### Cập nhật Database Migration (EF Core)
```powershell
dotnet ef migrations add <TenMigration> --project EnterpriseTaskManagement.Infrastructure --startup-project EnterpriseTaskManagement.API
dotnet ef database update --project EnterpriseTaskManagement.Infrastructure --startup-project EnterpriseTaskManagement.API
```
