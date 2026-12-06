# BÁO CÁO ĐÁNH GIÁ & NÂNG CẤP KỸ THUẬT HỆ THỐNG ENTERPRISE TASK MANAGEMENT

---

## 1. TÓM TẮT ĐIỀU HÀNH

Hệ thống **Enterprise Task Management (MH EPM)** hiện đã hoàn thiện đầy đủ kiến trúc nghiệp vụ theo mô hình Clean Architecture kết hợp CQRS/MediatR trên nền tảng ASP.NET Core 8, PostgreSQL (`pgvector`), SignalR và React 19, đáp ứng chặt chẽ các quy tắc kiểm soát truy cập đa tầng, kỷ luật luồng công việc Kanban và tích hợp Trợ lý AI bảo mật phạm vi dữ liệu. Tuy nhiên, qua phân tích chuyên sâu ở tầng kỹ thuật, kiến trúc hiện tại đang đặt gánh nặng lớn lên cơ sở dữ liệu quan hệ duy nhất và bộ nhớ cục bộ của từng tiến trình Web API: mọi yêu cầu xác thực đều truy vấn trực tiếp bảng phiên làm việc và bảng phân quyền trong PostgreSQL, ngữ cảnh dự án bị truy vấn lặp qua nhiều chốt pipeline, tìm kiếm tương đồng vector đang tính toán thủ công trong bộ nhớ ứng dụng, một số tiến trình ngầm và báo cáo còn hiện tượng truy vấn $N+1$ hoặc nạp dữ liệu khối lớn vào RAM, đồng thời việc thiếu lớp đồng bộ phân tán khiến hệ thống chưa thể mở rộng ngang nhiều bản sao API phía sau bộ cân bằng tải.

Báo cáo này đề xuất lộ trình nâng cấp thuần túy ở **tầng hạ tầng và kỹ thuật thực thi** — **giữ nguyên 100% chức năng và hành vi nghiệp vụ hiện hữu** — thông qua năm trụ cột: (1) Tích hợp **Redis** cho bộ nhớ đệm có cơ chế vô hiệu hóa tức thì, giới hạn tần suất phân tán, quản lý hiện diện và SignalR Backplane; (2) Tối ưu **chỉ mục tổ hợp có điều kiện (Partial/GIN/HNSW Index)** và đẩy phép tính tổng hợp/vector xuống PostgreSQL; (3) Gia cố **đồng bộ khóa hàng chống tranh chấp WIP** và hoàn thiện cơ chế xử lý lô **Outbox (`FOR UPDATE SKIP LOCKED` / RabbitMQ)**; (4) Bọc lớp chịu lỗi **Polly Resilience** cho các lời gọi AI bên ngoài; và (5) Thiết lập hệ thống quan sát **OpenTelemetry – Prometheus – Grafana** gắn liền với bộ kiểm thử tải, hỗn loạn và bảo mật quy mô lớn để lượng hóa minh bạch hiệu quả trước và sau nâng cấp.

---

## 2. TỔNG QUAN KIẾN TRÚC HIỆN TẠI

### 2.1. Sơ đồ Đường ống Xử lý Yêu cầu Đồng bộ (Request Pipeline)

Mọi yêu cầu HTTP từ trình duyệt đi qua lớp giới hạn tần suất, xác thực chữ ký JWT kết hợp đối chiếu phiên sống trong CSDL, sau đó tiến vào chuỗi 4 chốt chặn MediatR trước và sau khi thực thi Handler nghiệp vụ:

```mermaid
flowchart LR
    Client["Ứng dụng React 19"] -->|HTTPS + Bearer JWT| RL["Rate Limiter<br/>(In-Memory)"]
    RL --> Auth["JWT Bearer + OnTokenValidated<br/>(Query UserSessions DB)"]
    Auth --> Ctrl["API Controller"]
    Ctrl --> V["1. ValidationBehavior<br/>(FluentValidation)"]
    V --> P["2. AuthorizationBehavior<br/>(PermissionChecker -> Query DB)"]
    P --> A["3. ProjectAccessBehavior<br/>(Anti-IDOR 404 & Check Member/Writable)"]
    A --> H["4. Command / Query Handler"]
    H --> DB[("PostgreSQL + pgvector<br/>(xmin Concurrency)")]
    H --> R["5. ProjectRealtimeBroadcastBehavior"]
    R -->|SignalR In-Memory Hub| Client
```

### 2.2. Sơ đồ Luồng Bất đồng bộ (Transactional Outbox, Nhắc hạn & Realtime)

Các sự kiện phát sinh từ giao dịch nghiệp vụ và cảnh báo thời hạn công việc được xử lý tách biệt qua các `BackgroundService` chạy cùng tiến trình Web API:

```mermaid
sequenceDiagram
    participant C as React Client
    participant API as Command Handler
    participant DB as PostgreSQL (ACID)
    participant OB as OutboxProcessorService
    participant DL as DeadlineNotificationService
    participant Hub as SignalR ChatHub
    participant Mail as SMTP Server

    C->>API: Gửi Command thay đổi dữ liệu
    API->>DB: Lưu Entity + ActivityLog + OutboxMessage (Cùng Transaction)
    API->>Hub: Phát sóng ProjectChanged (Realtime UI)
    Hub-->>C: Đồng bộ bảng Kanban / Modal

    loop Mỗi 100ms
        OB->>DB: SELECT ... FOR UPDATE SKIP LOCKED (ClaimBatchAsync)
        OB->>DB: Lưu Notification & NotificationRecipients
        OB->>Hub: Đẩy chuông thông báo cá nhân
        OB->>Mail: Gửi Email HTML (nếu có)
        OB->>DB: Cập nhật trạng thái Processed / Retry / DeadLetter
    end

    loop Định kỳ (mặc định 60s)
        DL->>DB: Quét Projects & TaskItems sắp đến hạn / quá hạn
        DL->>DB: Kiểm tra DeduplicationKey & tạo Notification nhắc hạn
        DL->>Hub: Đẩy cảnh báo DUE_SOON / OVERDUE
    end
```

---

## 3. BẢNG CHÍNH: CÔNG NGHỆ HIỆN TẠI THEO TỪNG CHỨC NĂNG VÀ HƯỚNG CẢI TIẾN

