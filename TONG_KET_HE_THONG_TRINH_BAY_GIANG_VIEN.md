# TỔNG KẾT HỆ THỐNG & NGHIỆP VỤ ĐÃ XÂY DỰNG
**(Tài liệu Tóm tắt Trình bày Giảng viên / Hội đồng Bảo vệ)**

---

## 1. THÔNG TIN TỔNG QUAN ĐỀ TÀI

* **Tên đề tài:** Xây dựng Hệ thống Quản lý Công việc và Dự án Doanh nghiệp tích hợp Trợ lý ảo AI và Giao tiếp Thời gian thực (*Enterprise Task & Project Management System with AI Assistant and Realtime Collaboration*).
* **Mục tiêu cốt lõi:** Giải quyết bài toán phân mảnh thông tin trong doanh nghiệp bằng cách hợp nhất **Quản trị Nhân sự/Phòng ban + Quản lý Dự án Kanban + Nhắn tin nội bộ thời gian thực + Trợ lý AI phân tích dữ liệu** trên một nền tảng duy nhất.

### Kiến trúc & Công nghệ Sử dụng (Tech Stack)
| Thành phần | Công nghệ áp dụng | Vai trò trong hệ thống |
| :--- | :--- | :--- |
| **Kiến trúc Phần mềm** | **Clean Architecture (4 tầng) + CQRS (MediatR)** | Tách biệt hoàn toàn nghiệp vụ lõi (`Domain`, `Application`) khỏi hạ tầng (`Infrastructure`, `API`), dễ bảo trì và mở rộng. |
| **Backend** | **ASP.NET Core 8.0 Web API** | Xử lý RESTful API, xác thực, phân quyền, chạy Background Workers. |
| **Cơ sở dữ liệu** | **PostgreSQL 16 + Extension `pgvector`** | Lưu trữ dữ liệu quan hệ (30+ bảng) kết hợp lưu trữ Vector 768 chiều phục vụ tìm kiếm ngữ nghĩa AI. |
| **Thời gian thực (Realtime)** | **SignalR WebSockets** | Đồng bộ tức thì bảng kéo thả Kanban, Tin nhắn Chat nhóm/1-1 và Chuông thông báo. |
| **Trí tuệ nhân tạo (AI)** | **Google Gemini AI + Hybrid RAG** | Kết hợp *Dynamic Text-to-SQL* (truy vấn số liệu chính xác) và *Semantic Vector Search* (tìm kiếm ngữ nghĩa). |
| **Frontend** | **React 19 + TypeScript + CoreUI + Redux** | Giao diện quản trị doanh nghiệp hiện đại, phản hồi nhanh (SPA). |
| **Dịch vụ Đám mây & DevOps** | **Docker Compose + Vercel + GitHub Actions + Cloudinary + SMTP** | Đóng gói container trên VPS Ubuntu, tự động CI/CD, lưu trữ file đám mây và gửi email tự động. |

---

## 2. SƠ ĐỒ KIẾN TRÚC TỔNG THỂ HỆ THỐNG

```mermaid
flowchart TB
    subgraph Client ["TẦNG GIAO DIỆN (FRONTEND - REACT 19 / VERCEL)"]
        UI["Giao diện Web (Dashboard, Kanban, Chat, AI Widget)"]
    end

    subgraph API_Layer ["TẦNG GIAO TIẾP (PRESENTATION - .NET 8 API)"]
        Controllers["RESTful Controllers (JWT + Rate Limiter)"]
        Hubs["SignalR ChatHub (/hubs/chat)"]
    end

    subgraph App_Layer ["TẦNG NGHIỆP VỤ (APPLICATION - CQRS / MEDIATR)"]
        Handlers["Commands & Queries Handlers"]
        Behaviors["Pipeline Behaviors (Validation + Realtime Broadcast)"]
        AIEngine["Hybrid AI Engine (Zero-Trust Scope + SQL + Vector RAG)"]
    end

    subgraph Infra_Layer ["TẦNG HẠ TẦNG (INFRASTRUCTURE & WORKERS)"]
        EF["EF Core 8 + Repositories"]
        Outbox["Transactional Outbox Worker (8 luồng bất đồng bộ)"]
        Deadline["Deadline Notification Worker (Quét task sắp hết hạn)"]
    end

    subgraph External ["CƠ SỞ DỮ LIỆU & DỊCH VỤ NGOÀI"]
        DB[("PostgreSQL 16 + pgvector")]
        Gemini["Google Gemini AI API"]
        Cloud["Cloudinary (Lưu trữ File)"]
        SMTP["Gmail SMTP (Gửi Email)"]
    end

    UI <-->|HTTPS REST| Controllers
    UI <-->|WebSocket WSS| Hubs
    Controllers --> Handlers
    Handlers --> Behaviors
    Handlers --> AIEngine
    Handlers --> EF
    Behaviors --> Hubs
    EF --> DB
    AIEngine --> DB
    AIEngine --> Gemini
    Outbox --> DB
    Outbox --> SMTP
    Outbox --> Hubs
    Deadline --> DB
    Handlers --> Cloud
```

