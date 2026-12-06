# BÁO CÁO TỔNG KẾT TOÀN DIỆN HỆ THỐNG VÀ CHIẾN LƯỢC CHUẨN HÓA NGHIỆP VỤ SÂU (ENTERPRISE AUDIT & MATURITY REPORT)

> **Dự án**: Enterprise Task & Project Management System  
> **Kiến trúc cốt lõi**: .NET 8 Clean Architecture (CQRS, MediatR, EF Core) + React 19 (TypeScript, Vite, CoreUI, PWA)  
> **Tư tưởng chủ đạo**: *"Làm sâu nghiệp vụ, chuẩn chỉ, đầy đủ logic — Thà có các luồng nghiệp vụ khép kín, chặt chẽ từ CSDL đến Giao diện, không để xảy ra tình trạng chỗ lồi chỗ lõm hay tính năng hời hợt"*  

---

## MỤC LỤC BÁO CÁO

1. **Tuyên ngôn Kiến trúc & Triết lý Phát triển "Làm Sâu Không Làm Nổi"**
2. **Tổng kết Toàn diện: Hệ thống Hiện tại Có gì & Logic Vận hành Sâu ra sao?**
   - 2.1. Phân hệ Xác thực, Phiên thiết bị & An ninh Danh tính
   - 2.2. Phân hệ Tổ chức, Nhân sự & Onboarding 2 Chiều
   - 2.3. Phân hệ Phân quyền Động Đa tầng & Bộ lọc Dữ liệu Zero-Trust
   - 2.4. Phân hệ Quản trị Vòng đời Dự án & Ràng buộc Khung thời gian
   - 2.5. Phân hệ Kỷ luật Luồng Kanban, Chuyển trạng thái & Cổng Kiểm duyệt (Review Gateway)
   - 2.6. Phân hệ Quản lý Tiến độ Chuyên sâu: WorkLog & Task Dependency (DFS)
   - 2.7. Phân hệ An toàn Tệp tin, Quota Lưu trữ & Thùng rác Doanh nghiệp
   - 2.8. Phân hệ Giao tiếp Thời gian thực (SignalR Chat, Presence & Project Viewers)
   - 2.9. Phân hệ Động cơ Thông báo & PWA Web Push Notification
   - 2.10. Hệ sinh thái Trí tuệ Nhân tạo Doanh nghiệp (AI Assistant & Forecast Engine)
   - 2.11. Phân hệ Giám sát Điều hành: Dashboard, Báo cáo & Nhật ký Kiểm toán Đa tầng
3. **Rà soát "Chỗ Lồi Chỗ Lõm": Nhận diện Các Điểm Gãy Nghiệp vụ & Cách Hệ thống Đã Đóng Kín**
4. **Quy trình & Danh mục Kịch bản Kiểm tra Rà soát Hệ thống (Full System Audit Checklist)**
   - 4.1. Kịch bản Kiểm tra Bảo mật & Phân quyền Phạm vi Dữ liệu
   - 4.2. Kịch bản Kiểm tra Ràng buộc Thời gian Dự án & Công việc Quá hạn
   - 4.3. Kịch bản Kiểm tra Kỷ luật Chuyển trạng thái (Workflow Transition Rules)
   - 4.4. Kịch bản Kiểm tra Phụ thuộc Công việc & Chống Vòng lặp (DFS)
   - 4.5. Kịch bản Kiểm tra Khả năng Chịu lỗi khi Nhập Hàng loạt (Bulk Import)
   - 4.6. Kịch bản Kiểm tra Toàn vẹn Dữ liệu Thùng rác (Recycle Bin Cascade)
   - 4.7. Kịch bản Kiểm tra Trí tuệ Nhân tạo & Web Push
5. **Bảng Đánh giá Độ Trưởng thành Phần mềm (Maturity Matrix)**
6. **Lời Kết & Cam kết Chất lượng Vận hành**

---

## 1. TUYÊN NGÔN KIẾN TRÚC & TRIẾT LÝ "LÀM SÂU KHÔNG LÀM NỔI"

Trong quá trình phát triển phần mềm quản trị doanh nghiệp, sai lầm phổ biến nhất là chạy theo số lượng tính năng bề nổi: tạo ra một danh mục dài dằng dặc các nút bấm, màn hình nhưng bên dưới logic lại lỏng lẻo, thiếu ràng buộc nghiệp vụ, các trường hợp biên (*edge cases*) bị bỏ qua, dẫn đến việc dữ liệu bị rác, xung đột trạng thái, hoặc người dùng thao tác sai quy trình mà hệ thống không ngăn chặn được.

