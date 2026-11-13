# Kế Hoạch Kiến Trúc & Giải Pháp Nâng Cấp Hệ Thống Chuẩn Production (Enterprise Improvement Plan)

> **Vai trò thực hiện:** Senior Full-Stack / System Architect  
> **Phạm vi hệ thống:** Backend `.NET 8 Clean Architecture + CQRS` (`D:/EnterpriseTaskManagement`) & Frontend `React 19 + CoreUI + SignalR` (`D:/FeManagement`)  
> **Trạng thái tài liệu:** **Đã hoàn thành triển khai trọn vẹn Giai đoạn Chính (Mục 1 $\rightarrow$ Mục 6) trên cả Backend & Frontend** *(Mục 7 để giai đoạn sau theo kế hoạch)*

---

## Tổng Quan Lộ Trình Ưu Tiên

Theo đúng định hướng của bạn, toàn bộ 7 hạng mục được chia thành **2 Giai đoạn lớn**:
- **Giai đoạn Thực thi Chính (Mục 1 $\rightarrow$ Mục 6):** Xử lý dứt điểm lỗi kiến trúc ngầm, chuẩn hóa nghiệp vụ Email, cấu hình hạ tầng thực tế cho Website có Domain thật, gia cố bảo mật chống tấn công và nâng cấp trải nghiệm **Realtime cộng tác trực tiếp trên Project / Kanban**.
- **Giai đoạn Khóa chất lượng (Mục 7 — Làm sau khi hoàn tất 1 $\rightarrow$ 6):** Xây dựng `/health` giám sát server sống/chết và bộ Test tự động bảo vệ nghiệp vụ trước khi vận hành dài hạn.

---

## MỤC 1: Hoàn Thiện Triệt Để Outbox Pattern & Domain Events Pipeline