---

## 3. TỔNG KẾT 8 PHÂN HỆ NGHIỆP VỤ ĐÃ HOÀN THÀNH

### Phân hệ 1: Xác thực, Bảo mật & Quản lý Phiên đăng nhập (Auth & Security)
1. **Tự đăng ký & Xác thực Email:** Người dùng tự đăng ký tài khoản, hệ thống sinh token xác thực lưu vào bảng `EmailVerifications` và gửi email kích hoạt tự động. Tài khoản tự đăng ký **chưa có hồ sơ nhân sự**, sẽ nằm trong danh sách *chờ HR duyệt* (xem Phân hệ 2).
2. **Đăng nhập Đa lớp & Chống tấn công Brute-Force:**
   * Mật khẩu được băm bằng **PBKDF2-HMAC-SHA256, 600.000 vòng lặp + Salt ngẫu nhiên** (chuẩn khuyến nghị OWASP).
   * Tự động đếm số lần nhập sai (`FailedLoginCount`) và khóa tài khoản tạm thời (`LockedUntil`) khi sai quá **5 lần** liên tiếp, kết hợp **Rate Limiting** chống spam API.
3. **Cơ chế JWT + Refresh Token Rotation:** Cấp phát `AccessToken` ngắn hạn (chứa `role`, `employee_id`, `department_id`) kèm `RefreshToken` lưu DB, tự động làm mới phiên an toàn. Quyền chi tiết (Permission) **không nhúng vào JWT** mà kiểm tra phía server để token gọn nhẹ và thu hồi quyền có hiệu lực ngay.
4. **Quản lý Phiên thiết bị (`UserSessions`):** Ghi nhận thiết bị, trình duyệt, địa chỉ IP đang đăng nhập; giới hạn số phiên đồng thời; cho phép người dùng hoặc Admin **đăng xuất/thu hồi phiên từ xa** trên từng thiết bị hoặc toàn hệ thống.
5. **Quên mật khẩu & Đổi mật khẩu bắt buộc:** Gửi **mật khẩu tạm thời** qua email; tài khoản đăng nhập bằng mật khẩu tạm (hoặc do HR tạo) bị gắn cờ `PasswordMustChange` và **bắt buộc đổi mật khẩu** trước khi vào hệ thống.

---

### Phân hệ 2: Quản trị Tổ chức, Nhân sự & Phân quyền Động (Organization, HR & RBAC)
1. **Quản lý Phòng ban (`Departments`):** Tạo, sửa, xóa mềm phòng ban; bổ nhiệm Trưởng phòng (`ManagerId`); quản lý danh sách nhân sự thuộc từng phòng ban (`DepartmentMembers`).
2. **Quản lý Chức vụ & Cấp bậc (`Positions`):** Định nghĩa các vị trí công việc kèm cấp bậc (`Level`) từ nhân viên đến quản lý cấp cao; không cho xóa chức vụ đang có nhân viên.
3. **Hồ sơ Nhân viên (`EmployeeProfiles`) – Quy trình Onboarding 2 luồng:**
   * **Luồng A – HR tạo mới:** HR nhập mã nhân viên, họ tên, email, phòng ban, chức vụ $\rightarrow$ hệ thống **tự sinh tài khoản `User` + mật khẩu tạm**, gán role `EMPLOYEE` và gửi thông tin đăng nhập qua email.
   * **Luồng B – Duyệt tài khoản tự đăng ký (giống Jira/Slack):** Trang Nhân viên hiển thị banner **"Tài khoản chờ duyệt"** (API `GET /api/v1/employees/pending-accounts`). HR chọn nhanh tài khoản, gán Phòng ban + Chức vụ $\rightarrow$ hệ thống **liên kết hồ sơ vào `User` có sẵn** (không tạo trùng tài khoản), kích hoạt và gán role. Tài khoản bị khóa thì không cho liên kết.
   * **Quan hệ 1–1 User ↔ Hồ sơ:** Xóa nhân viên sẽ **xóa luôn tài khoản đăng nhập liên kết** và dọn dữ liệu `DepartmentMembers`, tránh tài khoản "mồ côi".
   * Người dùng chưa được duyệt khi vào Dashboard sẽ thấy cảnh báo *"Tài khoản đang chờ HR gán Phòng ban & Chức vụ"*.