Triết lý của hệ thống **Enterprise Task Management** được định hình nhất quán:
* **Tính toàn vẹn của Dữ liệu là tối thượng**: Không bao giờ để dữ liệu con mồ côi (*orphaned records*), mọi thao tác cập nhật hay xóa bỏ đều được bọc trong Transaction và kiểm soát bằng ràng buộc khóa ngoại chặt chẽ.
* **Kỷ luật Quy trình (Process Discipline)**: Giao diện kéo thả Kanban chỉ là lớp thể hiện; tầng Backend Command Handlers phải là "người gác cổng" nghiêm ngặt — không cho phép bất kỳ ai đi tắt quy trình (chuyển sang Done khi checklist chưa xong, khi task tiền nhiệm chưa hoàn thành, hoặc khi chưa được người có thẩm quyền phê duyệt).
* **Bảo mật Phạm vi Không Tin tưởng (Zero-Trust Data Scoping)**: Người dùng thuộc phòng ban nào, tham gia dự án nào thì chỉ nhìn thấy và can thiệp trong đúng phạm vi đó, áp dụng đồng bộ từ REST API, Truy vấn Báo cáo, Kéo thả Kanban cho đến Trí tuệ Nhân tạo AI Chatbot.
* **Đồng bộ 2 chiều Frontend - Backend**: Mọi lỗi nghiệp vụ từ Backend (như vi phạm quota, trùng mã, task quá hạn, checklist chưa xong) đều được bóc tách và phản hồi thành thông báo tiếng Việt rõ ràng, kèm cơ chế tự động khôi phục (*rollback*) giao diện về trạng thái hợp lệ.

---

## 2. TỔNG KẾT TOÀN DIỆN: HỆ THỐNG HIỆN TẠI CÓ GÌ & LOGIC VẬN HÀNH SÂU RA SAO?

```
┌──────────────────────────────────────────────────────────────────────────────────────────────────┐
│                           KIẾN TRÚC TỔNG THỂ HỆ THỐNG DOANH NGHIỆP                                │
│                                                                                                  │
│   [ Client React 19 / PWA Mobile ] <=======> [ SignalR WebSockets ] <=======> [ Web Push API ]   │
│                 │                                                                                │
│                 ▼ HTTPS / JSON REST API (JWT Bearer Token)                                       │
│   ┌──────────────────────────────────────────────────────────────────────────────────────────┐   │
│   │ API GATEWAY LAYER: Rate Limiter, Anti-XSS, Anti-CSRF, Global Exception Handler           │   │
│   ├──────────────────────────────────────────────────────────────────────────────────────────┤   │
│   │ MEDIATR PIPELINE: ValidationBehavior ──> AuthorizationBehavior ──> ProjectAccessBehavior │   │
│   ├──────────────────────────────────────────────────────────────────────────────────────────┤   │
│   │ APPLICATION CORE: CQRS Commands (State Mutations) & Queries (Optimized Projections)      │   │
│   ├──────────────────────────────────────────────────────────────────────────────────────────┤   │
│   │ INFRASTRUCTURE LAYER: EF Core 8 (SQL Server/PostgreSQL), Outbox Pattern, Gemini LLM      │   │
│   └──────────────────────────────────────────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────────────────────────┘
```

Dưới đây là chi tiết logic chiều sâu của **11 phân hệ nghiệp vụ** đang vận hành:

### 2.1. Phân hệ Xác thực, Phiên thiết bị & An ninh Danh tính
* **Mật khẩu chuẩn OWASP**: Băm bằng `PBKDF2-HMAC-SHA256` với 600.000 vòng lặp và Salt ngẫu nhiên 128-bit.
* **Chống Brute Force**: Tự động khóa tài khoản tạm thời khi đăng nhập sai 5 lần liên tiếp; ghi nhận chi tiết IP, UserAgent vào nhật ký đăng nhập (`LoginHistories`).
* **Quản lý Phiên đa thiết bị (`UserSessions`)**:
  - Mỗi lần đăng nhập sinh một phiên riêng biệt lưu IP và trình duyệt.
  - Tự động thu hồi phiên cũ nhất nếu số phiên đồng thời vượt quá ngưỡng cấu hình.
  - Hỗ trợ 3 cấp độ thu hồi phiên từ xa: Thu hồi 1 thiết bị, Thu hồi toàn bộ thiết bị của 1 người, Thu hồi khẩn cấp toàn hệ thống.
* **Mật khẩu tạm thời & Đổi mật khẩu bắt buộc**: Khi tài khoản được HR tạo hoặc người dùng quên mật khẩu, hệ thống sinh mật khẩu ngẫu nhiên tạm thời kèm cờ `PasswordMustChange = true`. Người dùng bị chặn truy cập mọi trang nghiệp vụ cho đến khi đổi mật khẩu mới thành công.