| Phân hệ | Chức năng | Công nghệ hiện tại | Vấn đề / Điểm nghẽn kỹ thuật | Mức ảnh hưởng tới DB | Công nghệ cải tiến đề xuất | Cơ chế nhất quán / Invalidate | Độ ưu tiên | Độ khó | Chỉ số đo để xác nhận |
|---|---|---|---|---|---|---|---|---|---|
| **A. Auth** | Đăng nhập & Kiểm tra phiên mỗi request | `PBKDF2` (600k vòng) + JWT (`ClockSkew=0`) + Query `UserSessions` mỗi request | (1) `OnTokenValidated` gọi DB trên 100% request.<br/>(2) Nhiều login đồng thời gây bão CPU do 600k vòng băm. | **Rất cao** (trên mọi request) | **Redis Cache** cho `UserSessions` + `SemaphoreSlim` (Bulkhead) giới hạn luồng băm đồng thời. | `DEL etm:session:{id}` ngay khi Logout/Revoke/Đổi mật khẩu; `INCR etm:session:epoch` khi thu hồi toàn hệ thống; fallback DB nếu Redis lỗi. | **Cao** | Trung bình | QPS bảng `UserSessions`, độ trễ p95 chung, thông lượng `login/s` và độ trễ thu hồi phiên ($< 50\text{ms}$). |
| **A. Auth** | Xoay vòng Refresh Token | EF Core Tracking trên `RefreshTokens` & `UserSessions` + JOIN 5 bảng quyền | Tải lại toàn bộ cây `User–Role–Permission` mỗi lần làm mới token; cần chặn tuyệt đối xoay vòng kép khi gọi song song. | Trung bình | Tái sử dụng cache quyền trên **Redis** + Ràng buộc cập nhật có điều kiện / `xmin` khi đánh dấu `Revoke` token cũ. | Đọc tập quyền từ `etm:perm:v{ver}:{userId}`; chỉ 1 giao dịch đổi trạng thái `RevokedAt IS NULL` thành công. | Trung bình | Thấp | Tỷ lệ thành công khi bắn 50 request refresh song song (đúng 1 `200`, 49 lỗi từ chối). |
| **Cửa ngõ API** | Giới hạn tần suất (`Rate Limiter`) | `System.Threading.RateLimiting` lưu trong RAM từng tiến trình (`Program.cs`) | Khi chạy $\ge 2$ bản sao API sau Nginx, bộ đếm tách rời trên từng máy làm nhân đôi hạn mức chống brute-force/flood. | Thấp (gián tiếp bảo vệ DB) | **Redis Distributed Rate Limiter** (Sliding Window / Token Bucket bằng Lua script nguyên tử). | Bộ đếm tập trung trên Redis tự hết hạn theo cửa sổ thời gian (`EXPIRE`); mở tĩnh trong RAM nếu Redis đứt kết nối. | **Cao** (khi scale-out) | Trung bình | Số request lọt qua ngưỡng cho phép khi chạy `API x2` dưới kịch bản flood `10.000` request. |
| **C. RBAC** | Kiểm tra quyền (`PermissionChecker`) | `IMemoryCache` 5 phút nhưng **gọi DB JOIN 5 bảng ở dòng 44 trước khi đọc cache dòng 65** | Lỗi thứ tự thực thi khiến cache vô tác dụng đối với câu JOIN nặng nhất; cache cục bộ cũng không đồng bộ giữa nhiều máy chủ. | **Rất cao** | Đưa kiểm tra **Redis Cache** lên đầu hàm (tra theo claim `sub`) + khóa phiên bản quyền `permVer`. | Tăng `INCR etm:perm:ver` hoặc xóa `etm:perm:*:{userId}` ngay trong các Handler sửa Role / Permission / UserRole. | **Cao** | Thấp | Số câu SQL JOIN bảng `RolePermissions`/giây giảm về xấp xỉ $0$ sau khi ấm cache; test hạ quyền có hiệu lực ngay. |
| **C. Scope** | Kiểm soát phạm vi dự án (`ProjectAccessBehavior`) | EF Core `ApplyScope` (4 nhánh `EXISTS`) chạy lặp 2–4 lần trong cùng 1 Command | Cùng một thao tác ghi phải tra cứu lặp lại `ProjectId`, quyền xem, tư cách thành viên và trạng thái cho phép ghi của dự án. | **Cao** | Bộ nhớ đệm theo phạm vi Request (`HttpContext.Items`) kết hợp **Redis Cache** cho metadata & danh sách thành viên dự án. | `DEL etm:proj:meta:{pid}` và `etm:proj:members:{pid}` ngay khi đổi trạng thái dự án, xóa/khôi phục dự án hoặc thêm/gỡ thành viên. | **Cao** | Trung bình | Số câu SQL trung bình trên mỗi lệnh `MoveTask` / `CompleteChecklistItem`; test Anti-IDOR 10.000 ID đạt 100% `404`. |
| **E. Kanban** | Đọc bảng Kanban & Kéo thả thẻ (`WIP Limit`) | EF Core `AsNoTracking` khi đọc; `WipLimitChecker` đếm `COUNT(*)` không khóa khi kéo thẻ | (1) Race condition TOCTOU: nhiều người kéo thẻ khác nhau vào cùng cột WIP có thể vượt trần.<br/>(2) Vòng lặp kiểm tra task tiền nhiệm gọi `GetByIdAsync` tuần tự ($N+1$). | **Cao** | Khóa hàng cột đích (`SELECT ... FROM "KanbanColumns" WHERE "Id"=@id FOR UPDATE`) trong giao dịch kéo thẻ + Batch `GetByIdsAsync` cho tiền nhiệm. | Khóa bi quan ngắn hạn ở cấp dòng cột đích đảm bảo tính tuần tự ACID tuyệt đối ngay trong PostgreSQL. | **Cao** | Trung bình | Kịch bản 50 request kéo vào cột `WIP = 5` (tổng số thẻ cuối cùng $\le 5$, 0 lỗi 500) và p95 `MoveTask`. |
| **E. Tasks** | Danh sách & Tìm kiếm công việc (`/getalltasks`) | `LIKE '%search%'` trên `Title`/`Description` + Phân trang `Skip/Take` + `CountAsync` + 11 index cột đơn | Quét tuần tự khi tìm từ khóa chứa giữa chuỗi; dư thừa index cột boolean đơn lẻ nhưng thiếu index tổ hợp theo mẫu lọc thực tế. | **Cao** | **PostgreSQL GIN Index (`pg_trgm`)** cho tìm kiếm văn bản + **Composite Partial Index** `(ProjectId, Status, CreatedAt DESC) WHERE NOT IsDeleted AND NOT IsArchived`. | Do PostgreSQL tự động duy trì đồng bộ 100% trong giao dịch ghi. | **Cao** | Thấp | Kế hoạch thực thi `EXPLAIN ANALYZE` chuyển từ `Seq Scan` sang `Bitmap/Index Scan`; độ trễ p95 trên 100k tasks. |
| **F. Lịch** | Tra cứu Lịch công việc (`Calendar`) | EF Core lọc khoảng ngày `StartDate`/`DueDate`/`CreatedAt` theo `ApplyScope` | Thiếu Partial Index chuyên biệt cho khoảng thời gian lịch của các công việc chưa xóa. | Trung bình | **Composite Partial Index** trên `(ProjectId, DueDate, StartDate, CreatedAt) WHERE "IsDeleted" = false`. | Đồng bộ tự động bởi hệ quản trị CSDL PostgreSQL. | Trung bình | Thấp | Độ trễ p95 của `GET /api/v1/calendar/tasks` khi truy vấn khung tháng trên 100k tasks. |
| **K. Analytics** | Tổng quan `Dashboard` | `DashboardRepository` chạy rời rạc 8+ lệnh `CountAsync` và truy vấn biểu đồ tuần tự | Mỗi lần mở trang tạo hàng chục lượt khứ hồi mạng tới DB và tính lặp lại subquery `scopedProjectIds`. | **Cao** | Gộp thành **1 câu SQL Conditional Aggregation (`COUNT(*) FILTER`)** + **Redis Cache ngắn hạn** (`30–60s`) kèm nén Brotli/Gzip. | Cache theo `userId + khoảng ngày` với TTL ngắn 45 giây (chấp nhận độ trễ thống kê vài chục giây, không ảnh hưởng luồng ghi). | **Trung bình – Cao** | Thấp – Trung bình | Số round-trip SQL mỗi lần tải Dashboard (giảm từ $\sim 10$ xuống $1-2$) và p95 dưới tải 100 VUs. |
| **K. Analytics** | Báo cáo chuyên sâu (`Reports`) | `ReportRepository.LoadSnapshotAsync` kéo toàn bộ dự án/task/phân công về RAM C# để tính LINQ | Tiêu tốn nhiều bộ nhớ Heap (LOH) và gây dừng GC khi dữ liệu lên hàng trăm nghìn công việc. | **Rất cao** (I/O & RAM) | Đẩy phép nhóm & tính tỷ lệ xuống **SQL `GROUP BY` / CTE** (hoặc **Materialized View** làm mới định kỳ cho báo cáo lịch sử). | Truy vấn SQL `GROUP BY` trực tiếp luôn phản ánh dữ liệu thời gian thực; nếu dùng Materialized View thì `REFRESH CONCURRENTLY` mỗi 5 phút. | **Trung bình** | Trung bình | Dung lượng RAM cấp phát mỗi request `/reports/overview` và thời gian phản hồi p95 trên tập seed 100k tasks. |
| **K. Audit & Activity** | Nhật ký Hoạt động & Chấm đỏ Header | `ActivityLogRepository` nối 5 subquery phức tạp + Phân trang `OFFSET`; Header hỏi định kỳ 30s | Truy vấn đếm chấm đỏ lặp đi lặp lại mỗi 30 giây từ mọi trình duyệt đang mở, tạo tải nền liên tục lên DB. | **Cao** | **Redis Cache** cho bộ đếm chưa đọc `etm:act:unread:{userId}` + **Keyset Pagination** `(CreatedAt, Id)` cho luồng cuộn sâu + Partial Index `(EntityId, CreatedAt DESC)`. | Xóa/cập nhật key đếm khi người dùng mở xem trang `/activities` hoặc hết TTL 30 giây. | **Trung bình – Cao** | Trung bình | Giảm $> 85\%$ truy vấn nền từ polling Header; độ trễ khi xem lịch sử hoạt động ở dữ liệu 500k dòng. |
| **H. Notify & Outbox** | Xử lý Outbox & Quét nhắc hạn (`DeadlineNotificationService`) | Outbox dùng `FOR UPDATE SKIP LOCKED` (poll 100ms, lưu gom cuối batch); Deadline lặp `foreach` $N+1$ | (1) `OutboxProcessorService` sửa entity đa luồng và chỉ `SaveChanges` cuối lô dễ gây gửi lặp nếu sập giữa lô.<br/>(2) `DeadlineNotificationService` bị $N+1$ nghiêm trọng khi nhiều task quá hạn. | **Rất cao** | (1) Cập nhật nguyên tử từng thông điệp Outbox (hoặc tách sang **MassTransit + RabbitMQ** khi tải lớn).<br/>(2) Gom lô **Batch Query** người nhận & `DeduplicationKey` cho Deadline Worker + Partial Index `DueDate`. | Giữ nguyên khóa duy nhất `DeduplicationKey` trên bảng `Notifications` đảm bảo tính **Idempotent** (không bao giờ tạo trùng thông báo cho người dùng). | **Cao** | Trung bình | Thời gian chạy 1 chu kỳ quét 5.000 task quá hạn; kiểm thử kill container giữa lô Outbox không sinh thông báo lặp. |
| **G. Realtime** | Đồng bộ Kanban & Hiện diện (`SignalR` + `Presence`) | SignalR In-Memory Hub + `ChatConnectionTracker` (`ConcurrentDictionary`) + broadcast `UserPresenceChanged` toàn cục | Không đồng bộ được sự kiện giữa nhiều máy chủ API; cập nhật `LastSeenAt` xuống DB và phát toàn cục gây nghẽn khi reconnect hàng loạt. | Trung bình | **Redis SignalR Backplane** (`AddStackExchangeRedis`) + Lưu trạng thái Online/Viewers trên **Redis Hash/Set** + Debounce ghi `LastSeenAt` theo lô. | TTL khóa kết nối trên Redis kết hợp sự kiện `OnConnected`/`OnDisconnected` giữ trạng thái hiện diện nhất quán xuyên cụm API. | **Trung bình – Cao** | Trung bình | Tỷ lệ nhận sự kiện chéo giữa `api-1` và `api-2` đạt $100\%$; độ trễ phát sóng p95 ở `1.000` và `5.000` kết nối. |
| **G. Chat** | Nhắn tin nội bộ & `@mention` | EF Core lưu `Messages`, đẩy qua `ChatHub` và `NotificationService` (`CHAT_MENTIONED`) | Thiếu Composite Index tối ưu đọc tin nhắn mới nhất theo hội thoại khi lịch sử chat dài. | Trung bình | **Composite Index** `(ConversationId, CreatedAt DESC)` + **Keyset Pagination** khi cuộn tải tin nhắn cũ + Redis Backplane. | Truy vấn trực tiếp trên chỉ mục thứ tự thời gian đảm bảo không nhảy hoặc trùng tin nhắn khi có tin mới đến. | Trung bình | Thấp | Độ trễ p95 tải lịch sử hội thoại và độ trễ gửi nhận tin nhắn thời gian thực xuyên node. |
| **E. Files** | Tải lên & Xem tệp đính kèm | Đọc tổng dung lượng dự án `SUM(FileSize)` + Stream qua API lên Cloudinary (`20MB` max) | Giữ luồng I/O khi mạng Cloudinary chậm; tính lại `SUM` mỗi lần upload. | Thấp – Trung bình | Bọc `HttpClient`/SDK Cloudinary với timeout & giới hạn đồng thời (**Bulkhead**); đánh index `(ProjectId) INCLUDE (FileSize) WHERE NOT IsDeleted`. | Kiểm tra hạn mức 500MB ngay trên chỉ mục bao phủ (Index-Only Scan), giữ nguyên kiểm tra Blacklist/Whitelist & `nosniff`. | Thấp – Trung bình | Thấp | Số luồng bị chiếm giữ khi 30 người tải tệp lớn cùng lúc; 100% tệp cấm bị chặn ở kiểm thử `SEC-06`. |
| **I. AI RAG** | AI Chatbot (`Text-to-SQL` + `Vector Search`) | `AIDynamicSqlGenerator` (whitelist) + `VectorSearchRepository` lấy `LIMIT 500` về C# tính Cosine | Kéo 500 mảng float 768 chiều về RAM ứng dụng mỗi câu hỏi làm tốn băng thông, GC và mất chính xác nếu dự án có $> 500$ đoạn tri thức. | **Cao** | Chuyển cột sang kiểu `vector(768)` chuẩn, tạo **HNSW Index (`vector_cosine_ops`)** và xếp hạng trực tiếp bằng toán tử `<=>` trong PostgreSQL (`LIMIT 5`) + Tự động gắn `IsDeleted = false` vào Dynamic SQL. | Khi tài liệu/công việc đổi hoặc xóa mềm, `KnowledgeSyncWorker` cập nhật/vô hiệu hóa chunk ngay trong cùng CSDL. | **Cao** | Trung bình | Độ trễ bước `VectorSearch` giảm từ hàng chục/trăm ms xuống vài ms; bộ nhớ cấp phát giảm $> 90\%$. |
| **I. AI Agent** | Phân rã Checklist, Tóm tắt & Dự báo rủi ro | `HttpClient` gọi trực tiếp Gemini API (`Timeout = 60s`), chưa có ngắt mạch tự động | Khi dịch vụ Gemini bên ngoài quá tải hoặc đứt mạng, các request chờ đủ 60 giây gây nghẽn tài nguyên máy chủ. | Thấp (ảnh hưởng ThreadPool/Socket) | **Polly Resilience Pipeline** (Timeout mỗi lần thử `15s`, Retry có Jitter cho `429/503`, **Circuit Breaker** ngắt nhanh sang nhánh Heuristic Fallback, Rate Limit riêng cho `/api/v1/ai/*`). | Không lưu đệm kết quả ghi dữ liệu; vẫn giữ nguyên chốt chặn `Task.ChecklistLockedWhenDone` ở đầu Handler trước khi chạm tới AI. | **Trung bình – Cao** | Thấp | Khi giả lập Gemini treo 65s (`FAULT-04`), API phản hồi fallback trong $< 1\text{s}$ ngay sau khi Circuit Breaker mở. |
| **F. Recycle** | Thùng rác & Khôi phục dữ liệu | `RecycleBinRepository` quét toàn bộ dự án/công việc `IsDeleted = true` vào bộ nhớ | Chưa có Partial Index riêng cho các bản ghi đã xóa mềm (`WHERE "IsDeleted" = true`) và chưa giới hạn số dòng nếu thùng rác tích tụ lâu năm. | Thấp – Trung bình | Bổ sung **Partial Index** `(ProjectId, DeletedAt DESC) WHERE "IsDeleted" = true` cho `TaskItems` và `(ManagerId, DeletedAt DESC) WHERE "IsDeleted" = true` cho `Projects`. | PostgreSQL tự động cập nhật chỉ mục một phần ngay khi xóa mềm, khôi phục hoặc xóa vĩnh viễn. | Thấp | Thấp | Thời gian phản hồi `GET /api/v1/recycle-bin` khi có $> 10.000$ công việc đã xóa mềm. |
| **B & E. Import** | Nhập hàng loạt Nhân sự & Công việc (`BulkImport`) | Đọc tuần tự CSV trong Handler, kiểm tra từng dòng và băm mật khẩu `PBKDF2` trên luồng HTTP | Tệp lớn vài trăm đến hàng nghìn dòng làm thời gian phản hồi HTTP kéo dài, dễ chạm ngưỡng timeout `10s` của `axiosClient`. | Trung bình – Cao | Gộp truy vấn kiểm tra trùng lặp trước vòng lặp (`WHERE Email = ANY(@emails)`), chèn theo lô (`AddRangeAsync` kích thước lô hợp lý) và giới hạn số tác vụ Import chạy đồng thời. | Giữ nguyên giao dịch và cấu trúc báo cáo lỗi chi tiết từng dòng `BulkImportResultDto` trả về cho người dùng. | Trung bình | Trung bình | Thời gian xử lý file CSV 500 dòng và mức tiêu thụ CPU/RAM trong lúc import. |