4. **Phân quyền Động Đa tầng (Multi-layered Dynamic RBAC):**
   * **Cấp Hệ thống (`Roles` & `Permissions`):** Admin có thể tạo mới Role, tạo mới Permission và gán quyền động trên giao diện mà không cần sửa code.
   * **Cấp Phòng ban (`DepartmentAccessService`):** Trưởng phòng được quyền quản lý dữ liệu và nhân sự trong phạm vi phòng ban của mình.
   * **Cấp Dự án (`ProjectMembers`):** Phân quyền riêng biệt trong từng dự án (`ProjectOwner`, `ProjectManager`, `Member`, `Viewer`).
5. **Phân quyền theo Phạm vi Dữ liệu (Data Scoping – `ProjectAccessService`):** Một bộ lọc dùng chung cho toàn hệ thống:
   * **Admin:** thấy toàn bộ dự án/công việc.
   * **Nhân viên:** chỉ thấy dự án mình **quản lý hoặc là thành viên**, và chỉ công việc thuộc các dự án đó.
   * Áp dụng đồng nhất cho: **Danh sách dự án, Danh sách công việc (`getalltasks`), Chi tiết dự án/Kanban, Dashboard, Activity Logs và Trợ lý AI**.
   * Truy cập dự án ngoài phạm vi (ví dụ gõ thẳng URL) bị chặn ở tầng Pipeline (`ProjectAccessBehavior`), **ghi Audit Log "Từ chối truy cập"** và trả thông báo: *"Dự án không tồn tại hoặc bạn chưa phải thành viên của dự án này"* – vừa rõ ràng cho người dùng, vừa không để lộ sự tồn tại của dự án.

---

### Phân hệ 3: Quản lý Vòng đời Dự án (Project Lifecycle Management)
1. **Khởi tạo & Điều phối Dự án (`Projects`):** Thiết lập dự án gắn với phòng ban phụ trách, thời gian bắt đầu/kết thúc, mức độ ưu tiên và trạng thái vòng đời (*Đang lập kế hoạch, Đang thực hiện, Tạm dừng, Hoàn thành, Đã hủy*).
2. **Quản lý Thành viên & Lời mời Dự án (`ProjectInvitations` & `ProjectMembers`):**
   * Thêm nhân viên vào dự án hoặc gửi lời mời tham gia dự án.
   * Phân công vai trò cụ thể trong dự án (Chủ dự án, Quản lý dự án, Thành viên thực thi).
3. **Cấu hình Dự án (`ProjectSettings`) & Tài liệu chung:** Quản lý tài liệu chung của dự án và theo dõi tổng quan tiến độ hoàn thành.

---

### Phân hệ 4: Quản lý Công việc & Bảng Kanban Thời gian thực (Kanban & Task Management)
1. **Bảng Kanban Động (`KanbanBoards` & `KanbanColumns`):**
   * Mỗi dự án tự động khởi tạo bảng Kanban với các cột trạng thái chuẩn (*Cần làm, Đang thực hiện, Đang kiểm duyệt, Hoàn thành*) và cho phép tùy chỉnh/thêm cột mới.
2. **Kéo thả Công việc Thời gian thực (Realtime Drag & Drop):**
   * Mỗi thẻ có chỉ số thứ tự `Position` (số nguyên). Khi kéo thẻ, hệ thống chèn thẻ vào vị trí mới và **đánh lại thứ tự liên tục (0, 1, 2…) cho cột nguồn và cột đích trong cùng 1 Transaction**, đồng thời tự cập nhật trạng thái công việc theo loại cột (VD: kéo vào cột *Hoàn thành* $\rightarrow$ `Done`). Cách này đảm bảo thứ tự luôn liền mạch, không bị trùng/hở vị trí.
   * Chống ghi đè khi nhiều người sửa cùng lúc bằng **Optimistic Concurrency** (cột phiên bản `xmin` của PostgreSQL): người lưu sau nhận cảnh báo *"Dữ liệu vừa được thành viên khác cập nhật"* và giao diện tự đồng bộ lại.
   * Tích hợp `ProjectRealtimeBroadcastBehavior`: Khi 1 người kéo thẻ hoặc sửa task, màn hình của **tất cả thành viên khác đang mở dự án tự động dịch chuyển thẻ ngay lập tức** qua SignalR.
