# Kế hoạch Tổng hợp: Chuẩn hóa Thành viên Phòng ban (`DepartmentMembersModal`) & Thông báo Email Offline

> **Trạng thái:** Bản kế hoạch chi tiết sau khi khảo sát code thật (`Backend` + `Frontend`) và đối chiếu dữ liệu thật trên PostgreSQL (`beepm`). **Chưa sửa code, chưa ghi DB** — chờ duyệt để triển khai.

---

## PHẦN 1: Vì sao `DepartmentMembersModal.tsx` đang rối / sai dữ liệu & Kế hoạch xử lý

### 1.1. 6 nguyên nhân gốc phát hiện từ DB `beepm` và Source Code

| # | Vấn đề thực tế đang xảy ra | Bằng chứng trong DB / Code | Hậu quả trên UI |
|---|---|---|---|
| **1** | **Lệch dữ liệu giữa `DepartmentMembers` và `EmployeeProfiles` (1 người nằm ở 2 phòng)** | Trong DB `beepm`, phòng `ENGINEERING` có **21** `DepartmentMembers` nhưng chỉ có **20** `EmployeeProfiles`: tài khoản `tranhiep2` có hồ sơ ở `EXEC` (`Head`) nhưng vẫn còn dòng active `ENGINEERING:Member`. | Mở phòng `ENGINEERING` thấy lẫn cả người của `EXEC`. Nguy hiểm hơn: nếu sửa Chức danh người đó ở modal `ENGINEERING`, FE gọi `updateEmployee` với `departmentId: member.departmentId` (`DepartmentMembersModal.tsx:199-207`) → **âm thầm chuyển phòng của họ sang `ENGINEERING`**! |
| **2** | **Chức danh (`Position`) của nhân viên cũ đang gắn lệch phòng ban + lẫn tài khoản Locked** | Trong `ENGINEERING`: `ggsg` giữ chức vụ *Chuyên viên nhân sự* (của `HR`), `gsgsgs` giữ *Kế toán viên* (của `FINANCE`), `sfsgsgsg` giữ *Kỹ sư kiểm thử* (của `QA`), `minhhiep` là `Member` nhưng mang chức danh *Phó phòng*, `eteeyeye` đang `Status = Locked` vẫn hiện như nhân viên active. | Nhìn bảng thấy phòng Phần mềm lại có Kế toán viên, Nhân sự, Phó phòng (nhưng vai trò là Thành viên) → rất rối và thiếu tin cậy. |
| **3** | **Đổi Chức danh trong Modal làm ghi đè sai `JoinedDate` của hồ sơ nhân sự** | `GetDepartmentMembersQueryHandler.cs:79-81` trả `JoinedDate` của bảng `DepartmentMembers` (ngày vào phòng), nhưng `handleUpdatePosition` (`DepartmentMembersModal.tsx:205`) lại gửi giá trị đó đè vào `EmployeeProfile.JoinedDate` (ngày vào công ty). | Sai lệch ngày gia nhập công ty của nhân viên mỗi khi đổi chức danh từ trang Phòng ban. |
| **4** | **Xóa thành viên khỏi phòng ban (`RemoveMember`) chưa đồng bộ `EmployeeProfile` & `ManagerUserId`** | `RemoveDepartmentMemberCommandHandler.cs:69-92` chỉ set `DepartmentMember.IsActive = false`, không dọn `Department.ManagerUserId` và không xử lý `EmployeeProfile.DepartmentId`. | Xóa ở `/departments` xong nhưng sang `/employees` người đó vẫn hiện thuộc phòng ban cũ. |
| **5** | **Khối "Thêm nhân viên vào phòng ban" luôn rỗng & link điều hướng bị hỏng** | `EmployeeProfile.DepartmentId` bắt buộc khi tạo/duyệt nhân viên → toàn DB có **0** nhân viên trống phòng ban; dropdown luôn bị disable. Ngoài ra link `<a href="#/employees">` (`dòng 394`) dùng `#` trong khi `App.tsx` dùng `BrowserRouter` nên bấm không chuyển trang. | Chiếm 1/3 chiều cao modal bởi một form không bao giờ chọn được; bấm link hướng dẫn thì không chạy. |
| **6** | **Giao diện `size="lg"` chật, lặp thông tin & chưa ẩn nút với `Member`** | Ô *Vai trò phòng ban* hiển thị cả `Badge` lẫn `Select` trùng nội dung trên cùng 1 dòng; modal rộng 800px bị ép cột; chưa có ô tìm kiếm/lọc trong modal (phòng 20+ người phải lật từng trang); nhân viên thường (`Member`) vẫn thấy nút Xóa thùng rác (bấm vào mới báo 403). | Bảng chật, rối mắt, trải nghiệm phân quyền trên UI chưa sạch. |