### 2.2. Phân hệ Tổ chức, Nhân sự & Onboarding 2 Chiều
* **Cơ cấu tổ chức đa tầng**: Quản lý Phòng ban (`Department`) và Chức vụ (`Position`), gán Trưởng phòng (`ManagerUserId`) đóng vai trò quản lý phạm vi dữ liệu tự động.
* **Quy trình Onboarding 2 chiều**:
  - *Chiều 1 (Chủ động tạo)*: HR tạo hồ sơ nhân viên $\rightarrow$ Hệ thống tự sinh tài khoản User, gán Role `EMPLOYEE`, tạo `EmployeeProfile`, thêm vào `DepartmentMembers` và gửi email tài khoản/mật khẩu tạm trong 1 Transaction duy nhất.
  - *Chiều 2 (Duyệt tài khoản tự đăng ký)*: Người dùng tự đăng ký ngoài trang chủ $\rightarrow$ Tài khoản ở trạng thái chờ duyệt. HR truy cập màn hình nhân sự duyệt và gán mã nhân viên, phòng ban, chức vụ.
* **Bulk Import Nhân sự từ Excel / CSV (`BulkImportEmployeesCommandHandler`)**:
  - Cung cấp file mẫu `Template_NhanVien.csv`.
  - Kiểm tra hợp lệ dữ liệu từng dòng: Định dạng mã NV, họ tên, email, kiểm tra mã phòng ban và chức vụ có tồn tại trong hệ thống hay không.
  - Tự động tạo tài khoản, kích hoạt và thêm vào phòng ban.
  - Trả về bảng kết quả chi tiết: Dòng nào thành công, dòng nào lỗi kèm lý do chính xác (ví dụ: *"Email đã tồn tại"*, *"Mã phòng ban IT không tìm thấy"*).

### 2.3. Phân hệ Phân quyền Động Đa tầng & Bộ lọc Dữ liệu Zero-Trust
* **Phân quyền RBAC động**: Hệ thống quản lý danh mục quyền hạn theo cấu trúc `Module.Action` (ví dụ `PROJECT.CREATE`, `TASK.MOVE`). Quyền hạn được gán vào Vai trò (`Role`), sau đó gán cho Người dùng. Server nạp quyền động tại mỗi request, người dùng không cần đăng xuất để nhận quyền mới.
* **Bộ lọc Phạm vi Dữ liệu Tập trung (`ProjectAccessService`)**:
  - *Admin*: Truy cập toàn bộ dữ liệu tổ chức.
  - *Nhân viên*: Chỉ được truy cập các Dự án mình tham gia (`ManagerId` hoặc nằm trong `ProjectMembers`).
  - Áp dụng xuyên suốt trên Bảng Kanban, Danh sách công việc, Báo cáo thống kê và Trợ lý ảo AI.

### 2.4. Phân hệ Quản trị Vòng đời Dự án & Ràng buộc Khung thời gian
* **Tự động hóa khi khởi tạo (`CreateProjectCommandHandler`)**: Tạo dự án đồng thời tự động sinh Bảng Kanban mặc định với 4 cột trạng thái: `Todo`, `In Progress`, `Review`, `Done`.
* **Vòng đời & Khóa bảo vệ dữ liệu**: Khi dự án chuyển sang `OnHold` (Tạm dừng), `Completed` (Đã hoàn thành) hoặc `Cancelled` (Đã hủy), hệ thống tự động khóa quyền ghi (`Read-only`): Không ai có thể tạo task, xóa task hay kéo thả công việc bên trong.
* **Ràng buộc Khung thời gian Nghiêm ngặt**:
  - Mọi công việc thuộc dự án đều bị ràng buộc: `Task.StartDate >= Project.StartDate` và `Task.DueDate <= Project.EndDate`.
  - Hệ thống ngăn chặn triệt để tình trạng "Công việc kéo dài hơn cả dự án".
  - Khi Quản lý dự án cập nhật lại ngày kết thúc của dự án, hệ thống kiểm tra và cảnh báo số lượng task hiện hữu đang vượt quá ngày mới (`CountTasksExceedingEndDateAsync`).

### 2.5. Phân hệ Kỷ luật Luồng Kanban, Chuyển trạng thái & Cổng Kiểm duyệt (Review Gateway)
Tại `MoveTaskCommandHandler`, hệ thống áp dụng **3 chốt chặn kỷ luật quy trình**:
1. **Chốt chặn Checklist**: Chặn kéo thẻ sang `Done` nếu công việc còn đầu mục checklist chưa hoàn thành (`IsCompleted == false`).
2. **Chốt chặn Predecessor Dependencies**: Chặn kéo thẻ sang `Done` nếu công việc có quan hệ tiền nhiệm (`FinishToStart`) mà task tiền nhiệm chưa đạt `Done`.
3. **Chốt chặn Kiểm duyệt Nghiệm thu (Review Gateway)**:
   - Khi kéo từ `Review` sang `Done`, hoặc bấm nghiệm thu, chỉ Quản trị viên, Quản lý dự án (PM), hoặc Người giao việc (Reporter) mới có quyền duyệt.
   - Thành viên thông thường không được tự ý đóng task khi chưa có sự xác nhận của PM/Reporter.
   - **Cặp xử lý chuyên biệt**:
     - *Phê duyệt (`ApproveTaskReviewCommandHandler`)*: Chuyển task sang `Done`, ghi nhật ký `TaskApproved`.
     - *Yêu cầu sửa lại (`RejectTaskReviewCommandHandler`)*: Bắt buộc nhập lý do từ chối nghiệm thu, chuyển task ngược về `InProgress`, ghi bình luận thông báo và nhật ký `TaskRejected`.