3. **Chi tiết Công việc Chuyên sâu (`TaskItems`):**
   * **Giao việc đa nhân sự (`TaskAssignments`):** Một công việc có thể giao cho nhiều người cùng phối hợp thực hiện.
   * **Danh sách kiểm tra (`Checklists` & `ChecklistItems`):** Chia nhỏ công việc thành các đầu mục con, tự động tính % tiến độ hoàn thành.
   * **Nhãn phân loại (`Labels` & `TaskLabels`):** Gắn thẻ màu sắc phân loại mức độ khẩn cấp hoặc nghiệp vụ.
   * **Bình luận trao đổi (`TaskComments`):** Thảo luận trực tiếp trong từng công việc.
   * **Đính kèm tệp tin (`Attachments`):** Upload tài liệu, hình ảnh trực tiếp lên đám mây **Cloudinary**.

---

### Phân hệ 5: Giao tiếp Nội bộ & Thông báo Đa kênh (Realtime Chat & Notification Engine)
1. **Hệ thống Chat Nội bộ Thời gian thực (`Conversations` & `Messages`):**
   * Hỗ trợ **Chat cá nhân (1-1)** và **Chat Nhóm dự án / Phòng ban**.
   * Tính năng hiện đại: Hiển thị trạng thái **Online/Offline** và thời gian truy cập cuối (`LastSeenAt`), đánh dấu **Đã xem (`MessageReadReceipts`)**, trả lời trích dẫn tin nhắn (`ReplyToMessageId`), gửi file/hình ảnh đính kèm, thu hồi tin nhắn, ghim/lưu trữ hội thoại.
2. **Hệ thống Thông báo Đa kênh Bất đồng bộ (Web Notification + Email Outbox):**
   * Tự động thông báo khi: Được giao task mới, task thay đổi trạng thái, có bình luận mới, được thêm vào dự án/phòng ban, hoặc sắp đến hạn chót.
   * **Transactional Outbox Pattern (`OutboxMessages`):** Mọi sự kiện được ghi cùng Transaction với nghiệp vụ chính, sau đó **8 Background Workers** đọc qua hàng đợi `Channel<Guid>` trong bộ nhớ để đẩy thông báo SignalR và gửi Email ngầm, giúp API phản hồi cực nhanh (< 50ms) mà không phải chờ SMTP gửi mail.
3. **Cảnh báo Công việc Sắp đến hạn (`DeadlineNotificationWorker`):** Dịch vụ chạy ngầm định kỳ tự động quét các công việc sắp tới hạn (`DueSoon`) hoặc quá hạn (`Overdue`) để nhắc nhở nhân viên.

---

### Phân hệ 6: Trợ lý Ảo AI Đa Tác tử & Bảo mật Zero-Trust (Hybrid RAG AI Assistant)
1. **Kiến trúc Hybrid RAG (Kết hợp SQL Động & Tìm kiếm Vector):**
   * **Intent Router:** Phân tích câu hỏi của người dùng để phân luồng thông minh (Hỏi số liệu thống kê $\rightarrow$ Sinh truy vấn SQL; Hỏi nội dung/tài liệu $\rightarrow$ Tìm kiếm ngữ nghĩa Vector `pgvector`; Hỏi quy trình $\rightarrow$ Hướng dẫn sử dụng).
   * **Dynamic Text-to-SQL (`AIDynamicSqlGenerator`):** Tự động chuyển câu hỏi tiếng Việt tự nhiên (VD: *"Tôi còn bao nhiêu việc quá hạn trong dự án ERP?"*) thành câu lệnh SQL chuẩn xác, thống kê con số thực tế 100% không bị ảo giác (Hallucination).
   * **Vector Semantic Search (`TaskEmbeddings`):** Nhúng nội dung công việc thành vector 768 chiều bằng mô hình `gemini-embedding-001` để tìm kiếm các công việc tương tự về mặt ý nghĩa.
