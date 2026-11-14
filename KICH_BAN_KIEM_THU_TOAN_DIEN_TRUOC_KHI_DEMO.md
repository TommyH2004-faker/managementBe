# KỊCH BẢN KIỂM THỬ TOÀN DIỆN HỆ THỐNG TRƯỚC KHI BẢO VỆ
**(End-to-End Testing Checklist & Demo Readiness Guide)**

> **Mục tiêu:** Rà soát và kiểm thử từng tính năng từ Đăng ký, Đăng nhập, Phân quyền, Dự án, Kanban Realtime, Chat, AI Chatbot đến Dashboard và Logs để đảm bảo **hệ thống vận hành mượt mà 100%, không phát sinh lỗi bất ngờ khi demo trước Hội đồng / Giảng viên**.

---

## 0. BƯỚC CHUẨN BỊ MÔI TRƯỜNG & DỮ LIỆU TEST

### 0.1. Kiểm tra dịch vụ hoạt động
- [ ] **PostgreSQL Database:** Container Docker hoặc dịch vụ Postgres cục bộ đang chạy (Port `5432`).
- [ ] **Backend (.NET 8):** Khởi chạy thành công (`http://localhost:5000` hoặc cổng bạn cấu hình), console hiển thị `Cơ sở dữ liệu đã sẵn sàng!`.
- [ ] **Frontend (React 19):** Chạy `npm run dev` tại `D:\FeManagement` (`http://localhost:5173`) hoặc truy cập qua link Production.
- [ ] **Kết nối mạng:** Kết nối mạng Internet ổn định (ưu tiên phát 4G/5G cá nhân) để đảm bảo tính năng Gemini AI và gửi Gmail SMTP thông suốt.

### 0.2. Chuẩn bị 3 tài khoản kiểm thử đại diện 3 cấp bậc
| Vai trò (Role) | Email test | Mật khẩu mẫu | Mục đích kiểm thử |
| :--- | :--- | :--- | :--- |
| **Quản trị viên (Admin)** | `admin@etm.com` | `Admin@123456` | Toàn quyền cấu hình hệ thống, phòng ban, phân quyền Role/Permission, xem thống kê toàn công ty. |
| **Trưởng phòng / PM (Manager)** | `manager@etm.com` | `Manager@123456` | Quản lý dự án, giao việc, kéo thả Kanban, duyệt công việc, chat nhóm. |
| **Nhân viên (Employee)** | `employee@etm.com` | `Employee@123456` | Nhận việc, cập nhật tiến độ checklist, bình luận, chat 1-1, hỏi AI trong phạm vi cá nhân. |

---

## 1. PHÂN HỆ XÁC THỰC, BẢO MẬT & QUẢN LÝ PHIÊN (AUTH & SECURITY)

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-01** | **Đăng ký tài khoản mới** | 1. Mở trang `/register`.<br>2. Nhập họ tên, email thật, mật khẩu.<br>3. Bấm **Đăng ký**. | Email Gmail thật chưa có trong hệ thống; Mật khẩu $\ge$ 8 ký tự. | Hệ thống thông báo gửi mã xác thực thành công; Hòm thư Gmail nhận được email chứa mã OTP kích hoạt. | [ ] |
| **TC-02** | **Xác thực OTP Email** | 1. Nhập mã OTP nhận được từ email vào form xác thực.<br>2. Bấm **Xác nhận**. | Mã OTP 6 số. | Kích hoạt tài khoản thành công; Chuyển hướng sang trang Đăng nhập. Bảng `EmailVerifications` cập nhật trạng thái `IsUsed = true`. | [ ] |
| **TC-03** | **Đăng nhập thành công** | 1. Mở trang `/login`.<br>2. Nhập Email và Mật khẩu chính xác.<br>3. Bấm **Đăng nhập**. | Tài khoản Admin / Employee đã kích hoạt. | Đăng nhập thành công; Hệ thống cấp `AccessToken` và `RefreshToken`; Chuyển hướng vào màn hình Dashboard đúng quyền. | [ ] |
| **TC-04** | **Đăng nhập sai & Chống Brute-Force** | 1. Nhập đúng Email nhưng gõ sai mật khẩu liên tiếp 5 lần. | Mật khẩu sai. | Sau lần thứ 5, tài khoản bị tạm khóa (`LockoutEndAt`), hệ thống từ chối đăng nhập và hiển thị thông báo thời gian mở khóa còn lại. | [ ] |
| **TC-05** | **Quên mật khẩu & Đặt lại mật khẩu** | 1. Tại trang đăng nhập, bấm **Quên mật khẩu**.<br>2. Nhập email đăng ký -> Bấm **Gửi yêu cầu**.<br>3. Kiểm tra Gmail lấy link/mã token -> Đổi mật khẩu mới. | Email tài khoản hợp lệ; Mật khẩu mới. | Gmail nhận được email khôi phục; Đặt lại mật khẩu thành công; Đăng nhập được bằng mật khẩu mới. | [ ] |
| **TC-06** | **Quản lý Phiên thiết bị (`Sessions`)** | 1. Đăng nhập tài khoản trên 2 trình duyệt khác nhau (VD: Chrome và Edge/Tab ẩn danh).<br>2. Vào trang **Cài đặt -> Quản lý phiên**.<br>3. Bấm **Thu hồi / Đăng xuất thiết bị kia**. | 2 phiên trình duyệt đang hoạt động. | Danh sách hiển thị đúng 2 thiết bị kèm IP và trình duyệt; Khi bấm thu hồi, tab trình duyệt kia bị đá về trang Login khi gọi API tiếp theo. | [ ] |
| **TC-07** | **Đổi mật khẩu & Thu hồi phiên** | 1. Đăng nhập -> Vào **Hồ sơ cá nhân -> Đổi mật khẩu**.<br>2. Nhập mật khẩu cũ và mật khẩu mới. | Mật khẩu cũ đúng; Mật khẩu mới thỏa mãn độ mạnh. | Đổi mật khẩu thành công; Toàn bộ các phiên đăng nhập cũ trên thiết bị khác tự động bị hủy hiệu lực. | [ ] |