---

## 4. PHÂN TÍCH CHI TIẾT CÁC NHÓM CẢI TIẾN TRỌNG TÂM

### 4.1. Nhóm 1: Kiến trúc Bộ nhớ đệm Phân tán Redis & Vô hiệu hóa Tức thì
* **Vấn đề:** Ba điểm chạm đọc nhiều nhất hệ thống (`OnTokenValidated` kiểm tra `UserSessions`, `PermissionChecker` JOIN 5 bảng trước khi xem cache cục bộ, và `ProjectAccessBehavior` kiểm tra lặp quyền dự án) đang đánh trực tiếp vào PostgreSQL trên từng request, đồng thời `IMemoryCache` không thể đồng bộ khi chạy nhiều máy chủ API.
* **Giải pháp & Đánh đổi (Trade-off):** Đưa **Redis** làm lớp Cache-Aside dùng chung với khóa có phiên bản (`epoch`/`permVer`) và xóa chủ động (`DEL`) ngay trong các Command quản trị. *Đánh đổi:* Tăng thêm một thành phần hạ tầng cần vận hành và thêm $\sim 0,5 - 1\text{ms}$ độ trễ mạng nội bộ tới Redis; nếu lập trình thiếu điểm xóa cache có thể gây đọc dữ liệu cũ. Để hóa giải, toàn bộ lời gọi Redis được bọc cơ chế *Circuit-safe Fallback* (tự chuyển về đọc PostgreSQL nếu Redis không phản hồi sau $50\text{ms}$).