---

### 1.2. Kế hoạch sửa & tối ưu `DepartmentMembersModal`

#### Bước A1 — Backend: Chuẩn hóa nguồn dữ liệu & API đổi Chức danh an toàn
1. **Đồng bộ 1 nguồn sự thật cho danh sách thành viên phòng ban (`GetDepartmentMembersQueryHandler.cs`):**
   - Chỉ trả về thành viên đang active mà `EmployeeProfile` chưa bị xóa (`!ep.IsDeleted`) và thuộc đúng `DepartmentId` đó (hoặc tự động bỏ qua bản ghi `DepartmentMembers` mồ côi của phòng cũ), kèm thêm trường `UserStatus` (`Active` / `Locked` / `Inactive`) và `PositionCode`.
2. **Tạo endpoint chuyên biệt đổi Chức danh thành viên phòng ban:**
   - Thêm `PATCH /api/v1/departments/{departmentId}/members/{userId}/position` (`UpdateDepartmentMemberPositionCommand`):
     - Chỉ cập nhật đúng `EmployeeProfile.PositionId` (kiểm tra `Position.DepartmentId == null || Position.DepartmentId == departmentId`).
     - Không đụng tới `Email`, `FullName`, `EmployeeCode`, `JoinedDate` hay `DepartmentId` (chấm dứt lỗi ghi đè ngày vào công ty và lỗi nhảy nhầm phòng ban).
     - Áp dụng chung quy tắc: `Admin` / `HR` / `Head` sửa được mọi thành viên trong phòng; `DeputyHead` sửa được `Member` và chính mình, chặn sửa `Head`.
3. **Rà soát hành vi "Xóa khỏi phòng ban" (`RemoveDepartmentMemberCommandHandler.cs`):**
   - Vì mỗi nhân viên trong hệ thống bắt buộc thuộc 1 phòng ban (`EmployeeProfile.DepartmentId` là `Guid` không null), không nên cho "xóa lơ lửng" làm lệch 2 bảng. Đổi thao tác này thành **"Điều chuyển phòng ban"** (chuyển sang trang `/employees` hoặc chọn phòng ban đích để chuyển), hoặc chặn xóa trực tiếp nếu nhân viên vẫn đang có hồ sơ chính tại phòng đó với hướng dẫn rõ ràng.

#### Bước A2 — Dọn dữ liệu lệch hiện có trong DB `beepm` (Script SQL có Transaction kiểm tra trước)
1. Đánh dấu `IsActive = false` cho các dòng `DepartmentMembers` bị lệch với `EmployeeProfiles.DepartmentId` (như dòng thừa `tranhiep2` ở `ENGINEERING`).
2. Chuẩn hóa lại các nhân viên trong `ENGINEERING` đang mang nhầm `Position` của phòng khác (`HR_SPECIALIST`, `ACCOUNTANT`, `QA_ENGINEER`) hoặc tên chức vụ test (`MANAGER2`) về chức vụ dùng chung (`STAFF`) hoặc chức vụ đúng của `ENGINEERING`.

#### Bước A3 — Tối ưu giao diện `DepartmentMembersModal.tsx`
1. **Mở rộng modal lên `size="xl"`** để bảng 5 cột thoáng, không bị gãy dòng.
2. **Thanh công cụ gọn nhẹ ở đầu danh sách:**
   - Thêm ô **Tìm nhanh** (theo tên, mã NV, email) + bộ lọc **Vai trò** (`Tất cả` / `Trưởng phòng` / `Phó phòng` / `Thành viên`) ngay trên bảng.
   - Hiển thị 3 chip thống kê nhỏ: `Tổng thành viên`, `Trưởng/Phó phòng`, `Thành viên`.