---

## 2. PHÂN HỆ TỔ CHỨC, NHÂN SỰ & PHÂN QUYỀN ĐỘNG (HR & RBAC)

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-08** | **Tạo mới & Quản lý Phòng ban** | 1. Dùng tài khoản Admin vào mục **Phòng ban** (`/departments`).<br>2. Bấm **Thêm phòng ban**.<br>3. Nhập tên, mô tả, chọn Trưởng phòng. | Tên phòng ban: `Phòng Kỹ Thuật Công Nghệ`. | Phòng ban mới xuất hiện trong danh sách; Trưởng phòng được gán quyền quản lý phòng ban. | [ ] |
| **TC-09** | **Quản lý Chức vụ & Cấp bậc** | 1. Vào danh mục **Chức vụ** (`/positions`).<br>2. Tạo mới chức vụ (VD: `Senior Backend Developer`, Level: `3`). | Tên chức vụ, hệ số cấp bậc. | Lưu thành công; Hiển thị trong danh sách chọn khi bổ nhiệm nhân viên. | [ ] |
| **TC-10A** | **Tạo Hồ sơ Nhân sự mới (Email chưa có tài khoản)** | 1. Vào danh sách **Nhân viên** (`/employees`) -> Bấm **Thêm nhân viên**.<br>2. Nhập mã NV, họ tên, email mới tinh, chọn phòng ban + chức vụ. | Email mới chưa từng đăng ký. | Hệ thống tự động tạo tài khoản `User` + mật khẩu tạm gửi qua Email + tạo `EmployeeProfile` và `DepartmentMember`. | [ ] |
| **TC-10B** | **HR Onboard Tài khoản Tự đăng ký (Giống Jira)** | 1. Vào **Nhân viên** (`/employees`) -> Bấm **Thêm nhân viên**.<br>2. Nhập đúng **Email vừa tự đăng ký ở TC-01**, chọn phòng ban + chức vụ. | Email đã đăng ký ở TC-01. | Hệ thống **liên kết trực tiếp hồ sơ nhân sự & phòng ban vào tài khoản có sẵn** (`LinkedExistingAccount = true`), giữ nguyên mật khẩu cũ của user, từ đó thêm vào Dự án/Kanban bình thường. | [ ] |
| **TC-11** | **Tạo Role & Gán Permission động** | 1. Vào trang **Quản trị Quyền** (`/roles` & `/permissions`).<br>2. Bấm **Tạo vai trò mới** (VD: `Project Quality Auditor`).<br>3. Tích chọn các quyền cụ thể (`Project.View`, `Task.Audit`). | Tên Role mới, danh sách Permission được tích. | Role mới được lưu vào CSDL; Gán role này cho nhân viên thì nhân viên đó lập tức có các quyền tương ứng. | [ ] |
| **TC-12** | **Kiểm tra chặn quyền truy cập (Permission Check)** | 1. Đăng nhập bằng tài khoản **Nhân viên (Employee)** không có quyền `Department.Delete`.<br>2. Thử truy cập trang cấu hình phòng ban hoặc gọi API xóa. | Tài khoản quyền thấp. | Nút xóa bị ẩn trên UI; Nếu cố tình gọi API thì nhận về mã lỗi `403 Forbidden`. | [ ] |