```mermaid
flowchart TD
    subgraph Trước nâng cấp
        R1["HTTP Request"] --> DB1[("PostgreSQL:<br/>1. SELECT UserSessions<br/>2. SELECT Users+Roles+Perms<br/>3. SELECT Project+Members (x2)")]
    end
    subgraph Sau nâng cấp
        R2["HTTP Request"] --> C["Redis Cache<br/>(Session + PermVer + ProjectScope)"]
        C -->|Cache Hit ~1ms| Next["Vào thẳng Handler"]
        C -->|Cache Miss / Redis Lỗi| DB2[("PostgreSQL")]
        DB2 -->|Ghi bù TTL ngắn| C
        Revoke["Command: Revoke / Đổi Quyền / Đổi Status Dự án"] -->|DEL / INCR Epoch tức thì| C
    end
```

* **Cách kiểm chứng hành vi nghiệp vụ không đổi:** Chạy tự động bộ kiểm thử bất biến `INV-01..04`: ngay sau lệnh thu hồi phiên, hạ quyền Role, gỡ thành viên dự án hoặc chuyển dự án sang `OnHold`, yêu cầu tiếp theo phải nhận đúng `401` / `403` / `404` / `400` tức thì giống hệt khi tắt Redis.

---

### 4.2. Nhóm 2: Tối ưu Chỉ mục PostgreSQL, `pgvector` HNSW & Khử Truy vấn $N+1$
* **Vấn đề:** `TaskItemConfiguration` đang duy trì nhiều chỉ mục đơn cột trên trường boolean (`IsDeleted`, `IsArchived`) có độ chọn lọc thấp nhưng thiếu chỉ mục tổ hợp cho câu lọc phổ biến; tìm kiếm văn bản dùng `LIKE '%...%'` quét tuần tự; `VectorSearchRepository` kéo 500 vector về C# tính Cosine; `DeadlineNotificationService` truy vấn lặp $N+1$.
* **Giải pháp & Đánh đổi (Trade-off):**
  1. Tạo **Composite Partial Indexes** khớp đúng điều kiện `WHERE "IsDeleted" = false AND "IsArchived" = false`, chỉ mục **GIN (`pg_trgm`)** cho `Title`/`Description`, và chỉ mục **HNSW (`vector_cosine_ops`)** cho `AIKnowledgeChunks` để tính toán trực tiếp bằng toán tử `<=>` trong PostgreSQL.
  2. Gom truy vấn theo lô (`ANY(@ids)`) ở `DeadlineNotificationService` và gộp các lệnh đếm trên `DashboardRepository` bằng `COUNT(*) FILTER (WHERE ...)`.
  3. *Đánh đổi:* Các chỉ mục GIN và HNSW chiếm thêm dung lượng đĩa và làm tăng nhẹ chi phí ghi khi thêm mới/cập nhật văn bản hoặc vector; tuy nhiên tỷ lệ đọc/ghi trên bảng công việc và tri thức nghiêng hẳn về phía đọc ($> 80\%$), nên lợi ích giảm tải CPU/IO vượt xa chi phí lưu trữ.

```mermaid
flowchart LR
    subgraph Trước: Vector Search trong RAM C#
        PG1[("PostgreSQL<br/>AIKnowledgeChunks")] -->|"Truyền 500 dòng x float[768]"| App1[".NET API:<br/>Tính vòng lặp Cosine & Sort"]
    end
    subgraph Sau: Native pgvector + HNSW Index
        App2[".NET API"] -->|"Gửi 1 vector câu hỏi"| PG2[("PostgreSQL HNSW Index:<br/>ORDER BY embedding <=> @q LIMIT 5")]
        PG2 -->|"Chỉ trả đúng 5 đoạn khớp nhất"| App2
    end
```