### 1.1. Chẩn đoán chính xác lỗi ngầm hiện tại trong source code
Qua kiểm tra trực tiếp từng dòng code trong [`ApplicationDbContext.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs#L145-L203), [`NotificationService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs#L106-L245) và [`OutboxProcessorService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/BackgroundServices/OutboxProcessorService.cs#L76-L137), hệ thống đang tồn tại **3 lỗ hổng kỹ thuật nghiêm trọng**:

1. **Lỗi đệ quy `SaveChangesAsync()` lồng nhau & bắn SignalR trước khi Transaction hoàn tất:**
   - Trong [`ApplicationDbContext.SaveChangesAsync()`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs#L179-L193), vòng lặp `await _mediator.Publish(domainEvent)` (dòng 181) đang chạy **TRƯỚC KHI** `entity.Entity.ClearDomainEvents()` (dòng 186) và **TRƯỚC KHI** `base.SaveChangesAsync()` (dòng 193).
   - Trong khi đó, các handler như [`TaskAssignedEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignEvent/TaskAssignedEventHandler.cs) và [`ProjectNotificationEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Projects/ProjectNotificationEventHandler.cs) lại gọi thẳng [`NotificationService.SendToUsersAsync()`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Services/NotificationService.cs#L206), mà ở dòng 206 hàm này lại gọi tiếp **`await _unitOfWork.SaveChangesAsync()`**!
   - **Hậu quả:** Khi `SaveChangesAsync()` lần 2 được gọi lồng bên trong lần 1, danh sách `DomainEvents` trên Entity gốc **vẫn chưa bị xóa** (`ClearDomainEvents` nằm ở dòng 186 chưa kịp chạy tới!) $\rightarrow$ sự kiện bị **Publish lặp lại gây đệ quy vô hạn (`StackOverflowException`) hoặc nhân bản thông báo**. Chưa kể dòng 238 bắn SignalR ngay cả khi lệnh lưu DB bên ngoài có thể gặp lỗi và rollback.

2. **Lỗi xung đột đa luồng (`Thread-Safety`) trên `DbContext` trong `OutboxProcessorService`:**
   - Trong [`OutboxProcessorService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/BackgroundServices/OutboxProcessorService.cs#L79-L128), dịch vụ tạo **1 `scope` duy nhất**, rồi dùng `Parallel.ForEachAsync` chạy **8 luồng song song** (`WorkerCount = 8`) cùng sử dụng `publisher` thuộc `scope` đó.
   - Trong EF Core, `ApplicationDbContext` **không an toàn đa luồng (not thread-safe)**. Nếu 2 message trong cùng 1 lô cùng truy cập DB qua `publisher`, hệ thống sẽ văng lỗi `InvalidOperationException: A second operation was started on this context instance before a previous operation completed`.

3. **Rủi ro gãy kiểu dữ liệu do `AssemblyQualifiedName` trong [`OutboxMessage.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Outbox/OutboxMessage.cs#L103):**
   - `GetType().AssemblyQualifiedName` lưu cứng chuỗi `Version=1.0.0.0, Culture=neutral, PublicKeyToken=null`. Khi bạn nâng version bản build lên `1.0.1.0` lúc còn tin nhắn cũ trong hàng đợi, `Type.GetType(message.Type)` sẽ trả về `null` và làm kẹt message.

### 1.2. Giải pháp triển khai chuẩn Doanh nghiệp
- **Bước 1.1 — Sửa quy trình `SaveChangesAsync` trong [`ApplicationDbContext.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs):**
  - Thu thập `DomainEvents` và gọi **`ClearDomainEvents()` NGAY LẬP TỨC trước khi `Publish`** (dùng vòng lặp `while` phòng trường hợp Handler A sinh ra DomainEvent B).
  - Cờ chống đệ quy `_isDispatchingDomainEvents` hoặc tách bạch: trong `NotificationService`, thêm chế độ `StageNotificationAsync` (hoặc không tự gọi `_unitOfWork.SaveChangesAsync()` nếu đang nằm trong luồng DomainEvent) và **chỉ đẩy thông báo SignalR sau khi `await base.SaveChangesAsync()` đã commit xuống PostgreSQL thành công 100%**.
- **Bước 1.2 — Cách ly `IServiceScope` cho từng Worker trong [`OutboxProcessorService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/BackgroundServices/OutboxProcessorService.cs):**
  - Mỗi message bên trong `Parallel.ForEachAsync` sẽ mở `using var messageScope = _scopeFactory.CreateScope();` riêng cho `IPublisher` để 8 luồng chạy song song tuyệt đối an toàn, không bao giờ đụng độ `DbContext`.
- **Bước 1.3 — Chuẩn hóa lưu `Type` trong [`OutboxMessage.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Outbox/OutboxMessage.cs):**
  - Lưu ngắn gọn `"{type.FullName}, {type.Assembly.GetName().Name}"` — bền vững qua mọi lần cập nhật phiên bản phần mềm.

---

## MỤC 2: Rà Soát Luồng Gửi Mật Khẩu Nhân Viên Về Gmail & Chuẩn Hóa Nghiệp Vụ Email

### 2.1. Xác nhận thực tế trong Codebase
Bạn nhớ **hoàn toàn chính xác**! Hệ thống **ĐÃ CÓ** luồng gửi mật khẩu tạm thời về Gmail cho nhân viên mới theo mô hình 2 bước rất bài bản:
1. Khi tạo nhân viên, `User.RaiseEmployeeCreated(...)` phát ra `EmployeeCreatedDomainEvent`.
2. [`EmployeeCreatedDomainEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Employee/EmployeeCreatedDomainEventHandler.cs) bắt sự kiện này và đóng gói thành [`EmployeeCreatedIntegrationEvent.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/IntergrationEvent/Employee/EmployeeCreatedIntegrationEvent.cs) lưu vào bảng `OutboxMessages` chung 1 Transaction với tạo User.
3. [`OutboxProcessorService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/BackgroundServices/OutboxProcessorService.cs) đọc bảng Outbox và gọi [`EmployeeCreatedIntegrationEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Employee/EmployeeCreatedIntegrationEventHandler.cs) để gửi email HTML chứa `Username` + `TemporaryPassword` về Gmail của nhân viên!

### 2.2. Tại sao nhìn vào code lại gây nhầm lẫn & các điểm chưa chuẩn nghiệp vụ cần sửa ngay?
Đúng như bạn nhận định (*"tên nó đang không đúng nghiệp vụ"*), hiện tại module Email đang mắc **4 vấn đề về đặt tên và cấu hình thực tế**:

| Vấn đề phát hiện | Vị trí trong source code | Hậu quả thực tế |
| :--- | :--- | :--- |
| **1. Tên hàm gửi mail bị đặt sai nghiệp vụ** | [`IEmailService`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Abstractions/Email/IEmailService.cs) & [`EmailService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Email/EmailService.cs#L24) | Hàm dùng chung cho **toàn hệ thống** lại đặt tên cứng là `SendRegistrationEmailAsync(...)`. Kể cả khi **Cấp tài khoản nhân viên**, **Quên mật khẩu OTP**, hay **Mời vào dự án** đều phải gọi `SendRegistrationEmailAsync`, và Log hệ thống lúc nào cũng in nhầm là `"Registration email sent successfully"`! |
| **2. Sai chính tả tên thư mục, tên Class & lệch Namespace** | Thư mục `Application/IntergrationEvent/` (thừa chữ `r`), `EmailRegistedIntergrationEvent.cs`, [`ForgotpasswordDomainEventHandle.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/User/Forgotpassword/ForgotpasswordDomainEventHandle.cs) | Dễ gây nhầm lẫn khi bảo trì, tìm kiếm file hoặc đọc log Type trong bảng `OutboxMessages`. |
| **3. Email cấp mật khẩu thiếu nút bấm mở trang Đăng nhập (`Login URL`)** | [`EmployeeCreatedIntegrationEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Employee/EmployeeCreatedIntegrationEventHandler.cs#L31-L50) | Nội dung mail chỉ viết chữ *"Vui lòng đăng nhập vào hệ thống..."* mà không có đường link/nút bấm dẫn thẳng tới `https://tenmiencongty.com/login` (lấy động từ cấu hình `AppUrls:FrontendBaseUrl`). |
| **4. Ép cứng `SecureSocketOptions.StartTls` khi gửi SMTP** | [`EmailService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Email/EmailService.cs#L51-L57) | Cổng `587` dùng `StartTls`, nhưng nhiều server mail doanh nghiệp hoặc cổng `465` của Gmail dùng `SslOnConnect`. Nếu lên server thật cấu hình cổng `465`, mail sẽ lỗi kết nối. |

### 2.3. Giải pháp chuẩn hóa Mục 2
1. Đổi chuẩn `IEmailService` sang phương thức tổng quát `SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)` (giữ alias nếu cần hoặc cập nhật toàn bộ các chỗ gọi sạch sẽ).
2. Chuẩn hóa tên thư mục/namespace sang `IntegrationEvents` (lưu ý giữ tương thích ngược với các bản ghi `OutboxMessages` cũ đã `Processed` hoặc map alias trong `OutboxProcessorService`).
3. Thiết kế lại **HTML Email Template chuẩn thương hiệu doanh nghiệp** cho:
   - **Email Cấp tài khoản Nhân viên mới** (`WelcomeEmployeeTemplate`): Hiển thị rõ Họ tên, Mã/Username, Mật khẩu tạm thời đóng khung nổi bật, cảnh báo đổi mật khẩu lần đầu và **Nút CTA "Đăng nhập hệ thống ngay"** trỏ thẳng về `AppUrls:FrontendBaseUrl + "/login"`.
   - **Email Khôi phục mật khẩu / OTP** & **Email Lời mời Dự án**.
4. Tự động chọn chuẩn mã hóa SMTP thông minh trong [`EmailService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Email/EmailService.cs): cổng `465` $\rightarrow$ `SslOnConnect`, cổng `587` $\rightarrow$ `StartTls`, tắt SSL $\rightarrow$ `None`.

---

## MỤC 3: Deploy Website Chính Thức Có Tên Miền (Domain) — Có Bắt Buộc Phải Dùng Redis Không?

### 3.1. Câu trả lời thẳng thắn từ góc độ Kỹ sư Hệ thống
> **KHÔNG BẮT BUỘC dùng Redis nếu bạn deploy Backend trên 1 Server / 1 VPS / 1 Container API duy nhất** — kể cả khi website đã chạy chính thức ngoài Internet với tên miền riêng (`https://yourdomain.com`) và chứng chỉ bảo mật HTTPS/SSL hoàn chỉnh!

Để bạn hiểu tường tận bản chất (không bị tốn chi phí thuê thêm Redis vô ích khi chưa cần), hãy nhìn sự khác biệt giữa **2 mô hình triển khai thực tế**:

```mermaid
flowchart TD
    subgraph CaseA["Mô hình 1: Single VPS / 1 Server (95% doanh nghiệp vừa & nhỏ)"]
        U1["Nhân viên A (Trình duyệt)"] -->|wss://api.tenmien.com/hubs/chat| NG1["Nginx + SSL Domain"]
        U2["Nhân viên B (Trình duyệt)"] -->|wss://api.tenmien.com/hubs/chat| NG1
        NG1 --> API1["1 Tiến trình Backend .NET 8 (RAM chung)"]
        API1 --> PG1[("PostgreSQL DB")]
    end

    subgraph CaseB["Mô hình 2: Multi-Server Cluster (Chạy >= 2 máy chủ API song song)"]
        U3["Nhân viên A"] --> LB["Load Balancer (Cân bằng tải)"]
        U4["Nhân viên B"] --> LB
        LB --> API_S1["Backend Server #1 (RAM máy 1)"]
        LB --> API_S2["Backend Server #2 (RAM máy 2)"]
        API_S1 <-->|"BẮT BUỘC QUA REDIS"| REDIS[("Redis Backplane")]
        API_S2 <-->|"BẮT BUỘC QUA REDIS"| REDIS
    end
```

#### Tại sao Mô hình 1 (1 VPS + Domain chính thức) KHÔNG cần Redis?
- Bản thân **ASP.NET Core 8 + Kestrel + SignalR In-Memory** cực kỳ mạnh: chỉ riêng **1 VPS 2 vCPU – 4GB RAM** đã chịu được **5.000 – 10.000 kết nối WebSocket (Chat + Thông báo + Kanban) cùng lúc**.
- Khi cả công ty bạn truy cập vào `https://tenmien.com`, mọi kết nối đều đi qua Nginx vào **cùng 1 tiến trình Backend `.NET 8`**. Vì nằm chung trên 1 bộ nhớ RAM nên Người A nhắn tin, bật trạng thái Online xanh hay kéo thẻ Kanban thì Người B nhận được **ngay lập tức (độ trễ < 5ms)** mà không cần Redis làm trung gian!
- **Nhược điểm duy nhất nếu chỉ lưu trên RAM ở 1 Server là gì?**
  - Hiện tại biến `LastSeenAt` (*"Hoạt động 15 phút trước"*) đang lưu tạm trong RAM của [`ChatConnectionTracker.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatConnectionTracker.cs). Nếu bạn cập nhật code mới và khởi động lại (restart) Backend trên VPS, RAM bị làm mới nên các tài khoản đang offline sẽ tạm quên mốc *"Hoạt động X phút trước"* cũ.
  - **Cách xử lý siêu gọn mà không cần Redis:** Thêm đúng 1 cột `LastSeenAt (timestamptz, nullable)` vào bảng `Users` trong PostgreSQL! Mỗi khi User kết nối / ngắt kết nối cuối cùng trên [`ChatHub.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatHub.cs), hệ thống cập nhật cột `LastSeenAt` xuống DB $\rightarrow$ **Dù bạn restart VPS 100 lần thì trạng thái "Hoạt động X phút trước" vẫn chính xác tuyệt đối!**

#### Khi nào bạn MỚI CẦN bật Redis?
- Chỉ khi hệ thống của bạn mở rộng lên quy mô hàng chục nghìn nhân sự, phải thuê **2 hoặc 3 máy chủ Backend chạy song song đằng sau Load Balancer** (Mô hình 2 ở hình trên). Khi đó Nhân viên A nối vào Máy 1, Nhân viên B nối vào Máy 2 $\rightarrow$ phải có **Redis Backplane** để Máy 1 báo tin sang Máy 2.

### 3.2. Giải pháp tối ưu nhất chúng ta sẽ làm cho bạn
1. **Lưu bền vững `LastSeenAt` vào bảng `Users` trong PostgreSQL** (kết hợp RAM cache trong `ChatConnectionTracker` để không phải query DB liên tục, chỉ ghi DB lúc online đầu tiên và lúc offline cuối cùng).
2. **Thiết kế công tắc cấu hình `Redis:Enabled` (Mặc định = `false`):**
   - Lúc bạn đưa web lên VPS chính thức có domain: cứ để `Redis:Enabled = false` $\rightarrow$ chạy thẳng, nhẹ máy, tiết kiệm tiền thuê server, không cần cài thêm dịch vụ phụ.
   - Code đăng ký SignalR trong [`Program.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs#L293) sẽ viết sẵn nhánh `if (redisEnabled) signalRBuilder.AddStackExchangeRedis(redisConnString)`. Sau này nếu công ty mở rộng lên nhiều server, bạn chỉ việc bật biến cấu hình thành `true` mà **không phải sửa lại code**!
3. **Bổ sung sẵn file mẫu cấu hình `Nginx` chuẩn cho Domain + WebSocket (`/hubs/chat`)**: Vì khi lên domain thật dùng HTTPS (`wss://`), Nginx bắt buộc phải có header `Upgrade $http_upgrade` và `Connection "upgrade"`, nếu thiếu dòng này trên VPS thì WebSocket sẽ bị rớt. Tôi sẽ đính kèm hướng dẫn cấu hình Nginx này cho bạn luôn!

---

## MỤC 4: Nên Tạo File `.env` Hay Cấu Hình Environment Trên Server Thật?

Đây là câu hỏi cực kỳ thực tế mà rất nhiều lập trình viên hay bối rối khi chuyển từ máy Local lên Server thật. Câu trả lời chuẩn xác nhất phụ thuộc vào **nơi chạy code (Local vs Server)** và **cách bạn đóng gói lên Server (Docker vs Chạy trực tiếp)**:

### 4.1. Nguyên tắc Vàng bắt buộc áp dụng trước tiên
1. **Trong file [`appsettings.json`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.json) (file được đẩy lên GitHub/GitLab):**
   - **TUYỆT ĐỐI XÓA BỎ** mật khẩu thật (Connection String thật, JWT `SecretKey` thật, `EmailSettings:Password` Gmail App Password, `Cloudinary:ApiSecret`, `Gemini:ApiKey`).
   - Chỉ để lại khung cấu hình với giá trị rỗng `""` hoặc giá trị định danh không nhạy cảm (như `Port: 587`, `Issuer: "EnterpriseTaskManagement"`).
2. **Sửa cứng CORS trong [`Program.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs#L298-L303):**
   - Hiện tại dòng 299 đang fix chết `.WithOrigins("http://localhost:5173")`. Nếu để nguyên mang lên server có domain `https://tenmien.com`, trình duyệt người dùng thật sẽ bị chặn trắng trang vì lỗi CORS! Chúng ta sẽ sửa thành đọc mảng `Cors:AllowedOrigins` từ biến môi trường.

### 4.2. So sánh `.env` vs `Server Environment` — Bạn nên chọn cách nào?

| Môi trường / Cách Deploy | Phương pháp chuẩn khuyên dùng | Giải thích chi tiết |
| :--- | :--- | :--- |
| **1. Máy tính cá nhân (Local Dev)** | `appsettings.Development.json` *(đã chặn trong `.gitignore`)* hoặc `dotnet user-secrets` | Giúp bạn chạy `dotnet run` ở máy nhà tiện lợi mà không bao giờ sợ lỡ tay `git push` lộ mật khẩu Gmail / DB lên GitHub. |
| **2. Server thật chạy bằng `Docker Compose` trên VPS Ubuntu/Linux** *(Khuyên dùng nhất)* | **Dùng file `.env` đặt riêng trên VPS (ngoài Git) bơm vào `Environment` của Container** | Trên VPS, bạn tạo 1 file `/opt/etm/.env` (gõ lệnh khóa quyền `chmod 600 .env` để chỉ chủ server đọc được). `docker-compose.yml` sẽ đọc file `.env` này và nạp thành **Biến môi trường hệ điều hành (Environment Variables)** bên trong Container `.NET 8`. |
| **3. Server thật chạy trực tiếp trên Linux (`systemd`), Windows (`IIS`), hoặc Cloud (`Render`, `Railway`, `Azure`, `AWS`)** | **Cấu hình trực tiếp trong `Environment` của Server / Cloud Panel (KHÔNG dùng file `.env`)** | Bản thân `.NET 8` **không tự đọc file `.env`** như Node.js, nhưng `.NET 8` lại **tự động đọc biến `Environment` của hệ điều hành** với độ ưu tiên cao nhất (ghi đè đè lên `appsettings.json`)! Hơn nữa, lưu trong IIS / Systemd / Cloud Secret Manager an toàn hơn để file text `.env` nằm chung thư mục web. |
| **4. Frontend React (`D:/FeManagement`)** | Dùng `.env.production` lúc `npm run build` | Chỉ chứa **URL công khai** như `VITE_API_BASE_URL=https://api.tenmien.com`. **Tuyệt đối không đặt bất kỳ Secret Key nào vào `.env` của Frontend**, vì khi build ra web tĩnh, mọi người dùng bấm F12 đều nhìn thấy biến `VITE_*`! |

### 4.3. Cách `.NET 8` tự động nhận Biến Môi Trường trên Server thật (Quy tắc 2 dấu gạch dưới `__`)
Trong ASP.NET Core, bạn không cần cài thêm thư viện đọc `.env` nào cả! Mọi cấu hình lồng nhau trong JSON đều tự động ánh xạ sang biến môi trường bằng dấu **`__` (2 gạch dưới)**:
- `ConnectionStrings:DefaultConnection` $\longrightarrow$ `ConnectionStrings__DefaultConnection="Host=...;Password=..."`
- `JwtOptions:SecretKey` $\longrightarrow$ `JwtOptions__SecretKey="Chuoi_Bi_Mat_Dai_It_Nhat_64_Ky_Tu..."`
- `EmailSettings:Password` $\longrightarrow$ `EmailSettings__Password="xxxx yyyy zzzz wwww"`
- `Cloudinary:ApiSecret` $\longrightarrow$ `Cloudinary__ApiSecret="..."`
- `Gemini:ApiKey` $\longrightarrow$ `Gemini__ApiKey="..."`
- `Cors:AllowedOrigins:0` $\longrightarrow$ `Cors__AllowedOrigins__0="https://tenmien.com"`
- `AppUrls:FrontendBaseUrl` $\longrightarrow$ `AppUrls__FrontendBaseUrl="https://tenmien.com"`

$\Rightarrow$ **Giải pháp triển khai trong Mục 4:** Tôi sẽ làm sạch `appsettings.json`, thêm kiểm tra báo lỗi rõ ràng lúc khởi động nếu thiếu biến quan trọng (`ValidateOnStart`), cấu hình động CORS + `AppUrls`, cập nhật `.gitignore` và tạo sẵn cho bạn file mẫu `.env.example` (kèm hướng dẫn nạp vào Docker / IIS / Linux Systemd) để khi lên server thật bạn chỉ việc điền thông số vào là chạy!

---

## MỤC 5: Giải Thích Dễ Hiểu Về Băm Mật Khẩu (`PBKDF2`) & Giới Hạn Tốc Độ Gọi API (`Rate Limiting`)

Bạn yên tâm, 2 khái niệm này nghe tên tiếng Anh có vẻ phức tạp nhưng bản chất đời thực lại **cực kỳ dễ hiểu**:

### 5.1. Số vòng băm mật khẩu (`PBKDF2 Iterations`: `10.000` vs `600.000`) là gì?
Hãy nhìn vào file [`PasswordHasher.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Authentication/PasswordHasher.cs#L9) hiện tại của bạn:
```csharp
private const int Iterations = 10000;
```
- **Cách hoạt động:** Khi nhân viên đặt mật khẩu là `"CongTy@2026"`, hệ thống không lưu chữ đó vào Database, mà bỏ vào một "cối xay" thuật toán `SHA-256` và cho xay lặp đi lặp lại **`10.000 vòng`** để ra một chuỗi ký tự ngẫu nhiên không thể dịch ngược.
- **Tại sao `10.000 vòng` hiện nay không còn đủ an toàn?**
  - Con số `10.000` là tiêu chuẩn của năm 2012. Ngày nay, một chiếc card màn hình chơi game mạnh (như NVIDIA RTX 4090) có thể chạy phép xay 10.000 vòng này với tốc độ **hơn 1.000.000 mật khẩu mỗi giây**!
  - Giả sử một ngày nào đó kẻ gian lấy trộm được bản sao lưu (backup) bảng `Users` trong Database. Chúng đem về máy chạy phần mềm dò tự động (Brute-force): mọi mật khẩu nhân viên dài 6–8 ký tự sẽ bị dò ra sạch chỉ trong vài phút đến vài giờ!
- **Điều kỳ diệu khi nâng từ `10.000` lên chuẩn OWASP mới (`310.000 – 600.000 vòng`):**
  - **Đối với nhân viên thật khi bấm nút Đăng nhập:** Máy chủ chỉ phải xay mật khẩu đúng **1 lần duy nhất**. Thời gian xay tăng từ `0.001 giây` lên khoảng **`0.03 – 0.05 giây` (30–50 phần nghìn giây)** — con người **không thể cảm nhận được bất kỳ độ trễ nào**!
  - **Đối với Hacker phải dò hàng tỷ mật khẩu:** Tốc độ dò của chúng lập tức bị làm chậm đi **gấp 30 đến 60 lần**, biến một cuộc dò mật khẩu từ vài giờ thành **vài tháng hoặc vài năm**, khiến hacker bỏ cuộc!
- **Tài khoản cũ trong Database có bị hỏng mật khẩu không? — KHÔNG HỀ!**
  - Code [`PasswordHasher.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Authentication/PasswordHasher.cs#L19-L29) của bạn đã lưu số vòng ngay ở đầu chuỗi hash: `"10000.Salt.Key"`.
  - Khi user cũ đăng nhập, hàm `Verify` tự đọc con số `10000` ở đầu chuỗi để kiểm tra $\rightarrow$ đăng nhập thành công bình thường! Ngay giây phút đó, chúng ta thêm hàm `NeedsRehash(hash)`: thấy user này vẫn đang ở mốc `10000` cũ thì tự động băm lại mật khẩu đó lên `600000.NewSalt.NewKey` và cập nhật vào DB trong âm thầm!

### 5.2. `Rate Limiting` (Giới hạn tần suất gọi API) là gì và tại sao Website có Domain thật bắt buộc phải có?
Khi còn chạy ở `localhost`, chỉ có một mình bạn bấm nút. Nhưng ngay ngày đầu tiên bạn gắn tên miền công khai lên Internet, hàng loạt công cụ bot tự động trên thế giới sẽ rà quét thấy trang web của bạn.

Nếu **KHÔNG** có `Rate Limiting` ("anh bảo vệ đếm lượt ở cửa"), 2 thảm họa rất dễ xảy ra:
1. **Dò mật khẩu trực tiếp trên API `/login`:** Bot bắn liên tục 5.000 lệnh đăng nhập mỗi phút vào tài khoản `admin` vừa để đoán mật khẩu, vừa làm CPU và PostgreSQL quá tải đơ cứng toàn website.
2. **Phá khóa sạch hạn mức Gmail công ty qua API `/forgot-password`:**
   - Tài khoản Gmail thông thường bị Google giới hạn **tối đa 500 email / 24 giờ**.
   - Nếu một kẻ xấu viết đoạn script 5 dòng bấm nút *"Quên mật khẩu"* 500 lần liên tiếp chỉ trong 15 giây $\rightarrow$ Backend của bạn sẽ ngoan ngoãn gửi đi 500 email $\rightarrow$ **Google lập tức khóa chức năng gửi mail của tài khoản Gmail hệ thống suốt 24 tiếng!** Hôm đó phòng Nhân sự tạo nhân viên mới sẽ không ai nhận được mật khẩu nữa!

**Giải pháp triển khai bằng `Microsoft.AspNetCore.RateLimiting` (tích hợp sẵn chính chủ trong `.NET 8`, siêu nhẹ):**
- **Nhóm nhạy cảm cao (`/api/auth/login`, `/api/auth/verify-otp`):** Tối đa **10 lần / 1 phút / 1 địa chỉ IP**. Ai cố tình spam lần thứ 11 sẽ nhận ngay mã `429 Too Many Requests` kèm thông báo tiếng Việt: *"Bạn đã thử quá nhiều lần. Vui lòng đợi 1 phút rồi thử lại."*
- **Nhóm gửi Email (`/api/auth/forgot-password`, `/api/auth/resend-otp`):** Tối đa **3 lần / 5 phút / 1 địa chỉ IP** $\rightarrow$ bảo vệ tuyệt đối hạn ngạch Gmail của bạn!
- **Nhóm API nghiệp vụ chung:** Tối đa **180 request / 1 phút / mỗi User** $\rightarrow$ người dùng thật bấm thoải mái không bao giờ chạm ngưỡng, nhưng chặn đứng mọi tool cào dữ liệu hoặc spam phá hoại.

---

## MỤC 6: Đồng Bộ Realtime Khi 2 Người Cùng Xem 1 Project / Kanban (Không Cần Refresh Trang) + Chống Ghi Đè Dữ Liệu

### 6.1. Giải đáp bài toán trải nghiệm thực tế
Câu hỏi của bạn rất đắt giá:
> *"2 người đang xem cùng 1 project, khi 1 người thay đổi thì người kia có thấy luôn dữ liệu mới render ra không hay vẫn phải F5 refresh lại trang?"*

- **Hiện trạng bây giờ:** Trong [`useKanban.ts`](file:///D:/FeManagement/src/views/kanban/hooks/useKanban.ts) và [`KanbanBoard.tsx`](file:///D:/FeManagement/src/views/kanban/KanbanBoard.tsx), dữ liệu chỉ được gọi qua REST API 1 lần lúc mở trang (`useEffect`). Nếu Nhân viên A kéo thẻ công việc từ cột *"Cần làm"* sang *"Hoàn thành"*, hoặc tạo Task mới, hoặc thêm bình luận $\rightarrow$ màn hình của Quản lý B đang mở cùng dự án đó **vẫn đứng im ở dữ liệu cũ** cho tới khi B tự bấm F5 tải lại trang!
- **Sau khi nâng cấp Mục 6:** **KHÔNG CẦN F5 NỮA!** Hệ thống sẽ hoạt động mượt mà đúng chuẩn **Jira / Trello / Linear**:
  1. Người A vừa thả chuột kéo thẻ sang cột mới / tạo thẻ / xóa thẻ / sửa tiêu đề, độ ưu tiên, người thực hiện, nhãn (label), checklist, comment... $\rightarrow$ **Màn hình của Người B tự động nhảy thẻ và cập nhật số liệu ngay tức khắc (dưới 100ms) mà không hề reload lại trang hay nháy trắng màn hình!**
  2. Thậm chí trên thanh tiêu đề bảng Kanban (`KanbanHeader`), Người A và Người B còn **nhìn thấy Avatar của những đồng nghiệp nào đang cùng mở bảng dự án này trực tuyến**!

### 6.2. Thiết kế Kiến trúc Cộng tác 2 Tầng (Realtime Sync + Concurrency Protection)

```mermaid
sequenceDiagram
    participant UserA as Nhân viên A (Trình duyệt)
    participant Hub as SignalR Hub (Phòng project:{id})
    participant API as Backend CQRS + PostgreSQL
    participant UserB as Quản lý B (Đang mở cùng Project)

    UserA->>Hub: Mở trang Kanban -> JoinProject(projectId)
    UserB->>Hub: Mở trang Kanban -> JoinProject(projectId)
    Hub-->>UserA: Cập nhật Avatar người đang cùng xem (A, B)
    Hub-->>UserB: Cập nhật Avatar người đang cùng xem (A, B)

    UserA->>API: Kéo thẻ Task #10 sang cột "Đang làm" (MoveTask API)
    API->>API: Kiểm tra quyền + Kiểm tra phiên bản xmin + Lưu DB
    API-->>UserA: 200 OK (Màn hình A đã cập nhật Optimistic UI)
    API->>Hub: Phát sự kiện ProjectRealtimeChanged(projectId, "TaskMoved", payload)
    Hub-->>UserB: Đẩy sự kiện tới mọi thành viên khác trong phòng project:{id}
    UserB->>UserB: Tự động di chuyển thẻ Task #10 sang cột "Đang làm" (Không F5!)
```

#### Tầng 1: Đồng bộ Giao diện Tức thì qua Phòng Dự Án SignalR (`project:{projectId}`)
1. **Trên Backend (`D:/EnterpriseTaskManagement`):**
   - Mở rộng Hub hiện tại (hoặc tách sạch thêm methods trên [`ChatHub.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatHub.cs) để FE tận dụng chung **1 kết nối WebSocket duy nhất**, tiết kiệm tài nguyên tối đa!):
     - `JoinProject(Guid projectId)`: Kiểm tra quyền thành viên dự án qua `IProjectAccessService` (ai không có quyền xem dự án tuyệt đối không được nghe lén room!), sau đó đưa connection vào group `project:{projectId}` và cập nhật danh sách người đang xem dự án (`ProjectViewersChanged`).
     - `LeaveProject(Guid projectId)`: Rời group khi người dùng chuyển sang trang khác.
   - Tạo `IProjectRealtimeNotifier` (`SignalRProjectRealtimeNotifier`) và gắn vào các Command thay đổi dữ liệu Dự án / Kanban / Task:
     - **Kanban & Task:** Tạo/Sửa/Xóa Board & Column, Tạo/Sửa/Xóa Task, Kéo thả chuyển cột/thứ tự (`MoveTask`), Gán/Gỡ người thực hiện (`Assign/Unassign`), Gắn/Gỡ Label.
     - **Chi tiết bên trong Task (`TaskDetailModal`):** Thêm/Sửa/Xóa Comment, Thêm/Tick Checklist, Upload/Xóa File đính kèm.
     - **Cấp Dự án (`Projects`):** Đổi trạng thái dự án, cập nhật thông tin dự án, thêm/bớt thành viên dự án.
   - Mỗi sự kiện gửi đi gói tin siêu nhẹ: `{ projectId, boardId, taskId, eventType, actorUserId, timestamp }`.

2. **Trên Frontend (`D:/FeManagement`):**
   - Xây dựng hook chuyên biệt `useProjectRealtime(projectId, options)` kết nối thẳng với SignalR:
     - Tự động `JoinProject(projectId)` khi vào trang Kanban/Project và `LeaveProject(projectId)` khi thoát trang (kể cả tự động Join lại nếu mạng Wifi chập chờn rồi có lại!).
     - **Xử lý thông minh chống giật lag (Smart Silent Sync):**
       - Bỏ qua sự kiện nếu `actorUserId === currentUser.id` (vì màn hình của người vừa bấm đã tự cập nhật tức thì bằng Optimistic UI rồi, tránh render 2 lần!).
       - Trong [`useKanban.ts`](file:///D:/FeManagement/src/views/kanban/hooks/useKanban.ts): bổ sung chế độ `silentReloadBoard()` (tải dữ liệu mới ngầm và ghép mượt vào state `board` mà **KHÔNG bật `setBoardLoading(true)`**, nên giao diện không bao giờ bị nháy vòng xoay loading!).
       - **Bảo vệ thao tác kéo thả đang dở tay:** Nếu Người B đang giữ chuột kéo một chiếc thẻ trên tay (`isDragging === true`) đúng lúc Người A sửa bảng, hệ thống sẽ đánh dấu `pendingSync = true` và đợi đúng khoảnh khắc Người B thả chuột ra mới cập nhật — đảm bảo thẻ trên tay Người B không bao giờ bị giật rớt!
       - Nếu Người B đang mở sẵn cửa sổ chi tiết `TaskDetailModal` của đúng chiếc thẻ mà Người A vừa bình luận hoặc tick checklist $\rightarrow$ bình luận và checklist mới cũng tự hiện ra luôn trong Modal!

#### Tầng 2: Chống Ghi Đè Âm Thầm (`Optimistic Concurrency Control` với `xmin` PostgreSQL)
Realtime giải quyết chuyện *nhìn thấy thay đổi ngay*, nhưng còn tình huống **2 người cùng bấm nút "Lưu" sửa mô tả của 1 Task trong cùng 1 tích tắc** thì sao?
- Kích hoạt `.UseXminAsConcurrencyToken()` (tính năng nguyên bản cực nhanh của PostgreSQL — không cần tạo cột rác) cho `TaskItem`, `KanbanColumn` và `Project`.
- Bắt ngoại lệ `DbUpdateConcurrencyException` trong [`GlobalExceptionFilter.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Filters/GlobalExceptionFilter.cs) trả về mã chuẩn **`409 Conflict`** với thông điệp rõ ràng: *"Dữ liệu vừa được một thành viên khác cập nhật. Hệ thống đã tải lại phiên bản mới nhất để tránh ghi đè."* $\rightarrow$ An toàn dữ liệu tuyệt đối 100%!

---

## MỤC 7: Giải Thích Về `/health` Check & Kiểm Thử Tự Động (Lộ Trình Làm Sau Khi Xong Mục 1 $\rightarrow$ 6)

Đúng như kế hoạch bạn đề xuất, mục này chúng ta **chưa làm ngay bây giờ**, mà để dành làm **Bước Chốt Hạ (Phase 7)** sau khi các mục từ 1 đến 6 đã chạy trơn tru. Dưới đây là giải thích rõ ràng để bạn nắm được giá trị thực sự của nó:

### 7.1. Endpoint `/health` (Khám sức khỏe tự động cho Server) là gì?
- Khi website đã chạy thật trên tên miền chính thức 24/7, đôi khi có những sự cố ngoài ý muốn xảy ra lúc nửa đêm (ví dụ: ổ cứng VPS bị đầy, dịch vụ PostgreSQL bị treo, hoặc khi bạn cập nhật phiên bản Backend mới lên server).
- Chúng ta gắn thêm 2 đường dẫn siêu nhẹ vào Backend:
  - `GET /health/live`: Kiểm tra tiến trình `.NET 8` còn thức hay đã treo.
  - `GET /health/ready`: Tự động thử kết nối vào PostgreSQL trong 2 giây xem Database còn phản hồi tốt không. Nếu tốt trả về `200 OK (Healthy)`, nếu DB sập trả về `503 Service Unavailable (Unhealthy)`.
- **Lợi ích thực tế cho bạn:**
  1. Khi deploy bằng Docker / Nginx, hệ thống chờ `/health/ready` báo `200 OK` rồi mới chuyển người dùng sang bản mới $\rightarrow$ **Cập nhật web không gây gián đoạn 1 giây nào (Zero-downtime)**.
  2. Bạn có thể gắn đường dẫn `https://api.tenmien.com/health/ready` vào công cụ miễn phí như **UptimeRobot**: hễ web hay DB chập chờn là điện thoại/email của bạn nhận được cảnh báo ngay lập tức!

### 7.2. Automated Testing (Kiểm thử tự động `xUnit`) là gì và sao nên viết sau cùng?
- Hiện tại mỗi khi sửa logic Phân quyền, Chuyển phòng ban, hay Kéo thẻ Kanban, chúng ta phải tự đăng nhập bằng tay nhiều tài khoản khác nhau để thử xem có lỗi không (Testing thủ công). Khi hệ thống lớn lên hàng trăm API, thử bằng tay rất dễ sót các góc khuất.
- **Automated Tests** là một project C# riêng (`EnterpriseTaskManagement.Tests`) chứa các kịch bản chạy tự động kiểm tra những luật quan trọng nhất:
  - *Nhân viên phòng A có xem trộm được dữ liệu phòng B không?*
  - *Chuyển phòng ban nhân viên thì quyền cũ có bị thu hồi sạch không?*
  - *Băm mật khẩu cũ 10.000 vòng đăng nhập vào có tự nâng lên 600.000 vòng không?*
  - *Outbox gặp lỗi mạng Gmail có tự động thử lại (retry) đúng số lần không?*
- Mỗi lần bạn sửa code trong tương lai, chỉ cần gõ 1 lệnh `dotnet test`: máy tính tự kiểm tra toàn bộ 50–100 kịch bản trong **vài giây**. Nếu xanh hết $\rightarrow$ tự tin đẩy lên server người dùng thật!
- **Lý do để làm sau Mục 1–6:** Vì ở Mục 1 đến Mục 6 chúng ta đang nâng cấp lại cấu trúc Outbox, Email, PasswordHasher và Concurrency. Đợi 1–6 hoàn chỉnh 100% rồi mới viết Test sẽ giúp viết 1 lần chuẩn luôn, không tốn công sửa đi sửa lại!

---

## Kế Hoạch Triển Khai Chi Tiết Theo Từng Bước (Execution Roadmap)

Khi bạn xác nhận đồng ý triển khai, tôi sẽ thực hiện tuần tự, sạch sẽ và kiểm tra build (`0 Error`) qua từng gói công việc từ **1 đến 6** như sau:

### Giai đoạn thực thi ngay (Mục 1 $\rightarrow$ Mục 6) — ĐÃ HOÀN THÀNH

- [x] **Bước 1 (Mục 1 — Outbox & Domain Events):**
  - Sửa quy trình thu thập & `ClearDomainEvents()` trước khi publish trong [`ApplicationDbContext.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Persistence/ApplicationDbContext.cs), chống gọi lồng `SaveChangesAsync()`.
  - Tách riêng `IServiceScope` cho từng luồng song song trong [`OutboxProcessorService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/BackgroundServices/OutboxProcessorService.cs) và chuẩn hóa chuỗi lưu `Type` bền vững trong [`OutboxMessage.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Outbox/OutboxMessage.cs).

- [x] **Bước 2 (Mục 2 — Chuẩn hóa Nghiệp vụ Email & Thông báo Mật khẩu Nhân viên):**
  - Chuẩn hóa [`IEmailService`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Abstractions/Email/IEmailService.cs) / [`EmailService.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Email/EmailService.cs) sang `SendEmailAsync` + tự động nhận diện SSL/StartTLS theo cổng (`465` / `587`).
  - Nâng cấp giao diện HTML Email cấp mật khẩu nhân viên mới ([`EmployeeCreatedIntegrationEventHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Employee/EmployeeCreatedIntegrationEventHandler.cs)) và Email quên mật khẩu ([`ForgotpasswordIntergrationEventHandle.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/User/Forgotpassword/ForgotpasswordIntergrationEventHandle.cs)) bổ sung nút bấm **Đăng nhập ngay** đọc động từ `AppUrls:FrontendBaseUrl`.

- [x] **Bước 3 (Mục 3 — Hạ tầng Realtime bền vững cho Production Domain — KHÔNG CẦN REDIS):**
  - Thêm cột `LastSeenAt` vào bảng `Users` (Migration `AddUserLastSeenAndConcurrency` đã cập nhật DB) để lưu bền vững mốc *"Hoạt động X phút trước"* ngay cả khi restart VPS.
  - Bật `UseForwardedHeaders()` trong [`Program.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs) + tạo file cấu hình mẫu [`nginx-production.conf`](file:///D:/EnterpriseTaskManagement/deploy/nginx-production.conf) chuẩn HTTPS + WebSocket `/hubs/`.

- [x] **Bước 4 (Mục 4 — Bảo mật Cấu hình, Biến Môi Trường Production & Gom 1 biến URL duy nhất cho FE):**
  - Tách thông tin nhạy cảm khỏi [`appsettings.json`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.json) sang [`appsettings.Development.json`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.Development.json) (đã chặn trong [`.gitignore`](file:///D:/EnterpriseTaskManagement/.gitignore)), cấu hình động `Cors:AllowedOrigins`, tạo [`.env.production.example`](file:///D:/EnterpriseTaskManagement/.env.production.example).
  - Trên Frontend: Tạo module tập trung [`env.ts`](file:///D:/FeManagement/src/config/env.ts) thay thế sạch 100% các chỗ gọi cứng `localhost:5000` (như [`positionService.ts`](file:///D:/FeManagement/src/services/positionService.ts), [`axiosClient.ts`](file:///D:/FeManagement/src/api/axiosClient.ts), [`authStorage.ts`](file:///D:/FeManagement/src/services/authStorage.ts), [`useNotificationConnection.ts`](file:///D:/FeManagement/src/hooks/useNotificationConnection.ts), [`utils.ts`](file:///D:/FeManagement/src/views/messages/utils/utils.ts)).

- [x] **Bước 5 (Mục 5 — Gia cố Mật khẩu `PBKDF2 600.000 vòng` + `Rate Limiting`):**
  - Nâng cấp [`PasswordHasher.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Authentication/PasswordHasher.cs) lên chuẩn OWASP `600.000` vòng kèm cơ chế **Auto-Rehash tự động khi đăng nhập** trong [`LoginCommandHandler.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/Auth/Login/LoginCommandHandler.cs).
  - Bật Middleware `RateLimiter` trong [`Program.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs) & [`AuthController.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/Authentication/AuthController.cs) (`auth-strict`, `auth-email`, và Global Limiter miễn trừ `/hubs`).

- [x] **Bước 6 (Mục 6 — Realtime Cộng tác trực tiếp trên Project / Kanban + Chống ghi đè `xmin`):**
  - **Backend:** Mở phòng SignalR `project:{projectId}` & `projects:list` trên [`ChatHub.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/ChatHub.cs) có kiểm tra quyền truy cập dự án, tự động phát sự kiện qua [`ProjectRealtimeBroadcastBehavior.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Common/Realtime/ProjectRealtimeBroadcastBehavior.cs) & [`SignalRProjectRealtimeNotifier.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Hubs/SignalRProjectRealtimeNotifier.cs), bật `xmin` Optimistic Concurrency (`409 Conflict`) trong [`GlobalExceptionFilter.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Filters/GlobalExceptionFilter.cs).
  - **Frontend:** Tích hợp [`useProjectRealtime.ts`](file:///D:/FeManagement/src/hooks/useProjectRealtime.ts) vào [`KanbanBoard.tsx`](file:///D:/FeManagement/src/views/kanban/KanbanBoard.tsx), [`KanbanHeader.tsx`](file:///D:/FeManagement/src/views/kanban/components/KanbanHeader.tsx), [`useKanban.ts`](file:///D:/FeManagement/src/views/kanban/hooks/useKanban.ts), [`TaskDetailModal.tsx`](file:///D:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx) và [`Projects.tsx`](file:///D:/FeManagement/src/views/projects/Projects.tsx) — cập nhật trực tiếp không cần F5 + hiển thị Avatar đồng nghiệp đang cùng mở bảng!

---

### Giai đoạn khóa sổ sau cùng (Làm sau khi hoàn tất & nghiệm thu Mục 1 $\rightarrow$ 6)

- [ ] **Bước 7 (Mục 7 — Health Checks & Automated Testing Suite):**
  - Bổ sung `/health/live` & `/health/ready` kiểm tra kết nối PostgreSQL.
  - Khởi tạo project `EnterpriseTaskManagement.Tests` (`xUnit`) bao phủ các luồng Phân quyền RBAC, Chuyển phòng ban, Xác thực & Auto-Rehash, Outbox và Nghiệp vụ Task/Project cốt lõi.