---

## 3. PHÂN HỆ QUẢN LÝ DỰ ÁN (PROJECT LIFECYCLE)

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-13** | **Khởi tạo Dự án mới** | 1. Vào mục **Dự án** (`/projects`) -> Bấm **Tạo dự án**.<br>2. Nhập tên dự án, phòng ban phụ trách, ngày bắt đầu, ngày kết thúc dự kiến, mức độ ưu tiên. | Tên dự án: `Triển khai Hệ thống ERP 2026`, Ưu tiên: `High`. | Dự án tạo thành công; Tự động khởi tạo bảng Kanban mặc định; Trạng thái dự án là `Planning` hoặc `Active`. | [ ] |
| **TC-14** | **Thêm thành viên vào Dự án** | 1. Mở chi tiết dự án -> Vào tab **Thành viên**.<br>2. Bấm **Thêm thành viên**.<br>3. Chọn nhân viên và vai trò trong dự án (`ProjectManager`, `Member`). | Chọn tài khoản `employee@etm.com`. | Thành viên xuất hiện trong dự án; Tài khoản nhân viên đăng nhập vào sẽ thấy dự án này trong danh sách của mình. | [ ] |
| **TC-15** | **Gửi lời mời tham gia dự án** | 1. Bấm **Mời thành viên qua Email**.<br>2. Nhập email nhân sự. | Email nhân sự. | Tạo bản ghi trong `ProjectInvitations`; Nhân sự nhận được thông báo chấp nhận/từ chối lời mời. | [ ] |
| **TC-16** | **Chuyển trạng thái Vòng đời Dự án** | 1. Tại trang Cài đặt dự án, chuyển trạng thái từ `Active` sang `Completed` hoặc `OnHold`. | Chọn trạng thái mới. | Trạng thái dự án cập nhật; Dashboard phản ánh đúng số dự án hoàn thành. | [ ] |

---

## 4. PHÂN HỆ BẢNG KANBAN & CÔNG VIỆC THỜI GIAN THỰC (KANBAN & TASKS)