* **Cách kiểm chứng hành vi nghiệp vụ không đổi:** Đối chiếu kết quả trả về của `/getalltasks`, `/dashboard/summary`, `/reports/overview` và danh sách người nhận thông báo nhắc hạn trên cùng bộ dữ liệu mẫu trước và sau tối ưu phải trùng khớp $100\%$.

---

### 4.3. Nhóm 3: Khóa Đồng bộ WIP Limit & Xử lý Tin cậy Transactional Outbox
* **Vấn đề:** (1) Kiểm tra `WIP Limit` bằng `COUNT(*)` không khóa dẫn tới nguy cơ vượt giới hạn cột khi nhiều người kéo thẻ cùng lúc; (2) `OutboxProcessorService` sửa trạng thái các thực thể thuộc `DbContext` cha từ nhiều luồng song song và chỉ lưu một lần ở cuối lô, tiềm ẩn rủi ro gửi lặp khi tiến trình dừng đột ngột.
* **Giải pháp & Đánh đổi (Trade-off):**
  - Trong `MoveTaskCommandHandler`, khi cột đích có `WipLimit > 0`, khóa dòng `KanbanColumn` đích bằng `SELECT ... FOR UPDATE` trong cùng giao dịch kiểm tra và chuyển cột. *Đánh đổi:* Các thao tác kéo thẻ **vào cùng một cột có giới hạn WIP** sẽ xếp hàng tuần tự vài mili-giây, đổi lại đảm bảo tính đúng đắn tuyệt đối của ràng buộc nghiệp vụ; các cột khác không bị ảnh hưởng.
  - Với Outbox: Giai đoạn 1 tách việc lưu trạng thái hoàn thành/lỗi về từng scope xử lý độc lập bằng câu lệnh cập nhật nguyên tử kèm `FOR UPDATE SKIP LOCKED` sẵn có; Giai đoạn 2 (khi mở rộng quy mô lớn) chuyển tiếp sự kiện sang **RabbitMQ (MassTransit)** để tách rời hoàn toàn tiến trình gửi mail/thông báo khỏi Web API. *Đánh đổi:* Thêm RabbitMQ làm tăng độ phức tạp vận hành broker nhưng giải phóng triệt để chu kỳ quét bảng CSDL.

```mermaid
sequenceDiagram
    participant T1 as Request Kéo Thẻ 1
    participant T2 as Request Kéo Thẻ 2
    participant PG as PostgreSQL (KanbanColumns & TaskItems)

    T1->>PG: BEGIN; SELECT * FROM KanbanColumns WHERE Id = @col FOR UPDATE
    T2->>PG: BEGIN; SELECT * FROM KanbanColumns WHERE Id = @col FOR UPDATE (Chờ khóa)
    T1->>PG: SELECT COUNT(*) -> 4/5 (Hợp lệ) -> UPDATE Task 1 -> COMMIT (Nhả khóa)
    PG-->>T2: Nhận khóa dòng cột đích
    T2->>PG: SELECT COUNT(*) -> 5/5 (Đầy!) -> ROLLBACK -> Trả lỗi 400 Task.WipLimitExceeded
```

* **Cách kiểm chứng hành vi nghiệp vụ không đổi:** Chạy kịch bản `CC-02` (50 luồng kéo đồng thời vào cột `WIP = 5`) xác nhận số thẻ không bao giờ vượt 5, và kịch bản `FAULT-06` (kill tiến trình giữa lô Outbox) xác nhận không mất và không nhân đôi thông báo.

---

### 4.4. Nhóm 4: Mở rộng Ngang Realtime với SignalR Redis Backplane
* **Vấn đề:** Khi triển khai $\ge 2$ container API phía sau Nginx, SignalR mặc định chỉ phát tin tới các kết nối nằm trên cùng máy chủ và `ChatConnectionTracker` lưu trạng thái người xem trên RAM cục bộ.
* **Giải pháp & Đánh đổi (Trade-off):** Tích hợp `Microsoft.AspNetCore.SignalR.StackExchangeRedis` làm kênh trung chuyển sự kiện Pub/Sub giữa các bản sao API, đồng thời chuyển trạng thái người đang xem dự án (`ProjectViewers`) và trạng thái Online sang cấu trúc dữ liệu `Hash`/`Set` trên Redis; cấu hình Nginx hỗ trợ nâng cấp kết nối WebSocket (`Upgrade`, `Connection "upgrade"`). *Đánh đổi:* Tăng nhẹ độ trễ phát sóng liên máy chủ ($\sim 1 - 3\text{ms}$ qua Redis Pub/Sub), đổi lại hệ thống đạt khả năng chịu lỗi phần cứng (High Availability) và nhân rộng kết nối WebSocket tuyến tính.

```mermaid
flowchart LR
    C1["Client A (Kanban)"] <-->|WebSocket| N["Nginx Load Balancer"]
    C2["Client B (Kanban)"] <-->|WebSocket| N
    N <--> API1["API Instance 1"]
    N <--> API2["API Instance 2"]
    API1 <-->|"Pub/Sub + Shared Presence"| Redis[("Redis Backplane")]
    API2 <-->|"Pub/Sub + Shared Presence"| Redis
```

* **Cách kiểm chứng hành vi nghiệp vụ không đổi:** Cho Client A kết nối vào `api-1`, Client B kết nối vào `api-2` cùng mở một bảng Kanban; khi Client A kéo thẻ hoặc nhắn tin `@mention`, Client B nhận được cập nhật thời gian thực và chuông thông báo chính xác như khi chạy 1 máy chủ.

---

### 4.5. Nhóm 5: Cơ chế Chịu lỗi Dịch vụ AI với Polly Resilience
* **Vấn đề:** `GeminiChatService` và `GeminiEmbeddingService` đang dùng `HttpClient` thuần với thời gian chờ lên tới `60s`, không có cơ chế thử lại thông minh khi chạm ngưỡng giới hạn tốc độ tạm thời hay ngắt mạch nhanh khi dịch vụ AI bên ngoài gặp sự cố diện rộng.
* **Giải pháp & Đánh đổi (Trade-off):** Tích hợp `Microsoft.Extensions.Http.Resilience` (Polly v8) gồm 4 lớp: (1) *Bulkhead / Rate Limiter* giới hạn số yêu cầu AI đồng thời trên mỗi người dùng và toàn cục; (2) *Attempt Timeout* `15s`; (3) *Retry* tối đa 2 lần với *Exponential Backoff + Jitter* cho lỗi mạng/`429`/`503`; (4) *Circuit Breaker* tự mở mạch trong `30s` nếu tỷ lệ lỗi vượt $50\%$, chuyển ngay sang nhánh phản hồi dự phòng (heuristic fallback) sẵn có của hệ thống. Không giữ giao dịch CSDL mở trong lúc chờ HTTP gọi Gemini. *Đánh đổi:* Khi mạch đang mở, một vài yêu cầu đầu sau khi Gemini vừa hồi phục vẫn nhận phản hồi dự phòng cho tới chu kỳ *Half-Open*, nhưng bảo vệ an toàn tuyệt đối cho toàn bộ hệ thống lõi.
* **Cách kiểm chứng hành vi nghiệp vụ không đổi:** Kiểm tra khóa `Task.ChecklistLockedWhenDone` vẫn chặn ngay từ đầu trước khi gọi Polly/Gemini, và kiểm tra kịch bản `FAULT-04` khi giả lập Gemini treo.