3. **Bỏ sự trùng lặp giữa Badge và Dropdown:**
   - **Nếu người xem có quyền sửa** (`canChangeDepartmentRole` / `canEditRowPosition`): chỉ hiển thị **1 Dropdown gọn có màu viền/icon theo vai trò**, không hiện thêm Badge lặp lại bên cạnh.
   - **Nếu người xem không có quyền sửa** (ví dụ `Member`, hoặc `DeputyHead` nhìn dòng `Head`): chỉ hiển thị **Badge sạch sẽ**, ẩn hoàn toàn dropdown và ẩn cột/nút Hành động xóa nếu không có quyền.
4. **Thay khối form "Thêm nhân viên" luôn bị khóa bằng thanh điều hướng đúng nghiệp vụ:**
   - Chỉ hiện khối thêm nhanh khi thực sự có `availableEmployees.length > 0`; ngược lại hiển thị một banner gọn với nút `useNavigate()` chuyển đúng sang `/employees` (sửa hẳn lỗi `<a href="#/employees">` không hoạt động trên `BrowserRouter`) để **Tạo nhân viên / Duyệt tài khoản chờ / Điều chuyển phòng ban**.
5. **Hiển thị trạng thái tài khoản:** Nếu thành viên có `UserStatus == Locked`, gắn badge nhỏ `Đã khóa` cạnh tên để Trưởng/Phó phòng nhận biết ngay.

---

## PHẦN 2: Rà soát `PLAN_EXTERNAL_NOTIFICATION_EMAIL.md` & Kế hoạch hoàn chỉnh

### 2.1. Đánh giá Plan cũ so với Source Code thật (6 điểm cần điều chỉnh)

| Hạng mục trong Plan cũ | Thực tế kiểm tra trong Codebase | Cách điều chỉnh chuẩn |
|---|---|---|
| **1. Ghi rằng gửi qua `OutboxWorker`** | `Program.cs:327` **không** đăng ký `OutboxWorker` (`OutboxChannel`), mà đăng ký **`OutboxProcessorService`** đọc bảng `OutboxMessages` trong PostgreSQL và publish MediatR `INotification` (kèm retry + timeout 30s + dead-letter). | Tạo `NotificationEmailQueuedIntegrationEvent : INotification` và lưu vào bảng `OutboxMessages` để `OutboxProcessorService` xử lý bền vững. |
| **2. Ghi rằng "Online SignalR thì không gửi Email"** | `IChatConnectionTracker.IsUserOnline(userId)` đang nằm ở `EnterpriseTaskManagement.API`, `Infrastructure` chưa gọi trực tiếp được. Ngoài ra nếu user treo tab nền mà bỏ hẳn email sẽ dễ sót việc quan trọng. | Đưa interface `IUserPresenceTracker` xuống `Application` (implement bởi `ChatConnectionTracker`). Với user **Offline/Logout**: gửi Email ngay. Với user **Online**: tạo Outbox message có độ trễ ngắn (hoặc kiểm tra khi xử lý: nếu thông báo vẫn **chưa đọc `IsRead == false`** và user đã rời mạng thì gửi, đã đọc rồi thì bỏ qua). |
| **3. Mở cài đặt `EmailNotificationEnabled`** | Phát hiện **bug hiện hữu** tại `NotificationsController.cs:245,283`: khi lưu settings lần đầu, code đang gọi `setting.Update(email: false, ...)` → **âm thầm tắt Email của user**! | Sửa `UpdateNotificationSettingsRequest` nhận `bool? EmailNotificationEnabled`, mặc định `true` khi tạo mới, và trả trường `emailNotificationEnabled` ở `GET /api/notifications/settings`. |
| **4. Link CTA trong Email mở thẳng Task sau khi Login** | Hiện tại **chưa chạy được** khi đã Logout: `ProtectedRoute.tsx:64-70` chỉ lưu `location.pathname` (làm mất `?boardId=...&taskId=...`), và `Login.tsx:138` hardcode `navigate('/dashboard')`! | Sửa `ProtectedRoute.tsx` lưu `from: location.pathname + location.search` (hoặc `?redirect=...`) và sửa `Login.tsx` điều hướng về đúng URL `from` (chỉ chấp nhận internal path bắt đầu bằng `/` để chống Open Redirect). |
| **5. Địa chỉ Email giả `@example.invalid` & tài khoản Locked** | DB `beepm` có hơn 20 user demo đuôi `@example.invalid` và user `Locked`. Nếu gửi thật qua Gmail SMTP sẽ bị bounce hàng loạt, dễ khóa tài khoản Gmail gửi đi. | Trước khi xếp hàng gửi Email: bắt buộc lọc `User.Status == Active`, `!User.IsDeleted`, email hợp lệ và **bỏ qua** các domain test (`.invalid`, `.test`, `.example`, `.local`). |
| **6. Mã `NotificationCode` trong Plan cũ** | Plan cũ viết `COMMENT_MENTION`, `TASK_REVIEW_REQUESTED`; code thật trong `NotificationSettingPolicy.cs` dùng `TASK_MENTIONED`, `TASK_REPLY_MENTIONED`, `TASK_SUBMITTED_FOR_REVIEW`, `TASK_ASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `PROJECT_MEMBER_ADDED`, `TASK_DUE_SOON`, `TASK_OVERDUE`. | Dùng đúng bộ mã trong `NotificationSettingPolicy` để đồng bộ 100% giữa In-app, Web Push và Email. |

---

### 2.2. Thiết kế chi tiết luồng Thông báo Email (Triển khai gọn, an toàn, không làm chậm API)

#### Bước B1 — Cấu hình & Chính sách gửi Email (`NotificationEmailOptions` + `NotificationSettingPolicy`)
- Thêm cấu hình trong `appsettings.json`:
  - `Notifications:EmailEnabled` (`bool`, mặc định `true` khi SMTP đã cấu hình, có thể tắt nhanh khi test local).
  - `Notifications:FrontendBaseUrl` (ví dụ `http://localhost:5173` ở local, domain thật khi lên VPS).