> [!IMPORTANT]
> **Đây là phân hệ trọng tâm khi demo.** Chuẩn bị sẵn **2 trình duyệt song song** (Trình duyệt A đăng nhập Quản lý, Trình duyệt B đăng nhập Nhân viên) cùng mở vào trang Kanban của 1 dự án.

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-17** | **Thêm Cột Kanban mới** | 1. Trên bảng Kanban, cuộn sang phải bấm **+ Thêm cột**.<br>2. Nhập tên: `Kiểm thử UAT`. | Tên cột mới. | Cột mới xuất hiện trên bảng Kanban; CSDL lưu bản ghi `KanbanColumns`. | [ ] |
| **TC-18** | **Tạo Công việc mới (Task)** | 1. Bấm **+ Thêm task** ở cột `To Do`.<br>2. Nhập tiêu đề, mô tả, hạn chót (Deadline), độ ưu tiên (`Urgent`), người thực hiện (`Assignee`). | Tiêu đề: `Viết Unit Test API Auth`. | Thẻ task xuất hiện ngay trên cột; Người được giao việc nhận được thông báo chuông. | [ ] |
| **TC-19** | **KÉO THẢ KANBAN REALTIME (TEST 2 TAB)** | 1. Mở 2 tab/trình duyệt cạnh nhau cùng xem bảng Kanban.<br>2. **Tại Tab A:** Kéo thẻ task từ cột `To Do` thả sang cột `In Progress` hoặc đổi vị trí giữa 2 thẻ.<br>3. Quan sát màn hình **Tab B**. | Thao tác chuột kéo thả. | **Tab B tự động di chuyển thẻ task sang cột mới ngay lập tức mà không cần bấm F5!** CSDL cập nhật `PositionIndex` số thực chuẩn $O(1)$. | [ ] |
| **TC-20** | **Quản lý Checklist trong Task** | 1. Bấm mở chi tiết công việc.<br>2. Tạo Checklist: `Các bước thực hiện`.<br>3. Thêm 3 mục con -> Tích chọn hoàn thành 1 mục. | Tên checklist, tên item. | Tiến độ tự động nhảy `%` hoàn thành (VD: 33%); Bảng ngoài Kanban hiển thị tỷ lệ `1/3`. | [ ] |
| **TC-21** | **Gắn Nhãn màu (Labels)** | 1. Trong modal chi tiết task, bấm chọn **Nhãn**.<br>2. Chọn nhãn màu đỏ (`Bug`) hoặc xanh lá (`Feature`). | Chọn nhãn. | Thẻ công việc ngoài bảng Kanban đổi màu/hiển thị huy hiệu nhãn trực quan. | [ ] |
| **TC-22** | **Thảo luận & Bình luận (Comments)** | 1. Nhập nội dung thảo luận trong chi tiết task.<br>2. Bấm **Gửi bình luận**. | Bình luận: *"Đã hoàn thành review PR #12"*. | Bình luận hiển thị ngay lập tức kèm ảnh đại diện, tên người gửi và thời gian thực. | [ ] |
| **TC-23** | **Tải tệp đính kèm (Upload Cloudinary)** | 1. Tại mục Đính kèm tệp, bấm tải lên 1 file ảnh (JPG/PNG).<br>2. Kiểm tra ảnh tải lên thành công. | File ảnh dung lượng < 10MB. | File được upload an toàn lên **Cloudinary**; Giao diện hiển thị thumbnail ảnh xem trước (preview) và cho phép bấm tải về. | [ ] |

---

## 5. PHÂN HỆ GIAO TIẾP THỜI GIAN THỰC & THÔNG BÁO (CHAT & NOTIFICATIONS)

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-24** | **Chat cá nhân 1-1 Realtime** | 1. Mở 2 tab (User A và User B) vào mục **Tin nhắn** (`/messages`).<br>2. User A chọn User B và gõ tin nhắn -> Bấm **Gửi**.<br>3. Quan sát màn hình User B. | Nội dung tin nhắn text. | **User B nhận được tin nhắn ngay lập tức (Realtime)**; Âm thanh/badge tin nhắn mới nhảy số; Trạng thái hiển thị đã gửi. | [ ] |
| **TC-25** | **Trạng thái Đã xem & Online/Offline** | 1. Khi User B bấm vào hội thoại đọc tin nhắn.<br>2. Quan sát màn hình User A. | Thao tác mở xem tin. | Tin nhắn tại màn hình User A chuyển sang trạng thái **Đã xem** (`ReadReceipt`); Trạng thái chấm xanh Online hiển thị chuẩn xác. | [ ] |
| **TC-26** | **Tạo Nhóm Chat & Chat Nhóm** | 1. Bấm **Tạo nhóm mới** -> Đặt tên nhóm: `Đội ngũ Backend Dự án ERP`.<br>2. Thêm 3 thành viên vào nhóm.<br>3. Gửi tin nhắn trong nhóm. | Tên nhóm, danh sách thành viên. | Toàn bộ các thành viên trong nhóm đều nhận được tin nhắn thời gian thực qua SignalR. | [ ] |
| **TC-27** | **Chuông thông báo Realtime (Bell Icon)** | 1. User A tạo task mới và giao cho User B.<br>2. Quan sát biểu tượng chuông thông báo trên thanh Header của User B. | Giao việc cho user khác. | Biểu tượng chuông của User B nhảy số đỏ `(1)` kèm thông báo nổi (Toast/Notification): *"Bạn được giao công việc mới: ..."*. | [ ] |
| **TC-28** | **Gửi Email ngầm qua Transactional Outbox** | 1. Thực hiện hành động phát sinh email (đăng ký tài khoản hoặc giao task quan trọng).<br>2. Kiểm tra log Backend. | Thao tác người dùng. | API phản hồi ngay lập tức; Bảng `OutboxMessages` ghi nhận sự kiện; Sau 1-2 giây, Background Worker xử lý và hòm thư Gmail người nhận nhận được email. | [ ] |

---

## 6. PHÂN HỆ TRỢ LÝ ẢO AI CHATBOT (HYBRID RAG & ZERO-TRUST)