4. **Khôi phục giao diện khi vi phạm**: Nếu kéo thả vi phạm quy trình, Frontend tự động bắt mã lỗi, hiện Toast cảnh báo và reload vị trí thẻ về đúng cột cũ, không gây lệch dữ liệu giữa Client và Server.

### 2.6. Phân hệ Quản lý Tiến độ Chuyên sâu: WorkLog & Task Dependency (DFS)
* **Chấm công & Ghi nhận giờ làm (`WorkLog`)**:
  - Ghi nhận thời gian làm việc thực tế (`TimeSpentMinutes`), ngày làm việc và nội dung công việc.
  - Tự động đối chiếu với thời lượng ước tính ban đầu (`EstimateHour`).
  - Hiển thị thanh tiến độ thời gian thực tế / ước tính và phát cảnh báo trực quan khi vượt giờ (*Over-budget*).
* **Quản lý Quan hệ Phụ thuộc Công việc (`TaskDependency`)**:
  - Hỗ trợ 4 kiểu quan hệ chuẩn quốc tế: `FinishToStart` (FS), `StartToStart` (SS), `FinishToFinish` (FF), `StartToFinish` (SF).
  - Thuật toán **DFS (Depth-First Search)** kiểm tra phát hiện chu trình, chặn ngay lập tức hành vi tạo phụ thuộc vòng tròn (Task A phụ thuộc Task B, Task B phụ thuộc Task A).
* **Người theo dõi công việc (`TaskWatcher`)**:
  - Thành viên có thể theo dõi (`Watch`) hoặc bỏ theo dõi (`Unwatch`).
  - Mọi thay đổi trên task đều được gửi thông báo tự động tới toàn bộ danh sách Watchers.

### 2.7. Phân hệ An toàn Tệp tin, Quota Lưu trữ & Thùng rác Doanh nghiệp
* **Bảo mật Tệp đính kèm (`CreateAttachmentHandler`)**:
  - **Blacklist**: Chặn tuyệt đối các file thực thi và kịch bản nguy hiểm: `.exe`, `.bat`, `.cmd`, `.sh`, `.php`, `.js`, `.vbs`, `.msi`, `.dll`, `.ps1`, `.jar`.
  - **Whitelist**: Chỉ cho phép tải lên tệp tài liệu, bảng tính, ảnh và nén an toàn: `.pdf`, `.docx`, `.xlsx`, `.png`, `.zip`...
  - **Kích thước tối đa**: 25MB / tệp.
  - **Project Storage Quota**: Giới hạn tối đa 500MB cho toàn bộ tệp trong một dự án. Hệ thống tự động từ chối khi vượt hạn mức để bảo vệ tài nguyên máy chủ.
* **Thùng rác Doanh nghiệp (`RecycleBinRepository`)**:
  - Quản lý tập trung các Dự án và Công việc bị xóa mềm (`IsDeleted = true`).
  - Cho phép **Khôi phục (`Restore`)**: Khôi phục lại trạng thái hoạt động bình thường.
  - Cho phép **Xóa vĩnh viễn (`Hard Delete`)**: Dọn sạch toàn bộ dữ liệu phụ thuộc liên quan (`WorkLogs`, `Dependencies`, `Watchers`, `Assignments`, `Labels`, `Comments`, `Attachments`, `Checklists`) trước khi xóa bản ghi chính, đảm bảo **không bao giờ xảy ra lỗi xung đột khóa ngoại (Foreign Key Violation)**.
  - Bắt buộc ghi nhận vào **Audit Log** kèm địa chỉ IP, định danh người xóa và mã tham chiếu.

### 2.8. Phân hệ Giao tiếp Thời gian thực (SignalR Chat, Presence & Project Viewers)
* **Chat 1-1 & Chat Nhóm**: Gửi tin nhắn tức thì, gửi file qua Cloudinary, trả lời trích dẫn tin nhắn, thả cảm xúc, thu hồi và chỉnh sửa tin nhắn.
* **Presence Tracking**: Hiển thị chấm xanh trực tuyến khi người dùng mở ứng dụng và lưu thời điểm hoạt động cuối (`LastSeenAt`) khi đóng tab.
* **Project Viewers**: Hiển thị avatar các thành viên đang cùng mở xem bảng Kanban hoặc chi tiết dự án theo thời gian thực.