---

### 4.6. Nhóm 6: Hệ thống Quan sát Toàn diện (Observability Stack)
* **Vấn đề:** Hiện tại việc chẩn đoán hiệu năng mới dựa vào dòng log văn bản rời rạc (như `Stopwatch` trong `AIChat`), thiếu số liệu phân vị độ trễ (`p50/p95/p99`), tốc độ truy vấn CSDL, tỷ lệ trúng cache (Cache Hit Ratio) và mức sử dụng Connection Pool theo thời gian thực.
* **Giải pháp & Đánh đổi (Trade-off):** Tích hợp **OpenTelemetry Metrics & Tracing** cho ASP.NET Core, `HttpClient`, `Npgsql` và `StackExchange.Redis`, xuất chỉ số ra endpoint `/metrics` (chỉ mở cho mạng nội bộ container) để **Prometheus** thu thập định kỳ và trực quan hóa trên **Grafana**, kết hợp bật extension `pg_stat_statements` trên PostgreSQL. *Đánh đổi:* Tốn khoảng $1\% - 3\%$ CPU/RAM cho việc thu thập chỉ số, đổi lại cung cấp bằng chứng định lượng khách quan cho mọi bước tối ưu.

---

## 5. KẾ HOẠCH KIỂM THỬ TỔNG HỢP

*(Các ngưỡng tại cột "Tiêu chí đạt" dưới đây được xác lập làm **mục tiêu** đánh giá nâng cấp kỹ thuật).*

| Mã KB | Nhóm | Mục tiêu kiểm thử | Quy mô tải & Dữ liệu | Chỉ số đo lường chính | Tiêu chí đạt *(Mục tiêu)* |
|---|---|---|---|---|---|
| **PERF-02** | Hiệu năng | Chịu tải luồng đọc chính (Kanban, Danh sách Task, Dashboard) | `100 VUs` $\times$ `5 phút` trên `100.000` tasks | RPS, p50/p95/p99, DB QPS, Cache Hit Ratio | Tỷ lệ lỗi $< 0,5\%$; p95 Kanban/Tasks $< 300\text{ms}$, Dashboard $< 500\text{ms}$. |
| **PERF-03** | Hiệu năng | Tải hỗn hợp thực tế $80\%$ đọc / $20\%$ ghi | `150 VUs` $\times$ `8 phút` | RPS, p95/p99, số kết nối DB active, tồn đọng Outbox | Lỗi 5xx $= 0\%$; p95 chung $< 500\text{ms}$; hàng đợi Outbox xả sạch $< 5\text{s}$. |
| **PERF-04** | Chịu tải | Stress Test tìm điểm gãy (Breakpoint) | Tăng bậc từ `100` $\rightarrow$ `1.200 RPS` | Ngưỡng RPS gãy, CPU/RAM, trạng thái DB Pool | Xác định chính xác điểm gãy Before/After; điểm gãy sau nâng cấp tăng rõ rệt so với Baseline. |
| **PERF-06** | Độ bền | Ngâm tải dài hạn (Soak Test) kiểm tra rò rỉ tài nguyên | `80 VUs` liên tục trong `2 giờ` | Biểu đồ RAM Managed/Working Set, số kết nối mở | Không rò rỉ bộ nhớ hay kết nối DB; độ lệch RAM ổn định $< 15\%$. |
| **PERF-08** | Realtime | Chịu tải kết nối đồng thời SignalR WebSocket | `500` / `1.000` / `5.000` kết nối sống | Thời gian bắt tay p95, RAM, độ trễ phát sóng end-to-end | Kết nối thành công $> 99\%$; độ trễ thông báo/Kanban p95 $< 500\text{ms}$ ở mốc 1.000 kết nối. |
| **FAULT-03** | Chịu lỗi | Tắt nóng Redis khi hệ thống đang chịu tải `150 VUs` | Dừng container Redis `2 phút` rồi bật lại | Tỷ lệ lỗi HTTP 5xx, tốc độ tự phục hồi | **0% lỗi 500** (tự động chuyển về đọc PostgreSQL và tự nối lại khi Redis sống). |
| **FAULT-04** | Chịu lỗi | Giả lập Gemini API treo `65s` / trả `429` dưới tải | `30 VUs` gọi AI đồng thời | Thời gian mở Circuit Breaker, độ trễ API thường | Mạch ngắt nhanh, trả fallback an toàn; các API Kanban/Task không bị vạ lây độ trễ. |
| **CC-01..04** | Đồng thời | Kiểm tra xung đột `xmin`, trần `WIP = 5`, duyệt kép, xoay vòng token kép | `100` luồng sửa 1 task; `50` luồng kéo vào cột `WIP=5`; `50` luồng refresh | Mã phản hồi HTTP (`200`/`409`/`400`), số bản ghi DB thực tế | `0` lỗi 500; cột `WIP = 5` chứa tối đa `5` thẻ; chỉ `1` luồng duyệt và `1` luồng refresh thành công. |
| **SEC-01..06** | Bảo mật tải lớn | Brute-force `1k`, Flood `10k`, IDOR `10k` ID, JWT giả `1k`, Prompt Injection `300`, Upload cấm `1k` | Chạy bằng k6, `sqlmap` và `OWASP ZAP` | Mã trả về (`401`/`404`/`429`/`400`), log kiểm toán `AuditLogs` | IDOR đạt **100% trả `404`**; khóa tài khoản sau 5 lần sai; 0 rò rỉ dữ liệu chéo dự án qua AI/SQL. |
| **INV-01..04** | Nhất quán Cache | Kiểm chứng không sai lệch hành vi nghiệp vụ khi bật Cache | Chạy tự động xUnit ngay sau các lệnh thu hồi phiên/quyền/thành viên | Mã HTTP ở mili-giây kế tiếp sau khi thay đổi trạng thái | Thu hồi phiên trả `401` tức thì; gỡ quyền/thành viên/khóa dự án có hiệu lực ngay lập tức. |

---

## 6. BẢNG KẾT QUẢ THỰC NGHIỆM BEFORE / AFTER

*(Các ô kết quả hiện để trống / ghi **`Chưa đo`** để điền số liệu thực nghiệm trung thực sau khi chạy bộ script đo kiểm trên cùng một cấu hình phần cứng và cùng tập dữ liệu Seed).*