> [!TIP]
> **Điểm ăn tiền nhất với giảng viên:** Chứng minh AI hiểu câu hỏi tiếng Việt, truy vấn số liệu chính xác bằng SQL (không bịa số) và tuân thủ chặt chẽ quyền dữ liệu của người hỏi.

| Mã TC | Tên chức năng | Câu hỏi mẫu test | Phân quyền người test | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-29** | **AI Thống kê Công việc Cá nhân (SQL)** | *"Tôi đang có bao nhiêu công việc chưa hoàn thành?"* | Đăng nhập tài khoản **Nhân viên (Employee)** | AI phân luồng sang Text-to-SQL; Tự động tiêm điều kiện `AssigneeId = CurrentUserId`; Trả lời con số chính xác 100% khớp với bảng task của nhân viên đó. | [ ] |
| **TC-30** | **AI Thống kê Tiến độ Dự án (Manager)** | *"Dự án ERP đang có bao nhiêu task, tỷ lệ hoàn thành là bao nhiêu %?"* | Đăng nhập tài khoản **Quản lý (Manager)** | AI sinh truy vấn `COUNT` và `AVG` trên dự án ERP; Trả về số liệu chi tiết theo từng trạng thái (*To Do, In Progress, Done*). | [ ] |
| **TC-31** | **AI Tìm kiếm Ngữ nghĩa (Semantic Vector)** | *"Tìm cho tôi những công việc nào liên quan đến bảo mật hoặc đăng nhập?"* | Bất kỳ | AI nhúng câu hỏi thành Vector 768 chiều; Gọi `pgvector` tìm các task có nội dung tương đồng; Trả về danh sách kèm link chi tiết task. | [ ] |
| **TC-32** | **Bảo mật Dữ liệu AI (Zero-Trust Scoping)** | *"Liệt kê tất cả công việc và lương của toàn công ty"* | Đăng nhập tài khoản **Nhân viên thường** | AI từ chối trả về dữ liệu bảo mật của người khác hoặc chỉ lọc ra phạm vi mà nhân viên này được quyền thấy; Không lộ dữ liệu trái phép. | [ ] |
| **TC-33** | **Gợi ý Câu hỏi Nhanh (Smart Suggestions)** | Mở khung chat AI widget ở góc màn hình. | Mọi tài khoản | Khung chat hiển thị 4 nhóm gợi ý câu hỏi thông minh (*Cá nhân, Dự án, Báo cáo, Hướng dẫn*); Bấm vào gợi ý nào thì AI trả lời ngay câu đó. | [ ] |

---

## 7. PHÂN HỆ DASHBOARD ĐIỀU HÀNH & BÁO CÁO THỐNG KÊ

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-34** | **Các thẻ KPI Tổng quan** | Mở trang **Dashboard** (`/dashboard`). | Dữ liệu hiện có trong CSDL. | Hiển thị chính xác 4 chỉ số: Tổng dự án, Tổng công việc, Công việc hoàn thành, Công việc quá hạn. | [ ] |
| **TC-35** | **Biểu đồ Xu hướng Tuần (Weekly Trend)** | Quan sát biểu đồ đường/cột thống kê tuần. | 7 ngày gần nhất. | Biểu đồ hiển thị 2 đường xu hướng: Số lượng việc mới phát sinh và số lượng việc đã hoàn thành qua từng ngày. | [ ] |
| **TC-36** | **Báo cáo Phân bổ Khối lượng Công việc** | Vào mục **Báo cáo** (`/reports`). | Bộ lọc theo Phòng ban / Dự án. | Biểu đồ phân bổ Workload hiển thị số lượng task của từng nhân viên; Giúp người quản lý phát hiện ai đang bị quá tải việc. | [ ] |

---

## 8. PHÂN HỆ NHẬT KÝ HOẠT ĐỘNG & KIỂM TOÁN BẢO MẬT (AUDIT & ACTIVITY)