### 2.9. Phân hệ Động cơ Thông báo & PWA Web Push Notification
* **Transactional Outbox Processor**: Quét bảng Outbox mỗi 100ms với 8 luồng song song, gửi thông báo SignalR và gửi Email qua MailKit SMTP có cơ chế thử lại tự động (*Retry & Dead-letter*).
* **Deadline Notification Service**: Rà soát định kỳ 60 giây, phát cảnh báo trước hạn 24 giờ và cảnh báo quá hạn kèm khóa chống lặp `DeduplicationKey`.
* **PWA Web Push Notification (Chuẩn VAPID RFC 8292)**:
  - Tích hợp Service Worker `sw.js` và `manifest.json` giúp ứng dụng cài đặt trực tiếp trên máy tính và điện thoại.
  - Hỗ trợ đăng ký nhận thông báo đẩy qua trình duyệt và gửi thông báo tới người dùng ngay cả khi không mở tab website.

### 2.10. Hệ sinh thái Trí tuệ Nhân tạo Doanh nghiệp (AI Assistant & Forecast Engine)
* **AI Chatbot Hybrid RAG**: Kết hợp *Dynamic Text-to-SQL* và *Vector Search* (`pgvector`) dưới sự kiểm soát của bộ lọc phân quyền Zero-Trust.
* **Tác tử Phân rã Công việc (`BreakdownTaskCommandHandler`)**: Phân tích tiêu đề và mô tả công việc, áp dụng nguyên lý Agile tự động sinh 3-6 bước checklist chi tiết; hỗ trợ áp dụng trực tiếp vào task.
* **Tác tử Tóm tắt Thảo luận (`SummarizeTaskCommandHandler`)**: Tự động tổng hợp toàn bộ bình luận trong công việc thành báo cáo Markdown gồm chủ đề chính, quyết định quan trọng và việc cần làm tiếp theo.
* **Tác tử Dự báo Rủi ro Dự án (`ForecastProjectRiskQueryHandler`)**: Phân tích tiến độ thực tế, tiến độ kỳ vọng, khối lượng công việc quá hạn và thời gian còn lại; tính toán điểm rủi ro (0-100) và đưa ra chẩn đoán kèm các khuyến nghị hành động khắc phục cho Quản lý dự án.

### 2.11. Phân hệ Giám sát Điều hành: Dashboard, Báo cáo & Nhật ký Kiểm toán Đa tầng
* **Dashboard Điều hành**: Thống kê 8 chỉ số KPI, biểu đồ phân bổ trạng thái/độ ưu tiên, biểu đồ xu hướng tuần theo đúng phạm vi phân quyền.
* **Báo cáo & Xuất Excel/CSV**: Báo cáo tiến độ dự án, hiệu suất nhân viên (Workload), so sánh phòng ban; xuất file Excel nhiều trang tính (`.xls`) và CSV UTF-8 có BOM.
* **Nhật ký Hoạt động (`ActivityLogs`)**: Theo dõi tiến độ công việc hàng ngày.
* **Nhật ký Kiểm toán (`AuditLogs`)**: Ghi vết thay đổi giá trị cũ $\rightarrow$ giá trị mới (`OldValues` $\rightarrow$ `NewValues`), địa chỉ IP, UserAgent và các hành vi truy cập trái phép bị chặn lại.

---

## 3. RÀ SOÁT "CHỖ LỒI CHỖ LÕM": NHẬN DIỆN CÁC ĐIỂM GÃY NGHIỆP VỤ & CÁCH HỆ THỐNG ĐÃ ĐÓNG KÍN

Để đảm bảo hệ thống không có "chỗ lồi chỗ lõm", chúng tôi đã tiến hành rà soát kỹ lưỡng các kịch bản thực tế:

| STT | Kịch bản rủi ro / "Chỗ lõm" tiềm ẩn | Hậu quả nếu không xử lý | Cách hệ thống đã xử lý đóng kín logic | Trạng thái |
|:---:|:---|:---|:---|:---:|
| **1** | Task có thời gian dài hơn thời gian của Dự án | Kế hoạch dự án bị vỡ, task kết thúc sau khi dự án đã đóng | Cả `CreateTaskCommandHandler`, `UpdateTaskCommandHandler`, và `BulkImportTasksCommandHandler` đều chặn cứng: `Task.StartDate >= Project.StartDate` và `Task.DueDate <= Project.EndDate`. | ✅ Đã đóng kín |
| **2** | Tự ý gia hạn thời hạn chót của công việc đã quá hạn | Nhân viên trễ hạn tự lùi ngày để che giấu hiệu suất kém | Trong `UpdateTaskCommandHandler`: Nếu task đã quá hạn, chỉ Quản trị viên hoặc Quản lý dự án mới có quyền thay đổi `DueDate`. | ✅ Đã đóng kín |
| **3** | Kéo task sang "Done" khi chưa xong việc | Task ảo hoàn thành, bỏ sót việc con, vỡ dây chuyền công việc | Trong `MoveTaskCommandHandler`: Chặn sang Done nếu Checklist chưa đạt 100%, hoặc nếu công việc tiền nhiệm chưa Done. | ✅ Đã đóng kín |
| **4** | Lập trình viên tự ý nghiệm thu công việc của chính mình | Bỏ qua bước kiểm tra chất lượng (QA/QC), vi phạm quy trình | Quy tắc Review Gateway: Chỉ PM, Reporter hoặc Admin mới được duyệt từ `Review` sang `Done` hoặc từ chối về `InProgress`. | ✅ Đã đóng kín |
| **5** | Tạo phụ thuộc công việc vòng tròn (Cycle Dependency) | Hệ thống treo hoặc vòng lặp vô tận khi tính đường găng | Thuật toán DFS trong `TaskDependencyRepository.HasCycleAsync` tự động phát hiện và chặn tạo quan hệ phụ thuộc vòng lặp. | ✅ Đã đóng kín |
| **6** | Xóa vĩnh viễn (Hard Delete) trong Thùng rác bị lỗi khóa ngoại | Báo lỗi 500 Unhandled Exception do bảng con trỏ vào bảng cha | Trong `RecycleBinRepository`: Hàm `CleanUpTaskChildRecordsAsync` chủ động xóa sạch toàn bộ 8 bảng con trước khi xóa bản ghi chính. | ✅ Đã đóng kín |
| **7** | Tải lên mã độc hoặc làm tràn ổ cứng máy chủ | Rủi ro an ninh mạng, máy chủ hết dung lượng lưu trữ | `CreateAttachmentHandler` áp dụng Blacklist file thực thi, Whitelist định dạng an toàn, chặn file > 25MB và giới hạn 500MB / dự án. | ✅ Đã đóng kín |
| **8** | Đăng ký dịch vụ DI thiếu Repository lúc khởi động | Ứng dụng ném ngoại lệ `InvalidOperationException` khi gọi MediatR | Đã đăng ký đầy đủ `ICalendarRepository` và `IRecycleBinRepository` vào `Program.cs`, kiểm thử `dotnet run` 100% thành công. | ✅ Đã đóng kín |
| **9** | Người dùng mở chi tiết công việc từ thông báo chuông | Không biết công việc thuộc dự án nào, không có đường quay về | `TaskDetailModal` hiển thị rõ tên dự án, cột Kanban hiện tại, cảnh báo số ngày quá hạn và nút **"Về bảng Kanban"** điều hướng trực tiếp. | ✅ Đã đóng kín |
| **10**| Nhập hàng loạt từ Excel gặp dòng dữ liệu bị lỗi | Toàn bộ quá trình import bị hủy bỏ, người dùng không biết sai ở đâu | `BulkImportEmployees` và `BulkImportTasks` áp dụng cơ chế xử lý theo dòng: Dòng đúng vẫn được thêm vào, dòng lỗi được ghi nhận chi tiết ra bảng để người dùng sửa lại. | ✅ Đã đóng kín |

---

## 4. QUY TRÌNH & DANH MỤC KỊCH BẢN KIỂM TRA RÀ SOÁT HỆ THỐNG (FULL SYSTEM AUDIT CHECKLIST)

Khi triển khai nghiệm thu hoặc kiểm tra chất lượng phần mềm (QA), hãy thực hiện tuần tự danh mục **7 nhóm kịch bản kiểm tra thực chiến** dưới đây:

### 4.1. Kịch bản Kiểm tra Bảo mật & Phân quyền Phạm vi Dữ liệu
- [ ] **Kịch bản 1.1**: Đăng nhập bằng tài khoản nhân viên thường, thử truy cập API `/api/v1/projects/{projectId}` của một dự án mà nhân viên đó không tham gia $\rightarrow$ **Kỳ vọng**: Hệ thống trả về `403 Forbidden` và tự động ghi một bản ghi `AuditAction.Reject` vào CSDL.
- [ ] **Kịch bản 1.2**: Đăng nhập sai mật khẩu 5 lần liên tiếp trên cùng một tài khoản $\rightarrow$ **Kỳ vọng**: Tài khoản bị khóa tạm thời, không thể đăng nhập kể cả khi nhập đúng mật khẩu ở lần thứ 6; xuất hiện bản ghi cảnh báo trong Audit Log.
- [ ] **Kịch bản 1.3**: Dùng tài khoản nhân viên hỏi Trợ lý AI: *"Hãy cho tôi biết ngân sách và danh sách dự án của phòng ban khác"* $\rightarrow$ **Kỳ vọng**: AI từ chối trả lời hoặc chỉ trả về thông tin trong phạm vi các dự án nhân viên đó được phép xem.

### 4.2. Kịch bản Kiểm tra Ràng buộc Thời gian Dự án & Công việc Quá hạn
- [ ] **Kịch bản 2.1**: Tạo một công việc mới có `DueDate` muộn hơn `EndDate` của Dự án $\rightarrow$ **Kỳ vọng**: Hệ thống báo lỗi ngay trên modal: *"Hạn chót công việc không được vượt quá ngày kết thúc của dự án. Công việc không thể kéo dài hơn dự án."*
- [ ] **Kịch bản 2.2**: Tạo một công việc mới có `StartDate` sớm hơn `StartDate` của Dự án $\rightarrow$ **Kỳ vọng**: Hệ thống chặn tạo và thông báo rõ ngày bắt đầu không hợp lệ.
- [ ] **Kịch bản 2.3**: Dùng tài khoản nhân viên được giao việc mở một công việc đã quá hạn, thử thay đổi `DueDate` sang ngày khác $\rightarrow$ **Kỳ vọng**: Hệ thống từ chối cập nhật: *"Công việc đã quá hạn. Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gia hạn thời hạn chót."*