- Mở rộng `NotificationSettingPolicy.IsEmailEnabled(setting, notificationCode, type)`:
  - Kiểm tra `setting?.EmailNotificationEnabled ?? true`.
  - Chỉ bật gửi Email tức thời cho **nhóm sự kiện quan trọng**:
    1. **Công việc được giao / tạo mới có giao người:** `TASK_ASSIGNED`
    2. **Nhắc tên trong trao đổi công việc:** `TASK_MENTIONED`, `TASK_REPLY_MENTIONED` (tôn trọng cờ `MentionNotificationEnabled`)
    3. **Luồng duyệt công việc:** `TASK_SUBMITTED_FOR_REVIEW`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_REOPENED`
    4. **Dự án:** `PROJECT_MEMBER_ADDED`
    5. **Nhắc hạn / Quá hạn:** `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_Overdue` (tôn trọng cờ `TaskReminderEnabled`)
  - **Không gửi Email** cho các thao tác nhiễu: kéo cột bình thường, sửa mô tả nhỏ, tick checklist, chat liên tục.

#### Bước B2 — Xếp hàng gửi nền qua `OutboxMessages` & `OutboxProcessorService`
1. Tạo `IUserPresenceTracker` ở `Application` để `ChatConnectionTracker` (Singleton) cung cấp `IsUserOnline(Guid userId)`.
2. Trong `NotificationService.SendToUsersAsync`:
   - Sau khi lưu `Notification` + `NotificationRecipient` (chống trùng sẵn bằng `DeduplicationKey`), lọc ra các `userId` đủ điều kiện nhận Email:
     - `NotificationSettingPolicy.IsEmailEnabled(...) == true`
     - User `Active`, có email thật (không phải `*.invalid` / `*.test`)
     - User đang **không online** trên SignalR (`!_presenceTracker.IsUserOnline(userId)`).
   - Với mỗi người nhận hợp lệ, thêm bản ghi `OutboxMessage` (`SendNotificationEmailIntegrationEvent`) và lưu xuống DB. Nhờ đó API `POST /api/v1/tasks` **không phải chờ SMTP** (vẫn phản hồi ngay lập tức).
3. Handler `SendNotificationEmailIntegrationEventHandler` (chạy ngầm trong `OutboxProcessorService`):
   - Kiểm tra lại lần cuối trước khi gửi SMTP: nếu user vừa vào web và **đã đọc thông báo đó rồi (`IsRead == true`)** thì bỏ qua không gửi mail thừa.
   - Render HTML Email gọn đẹp mang thương hiệu **MH Work** (Tiêu đề, Nội dung, Người thao tác, Thời gian, Nút **"Xem công việc trên MH Work"** trỏ tới `{FrontendBaseUrl}{DeepLinkUrl}`, và dòng chú thích cách tắt nhận email tại trang Cài đặt).
   - Gửi qua `IEmailService.SendEmailAsync`. Nếu SMTP chập chờn, `OutboxProcessorService` tự động retry theo `MaxRetry` có sẵn.

#### Bước B3 — Cập nhật API Cài đặt & Giao diện Frontend (`Settings.tsx` + Deep-link Login)
1. **Backend `NotificationsController.cs`:**
   - Sửa bug `email: false` thành đọc/lưu đúng `EmailNotificationEnabled` trong `GET /api/notifications/settings` và `PUT /api/notifications/settings`.
2. **Frontend `Settings.tsx` (Tab Thông báo):**
   - Thêm switch **"Thông báo qua Email (Gmail) khi không trực tuyến"** (`emailNotificationEnabled`), giải thích rõ: *"Nhận email khi được giao việc mới, nhắc tên (@mention), duyệt công việc hoặc sắp đến hạn lúc bạn không mở ứng dụng."*
3. **Frontend `ProtectedRoute.tsx` & `Login.tsx`:**
   - Giữ nguyên đầy đủ `pathname + search` khi chuyển hướng sang `/login`, và sau khi đăng nhập thành công (nếu không bị ép đổi mật khẩu lần đầu) tự động mở thẳng đúng URL dự án & popup chi tiết `taskId` từ link trong Gmail.

*(Ghi chú: Tính năng **Daily Digest — Email tổng hợp cuối ngày** nên tách làm Giai đoạn mở rộng tùy chọn sau khi luồng Email tức thời qua Outbox đã chạy ổn định trên môi trường thật.)*

---

## PHẦN 3: Thứ tự triển khai đề xuất & Checklist kiểm thử

1. **Đợt 1 — Sửa sạch dữ liệu & tối ưu UI `DepartmentMembersModal`**
   - Cập nhật Backend (`GetDepartmentMembers`, `PATCH .../position`, đồng bộ `RemoveMember`), chạy script dọn dữ liệu lệch trong `beepm`, nâng cấp UI `DepartmentMembersModal.tsx`.
   - **Kiểm thử:** Mở modal phòng `ENGINEERING` bằng `Admin`, `Head` (`gdgdgd`), `DeputyHead` (`demo_engineering_manager`) và `Member`: số lượng khớp 100% với `/employees`, không lẫn người phòng khác, đổi chức danh không làm hỏng `JoinedDate`, UI `xl` có tìm kiếm/lọc mượt.
2. **Đợt 2 — Triển khai Thông báo Email Offline qua Outbox & Deep-link Login**
   - Cập nhật `IUserPresenceTracker`, `NotificationSettingPolicy`, `NotificationService` -> `OutboxMessages`, `SendNotificationEmailIntegrationEventHandler`, sửa `NotificationsController`, `Settings.tsx`, `ProtectedRoute.tsx`, `Login.tsx`.
   - **Kiểm thử:**
     - Tạo & giao task cho user đang mở web → chỉ nhảy chuông SignalR, **không** gửi Email.
     - Tạo & giao task cho user đã **Logout** (email Gmail thật) → `OutboxProcessorService` gửi Email HTML trong vài giây; bấm nút trong Gmail → đăng nhập xong tự mở thẳng đúng bảng Kanban & chi tiết Task đó.
     - Tắt công tắc Email trong `Settings` → không gửi Email nữa.
     - User demo `@example.invalid` hoặc `Locked` → tự động bỏ qua, không gọi SMTP.
     - Chạy full `dotnet test` + `npx tsc --noEmit` + `npm run build`.