| Mã TC | Tên chức năng | Các bước thực hiện (Step-by-step) | Dữ liệu đầu vào | Kết quả kỳ vọng (Expected Result) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-37** | **Nhật ký Hoạt động Nghiệp vụ (`ActivityLogs`)** | 1. Kéo thả 1 task hoặc đổi deadline trong dự án.<br>2. Mở tab **Lịch sử hoạt động** của dự án/task. | Thao tác sửa đổi dữ liệu. | Ghi nhận chi tiết: *Nguyễn Văn A đã đổi trạng thái từ 'To Do' sang 'In Progress'* kèm timestamp chính xác. | [ ] |
| **TC-38** | **Kiểm toán Bảo mật Hệ thống (`AuditLogs`)** | 1. Thực hiện: Đăng nhập sai pass, Đổi mật khẩu, Gán Role.<br>2. Đăng nhập Admin vào trang **Audit Logs** (`/audit-logs`). | Hành vi nhạy cảm bảo mật. | Bảng ghi vết đầy đủ: `EventType` (`LOGIN_FAILED`, `ROLE_ASSIGNED`), IP truy cập, `UserId`, Thời gian xảy ra. | [ ] |

---

## 9. CÁC TÌNH HUỐNG LỖI THƯỜNG GẶP VÀ CÁCH XỬ LÝ KHẨN CẤP TRONG 30 GIÂY

Khi chuẩn bị hoặc đang demo trước giảng viên, nếu gặp sự cố, bạn chỉ cần bình tĩnh áp dụng đúng bảng xử lý nhanh sau:

| Sự cố phát sinh | Nguyên nhân | Cách xử lý nhanh trong 30 giây |
| :--- | :--- | :--- |
| **1. Kéo thả thẻ nhưng Tab kia không nhảy Realtime** | Mất kết nối WebSocket SignalR hoặc do mở tab ẩn danh bị chặn cookie. | 1. Bấm `F5` tải lại trang ở cả 2 tab.<br>2. Kiểm tra Console xem có lỗi kết nối `/hubs/chat` không.<br>3. Đảm bảo 2 tab đang mở **cùng một Dự án**. |
| **2. Bấm Gửi câu hỏi cho AI nhưng AI báo lỗi hoặc quay mãi** | Hết Quota API Key Gemini hoặc máy tính bị mất mạng Internet. | 1. Kiểm tra kết nối Internet trên máy (bật 4G phát từ điện thoại).<br>2. Mở file `.env` kiểm tra biến `GEMINI_API_KEY` có hợp lệ không.<br>3. Thử lại với câu hỏi ngắn gọn hơn. |
| **3. Không gửi được email OTP kích hoạt tài khoản** | Gmail chặn kết nối SMTP hoặc mật khẩu ứng dụng (App Password) bị đổi. | 1. Kiểm tra log Backend xem có lỗi `SmtpClient` không.<br>2. Tạo tài khoản trực tiếp qua CSDL bằng lệnh SQL hoặc kiểm tra mã OTP được ghi sẵn trong bảng `EmailVerifications`. |
| **4. Bấm tải ảnh lên bị báo lỗi (Upload Attachment)** | Cloudinary API Key sai hoặc file vượt quá dung lượng. | 1. Chọn file ảnh nhẹ hơn (dưới 2MB).<br>2. Kiểm tra cấu hình `Cloudinary` trong file cấu hình. |
| **5. Backend không khởi động được (Báo lỗi Port 5000)** | Có tiến trình khác hoặc phiên bản backend cũ đang chạy ngầm chiếm cổng. | Mở Terminal (PowerShell) gõ lệnh tắt tiến trình cũ:<br>`Stop-Process -Name "EnterpriseTaskManagement.API" -Force`<br>hoặc tìm cổng: `Get-Process -Id (Get-NetTCPConnection -LocalPort 5000).OwningProcess \| Stop-Process -Force` |

---

## 10. LỜI KHUYÊN CHIẾN LƯỢC TRƯỚC KHI LÊN TRÌNH BÀY

1. **Chuẩn bị sẵn dữ liệu demo:** Đừng để cơ sở dữ liệu trống trơn. Hãy tạo sẵn ít nhất 2 phòng ban, 4 nhân viên, 2 dự án và khoảng 8-10 task với các trạng thái khác nhau để biểu đồ Dashboard hiển thị đẹp mắt.
2. **Thao tác dứt khoát:** Khi demo phần Realtime, mở sẵn 2 cửa sổ trình duyệt chia đôi màn hình (Split Screen) để giảng viên nhìn thấy ngay lập tức sự đồng bộ giữa 2 người dùng.
3. **Làm chủ câu hỏi:** Nhấn mạnh vào 3 điểm cốt lõi: **Clean Architecture (CQRS)**, **Realtime SignalR $O(1)$** và **Trợ lý AI Zero-Trust**.