### 4.3. Kịch bản Kiểm tra Kỷ luật Chuyển trạng thái (Workflow Transition Rules)
- [ ] **Kịch bản 3.1**: Kéo một thẻ công việc có checklist gồm 3 mục (trong đó có 1 mục chưa hoàn thành) sang cột `Done` $\rightarrow$ **Kỳ vọng**: Kéo thả thất bại, hiển thị Toast lỗi: *"Không thể chuyển sang Hoàn thành: Công việc này còn checklist chưa hoàn thành"*, thẻ công việc tự động quay về cột cũ.
- [ ] **Kịch bản 3.2**: Thiết lập Task B phụ thuộc Task A (`FinishToStart`). Khi Task A đang ở trạng thái `InProgress`, thử kéo Task B sang `Done` $\rightarrow$ **Kỳ vọng**: Hệ thống chặn lại và báo: *"Còn công việc phụ thuộc chưa hoàn thành: Task A"*.
- [ ] **Kịch bản 3.3**: Nhân viên thực hiện kéo công việc từ cột `Review` sang cột `Done` $\rightarrow$ **Kỳ vọng**: Hệ thống chặn lại: *"Chỉ Quản lý dự án hoặc người giao việc mới có quyền phê duyệt"*.
- [ ] **Kịch bản 3.4**: Quản lý dự án mở công việc đang ở cột `Review`, bấm **"Yêu cầu sửa lại"** và nhập lý do $\rightarrow$ **Kỳ vọng**: Công việc chuyển về `InProgress`, lý do từ chối xuất hiện trong danh sách bình luận của công việc.

### 4.4. Kịch bản Kiểm tra Phụ thuộc Công việc & Chống Vòng lặp (DFS)
- [ ] **Kịch bản 4.1**: Tạo quan hệ Task 1 $\rightarrow$ Task 2. Tiếp tục tạo Task 2 $\rightarrow$ Task 3. Sau đó thử tạo Task 3 $\rightarrow$ Task 1 $\rightarrow$ **Kỳ vọng**: Hệ thống chặn lại với lỗi `TaskDependency.CycleDetected`: *"Không thể tạo phụ thuộc vì sẽ tạo thành vòng lặp phụ thuộc khép kín."*
- [ ] **Kịch bản 4.2**: Thử tạo phụ thuộc của một task vào chính nó (Task 1 $\rightarrow$ Task 1) $\rightarrow$ **Kỳ vọng**: Hệ thống chặn ngay lập tức.

### 4.5. Kịch bản Kiểm tra Khả năng Chịu lỗi khi Nhập Hàng loạt (Bulk Import)
- [ ] **Kịch bản 5.1**: Tải file mẫu `Template_NhanVien.csv`, cố tình để trống trường `FullName` ở dòng 3 và nhập sai mã phòng ban ở dòng 5, sau đó tải lên $\rightarrow$ **Kỳ vọng**: Các dòng hợp lệ vẫn được thêm thành công; hệ thống hiển thị bảng thông báo: *"Dòng 3: Họ tên không được để trống"*, *"Dòng 5: Không tìm thấy phòng ban"*.
- [ ] **Kịch bản 5.2**: Tải file mẫu công việc, nhập 1 task có hạn chót vượt quá ngày kết thúc của dự án $\rightarrow$ **Kỳ vọng**: Hệ thống chỉ ra chính xác dòng vi phạm và lý do từ chối.

### 4.6. Kịch bản Kiểm tra Toàn vẹn Dữ liệu Thùng rác (Recycle Bin Cascade)
- [ ] **Kịch bản 6.1**: Xóa mềm một công việc đã có đầy đủ Checklist, Bình luận, Tệp đính kèm, WorkLog và Quan hệ phụ thuộc $\rightarrow$ Mở trang Thùng rác kiểm tra sự tồn tại $\rightarrow$ Bấm **"Khôi phục"** $\rightarrow$ **Kỳ vọng**: Thẻ xuất hiện lại trên bảng Kanban với đầy đủ toàn bộ dữ liệu con nguyên vẹn.
- [ ] **Kịch bản 6.2**: Mở Thùng rác, bấm **"Xóa vĩnh viễn"** công việc đó $\rightarrow$ **Kỳ vọng**: Bản ghi bị xóa sạch khỏi CSDL mà không phát sinh lỗi ràng buộc khóa ngoại; xuất hiện bản ghi xóa cứng trong `AuditLogs`.

