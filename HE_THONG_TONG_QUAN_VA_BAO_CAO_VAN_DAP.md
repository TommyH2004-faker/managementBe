# TỔNG QUAN HỆ THỐNG ENTERPRISE TASK MANAGEMENT & TÀI LIỆU VẤN ĐÁP ĐỒ ÁN

> **Tài liệu thuyết minh đồ án & Cẩm nang vấn đáp tốt nghiệp / bảo vệ đồ án**  
> **Tên hệ thống:** Nền tảng Quản trị Dự án, Công việc & Điều hành Doanh nghiệp (Enterprise Task Management - EPM)  
> **Mã nguồn:** Backend (.NET 8 Clean Architecture) & Frontend (React 19 + TypeScript + Vite)  
> **Tác giả:** Đội ngũ phát triển dự án  
> **Cập nhật:** Tháng 11/2026  

--- 

## MỤC LỤC
1. [Hệ thống của tôi là gì?](#1-hệ-thống-của-tôi-là-gì)
2. [Hệ thống đang giải quyết bài toán gì trong thực tế?](#2-hệ-thống-đang-giải-quyết-bài-toán-gì-trong-thực-tế)
3. [Kiến trúc kỹ thuật & Công nghệ sử dụng](#3-kiến-trúc-kỹ-thuật--công-nghệ-sử-dụng)
4. [Danh mục toàn bộ các phân hệ và chức năng chi tiết](#4-danh-mục-toàn-bộ-các-phân-hệ-và-chức-năng-chi-tiết)
5. [Các điểm sáng kỹ thuật nổi bật để ghi điểm với Giảng viên](#5-các-điểm-sáng-kỹ-thuật-nổi-bật-để-ghi-điểm-với-giảng-viên)
6. [Bộ câu hỏi vấn đáp giả định & Kịch bản trả lời chuẩn](#6-bộ-câu-hỏi-vấn-đáp-giả-định--kịch-bản-trả-lời-chuẩn)

---

## 1. HỆ THỐNG CỦA TÔI LÀ GÌ?

**EnterpriseTaskManagement** là **Nền tảng Quản trị Dự án và Điều hành Công việc Doanh nghiệp cấp độ Chuyên nghiệp (Enterprise Project & Task Management - EPM)**, được thiết kế theo mô hình **All-In-One (Tất cả trong một)**.

Hệ thống kết hợp hài hòa giữa:
1. **Quản trị cơ cấu doanh nghiệp (HRM & Organization):** Phân chia Phòng ban, Chức vụ, Hồ sơ nhân sự và Ma trận phân quyền động (Granular RBAC).
2. **Quản lý Vòng đời Dự án & Luồng công việc (Project & Kanban Flow):** Quản trị dự án từ lập kế hoạch đến đóng dự án, vận hành bảng Kanban linh hoạt với kiểm soát giới hạn công việc đang xử lý (WIP Limit).
3. **Cộng tác Thời gian thực (Real-time Collaboration):** Hệ thống tin nhắn nội bộ (Chat 1-1, Chat nhóm), chuông thông báo đẩy tức thì (Web Notification) qua SignalR.
4. **Trí tuệ nhân tạo Doanh nghiệp (Enterprise AI Assistant):** Trợ lý ảo AI sử dụng công nghệ RAG Lai (Hybrid RAG) kết hợp Dynamic SQL có phân quyền và Tìm kiếm ngữ nghĩa (pgvector) trên nền tảng Google Gemini Flash-Lite.

---

## 2. HỆ THỐNG ĐANG GIẢI QUYẾT BÀI TOÁN GÌ TRONG THỰC TẾ?

### 2.1. Nỗi đau của doanh nghiệp hiện nay (Pain Points)
* **Dữ liệu phân tán, rời rạc:** Quản lý dự án trên Excel, giao việc qua Zalo/Telegram, theo dõi nhân sự ở phần mềm khác $\rightarrow$ Dữ liệu bị thất thoát, người quản lý không có cái nhìn tổng thể.
* **Tắc nghẽn công việc và trễ hạn (Bottleneck & Delay):** Nhân viên ôm quá nhiều việc cùng lúc mà không có cơ chế giới hạn tải (WIP Limit); Quản lý không biết task nào đang bị nghẽn ở khâu Review.
* **Rò rỉ thông tin nội bộ:** Khi dùng phần mềm chat bên ngoài, dữ liệu dự án và tệp tài liệu mật dễ dàng bị tải về hoặc lộ ra ngoài công ty.
* **Quyền hạn lỏng lẻo:** Nhân viên thường vô tình xem hoặc sửa được dự án/công việc của phòng ban khác, gây xung đột trách nhiệm.
* **Tra cứu thông tin tốn thời gian:** Lãnh đạo hoặc nhân viên mất cả buổi lục lọi báo cáo để biết: *"Dự án X còn bao nhiêu task trễ hạn?"*, *"Hôm nay tôi cần ưu tiên việc gì?"*.

### 2.2. Lời giải của EnterpriseTaskManagement
* **Hợp nhất một nguồn chân lý (Single Source of Truth):** Toàn bộ nhân sự, phòng ban, dự án, tài liệu và trao đổi thảo luận được quy về một nền tảng duy nhất.
* **Tối ưu hóa năng suất với Kanban chuẩn mực:** Kiểm soát tiến độ theo thời gian thực, cảnh báo quá hạn tự động, kiểm soát WIP Limit ngăn ngừa tình trạng quá tải.
* **Bảo mật đa tầng (Zero-Trust Security):** Phân quyền chi tiết từng chức năng (hơn 40 quyền hạn), bảo vệ phiên đăng nhập, ghi log kiểm toán (Audit Trail) mọi hành vi sửa xóa.
* **Trợ lý AI thấu hiểu doanh nghiệp:** Hỏi đáp bằng ngôn ngữ tự nhiên, trả lời tức thì số liệu tiến độ công việc trong vài giây mà vẫn tuân thủ nghiêm ngặt quyền hạn bảo mật của người hỏi.

---

## 3. KIẾN TRÚC KỸ THUẬT & CÔNG NGHỆ SỬ DỤNG

### 3.1. Sơ đồ Kiến trúc Tổng thể (Clean Architecture & CQRS)

```mermaid
graph TD
    Client["Frontend (React 19 + TypeScript + Vite)"] -->|REST API / JSON| API["Presentation Layer (ASP.NET Core Web API)"]
    Client -->|WebSocket / WSS| SignalR["Realtime Hubs (ChatHub, NotificationHub)"]
    
    API --> Application["Application Layer (MediatR CQRS, FluentValidation)"]
    SignalR --> Application
    
    Application --> Domain["Domain Layer (Entities, Aggregates, State Machine, Domain Events)"]
    Infrastructure["Infrastructure Layer (EF Core 9, PostgreSQL, Npgsql)"] --> Application
    Infrastructure --> Domain
    
    subgraph Storage & External Services
        Postgres[("PostgreSQL Database (Relational Data)")]
        PgVector[("PostgreSQL pgvector (Knowledge Embeddings)")]
        Gemini["Google Gemini AI API (Flash-Lite Model)"]
    end
    
    Infrastructure --> Postgres
    Infrastructure --> PgVector
    Infrastructure --> Gemini
```

### 3.2. Công nghệ & Thư viện chủ đạo
* **Backend:**
  * **Framework:** .NET 8 (C# 12), ASP.NET Core Web API.
  * **Architecture Pattern:** Clean Architecture (Domain - Application - Infrastructure - API), Domain-Driven Design (DDD), CQRS (Command Query Responsibility Segregation) điều phối bởi **MediatR**.
  * **ORM & Database:** Entity Framework Core 9 kết hợp Npgsql trên CSDL **PostgreSQL 16**.
  * **Realtime Communication:** Microsoft SignalR Core (WebSockets).
  * **Vector Database:** Tiện ích mở rộng **pgvector** tích hợp trực tiếp trong PostgreSQL để lưu trữ và truy vấn Embedding (Cosine Distance).
  * **AI Integration:** Google Gemini API (`gemini-flash-lite-latest`) với kiến trúc phân luồng câu lệnh thông minh (Query Planner).
  * **Security & Auth:** JWT (JSON Web Token), Refresh Token luân phiên (Sliding Expiration), BCrypt Password Hashing, Session Tracking, Concurrency Control (`xmin`).
* **Frontend:**
  * **Framework:** React 19, TypeScript 5, Vite 8 (Tối ưu hóa build cực nhanh).
  * **UI Kit:** CoreUI v5 Free React Admin Template, SCSS tùy biến, Lucide Icons, CoreUI Icons.
  * **State Management & Routing:** Redux Toolkit, React Router DOM v6.
  * **API Client:** Axios với Interceptor tự động làm mới Access Token (Silent Refresh Token) và gắn CSRF/Bearer Header.
  * **Biểu đồ & Kanban:** Chart.js, React-Chartjs-2, HTML5 Drag & Drop.

---

## 4. DANH MỤC TOÀN BỘ CÁC PHÂN HỆ VÀ CHỨC NĂNG CHI TIẾT

Hệ thống được chia thành **10 phân hệ nghiệp vụ chính**:

### Phân hệ 1: Xác thực & Quản lý Phiên đăng nhập (Authentication & IAM)
1. **Đăng nhập & Cấp phát JWT:** Hỗ trợ đăng nhập tài khoản/mật khẩu, trả về Access Token (thời hạn ngắn) và Refresh Token (lưu an toàn trong Cookie HttpOnly hoặc LocalStorage được mã hóa).
2. **Cơ chế Silent Refresh Token:** Tự động gọi API cấp lại Access Token khi hết hạn mà không làm gián đoạn trải nghiệm của người dùng.
3. **Quản lý Phiên đăng nhập (Session Management):** Theo dõi danh sách thiết bị/trình duyệt đang đăng nhập (IP, User-Agent, thời gian hoạt động cuối). Cho phép người dùng hoặc Admin đăng xuất từ xa từng thiết bị hoặc toàn bộ thiết bị khi nghi ngờ lộ tài khoản.
4. **Đổi mật khẩu & Khôi phục mật khẩu:** Đổi mật khẩu cá nhân có kiểm tra mật khẩu cũ; Cấp lại mật khẩu an toàn.

### Phân hệ 2: Quản trị Phân quyền Động (Granular RBAC Matrix)
1. **Quản lý Vai trò (Roles):** Tạo mới, chỉnh sửa, khóa vai trò người dùng (ví dụ: SuperAdmin, ProjectManager, TeamLeader, Employee, Guest...).
2. **Ma trận Quyền hạn (Permissions Matrix):** Hơn **40 quyền hạn chi tiết** được định danh chuẩn mực theo format `RESOURCE.ACTION` (ví dụ: `PROJECT.CREATE`, `TASK.ASSIGN`, `REPORT.EXPORT`...).
3. **Gán quyền động:** SuperAdmin có thể tick chọn bật/tắt từng quyền cho từng vai trò trực tiếp trên giao diện Frontend mà không cần sửa code hay build lại backend.
4. **SuperAdmin Bypass:** Tài khoản quản trị tối cao được tự động vượt qua các chốt kiểm tra quyền để quản trị hệ thống cứu nguy khi cấu hình lỗi.

### Phân hệ 3: Cơ cấu Tổ chức & Quản lý Nhân sự (Organization & HRM)
1. **Quản lý Phòng ban (Departments):** Tạo cấu trúc phòng ban (IT, Kế toán, Marketing...), bổ nhiệm Trưởng phòng (ManagerUserId), quản lý danh sách thành viên phòng ban với vai trò chuyên biệt (Manager, Deputy, Leader, Member).
2. **Quản lý Chức vụ (Positions):** Quản lý danh mục chức danh, phân cấp bậc chức vụ (PositionLevel). Cơ chế `IsActive` bảo vệ các chức vụ cũ để giữ vẹn toàn dữ liệu hợp đồng lịch sử, ngăn xóa chức vụ khi đang có nhân viên nắm giữ.
3. **Hồ sơ Nhân sự (Employee Profiles):** Quản lý hồ sơ nhân viên hoàn chỉnh: Mã nhân viên, Họ tên, Email, Số điện thoại, Ngày vào làm, Trạng thái hoạt động, Phòng ban và Chức vụ trực thuộc.

### Phân hệ 4: Quản lý Dự án & Vòng đời Dự án (Project Lifecycle)
1. **Thiết lập Dự án:** Tạo mới dự án với Mã dự án (Code), Tên, Mô tả, Phòng ban phụ trách, Quản lý dự án (Project Manager), Thời gian bắt đầu - kết thúc, Độ ưu tiên (Low, Medium, High, Urgent).
2. **Máy trạng thái Vòng đời Dự án (State Machine):** Dự án tuân thủ nghiêm ngặt 6 trạng thái nghiệp vụ chuẩn:
   $$\text{Planning} \longrightarrow \text{Active} \longleftrightarrow \text{OnHold} \longrightarrow \text{Completed} \longrightarrow \text{Archived / Cancelled}$$
   Chỉ cho phép chuyển trạng thái theo đúng quy trình nghiệp vụ; Ngăn chặn hành vi nhảy cóc phi logic.
3. **Thành viên Dự án (Project Members):** Cho phép mời nhân viên từ bất kỳ phòng ban nào vào dự án với vai trò linh hoạt; Phân quyền xem dữ liệu theo danh sách thành viên tham gia.
4. **Tiêu chuẩn hoàn thành (Completion Criteria):** Hệ thống kiểm tra điều kiện toàn bộ task phải được giải quyết hoặc nghiệm thu trước khi cho phép đóng (Complete) dự án.

### Phân hệ 5: Bảng Kanban & Quản lý Công việc Chuyên sâu (Advanced Kanban & Tasks)
1. **Bảng Kanban trực quan:** Phân chia các cột luồng làm việc mặc định: **To Do $\rightarrow$ In Progress $\rightarrow$ Review $\rightarrow$ Done**.
2. **Kéo thả thời gian thực (Drag & Drop):** Kéo thả thẻ công việc giữa các cột, tự động cập nhật trạng thái và vị trí thứ tự (Order Index).
3. **Kiểm soát Giới hạn WIP (Work In Progress Limit):** Cho phép đặt giới hạn số lượng task tối đa trong một cột (ví dụ cột *In Progress* tối đa 3 task/người). Khi vượt quá, hệ thống cảnh báo hoặc chặn kéo thả để tránh quá tải.
4. **Chi tiết Công việc Toàn diện (Task Details Modal):**
   * Tiêu đề, Mô tả hỗ trợ định dạng phong phú.
   * Ngày bắt đầu, Hạn hoàn thành (Due Date) kèm gắn cờ cảnh báo quá hạn.
   * Độ ưu tiên (Thấp, Trung bình, Cao, Khẩn cấp), Điểm ước lượng (Story Point), Giờ dự kiến (Estimate Hours).
   * Phân công đa người thực hiện (Multiple Assignees).
   * Danh sách công việc con / Danh sách kiểm tra (Checklists) có thanh % hoàn thành tự động.
   * Nhãn phân loại màu sắc (Project & Task Labels).
   * Đính kèm tệp tin tài liệu (Attachments).
   * Bình luận trao đổi công việc (Comments).
   * Nhật ký lịch sử thay đổi của từng task (Task History Trail).

### Phân hệ 6: Nhắn tin Nội bộ Thời gian thực (Enterprise Chat)
1. **Chat 1-1 Cá nhân (Direct Message):** Nhắn tin bảo mật giữa 2 nhân viên bất kỳ trong công ty.
2. **Chat Nhóm Dự án (Group Chat):** Tạo nhóm chat theo dự án hoặc theo chủ đề, quản lý thêm/xóa thành viên trong nhóm chat.
3. **Độ trễ mili-giây với SignalR:** Tin nhắn đến ngay lập tức mà không cần F5 trình duyệt.
4. **Tiện ích trò chuyện nâng cao:** Trạng thái online/offline của đồng nghiệp, hiển thị đang gõ phím (Typing Indicator), đếm tin nhắn chưa đọc, gửi ảnh/tệp đính kèm.

### Phân hệ 7: Động cơ Thông báo Đẩy (Real-time Notification Engine)
1. **Thông báo đa kênh nội bộ:** Tự động phát sinh thông báo khi: được giao task mới, task bị đổi hạn chót, có bình luận nhắc tên (@mention), được thêm vào dự án mới.
2. **Chuông thông báo Realtime:** Hiển thị Badge số đếm tin chưa đọc trên thanh Header; phát âm thanh và hiển thị Toast bật lên tức thì khi có thông báo mới qua WebSocket.
3. **Trung tâm quản lý thông báo:** Xem danh sách thông báo đã nhận, đánh dấu đã đọc từng thông báo hoặc "Đánh dấu tất cả đã đọc".

### Phân hệ 8: Báo cáo Thống kê & Bảng điều khiển (Analytics Dashboard)
1. **Các thẻ chỉ số KPI tổng quan:** Tổng số dự án đang chạy, tổng số công việc đang xử lý, số task hoàn thành đúng hạn, số task bị trễ hạn.
2. **Biểu đồ Xu hướng Tiến độ Hàng tuần (Weekly Trend Chart):** Trực quan hóa số lượng task hoàn thành và task phát sinh trong từng tuần để đánh giá vận tốc làm việc (Velocity).
3. **Thống kê Phân bổ Tải công việc:** Đánh giá số lượng công việc được giao trên từng nhân sự và từng phòng ban.

### Phân hệ 9: Trợ lý Ảo AI Doanh nghiệp (Enterprise AI Assistant - RAG)
1. **Hỏi đáp Tự nhiên thông minh:** Giao diện Chatbot nổi hoặc trang toàn màn hình hỗ trợ nhân viên và lãnh đạo hỏi đáp mọi vấn đề về hệ thống.
2. **Kiến trúc Định tuyến RAG Lai (Hybrid RAG):**
   * Câu hỏi về số lượng, danh sách, hạn chót $\rightarrow$ Sinh truy vấn **Dynamic SQL an toàn** (không sợ SQL Injection).
   * Câu hỏi về tài liệu, kinh nghiệm dự án $\rightarrow$ Truy vấn Vector ngữ nghĩa trên **PostgreSQL pgvector**.
   * Câu hỏi về tính năng, cách sử dụng $\rightarrow$ AI giải thích dựa trên kho tri thức hệ thống.
3. **Bảo mật Cô lập Dữ liệu Zero-Trust (AI Data Scope Isolation):** AI **không thể** tiết lộ thông tin dự án mật hay lương thưởng. Dữ liệu được backend lọc cưỡng chế theo đúng quyền của tài khoản đăng nhập trước khi gửi context cho AI.
4. **Gợi ý Thông minh phân theo 4 nhóm đối tượng:** Cung cấp sẵn các mẫu câu hỏi hay cho Nhân viên, Quản lý dự án, Giám đốc và Người mới dùng.

### Phân hệ 10: Nhật ký Kiểm toán & An toàn Hệ thống (Audit Trail & Activity Log)
1. **Nhật ký Kiểm toán (Audit Logs):** Ghi nhận tự động các sự kiện nhạy cảm: Đăng nhập thành công/thất bại, phân quyền người dùng, đổi mật khẩu, xóa bản ghi... kèm địa chỉ IP và mã người dùng.
2. **Nhật ký Hoạt động (Activity Logs):** Theo dõi toàn bộ chuỗi hành vi tác nghiệp trên dự án và task: Ai đã kéo task sang Review, ai đã gán nhãn, ai tải tệp đính kèm lên.

---

## 5. CÁC ĐIỂM SÁNG KỸ THUẬT NỔI BẬT ĐỂ GHI ĐIỂM VỚI GIẢNG VIÊN

Khi trình bày đồ án, đây là **6 "vũ khí kỹ thuật"** tạo sự khác biệt vượt trội so với các đồ án thông thường:

### ⭐ Điểm sáng 1: Áp dụng Clean Architecture & Domain-Driven Design (DDD) chuẩn mực
* Không viết logic nghiệp vụ bừa bãi trong Controller. Tách biệt hoàn toàn 4 tầng:
  * **Domain:** Chứa Aggregate Root (`Project`, `TaskItem`), Entity, Value Object, Domain Events. Bất biến nghiệp vụ (Invariants) được đóng gói chặt chẽ bên trong Domain.
  * **Application:** Sử dụng mô hình **CQRS với MediatR**. Mỗi chức năng là một Command hoặc Query độc lập, dễ dàng bảo trì và viết Unit Test.
  * **Infrastructure:** Đảm nhiệm kết nối CSDL, gọi AI bên ngoài, gửi email.
  * **API:** Chỉ đóng vai trò tiếp nhận Request và trả về HTTP Response.

### ⭐ Điểm sáng 2: Máy trạng thái (State Machine) bảo vệ quy trình nghiệp vụ
* Trạng thái dự án không phải là một chuỗi ký tự tự do được sửa tùy tiện.
* Phương thức `ChangeStatus(...)` trong Domain Entity kiểm soát quy tắc chuyển dịch:
  * Không thể nhảy từ `Planning` sang `Completed` nếu chưa qua `Active`.
  * Không thể đóng dự án nếu còn công việc dang dở.
  * Mọi lần đổi trạng thái đều kích hoạt Domain Event để ghi nhận vết và gửi thông báo.

### ⭐ Điểm sáng 3: Bảo mật Zero-Trust AI Data Scoping (Chống Prompt Injection)
* Điểm yếu chết người của nhiều ứng dụng tích hợp AI là để LLM tự do sinh mã SQL hoặc hỏi gì đáp nấy.
* Hệ thống của chúng ta giải quyết triệt để bằng **`AIDataScopeResolver`**:
  * Tài khoản đăng nhập được Backend giải mã ra danh sách `AllowedProjectIds` và `AllowedDepartmentIds`.
  * Câu lệnh SQL do hệ thống sinh tự động chèn mệnh đề:
    `WHERE t."ProjectId" IN (@scope_projects)`
  * Khi nhân viên hỏi *"công việc của tôi"*, hệ thống tự động tiêm subquery lọc bảng phân công `TaskAssignments`.
  * Dù người dùng cố tình "bẻ khóa" (jailbreak) bằng câu lệnh prompt lắt léo, tầng CSDL vẫn chặn đứng không cho phép dữ liệu ngoài quyền hạn lọt vào Context của AI.

### ⭐ Điểm sáng 4: Tìm kiếm Tri thức Ngữ nghĩa tích hợp sẵn (PostgreSQL pgvector)
* Không cần chi tiền thuê các dịch vụ Vector Database bên ngoài đắt đỏ (như Pinecone hay Weaviate).
* Dự án tận dụng trực tiếp extension **`pgvector`** trên PostgreSQL để lưu trữ vector đặc trưng (1536/768 chiều) của tài liệu và trao đổi dự án.
* Cho phép tìm kiếm ngữ nghĩa (Cosine Distance) kết hợp cùng lúc với bộ lọc quyền SQL quan hệ (`ProjectId = ANY(...)`) trong cùng một câu truy vấn tốc độ cao.

### ⭐ Điểm sáng 5: Kiến trúc Thời gian thực Đồng bộ Cao (SignalR Hubs)
* Hệ thống chia nhỏ thành các Hub chuyên trách: `ChatHub`, `NotificationHub`, `ProjectRealtimeHub`.
* Khi một thành viên kéo thả thẻ Kanban trên máy của họ, các thành viên khác đang mở cùng dự án sẽ thấy thẻ nhảy vị trí tức thì mà không cần tải lại trang.

### ⭐ Điểm sáng 6: Kiểm soát Xung đột Dữ liệu (Optimistic Concurrency Control)
* Tận dụng cơ chế phiên bản hàng (`xmin` / row versioning) của PostgreSQL.
* Ngăn chặn triệt để lỗi "Lost Update" khi hai người quản lý cùng mở một task và nhấn lưu đè dữ liệu lên nhau.

---

## 6. BỘ CÂU HỎI VẤN ĐÁP GIẢ ĐỊNH & KỊCH BẢN TRẢ LỜI CHUẨN

Dưới đây là bộ **24 câu hỏi kinh điển** được phân loại theo **6 chủ đề trọng tâm** mà Hội đồng Giám khảo / Giảng viên phản biện thường xuyên đặt ra, kèm theo kịch bản trả lời tự tin và chính xác nhất:

---

### CHỦ ĐỀ I: KIẾN TRÚC HỆ THỐNG, CLEAN ARCHITECTURE & DESIGN PATTERNS

#### ❓ Câu 1: Hệ thống của em có điểm gì khác biệt so với các phần mềm quản lý như Trello, Jira hay Base.vn?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, các phần mềm như Trello hay Jira rất mạnh về quản lý task kỹ thuật nhưng lại thiếu sự tích hợp chặt chẽ với cơ cấu nhân sự nội bộ và chi phí bản quyền rất cao đối với doanh nghiệp vừa và nhỏ (SME).  
> Điểm khác biệt của hệ thống em là:  
> 1. **Mô hình Tất cả trong một (All-in-one):** Tích hợp từ Cơ cấu phòng ban - chức vụ nhân sự (HRM), Bảng Kanban dự án, Chat nội bộ bảo mật cho đến Thông báo đẩy tức thì.  
> 2. **Trợ lý AI Doanh nghiệp có phân quyền Zero-Trust:** Không chỉ là chat giải trí, AI trong hệ thống có thể truy vấn số liệu tiến độ thực tế từ CSDL và chỉ trả về những gì người hỏi được phép thấy.  
> 3. **Tối ưu chi phí hạ tầng:** Tận dụng tối đa PostgreSQL kết hợp pgvector để quản trị cả dữ liệu quan hệ lẫn tìm kiếm ngữ nghĩa AI mà không cần phụ thuộc vào bên thứ ba."*

---

#### ❓ Câu 2: Tại sao em lại chọn Clean Architecture và mô hình CQRS mà không viết theo mô hình 3 lớp truyền thống?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, mô hình 3 lớp truyền thống thường dẫn tới tình trạng Business Logic bị tràn vào Controller hoặc phụ thuộc chặt chẽ vào Database, rất khó bảo trì khi hệ thống lớn lên.  
> Em chọn **Clean Architecture kết hợp CQRS & MediatR** vì:  
> 1. **Nguyên tắc đảo ngược phụ thuộc (DIP):** Lớp Domain và Application nằm ở trung tâm và không phụ thuộc vào Database hay UI bên ngoài.  
> 2. **Phân tách rõ ràng giữa Đọc và Ghi (CQRS):** Các thao tác Ghi (Commands) tập trung xử lý Business Rule, kiểm tra bất biến và kích hoạt Domain Events. Các thao tác Đọc (Queries) được tối ưu hóa riêng biệt với DTO phẳng, sử dụng `AsNoTracking()` giúp tăng tốc độ đọc dữ liệu lên tối đa.  
> 3. **Dễ mở rộng và kiểm thử:** Khi cần thay đổi CSDL hoặc nâng cấp công nghệ UI, tầng nghiệp vụ cốt lõi không bị ảnh hưởng."*

---

#### ❓ Câu 3: Aggregate Root là gì? Trong hệ thống của em có những Aggregate Root nào và tại sao lại chọn chúng?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, theo nguyên lý Domain-Driven Design (DDD), **Aggregate Root (Gốc kết tập)** là Entity đầu não chịu trách nhiệm bảo vệ tính toàn vẹn và các quy tắc bất biến (Invariants) của toàn bộ cụm dữ liệu bên trong nó. Mọi thao tác từ bên ngoài muốn thay đổi các Entity con bắt buộc phải đi qua Aggregate Root.  
> Trong hệ thống của em có các Aggregate Root tiêu biểu:  
> 1. **`Project`:** Quản lý toàn bộ vòng đời dự án và danh sách `ProjectMember`. Mọi thao tác thêm/xóa thành viên hay đổi trạng thái dự án đều phải thông qua các hàm nghiệp vụ của `Project`.  
> 2. **`TaskItem`:** Quản lý toàn bộ `TaskAssignment`, `TaskComment`, `TaskAttachment`, `TaskChecklist`. Khi cập nhật tiến độ checklist, `TaskItem` tự động tính toán lại % Progress của task.  
> 3. **`Department`:** Quản lý thông tin phòng ban, Trưởng phòng và danh sách `DepartmentMember`.  
> 4. **`User`:** Quản lý danh tính, phân quyền vai trò và bảo vệ mật khẩu đăng nhập.  
> 5. **`Conversation`:** Quản lý phòng chat trực tiếp/nhóm và danh sách thành viên tham gia."*

---

#### ❓ Câu 4: Em sử dụng MediatR trong hệ thống để làm gì? Liệu MediatR có làm chậm hệ thống không?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, MediatR là hiện thực hóa của **Mediator Pattern**. Em dùng MediatR để:  
> 1. **Giảm thiểu sự phụ thuộc (Decoupling):** Controller không cần inject trực tiếp hàng tá Service, Repository. Controller chỉ nhận Request, đóng gói thành Command/Query rồi gửi vào `_mediator.Send(...)`.  
> 2. **Tận dụng Pipeline Behaviors:** Cho phép em can thiệp xử lý chéo (Cross-cutting Concerns) cực kỳ thanh lịch: Tự động Validate dữ liệu đầu vào bằng `FluentValidation`, tự động đo thời gian thực thi (Performance Logging), và tự động bắt lỗi tập trung trước khi logic đi vào Handler.  
> 3. **Về mặt hiệu năng:** MediatR hoạt động in-memory, độ trễ phát sinh chỉ tính bằng micro-giây ($\mu s$), hoàn toàn không đáng kể so với thời gian I/O truy vấn CSDL (mili-giây), nhưng lại đem lại lợi ích kiến trúc cực kỳ to lớn."*

---

#### ❓ Câu 5: Domain Events là gì và em đã áp dụng nó ở những nghiệp vụ nào?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, **Domain Event** là cơ chế phát tín hiệu khi có một sự kiện nghiệp vụ quan trọng vừa diễn ra trong Domain Layer. Nó giúp phân tách (decouple) logic cốt lõi với các hành động phụ trợ.  
> Trong hệ thống của em:  
> - Khi một Task được giao: Domain kích hoạt `TaskAssignedDomainEvent`. Handler của sự kiện này sẽ tự động: 1. Ghi vết vào `TaskHistory`, 2. Gửi thông báo đẩy qua SignalR cho người được giao, 3. Gửi email thông báo nếu người đó đang offline.  
> - Khi Dự án hoàn thành: Kích hoạt `ProjectCompletedDomainEvent` để lưu trữ dữ liệu và thông báo cho Trưởng phòng ban. Nhờ Domain Event, mã nguồn của Entity `Project` không bị dính líu đến logic gửi thông báo hay SignalR."*

---

#### ❓ Câu 6: Outbox Pattern hoạt động như thế nào và tại sao em lại cần nó?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, **Outbox Pattern** giải quyết bài toán tính nhất quán dữ liệu (Dual-Write Problem). Khi lưu dữ liệu nghiệp vụ vào Database đồng thời gửi thông báo qua SignalR/Email, nếu server gặp sự cố giữa chừng, CSDL đã lưu nhưng thông báo bị mất.  
> Để khắc phục, hệ thống lưu Domain Event vào bảng `OutboxMessages` ngay trong cùng một Transaction với dữ liệu chính. Sau đó, một Background Service sẽ quét bảng Outbox để gửi tin nhắn/thông báo sang SignalR và đánh dấu `ProcessedOnUtc`. Cơ chế này đảm bảo thông báo luôn được gửi ít nhất một lần (At-least-once delivery) mà không bao giờ bị rớt."*

---

### CHỦ ĐỀ II: BẢO MẬT & CƠ CHẾ XÁC THỰC (SECURITY & AUTHENTICATION)

#### ❓ Câu 7: Cơ chế JWT và Refresh Token luân phiên (Sliding Expiration) hoạt động ra sao?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô:  
> - **Access Token:** Mang thông tin định danh (UserId, Email, Roles) được ký số bằng thuật toán HMAC-SHA256 với Secret Key bí mật trên Server. Thời gian sống ngắn (15 - 30 phút) để giảm thiểu rủi ro nếu bị lộ.  
> - **Refresh Token:** Lưu an toàn trong Database bảng `RefreshTokens`, thời hạn dài hơn (7 ngày).  
> - **Cơ chế Sliding Expiration:** Khi Access Token hết hạn, Frontend ngầm gửi Refresh Token lên API `/refresh-token` (Silent Refresh). Backend kiểm tra nếu token còn hiệu lực sẽ cấp một cặp Access Token + Refresh Token mới và thu hồi token cũ (Token Rotation). Nhờ đó, người dùng không bị văng ra đăng nhập lại khi đang làm việc liên tục."*

---

#### ❓ Câu 8: Nếu Access Token bị kẻ xấu đánh cắp thì sao? Hệ thống thu hồi (Revoke) token thế nào khi người dùng bấm Đăng xuất?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, đây là nhược điểm kinh điển của JWT không trạng thái (stateless). Em đã giải quyết bài toán này bằng phân hệ **Session Management (`UserSessions`)**:  
> 1. Mỗi khi đăng nhập, hệ thống cấp một mã định danh phiên (`SessionId`) gắn kèm vào Claim của Access Token và ghi nhận vào bảng `UserSessions`.  
> 2. Khi người dùng bấm **Đăng xuất**, hoặc bấm **Đăng xuất thiết bị này từ xa**, hệ thống đánh dấu cờ `IsRevoked = true` cho phiên đó.  
> 3. Trong Middleware của Backend, mỗi Request nhạy cảm sẽ đối chiếu SessionId. Nếu session đã bị thu hồi, request lập tức bị từ chối với mã lỗi 401 Unauthorized dù Access Token trên lý thuyết vẫn còn hạn thời gian."*

---

#### ❓ Câu 9: Mật khẩu người dùng được lưu trữ như thế nào? Có Salt không? Tại sao không dùng MD5 hay SHA256?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, hệ thống tuyệt đối không bao giờ lưu mật khẩu dạng văn bản rõ (plaintext) và cũng không dùng MD5 hay SHA256 vì các thuật toán này có tốc độ tính toán quá nhanh, rất dễ bị bẻ khóa bằng bảng băm tính sẵn (Rainbow Table) hoặc tấn công brute-force bằng GPU.  
> Em sử dụng **BCrypt Password Hashing**:  
> - BCrypt là hàm băm chậm (Slow Hash Function), tự động sinh chuỗi Salt ngẫu nhiên gắn vào đầu mật khẩu băm. Dù hai người dùng đặt cùng một mật khẩu, chuỗi băm lưu trong CSDL vẫn hoàn toàn khác nhau.  
> - BCrypt có tham số Work Factor (Cost Factor), cho phép tăng độ khó tính toán theo thời gian để chống lại sự phát triển của phần cứng bẻ khóa."*

---

#### ❓ Câu 10: Hệ thống phòng chống các lỗ hổng bảo mật phổ biến như SQL Injection, XSS, CSRF, IDOR ra sao?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, hệ thống áp dụng chiến lược phòng thủ chiều sâu:  
> - **Chống SQL Injection:** 100% câu truy vấn qua EF Core đều được tham số hóa (Parameterized Queries). Ngay cả các câu Dynamic SQL do AI sinh ra cũng sử dụng `NpgsqlParameter` chứ không cộng chuỗi tự do.  
> - **Chống XSS (Cross-Site Scripting):** Frontend sử dụng React 19 tự động escape mọi ký tự HTML trong biến JSX. Ngoài ra, các nội dung Markdown trước khi render đều qua bộ lọc DOMPurify.  
> - **Chống CSRF:** API là Stateless JWT, không tự động gửi Cookie xác thực khi gọi chéo domain (CORS Whitelist nghiêm ngặt).  
> - **Chống IDOR (Insecure Direct Object Reference):** Không chỉ kiểm tra xem TaskId hay ProjectId có tồn tại hay không, mà trong Handler luôn kiểm tra xem người dùng hiện tại (`CurrentUser.UserId`) có quyền hạn hoặc có thuộc dự án chứa Task đó hay không."*

---

### CHỦ ĐỀ III: TRÍ TUỆ NHÂN TẠO (AI), RAG & PGVECTOR

#### ❓ Câu 11: Trợ lý AI trong hệ thống hoạt động như thế nào? Làm sao đảm bảo nhân viên không hỏi AI để xem trộm lương hay thông tin dự án mật khác?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, hệ thống của em sử dụng kiến trúc **RAG Lai (Hybrid Retrieval-Augmented Generation)** và tuân thủ nguyên tắc bảo mật **Zero-Trust**:  
> - **Tuyệt đối không để AI tự quyết định quyền:** Khi người dùng gửi câu hỏi, AI chỉ đóng vai trò phân tích ý định (Query Planner).  
> - **Backend cưỡng chế phạm vi dữ liệu (AIDataScope):** Backend sẽ xác định tài khoản người hỏi là ai, thuộc phòng ban nào, tham gia dự án nào. Sau đó, bộ sinh SQL động (`AIDynamicSqlGenerator`) tự động gắn thêm điều kiện lọc `WHERE ProjectId IN (@AllowedProjects)`.  
> - Nếu nhân viên cố tình hỏi về một dự án mật mà họ không tham gia, câu truy vấn CSDL trả về 0 kết quả $\rightarrow$ AI sẽ phản hồi lịch sự là không tìm thấy dữ liệu trong phạm vi quyền hạn.  
> - Ngoài ra, trong Schema cung cấp cho AI, các cột nhạy cảm như Mật khẩu, CCCD đã bị ẩn hoàn toàn (Field Masking)."*

---

#### ❓ Câu 12: RAG (Retrieval-Augmented Generation) là gì? Nó khác gì so với việc gửi thẳng câu hỏi cho Chatbot thông thường?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô:  
> - **Chatbot thông thường:** Chỉ trả lời dựa trên dữ liệu đã được huấn luyện từ trước (kiến thức chung trên Internet), không biết gì về dữ liệu nội bộ của công ty và rất dễ bị 'ảo giác' (Hallucination - tự bịa số liệu).  
> - **Kiến trúc RAG:** Khi người dùng đặt câu hỏi, hệ thống thực hiện 3 bước:  
>   1. **Retrieve (Truy xuất):** Tìm kiếm các dữ kiện chính xác từ CSDL doanh nghiệp (bảng quan hệ SQL và Vector ngữ nghĩa pgvector).  
>   2. **Augment (Bổ sung):** Nhồi các dữ liệu thực tế này vào thẻ `<context>...</context>` của System Prompt.  
>   3. **Generate (Sinh câu trả lời):** Yêu cầu mô hình AI tổng hợp câu trả lời dựa trên đúng dữ liệu đã cung cấp. Nhờ vậy, câu trả lời vừa đúng thời gian thực, vừa triệt tiêu hoàn toàn hiện tượng bịa đặt số liệu."*

---

#### ❓ Câu 13: Embedding là gì? Em chuyển đổi văn bản sang vector và tìm kiếm trên PostgreSQL bằng cách nào?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô:  
> - **Embedding:** Là quá trình biến đổi một đoạn văn bản tự nhiên thành một mảng số thực nhiều chiều (Vector). Các đoạn văn bản có nghĩa gần giống nhau sẽ có khoảng cách vector gần nhau trong không gian vector.  
> - **Lưu trữ & Truy vấn:** Em sử dụng tiện ích mở rộng **`pgvector`** trực tiếp trong PostgreSQL:  
>   * Tạo bảng `AIKnowledgeChunks` với cột `embedding vector(768)`.  
>   * Đánh chỉ mục `HNSW` (Hierarchical Navigable Small World) hoặc `IVFFlat` để tăng tốc tìm kiếm.  
>   * Khi người dùng tìm kiếm tài liệu, câu hỏi được embed thành vector và so khớp bằng toán tử khoảng cách **Cosine Distance (`<=>`)** để lấy ra top 5 đoạn tài liệu phù hợp nhất."*

---

#### ❓ Câu 14: Tại sao em lại chọn mô hình `gemini-flash-lite-latest` mà không dùng Gemini Pro hay GPT-4?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, em chọn `gemini-flash-lite-latest` vì 3 lý do kỹ thuật mang tính thực tiễn cao:  
> 1. **Tốc độ phản hồi cực nhanh (Low Latency):** Thời gian sinh Query Plan chỉ mất dưới 1 giây, giúp trải nghiệm chat của người dùng diễn ra tức thì, không phải chờ đợi 5-10 giây như các mô hình Pro nặng nề.  
> 2. **Độ ổn định cao:** Trong quá trình thử nghiệm năm 2026, các mô hình Flash-Lite duy trì tỉ lệ sẵn sàng 99.9%, trong khi các mô hình Pro thường xuyên gặp quá tải (HTTP 503).  
> 3. **Tối ưu chi phí:** Chi phí gọi API của Flash-Lite chỉ bằng một phần nhỏ so với mô hình lớn, rất phù hợp với bài toán của doanh nghiệp khi cần xử lý hàng ngàn lượt hỏi đáp mỗi ngày."*

---

### CHỦ ĐỀ IV: CƠ SỞ DỮ LIỆU & TỐI ƯU HIỆU NĂNG (DATABASE & TUNING)

#### ❓ Câu 15: Em đã tối ưu hóa hiệu năng Cơ sở dữ liệu (Database Tuning) như thế nào?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, em đã thực hiện tối ưu CSDL ở nhiều tầng:  
> 1. **Đánh chỉ mục (Indexing):** Thiết lập Index trên toàn bộ các khóa ngoại (`ProjectId`, `DepartmentId`, `AssigneeId`), các cột hay lọc (`Status`, `DueDate`, `IsActive`) và các chỉ mục kết hợp (Composite Index) như `(TaskId, EmployeeId)` để tìm kiếm nhanh và chống phân công trùng lặp.  
> 2. **Tối ưu hóa EF Core:** Mọi câu lệnh Query chỉ để hiển thị đều dùng `.AsNoTracking()` để tránh overhead theo dõi thay đổi (Change Tracker) của EF Core.  
> 3. **Chống lỗi N+1 Query:** Luôn sử dụng `.Include()` hoặc phép chiếu trực tiếp `.Select()` ra DTO phẳng để gom truy vấn thành một lệnh SQL duy nhất.  
> 4. **Phân trang (Pagination):** Mọi API danh sách (Logs, Tasks, Audit) đều ép buộc phân trang bằng `Skip()` và `Take()`, không bao giờ load toàn bộ hàng chục ngàn dòng lên RAM."*

---

#### ❓ Câu 16: Cơ chế Xử lý Xung đột Đồng thời (Optimistic Concurrency Control) hoạt động thế nào?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, hệ thống xử lý bài toán này ở cả 2 tầng:  
> 1. **Tầng Giao diện Thời gian thực (SignalR):** Ngay khi người thứ nhất cập nhật task, sự kiện lập tức được broadcast qua SignalR tới toàn bộ người dùng đang mở cùng dự án, giúp màn hình của người thứ hai tự động cập nhật mà không cần tải lại.  
> 2. **Tầng Cơ sở dữ liệu (Optimistic Concurrency Control):** Hệ thống sử dụng cơ chế kiểm soát tương tranh lạc quan dựa trên cột phiên bản `xmin` của PostgreSQL. Nếu hai thao tác ghi xảy ra đồng thời, người gửi sau sẽ nhận được cảnh báo xung đột (DbUpdateConcurrencyException) để tải lại dữ liệu mới nhất, tránh tình trạng ghi đè mất dữ liệu (Lost Update)."*

---

#### ❓ Câu 17: Soft Delete vs Hard Delete: Tại sao hệ thống dùng `IsDeleted` và `IsActive` mà không xóa hẳn khỏi CSDL?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, trong các hệ thống doanh nghiệp cấp cao, **Hard Delete (Xóa vật lý)** là điều tối kỵ vì:  
> 1. **Bảo toàn dữ liệu lịch sử:** Nếu xóa cứng một Dự án hoặc Nhân viên, toàn bộ Task, bình luận, nhật ký phân công liên quan sẽ bị lỗi khóa ngoại hoặc biến thành dữ liệu mồ côi (Orphan Records).  
> 2. **Tuân thủ Kiểm toán (Audit Compliance):** Khi có tranh chấp hoặc sự cố, doanh nghiệp bắt buộc phải có log để kiểm tra ai đã làm gì.  
> - Em sử dụng **Soft Delete (`IsDeleted`)** và **Trạng thái hoạt động (`IsActive`)**: Bản ghi chỉ bị đánh dấu cờ và ẩn khỏi màn hình nghiệp vụ thông thường thông qua EF Core Global Query Filters (`builder.HasQueryFilter(x => !x.IsDeleted)`). Dữ liệu lịch sử và báo cáo thống kê quá khứ vẫn được bảo toàn trọn vẹn."*

---

#### ❓ Câu 18: Tại sao em lại chọn PostgreSQL thay vì Microsoft SQL Server hay MySQL?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, PostgreSQL là sự lựa chọn tối ưu nhất cho dự án này vì:  
> 1. **Hỗ trợ Hệ sinh thái AI bản địa (pgvector):** PostgreSQL cho phép cài đặt extension pgvector để lưu trữ và tìm kiếm vector trực tiếp trong CSDL mà không cần cài thêm một CSDL phụ.  
> 2. **Kiểu dữ liệu UUID chuẩn và hiệu năng cao:** Hệ thống sử dụng Guid (UUID v4) làm khóa chính xuyên suốt để thuận tiện cho việc phân tán dữ liệu, PostgreSQL hỗ trợ kiểu `uuid` tự nhiên rất nhẹ và nhanh.  
> 3. **Cơ chế Concurrency Control tích hợp sẵn:** PostgreSQL có sẵn cột ẩn hệ thống `xmin` để làm Row Versioning phục vụ Optimistic Concurrency mà không cần tạo thêm cột thủ công.  
> 4. **Mã nguồn mở và Miễn phí:** Tiết kiệm chi phí bản quyền khổng lồ so với MS SQL Server khi doanh nghiệp triển khai thực tế."*

---

### CHỦ ĐỀ V: THỜI GIAN THỰC (SIGNALR) & GIAO DIỆN FRONTEND (REACT 19)

#### ❓ Câu 19: SignalR hoạt động theo cơ chế nào? Nếu người dùng mất mạng rồi kết nối lại thì xử lý ra sao?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô:  
> - **Cơ chế truyền tải:** SignalR ưu tiên sử dụng giao thức **WebSockets** (kết nối hai chiều full-duplex, độ trễ cực thấp). Nếu môi trường mạng hoặc proxy chặn WebSockets, SignalR sẽ tự động hạ cấp (fallback) xuống Server-Sent Events (SSE) hoặc Long Polling.  
> - **Quản lý kết nối:** Hệ thống có `ChatConnectionTracker` để ánh xạ danh sách `ConnectionId` theo từng `UserId`.  
> - **Xử lý mất kết nối:** Phía Frontend cấu hình `.withAutomaticReconnect()`. Khi mạng chập chờn, client sẽ tự động thử kết nối lại với khoảng thời gian dãn cách (0s, 2s, 10s, 30s). Sau khi kết nối lại thành công, client sẽ phát sự kiện đồng bộ lại các tin nhắn bị bỏ lỡ trong khoảng thời gian offline."*

---

#### ❓ Câu 20: Em quản lý State ở Frontend React ra sao? Khi nào dùng Redux Toolkit, khi nào dùng React Hooks thông thường?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, em phân chia State theo đúng phạm vi hoạt động:  
> 1. **Global State (Dùng Redux Toolkit):** Dành cho dữ liệu dùng chung toàn ứng dụng, cần chia sẻ giữa nhiều component không cùng cha con, ví dụ: Thông tin xác thực người dùng (`authSlice`), trạng thái thu phóng Sidebar giao diện (`sidebarShow`), danh sách thông báo chưa đọc.  
> 2. **Server Cache State:** Dữ liệu tải từ API về (danh sách dự án, danh sách phòng ban) được quản lý qua Custom Hooks với trạng thái `loading`, `error`, `data`.  
> 3. **Local Component State (Dùng `useState`, `useReducer`):** Dành cho dữ liệu nội bộ của một màn hình, ví dụ: Giá trị ô nhập liệu Form, trạng thái đóng/mở Modal, tab câu hỏi gợi ý đang chọn trong widget Chat AI."*

---

#### ❓ Câu 21: Kiểm soát Giới hạn WIP Limit trên bảng Kanban được thực hiện như thế nào?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, **WIP Limit (Work In Progress Limit)** là nguyên lý cốt lõi của phương pháp luận Kanban để ngăn chặn tình trạng thắt cổ chai.  
> - Mỗi cột Kanban có một thuộc tính `MaxTasks` (WIP Limit).  
> - **Ở Frontend:** Khi người dùng bắt đầu kéo một thẻ công việc sang cột mới, hệ thống đếm số lượng task hiện có trong cột đích. Nếu số lượng đã đạt hoặc vượt quá giới hạn, thẻ Kanban hiển thị cảnh báo viền đỏ hoặc vô hiệu hóa vùng thả thẻ.  
> - **Ở Backend:** Trong Command Handler di chuyển task (`MoveTaskCommandHandle`), hệ thống kiểm tra lại điều kiện WIP Limit một lần nữa để đảm bảo tính toàn vẹn dữ liệu, trả về lỗi nghiệp vụ nếu vi phạm."*

---

#### ❓ Câu 22: Khi deploy Frontend lên môi trường thực tế, em làm thế nào để không bị dính cứng (hardcode) địa chỉ `localhost:5000`?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, toàn bộ các lời gọi API ở Frontend đã được trừu tượng hóa qua file cấu hình tập trung [`axiosClient.ts`](file:///D:/FeManagement/src/api/axiosClient.ts).  
> - Địa chỉ gốc của API được đọc từ biến môi trường của Vite: `import.meta.env.VITE_API_BASE_URL`.  
> - Khi phát triển ở máy cá nhân (Development), hệ thống dùng file `.env.development` trỏ về `http://localhost:5000/api/v1`.  
> - Khi deploy thực tế lên máy chủ (Production), chỉ cần khai báo file `.env.production` trỏ về domain thật (ví dụ `https://api.mydomain.com/api/v1`). Khi chạy lệnh `npm run build`, Vite tự động nạp cấu hình production mà không cần phải sửa bất kỳ dòng code nào trong dự án."*

---

### CHỦ ĐỀ VI: KINH NGHIỆM THỰC TẾ & KHÓ KHĂN DỰ ÁN

#### ❓ Câu 23: Khó khăn kỹ thuật lớn nhất em gặp phải trong suốt quá trình xây dựng hệ thống là gì và em đã vượt qua nó như thế nào?
> **Kịch bản trả lời:**  
> *(Đây là câu hỏi xuất sắc để thể hiện tư duy giải quyết vấn đề)*  
> *"Dạ thưa Thầy/Cô, khó khăn lớn nhất của em nằm ở **Phân hệ Trợ lý AI: Bài toán cô lập phân quyền và kiểm soát ảo giác (Hallucination)**.  
> Ban đầu, khi thử nghiệm để LLM tự do sinh câu trả lời hoặc tự viết SQL, AI thường xuyên bị ảo giác: tự bịa ra dự án không có thật, hoặc nguy hiểm hơn là nhân viên thử việc có thể hỏi AI để xem dữ liệu dự án của phòng ban khác.  
> **Cách em giải quyết:**  
> 1. Em xây dựng kiến trúc **Zero-Trust AIDataScopeResolver**: Cưỡng chế Backend phải xác định phạm vi quyền của tài khoản trước.  
> 2. Chuyển đổi sang mô hình **Query Planner**: AI chỉ đóng vai trò phân tích xem người dùng muốn gì (Route: SQL hay Vector) và trích xuất tham số, còn việc sinh câu lệnh SQL và tiêm điều kiện bảo mật `WHERE ProjectId IN (@AllowedProjects)` do Backend kiểm soát 100%.  
> 3. Tự động nhận diện ngữ cảnh cá nhân để lọc chính xác `AssigneeId` trong bảng `TaskAssignments`.  
> Nhờ giải pháp này, hệ thống vừa phản hồi thông minh, vừa bảo mật dữ liệu doanh nghiệp an toàn tuyệt đối."*

---

#### ❓ Câu 24: Nếu có thêm thời gian để phát triển phiên bản tiếp theo, em sẽ nâng cấp những tính năng gì?
> **Kịch bản trả lời:**  
> *"Dạ thưa Thầy/Cô, nếu tiếp tục phát triển sản phẩm lên quy mô thương mại lớn, em sẽ bổ sung 3 hướng nâng cấp:  
> 1. **Biểu đồ Gantt (Gantt Chart & Task Dependencies):** Bổ sung mối quan hệ phụ thuộc giữa các công việc (Finish-to-Start) để tính toán đường găng (Critical Path) cho dự án.  
> 2. **Chấm công & Quản lý Chi phí (Timesheet & Budget Tracking):** Cho phép nhân viên log thời gian thực tế (Logged Hours) trên từng task để tính toán chi phí lương và so sánh với ngân sách dự toán của dự án.  
> 3. **Tích hợp thông báo qua Telegram / Zalo ZNS / Mobile Push:** Mở rộng Notification Engine sang các kênh thông báo di động bên ngoài."*

---

## 7. KẾT LUẬN

Hệ thống **EnterpriseTaskManagement** là một sản phẩm hoàn thiện, kết hợp giữa tính ứng dụng thực tiễn cao của một phần mềm quản trị doanh nghiệp hiện đại với các chuẩn mực kỹ thuật phần mềm tiên tiến nhất hiện nay (.NET 8, Clean Architecture, DDD, CQRS, React 19, SignalR, pgvector và Generative AI).

Tài liệu này là nền tảng vững chắc giúp bạn nắm trọn vẹn kiến trúc, tính năng và tự tin đạt điểm xuất sắc trong buổi bảo vệ đồ án!