2. **Bảo mật Dữ liệu Zero-Trust (`AIDataScopeResolver`):**
   * AI **tuyệt đối tuân thủ phân quyền**: Trước khi truy vấn, hệ thống tự động tiêm bộ lọc phạm vi (`DataScope`) vào câu lệnh:
     * **Nhân viên (Employee):** Chỉ hỏi và xem được công việc của chính mình hoặc dự án mình tham gia.
     * **Trưởng phòng (Manager):** Truy vấn được dữ liệu của phòng ban mình quản lý và dự án liên quan.
     * **Quản trị viên (Admin):** Truy vấn được báo cáo toàn doanh nghiệp.
   * Gợi ý câu hỏi thông minh theo 4 nhóm: *Cá nhân, Dự án, Báo cáo, Hướng dẫn*.
   * 📄 **Chi tiết kịch bản câu hỏi demo phân quyền (Admin vs Employee):** Xem tài liệu [KICH_BAN_DEMO_AI_CHAT_PHAN_QUYEN.md](file:///d:/EnterpriseTaskManagement/KICH_BAN_DEMO_AI_CHAT_PHAN_QUYEN.md) gồm các câu hỏi mẫu, SQL sinh ngầm và so sánh kết quả trực tiếp khi demo trước Hội đồng.

---

### Phân hệ 7: Dashboard Điều hành & Báo cáo Thống kê (Executive Analytics)
1. **Chỉ số KPI Tổng quan:** Tổng phòng ban, tổng nhân viên, tổng dự án, tổng công việc, đang thực hiện, đã hoàn thành, quá hạn và đến hạn hôm nay (mặc định 28 ngày gần nhất, có thể lọc theo khoảng ngày).
2. **Biểu đồ phân bổ:** Công việc theo **trạng thái** và theo **mức độ ưu tiên**.
3. **Biểu đồ Xu hướng Tuần (`WeeklyTrend`):** So sánh số lượng công việc mới phát sinh và số lượng công việc hoàn thành qua từng ngày/tuần, kèm tỷ lệ hoàn thành.
4. **Hoạt động gần đây & Thông báo hệ thống** ngay trên Dashboard.
5. **Dashboard theo phạm vi quyền (Data Scoping):** Cùng một màn hình nhưng **Admin thấy số liệu toàn công ty**, còn **Nhân viên chỉ thấy số liệu của các dự án mình tham gia**. Nhân viên mới chưa được thêm vào dự án nào sẽ thấy hướng dẫn *"Bạn chưa tham gia vào dự án nào – thống kê sẽ tự xuất hiện khi được thêm vào dự án"* thay vì một màn hình trống khó hiểu.

---

### Phân hệ 8: Nhật ký Hoạt động & Kiểm toán Bảo mật (Activity & Security Audit Logs)
1. **Lịch sử Hoạt động Nghiệp vụ (`ActivityLogs`):** Tự động ghi lại toàn bộ lịch sử thao tác trên Dự án và Công việc (Ai vừa chuyển trạng thái thẻ, ai thêm thành viên, giá trị cũ $\rightarrow$ giá trị mới) phục vụ minh bạch hóa trách nhiệm.
2. **Nhật ký Kiểm toán Hệ thống (`AuditLogs`):** Ghi vết các hành động nhạy cảm về bảo mật (Đăng nhập thành công/thất bại, thay đổi quyền hạn Role/Permission, khóa tài khoản, thu hồi phiên) kèm địa chỉ IP và dấu thời gian chuẩn xác.

---

## 4. TỔNG HỢP 6 ĐIỂM NHẤN KỸ THUẬT ĐỂ TRẢ LỜI VẤN ĐÁP (GHI ĐIỂM CAO)

Khi giảng viên hỏi: *"Hệ thống của em có điểm gì nổi bật về mặt kỹ thuật so với các đồ án CRUD thông thường?"*, bạn hãy trình bày 6 điểm sau:

| STT | Điểm nhấn kỹ thuật | Giải quyết bài toán gì? (Lý do áp dụng) |
| :-: | :--- | :--- |
| **1** | **Clean Architecture + CQRS (MediatR)** | Tách bạch hoàn toàn luồng Đọc (Queries tối ưu tốc độ) và luồng Ghi (Commands chặt chẽ nghiệp vụ), giúp code sạch, dễ kiểm thử và tuân thủ chuẩn SOLID. |
| **2** | **Data Scoping tập trung (`ProjectAccessService` + `ProjectAccessBehavior`)** | Thay vì kiểm tra quyền rải rác ở từng API, hệ thống dùng **1 bộ lọc phạm vi dùng chung** cho Danh sách dự án, Danh sách công việc, Dashboard, Activity Log và AI; đồng thời chặn truy cập trái phép ngay ở tầng Pipeline MediatR và ghi Audit Log. Tránh lỗi rò rỉ dữ liệu kiểu "thấy công việc của dự án mình không tham gia". |
| **3** | **Transactional Outbox Pattern + In-Memory Channel** | Đảm bảo không bao giờ mất thông báo/email khi mạng lỗi, đồng thời tách việc gửi Email/SignalR ra xử lý ngầm bằng 8 luồng Worker, giúp API chính phản hồi tức thì. |
| **4** | **MediatR Realtime Broadcast Behavior** | Tự động hóa việc phát tín hiệu SignalR ở tầng Pipeline: Khi bất kỳ Command nào làm thay đổi Dự án/Kanban hoàn tất, hệ thống tự động đồng bộ màn hình của mọi thành viên đang xem mà không làm rối code ở từng Handler. |
| **5** | **AI Hybrid RAG + Zero-Trust Data Scoping** | Khắc phục nhược điểm "ảo giác số liệu" của RAG truyền thống bằng cách kết hợp sinh SQL động cho câu hỏi thống kê và Vector Search cho câu hỏi ngữ nghĩa; đồng thời khóa chặt phạm vi dữ liệu theo đúng quyền RBAC của người hỏi. |
| **6** | **Chuẩn hóa DevOps: Docker + pgvector + CI/CD** | Đóng gói toàn bộ Backend & CSDL Vector bằng Docker Compose, tự động chạy Migration khi khởi động, kết hợp Vercel & GitHub Actions tự động hóa triển khai 100%. |

---

## 5. KỊCH BẢN DEMO GỢI Ý TRƯỚC GIẢNG VIÊN (5 - 7 PHÚT)

1. **Phút 1 — Quản trị, Onboarding & Phân quyền (Tài khoản Admin):**
   * Mở Dashboard xem biểu đồ tổng quan toàn công ty.
   * Mở trang Nhân viên $\rightarrow$ banner **"Tài khoản chờ duyệt"** $\rightarrow$ chọn một tài khoản vừa tự đăng ký, gán Phòng ban + Chức vụ để duyệt.
   * Mở trang Phòng ban và Phân quyền động (Role & Permission) để chứng minh hệ thống phân quyền linh hoạt.
   * **Chứng minh Data Scoping:** Đăng nhập bằng nhân viên vừa duyệt $\rightarrow$ Dashboard/Công việc trống kèm hướng dẫn. Admin thêm nhân viên đó vào 1 dự án $\rightarrow$ nhân viên tải lại thấy ngay số liệu và công việc của đúng dự án đó.
2. **Phút 2 - 3 — Quản lý Dự án & Kéo thả Kanban Realtime (Mở 2 tab trình duyệt song song):**
   * Tab 1 (Quản lý dự án) và Tab 2 (Nhân viên) cùng mở 1 bảng Kanban dự án.
   * Kéo thả 1 thẻ công việc ở Tab 1 $\rightarrow$ **Tab 2 tự động nhảy thẻ theo ngay lập tức** không cần tải lại trang.
   * Mở chi tiết 1 công việc: Tạo Checklist, gắn Label, bình luận và đính kèm 1 file ảnh lên Cloudinary.
3. **Phút 4 — Chat Nội bộ & Thông báo Thời gian thực:**
   * Gửi tin nhắn + hình ảnh trong nhóm Chat dự án giữa 2 tab, chỉ cho giảng viên thấy trạng thái *Online* và nhãn *Đã xem* cập nhật tức thì.
   * Chỉ vào biểu tượng Chuông thông báo nhận cảnh báo công việc mới theo thời gian thực.
4. **Phút 5 — Trợ lý ảo AI Chatbot (Điểm ăn tiền):**
   * Bấm vào nút gợi ý trên khung Chat AI (VD: *"Thống kê các công việc của tôi theo trạng thái"* hoặc *"Dự án nào đang có công việc quá hạn?"*).
   * Cho giảng viên thấy AI trả lời số liệu khớp 100% với bảng Kanban và giải thích cơ chế **Zero-Trust** (Nhân viên hỏi chỉ thấy việc của mình, Admin hỏi thấy toàn công ty).
5. **Phút 6 — Nhật ký Kiểm toán (Audit & Activity Logs):**
   * Mở trang Activity Logs và Audit Logs để chứng minh mọi thao tác vừa demo từ đầu buổi đều đã được hệ thống ghi vết đầy đủ kèm IP và thời gian.