| Chỉ số đo lường | Đơn vị | Baseline (Hiện trạng) | Giai đoạn 1 (+ Index & Redis) | Giai đoạn 2 (+ Redis Backplane & Outbox Tối ưu / RabbitMQ) |
|---|---|---|---|---|
| **Thông lượng tối đa ổn định (Max Sustainable RPS)** | `req/s` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Điểm gãy hệ thống (Breakpoint RPS khi lỗi $> 2\%$)** | `req/s` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Đọc bảng Kanban (`/boards/{id}/tasks`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Danh sách công việc (`/getalltasks`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Kéo thả thẻ (`PUT /tasks/{id}/move`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Tổng quan Dashboard (`/dashboard/summary`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Báo cáo tổng hợp (`/reports/overview`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ `p95` – Truy xuất AI RAG nội bộ (SQL + Vector)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Số lượng truy vấn CSDL trung bình ở mức tải `150 VUs`** | `queries/s` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Tỷ lệ trúng bộ nhớ đệm (Redis Cache Hit Ratio)** | `%` | `Không áp dụng` | *Chưa đo* | *Chưa đo* |
| **Mức sử dụng CPU / RAM của API Server (ở `150 VUs`)** | `% / MB` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Mức sử dụng CPU / RAM của PostgreSQL (ở `150 VUs`)** | `% / MB` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Độ trễ thông báo & đồng bộ Kanban End-to-End (`p95`)** | `ms` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Số kết nối SignalR đồng thời chịu được ổn định** | `connections` | *Chưa đo* | *Chưa đo* | *Chưa đo* |
| **Tỷ lệ lỗi dưới tải hỗn hợp `PERF-03`** | `%` | *Chưa đo* | *Chưa đo* | *Chưa đo* |

---

## 7. MÔI TRƯỜNG ĐO KIỂM CHUẨN

* **Cấu hình phần cứng máy chủ đo:** `[Điền CPU model, số nhân/luồng, dung lượng RAM, loại ổ cứng NVMe SSD]` *(hiện chưa chạy đo thực tế)*.
* **Hệ điều hành & Nền tảng ảo hóa:** Docker Engine + Docker Compose giới hạn cứng tài nguyên (`cpus` & `mem_limit`) cho từng container để đảm bảo phép so sánh lặp lại công bằng giữa các lần chạy.
* **Cấu trúc triển khai khi đo:**
  - *Baseline:* `1` container API + `1` container PostgreSQL 16 (`pgvector`).
  - *Sau nâng cấp mở rộng ngang:* `1` Nginx Reverse Proxy + `2` container API (`api-1`, `api-2`) + `1` PostgreSQL 16 (`pgvector`) + `1` Redis 7 + `1` RabbitMQ 3.13.
* **Quy mô dữ liệu Seed cố định:** `20` phòng ban, `1.000` nhân sự, `200` dự án, `100.000` công việc, `300.000` mục checklist, `200.000` bình luận, `500.000` dòng nhật ký hoạt động, `50.000` đoạn vector tri thức.
* **Bộ công cụ & Phiên bản:** `.NET SDK 8.0`, `EF Core 8.0`, `PostgreSQL 16 + pgvector`, `Grafana k6`, `xUnit + Testcontainers`, `Prometheus + Grafana`, `OWASP ZAP`, `sqlmap`.

---

## 8. PHÁT HIỆN RỦI RO KỸ THUẬT TỪ MÃ NGUỒN & PHƯƠNG ÁN KHẮC PHỤC

*(Bảng dưới đây ghi nhận trước các điểm khuyết kỹ thuật đã phát hiện qua rà soát tĩnh mã nguồn và dành cột kết quả xác nhận sau khi chạy bộ kiểm thử thực nghiệm).*

| Mã | Hạng mục rủi ro / Lỗi tiềm ẩn | Vị trí phát hiện trong mã nguồn | Nguyên nhân gốc rễ | Cách vá kỹ thuật (Giữ nguyên nghiệp vụ) | Trạng thái xác nhận Test |
|---|---|---|---|---|---|
| **BUG-01** | Bộ nhớ đệm quyền `PermissionChecker` bị vô hiệu hóa một phần | `PermissionChecker.cs` (dòng 44 so với dòng 65) | Câu lệnh `_userRepository.GetByUsernameWithRolesAndPermissionsAsync` chạy trước khi kiểm tra `_cache.TryGetValue`, khiến DB luôn phải gánh phép JOIN 5 bảng. | Trích `userId` trực tiếp từ claim `sub` đã xác thực để kiểm tra Redis/MemoryCache ngay đầu hàm; chỉ truy vấn DB khi Cache Miss. | *Chờ đo xác nhận* |
| **BUG-02** | Tranh chấp vượt trần `WIP Limit` (TOCTOU Write-Skew) | `WipLimitChecker.cs` (dòng 26) & `MoveTaskCommandHandler.cs` (dòng 132) | Đếm `COUNT(*)` không khóa trước khi cập nhật cột của các dòng `TaskItem` khác nhau ở mức cô lập `READ COMMITTED`. | Khóa dòng `KanbanColumn` đích bằng `SELECT ... FOR UPDATE` trong cùng giao dịch trước khi đếm số thẻ hiện có. | *Chờ chạy `CC-02`* |
| **BUG-03** | Rủi ro xung đột trạng thái & gửi lặp khi dừng nóng `OutboxProcessorService` | `OutboxProcessorService.cs` (dòng 108–127) | Nhiều luồng trong `Parallel.ForEachAsync` cùng sửa thực thể được theo dõi bởi `DbContext` ngoài và chỉ gọi `SaveChangesAsync` một lần ở cuối cả lô. | Cập nhật trạng thái hoàn thành/thất bại nguyên tử ngay khi từng sự kiện xử lý xong trên `DbContext` riêng của luồng đó (kết hợp khóa `DeduplicationKey` sẵn có). | *Chờ chạy `FAULT-06`* |
| **BUG-04** | Truy vấn $N+1$ theo số lượng công việc quá hạn trong `DeadlineNotificationService` | `DeadlineNotificationService.cs` (dòng 128–205) | Gọi tuần tự `taskRecipients.ResolveAsync` và `SendToUsersAsync` bên trong vòng lặp `foreach` cho từng công việc sắp đến hạn và quá hạn. | Tải danh sách người nhận và kiểm tra các khóa `DeduplicationKey` đã phát theo lô (`WHERE TaskId = ANY(@ids)`), chỉ xử lý những công việc chưa gửi cảnh báo. | *Chờ đo xác nhận* |
| **BUG-05** | Tính toán khoảng cách Vector trong bộ nhớ C# thay vì CSDL | `VectorSearchRepository.cs` (dòng 65–107) | Lấy `LIMIT 500` bản ghi bất kỳ về ứng dụng mới tính `CosineSimilarity`, vừa tốn RAM/băng thông vừa thiếu chính xác nếu có $> 500$ đoạn tri thức. | Khai báo cột `vector(768)`, đánh chỉ mục HNSW và sắp xếp `ORDER BY embedding <=> @query LIMIT @topK` trực tiếp trong PostgreSQL. | *Chờ đo xác nhận* |
| **BUG-06** | Nguy cơ lệch trạng thái phiên nếu dùng Cache thiếu cơ chế vô hiệu hóa | `Program.cs` (`OnTokenValidated`) khi nâng cấp lên Redis | Nếu lưu đệm trạng thái phiên sống mà không xóa ngay lúc thu hồi, token cũ có thể sống sót trong thời gian TTL. | Xóa khóa `etm:session:{id}` đồng bộ và tăng biến `epoch` toàn cục ngay trong mọi Handler thu hồi phiên / đổi mật khẩu. | *Chờ chạy `INV-01`* |

---

## 9. HẠN CHẾ HIỆN TẠI & HƯỚNG PHÁT TRIỂN TIẾP THEO

* **Hạn chế trong phạm vi đồ án:**
  1. Các bài đo chịu tải được thực hiện trên môi trường giả lập container cục bộ / máy chủ đơn lẻ nên chịu giới hạn vật lý chung về CPU và băng thông ổ cứng giữa máy phát tải và cụm dịch vụ.
  2. Cơ chế đồng bộ Vector tri thức (`KnowledgeSyncWorker`) và hạn mức gọi mô hình ngôn ngữ lớn bên ngoài vẫn phụ thuộc vào độ trễ mạng công cộng và giới hạn quota của nhà cung cấp Google Gemini.
* **Hướng phát triển trong thực tế sản xuất:**
  1. Triển khai mô hình **PostgreSQL Primary – Read Replica** kết hợp bộ định tuyến kết nối `PgBouncer` để tách bạch hoàn toàn tải phân tích báo cáo khỏi luồng giao dịch chính.
  2. Áp dụng **Partitioning theo thời gian (Monthly Range Partitioning)** cho các bảng tăng trưởng nhanh theo lịch sử gồm `ActivityLogs`, `AuditLogs`, `Notifications` và `OutboxMessages` kèm chính sách lưu trữ lạnh tự động.
  3. Bổ sung hàng đợi xử lý bất đồng bộ có thông báo tiến trình qua SignalR cho tác vụ **Nhập hàng loạt (Bulk Import)** quy mô hàng chục nghìn dòng.

---

## 10. PHỤ LỤC KỸ THUẬT

### 10.1. Danh mục Kịch bản & Script Kiểm thử Đính kèm
* `load-tests/k6/etm-load-and-stress.js` — Script kiểm thử hiệu năng HTTP tổng hợp (Smoke, Read Load, Mixed 80/20, Stress Breakpoint, Spike, Soak 2h, Login PBKDF2, Anti-IDOR 10.000 ID).
* `load-tests/k6/etm-signalr-ws.js` — Script kiểm thử kết nối đồng thời WebSocket SignalR (`500 / 1.000 / 5.000` VUs) và đo độ trễ đồng bộ end-to-end.
* `load-tests/xunit/ConcurrencyAndCacheInvariantsSampleTests.cs` — Bộ kiểm thử tích hợp xUnit cho tranh chấp đồng thời (`xmin`, `WIP Limit`) và kiểm chứng tính nhất quán tức thì của bộ nhớ đệm Redis.

### 10.2. Cấu hình `docker-compose.scale.yml` Đề xuất cho Cụm Mở rộng Ngang & Quan sát Hệ thống

```yaml
version: "3.9"

services:
  nginx:
    image: nginx:1.27-alpine
    container_name: etm-nginx
    ports:
      - "8080:80"
    volumes:
      - ./deploy/nginx/nginx.conf:/etc/nginx/nginx.conf:ro
    depends_on:
      - api-1
      - api-2
    deploy:
      resources:
        limits:
          cpus: "0.50"
          memory: 256M

  api-1:
    build:
      context: .
      dockerfile: EnterpriseTaskManagement.API/Dockerfile
    container_name: etm-api-1
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=postgres;Port=5432;Database=etm_db;Username=etm_user;Password=${DB_PASSWORD};Maximum Pool Size=100
      - Redis__ConnectionString=redis:6379,abortConnect=false,connectTimeout=1000,syncTimeout=50
      - RabbitMQ__Host=rabbitmq
      - JwtOptions__SecretKey=${JWT_SECRET_KEY}
      - Performance__UseRedisSessionCache=true
      - Performance__UseRedisPermissionAndProjectCache=true
      - Performance__UseRedisSignalRBackplane=true
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    deploy:
      resources:
        limits:
          cpus: "1.50"
          memory: 1G

  api-2:
    build:
      context: .
      dockerfile: EnterpriseTaskManagement.API/Dockerfile
    container_name: etm-api-2
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=postgres;Port=5432;Database=etm_db;Username=etm_user;Password=${DB_PASSWORD};Maximum Pool Size=100
      - Redis__ConnectionString=redis:6379,abortConnect=false,connectTimeout=1000,syncTimeout=50
      - RabbitMQ__Host=rabbitmq
      - JwtOptions__SecretKey=${JWT_SECRET_KEY}
      - Performance__UseRedisSessionCache=true
      - Performance__UseRedisPermissionAndProjectCache=true
      - Performance__UseRedisSignalRBackplane=true
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    deploy:
      resources:
        limits:
          cpus: "1.50"
          memory: 1G

  postgres:
    image: pgvector/pgvector:pg16
    container_name: etm-postgres
    environment:
      - POSTGRES_DB=etm_db
      - POSTGRES_USER=etm_user
      - POSTGRES_PASSWORD=${DB_PASSWORD}
    command: >
      postgres -c shared_preload_libraries=pg_stat_statements
               -c max_connections=250
               -c shared_buffers=512MB
    ports:
      - "5432:5432"
    volumes:
      - etm_pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U etm_user -d etm_db"]
      interval: 5s
      timeout: 3s
      retries: 5
    deploy:
      resources:
        limits:
          cpus: "2.00"
          memory: 2G

  redis:
    image: redis:7.4-alpine
    container_name: etm-redis
    command: redis-server --maxmemory 512mb --maxmemory-policy allkeys-lru
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 5s
      timeout: 3s
      retries: 5
    deploy:
      resources:
        limits:
          cpus: "0.50"
          memory: 600M

  rabbitmq:
    image: rabbitmq:3.13-management-alpine
    container_name: etm-rabbitmq
    environment:
      - RABBITMQ_DEFAULT_USER=etm_mq
      - RABBITMQ_DEFAULT_PASS=${MQ_PASSWORD}
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5
    deploy:
      resources:
        limits:
          cpus: "0.75"
          memory: 768M

  prometheus:
    image: prom/prometheus:v2.54.1
    container_name: etm-prometheus
    volumes:
      - ./deploy/prometheus/prometheus.yml:/etc/prometheus/prometheus.yml:ro
    ports:
      - "9090:9090"

  grafana:
    image: grafana/grafana:11.2.0
    container_name: etm-grafana
    ports:
      - "3001:3000"
    depends_on:
      - prometheus

volumes:
  etm_pgdata:
```

---

## MÔ TẢ THÀNH TỰU DÀNH CHO CV / SLIDE BẢO VỆ ĐỒ ÁN

> **Hệ thống Quản lý Dự án & Công việc Doanh nghiệp (MH EPM – ASP.NET Core 8, PostgreSQL/pgvector, Redis, SignalR, React 19):**
> - Thiết kế và triển khai kiến trúc Clean Architecture + CQRS với chuỗi chốt chặn phân quyền đa tầng (kiểm soát phiên sống tức thì, chống dò quét IDOR đạt **100% phản hồi `404`** trên `[điền số thật]` lượt kiểm thử tự động, kiểm soát đồng thời lạc quan bằng `xmin` và khóa chống tranh chấp giới hạn WIP).
> - Tối ưu hóa hiệu năng cơ sở dữ liệu và mở rộng ngang lên cụm đa bản sao API (`Nginx + API x2 + Redis Backplane`): giảm `[điền số thật]%` số lượng truy vấn SQL/giây nhờ bộ nhớ đệm phân tán có cơ chế vô hiệu hóa tức thì và hệ thống chỉ mục Partial/GIN/HNSW trên PostgreSQL; nâng thông lượng chịu tải tối đa từ `[điền số thật] RPS` lên `[điền số thật] RPS` và giảm độ trễ `p95` trên tập dữ liệu `[điền số thật]` công việc từ `[điền số thật] ms` xuống `[điền số thật] ms`.
> - Đảm bảo độ tin cậy thời gian thực và khả năng chịu lỗi dịch vụ ngoài: duy trì ổn định `[điền số thật]` kết nối SignalR WebSocket đồng thời với độ trễ phát sóng `p95` đạt `[điền số thật] ms`, tích hợp Transactional Outbox (`FOR UPDATE SKIP LOCKED` / RabbitMQ) và Polly Circuit Breaker giúp hệ thống vận hành không gián đoạn (`0%` lỗi 500) ngay cả khi giả lập sự cố mất kết nối Redis hoặc gián đoạn dịch vụ AI bên ngoài.