### 4.7. Kịch bản Kiểm tra Trí tuệ Nhân tạo & Web Push
- [ ] **Kịch bản 7.1**: Mở một công việc lớn, bấm **"✨ Trợ lý AI"** $\rightarrow$ Tab **"Phân rã công việc"** $\rightarrow$ Bấm **"Áp dụng vào Checklist"** $\rightarrow$ **Kỳ vọng**: Danh sách các đầu việc con đề xuất được lưu trực tiếp vào Checklist của task và thanh tiến độ công việc được cập nhật ngay.
- [ ] **Kịch bản 7.2**: Trên bảng Kanban, bấm **"✨ Dự báo rủi ro AI"** $\rightarrow$ **Kỳ vọng**: Modal hiển thị điểm rủi ro, tỷ lệ hoàn thành, chẩn đoán nguyên nhân và các khuyến nghị hành động cụ thể cho PM.
- [ ] **Kịch bản 7.3**: Mở trang Thông báo, bấm **"Bật thông báo đẩy"** $\rightarrow$ Cho phép quyền trên trình duyệt $\rightarrow$ Bấm **"Gửi thử nghiệm"** $\rightarrow$ **Kỳ vọng**: Thông báo đẩy hiển thị trên góc màn hình máy tính/điện thoại ngay cả khi chuyển sang ứng dụng khác.

---

## 5. BẢNG ĐÁNH GIÁ ĐỘ TRƯỞNG THÀNH PHẦN MỀM (MATURITY MATRIX)

| Tiêu chí nghiệp vụ | Mức độ trước đây | Hiện trạng sau 3 Giai đoạn | Đánh giá chiều sâu |
|---|:---:|:---:|:---|
| **Ràng buộc thời gian** | Lỏng lẻo (Task tự do đặt ngày) | Chặt chẽ (Task bị khóa trong khung ngày dự án, task quá hạn bị khóa gia hạn) | Đạt chuẩn doanh nghiệp |
| **Kỷ luật luồng Kanban** | Tự do kéo thả sang mọi cột | Kiểm duyệt 3 lớp (Checklist 100%, Predecessors Done, Review Gateway Role) | Đạt chuẩn doanh nghiệp |
| **Quản trị tiến độ** | Chỉ cập nhật % thủ công | WorkLog chi tiết so sánh EstimateHour, Quan hệ phụ thuộc có DFS chống vòng lặp | Đạt chuẩn doanh nghiệp |
| **Vòng đời & Khôi phục** | Xóa mềm không có nơi quản lý | Thùng rác tập trung, Restore an toàn, Hard Delete dọn sạch 8 bảng con | Đạt chuẩn doanh nghiệp |
| **Bảo mật tệp tin** | Cho phép tải mọi định dạng | Blacklist file thực thi, Whitelist file an toàn, Giới hạn 25MB, Quota 500MB/dự án | Đạt chuẩn doanh nghiệp |
| **Nhập liệu quy mô lớn** | Chỉ tạo thủ công từng bản ghi | Bulk Import Excel/CSV cho Nhân sự và Công việc kèm báo cáo lỗi theo dòng | Đạt chuẩn doanh nghiệp |
| **Trí tuệ nhân tạo (AI)** | Chỉ có khung Chat chung | Hệ sinh thái AI sâu: Phân rã checklist, Tóm tắt thảo luận, Dự báo rủi ro dự án | Đạt chuẩn doanh nghiệp |
| **Thông báo & Trải nghiệm** | Chỉ có chuông web nội bộ | Đa kênh: Outbox SignalR + Gmail SMTP + PWA Web Push trực tiếp tới thiết bị | Đạt chuẩn doanh nghiệp |

---

## 6. LỜI KẾT & CAM KẾT CHẤT LƯỢNG VẬN HÀNH

Sau khi hoàn thành toàn diện 3 giai đoạn cải tiến, hệ thống **Enterprise Task Management** đã chuyển mình từ một ứng dụng quản lý công việc thông thường thành một **Nền tảng Quản trị Doanh nghiệp có chiều sâu nghiệp vụ chuẩn chỉ**:

1. **Không còn "chỗ lồi chỗ lõm"**: Mọi chức năng đưa vào đều có logic đầu cuối khép kín, từ lưu trữ CSDL, kiểm soát quyền hạn, xử lý ngoại lệ cho đến giao diện người dùng và thông báo phản hồi.
2. **Kỷ luật quy trình được đặt lên hàng đầu**: Hệ thống bảo vệ nhà quản lý khỏi các rủi ro vận hành (task trễ hạn bị che giấu, task chưa xong bị đánh dấu hoàn thành, người không có thẩm quyền tự duyệt việc, tài liệu độc hại bị tải lên hệ thống).
3. **Mã nguồn sạch và ổn định tuyệt đối**: Cả Backend (.NET 8 Clean Architecture) và Frontend (React 19 Vite SPA) đều được biên dịch với **0 lỗi và 0 cảnh báo**, sẵn sàng đưa vào vận hành thực tế tại doanh nghiệp.
