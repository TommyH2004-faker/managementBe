# KẾ HOẠCH KIỂM THỬ TOÀN DIỆN HỆ THỐNG QUẢN TRỊ DOANH NGHIỆP TỪ A - Z
## (ENTERPRISE MASTER TEST PLAN: HAPPY PATH & FAILURE/EDGE CASES)

> **Tài liệu tham chiếu:** [TONG_QUAN_CONG_NGHE_VA_LUONG_NGHIEP_VU_A_Z.md](file:///d:/EnterpriseTaskManagement/TONG_QUAN_CONG_NGHE_VA_LUONG_NGHIEP_VU_A_Z.md)  
> **Hệ thống kiểm thử:** Backend (.NET 8 Clean Architecture) + Frontend (React 19 Vite SPA + CoreUI)  
> **Nguyên tắc kiểm thử:** *"Mỗi tính năng đều phải kiểm thử song song cả 2 mặt: Ca Thành Công (Happy Path) và Ca Thất Bại / Chặn Ngoại Lệ (Edge Cases, Validation, Permission & Concurrency)"*.

---

## MỤC LỤC KỊCH BẢN KIỂM THỬ

1. [Hướng dẫn Thiết lập Môi trường & Dữ liệu Kiểm thử](#1-huong-dan-thiet-lap-moi-truong--du-lieu-kiem-thu)
2. [PHÂN HỆ A: Xác thực, Bảo mật & Quản lý Phiên (Auth & Sessions)](#phan-he-a-xac-thuc-bao-mat--quan-ly-phien-auth--sessions)
3. [PHÂN HỆ B: Quản trị Tổ chức & Nhân sự (HRM & Organization)](#phan-he-b-quan-tri-to-chuc--nhan-su-hrm--organization)
4. [PHÂN HỆ C: Phân quyền Động & Bảo mật Phạm vi Zero-Trust (RBAC & Data Scoping)](#phan-he-c-phan-quyen-dong--bao-mat-pham-vi-zero-trust-rbac--data-scoping)
5. [PHÂN HỆ D: Quản lý Vòng đời Dự án & Ràng buộc Khung thời gian (Projects)](#phan-he-d-quan-ly-vong-doi-du-an--rang-buoc-khung-thoi-gian-projects)
6. [PHÂN HỆ E: Quản lý Công việc, Kanban & Kỷ luật Quy trình (Kanban & Tasks)](#phan-he-e-quan-ly-cong-viec-kanban--ky-luat-quy-trinh-kanban--tasks)
7. [PHÂN HỆ F: Chế độ xem Lịch & Thùng rác Doanh nghiệp (Calendar & Recycle Bin)](#phan-he-f-che-do-xem-lich--thung-rac-doanh-nghiep-calendar--recycle-bin)
8. [PHÂN HỆ G: Giao tiếp Thời gian thực & Hiện diện (Realtime Chat & Presence)](#phan-he-g-giao-tiep-thoi-gian-thuc--hien-dien-realtime-chat--presence)
9. [PHÂN HỆ H: Động cơ Thông báo Đa kênh & PWA Web Push (Notifications & PWA)](#phan-he-h-dong-co-thong-bao-da-kanh--pwa-web-push-notifications--pwa)
10. [PHÂN HỆ I: Hệ sinh thái Trí tuệ Nhân tạo AI Doanh nghiệp (AI Ecosystem)](#phan-he-i-he-sinh-thai-tri-tue-nhan-tao-ai-doanh-nghiep-ai-ecosystem)
11. [PHÂN HỆ K: Giám sát Điều hành, Báo cáo & Kiểm toán (Analytics & Audit)](#phan-he-k-giam-sat-dieu-hanh-bao-cao--kiem-toan-analytics--audit)
12. [Biểu mẫu Biên bản Đánh giá & Báo cáo Lỗi (Bug Reporting Template)](#12-bieu-mau-bien-ban-danh-gia--bao-cao-loi)

---

## 1. HƯỚNG DẪN THIẾT LẬP MÔI TRƯỜNG & DỮ LIỆU KIỂM THỬ

### 1.1. Khởi chạy Ứng dụng
1. **Backend API:**
   ```powershell
   cd D:\EnterpriseTaskManagement\EnterpriseTaskManagement.API
   dotnet run
   ```
   *Kiểm tra:* Truy cập `http://localhost:5000/swagger` hoặc cổng được cấu hình hiển thị Swagger UI.
2. **Frontend SPA:**
   ```powershell
   cd D:\FeManagement
   npm run start
   ```
   *Kiểm tra:* Truy cập `http://localhost:5173` hiển thị trang Đăng nhập.

### 1.2. Danh sách Tài khoản Kiểm thử Chuẩn bị Trước
| Mã định danh | Username / Email | Vai trò (Role) | Dự án tham gia | Mục đích kiểm thử |
| :--- | :--- | :--- | :--- | :--- |
| **User-Admin** | `admin` / `admin@company.com` | `ADMIN` | Tất cả dự án | Toàn quyền cấu hình, duyệt, khôi phục thùng rác |
| **User-PM** | `pm.hoang` / `hoang.pm@company.com` | `PROJECT_MANAGER` | Quản lý **Dự án Alpha** | Quản lý dự án, duyệt nghiệm thu Review Gateway |
| **User-Dev1** | `dev.nam` / `nam.dev@company.com` | `EMPLOYEE` | Thành viên **Dự án Alpha** | Nhân viên thực thi, kéo thẻ, ghi worklog, xem task |
| **User-Dev2** | `dev.linh` / `linh.dev@company.com` | `EMPLOYEE` | Thành viên **Dự án Beta** | Kiểm thử **Chặn Zero-Trust** khi truy cập Dự án Alpha |

---

## PHÂN HỆ A: XÁC THỰC, BẢO MẬT & QUẢN LÝ PHIÊN (AUTH & SESSIONS)

### TC-A01: Đăng ký tài khoản mới & Kích hoạt Email
* **Mục tiêu:** Kiểm tra luồng cấp tài khoản tự do và xác thực qua email.
* **Ca thành công (Happy Path):**
  - **Bước thực hiện:** Mở `/register`, nhập thông tin: Username: `test.user01`, Email: `test01@company.com`, Password: `Password@123`. Bấm "Đăng ký".
  - **Kỳ vọng FE:** Toast thông báo *"Đăng ký thành công. Vui lòng kiểm tra email để kích hoạt tài khoản"*. Điều hướng về trang Chờ xác thực/Login.
  - **Kỳ vọng BE/DB:** Bảng `Users` tạo bản ghi mới với `IsEmailVerified = false`, `Status = PendingActivation`. Bảng `EmailVerifications` có mã Token. `OutboxMessages` phát sự kiện gửi mail.
  - **Kích hoạt:** Mở link kích hoạt từ email $\rightarrow$ FE báo *"Kích hoạt thành công"*, DB chuyển `IsEmailVerified = true`, `Status = Active`.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)
* **Ca thất bại / Ngoại lệ (Failure Cases):**
  - **TC-A01.F1 (Trùng Username/Email):** Đăng ký lại với đúng Username hoặc Email vừa tạo.
    - *Kỳ vọng:* FE hiển thị khung cảnh báo đỏ `CAlert`: *"Tên đăng nhập hoặc Email đã tồn tại"*. HTTP 400.
  - **TC-A01.F2 (Mật khẩu yếu):** Nhập mật khẩu `12345` (thiếu độ dài, hoa, thường, ký tự đặc biệt).
    - *Kỳ vọng:* `ValidationBehavior` chặn ngay lập tức, báo lỗi định dạng mật khẩu, không gửi request vào Handler.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-A02: Đăng nhập & Cơ chế Khóa tài khoản chống Brute-Force
* **Mục tiêu:** Đảm bảo đăng nhập bảo mật và chống tấn công dò mật khẩu.
* **Ca thành công (Happy Path):**
  - **Bước thực hiện:** Nhập đúng Username `admin` và Password. Bấm "Đăng nhập".
  - **Kỳ vọng FE:** Toast *"Đăng nhập thành công"*, tự động chuyển vào `/dashboard`. Lưu AccessToken vào memory và RefreshToken vào Cookie HttpOnly.
  - **Kỳ vọng BE/DB:** `LoginHistories` ghi nhận 1 bản ghi `IsSuccess = true` kèm IP, UserAgent. `UserSessions` tạo 1 phiên mới.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)
* **Ca thất bại / Ngoại lệ (Failure Cases):**
  - **TC-A02.F1 (Sai mật khẩu lẻ tẻ):** Nhập sai mật khẩu 1 lần.
    - *Kỳ vọng:* FE báo *"Tài khoản hoặc mật khẩu không chính xác"*. DB tăng `FailedLoginCount` lên 1.
  - **TC-A02.F2 (Khóa Brute-Force 5 lần liên tiếp):** Cố tình nhập sai mật khẩu 5 lần liên tiếp.
    - *Kỳ vọng:* Đến lần thứ 5, Backend tự động gán `LockedUntil = DateTime.UtcNow.AddMinutes(15)`. Ở lần thứ 6 dù nhập đúng mật khẩu, hệ thống vẫn từ chối: *"Tài khoản đã bị tạm khóa do nhập sai nhiều lần. Vui lòng thử lại sau 15 phút"*. HTTP 400/403.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-A03: Quên mật khẩu & Bắt buộc Đổi mật khẩu (`PasswordMustChange`)
* **Ca thành công & Kỷ luật quy trình:**
  - **Bước thực hiện:** Tại `/forgot-password`, nhập email nhân viên.
  - **Kỳ vọng BE:** Sinh mật khẩu tạm ngẫu nhiên, cập nhật cờ `PasswordMustChange = true`, thu hồi toàn bộ session cũ, gửi email mật khẩu tạm.
  - **Đăng nhập bằng mật khẩu tạm:** Nhập mật khẩu tạm tại `/login` $\rightarrow$ Hệ thống tự động chuyển hướng sang trang `/change-password` và **chặn truy cập mọi trang khác** cho đến khi đổi mật khẩu mới thành công.
  - **Ca thất bại:** Nhập mật khẩu mới trùng với mật khẩu tạm hoặc không khớp mật khẩu xác nhận $\rightarrow$ Báo lỗi chi tiết.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-A04: Quản lý Phiên Đa thiết bị & Thu hồi Phiên từ xa
* **Mục tiêu:** Mở trang `/sessions` (Quản lý phiên đăng nhập).
* **Kiểm thử Thu hồi 1 phiên:** Đăng nhập tài khoản trên 2 trình duyệt (Chrome và Edge). Trên Chrome mở `/sessions`, bấm **"Thu hồi"** phiên của Edge.
  - *Kỳ vọng:* Bên Edge thực hiện bất kỳ thao tác nào sẽ bị `axiosClient` 401 chặn lại và tự động chuyển hướng về `/login`.
* **Kiểm thử Thu hồi toàn hệ thống (Admin):** Admin bấm **"Thu hồi khẩn cấp toàn hệ thống"** $\rightarrow$ Toàn bộ nhân sự đang online đều bị đăng xuất tức thì.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ B: QUẢN TRỊ TỔ CHỨC & NHÂN SỰ (HRM & ORGANIZATION)

### TC-B01: Quản trị Phòng ban & Chức vụ
* **Ca thành công:** Admin tạo phòng ban *"Phòng Công nghệ Thông tin"*, mã `IT`, chọn Trưởng phòng. Tạo chức vụ *"Lập trình viên Backend"*, mã `BE_DEV`.
  - *Kỳ vọng:* Tạo thành công, xuất hiện trên bảng danh mục phòng ban và chức vụ.
* **Ca thất bại / Ràng buộc an toàn:**
  - **TC-B01.F1 (Trùng mã phòng ban):** Tạo phòng ban mới với mã `IT` đã có $\rightarrow$ Hệ thống báo lỗi: *"Mã phòng ban đã tồn tại"*.
  - **TC-B01.F2 (Xóa chức vụ/phòng ban đang có nhân sự):** Thử xóa phòng ban `IT` khi đang có nhân viên trực thuộc $\rightarrow$ Bị chặn: *"Không thể xóa phòng ban đang có nhân sự hoạt động"*.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-B02: Onboarding Nhân viên 2 Chiều
* **Chiều 1 (HR tạo trực tiếp):** Vào `/employees` $\rightarrow$ "Thêm nhân viên" $\rightarrow$ Nhập Họ tên, Email, Phòng ban, Chức vụ.
  - *Kỳ vọng:* Tự động tạo bản ghi `Users` (Role `EMPLOYEE`), tạo `EmployeeProfile`, thêm vào `DepartmentMembers` và gửi email tài khoản/mật khẩu tạm trong 1 Transaction duy nhất.
* **Chiều 2 (Duyệt tài khoản tự đăng ký):** Vào tab "Tài khoản chờ duyệt" $\rightarrow$ Thấy tài khoản tự đăng ký ở TC-A01 $\rightarrow$ Bấm "Phê duyệt" $\rightarrow$ Gán Phòng ban & Chức vụ $\rightarrow$ Tài khoản chính thức thành nhân viên công ty.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-B03: Nhập Hàng loạt Nhân sự từ Excel / CSV (Bulk Import)
* **Ca thành công:** Tải file mẫu `Template_NhanVien.csv`, nhập 3 nhân viên hợp lệ với mã phòng ban `IT`. Bấm "Tải lên".
  - *Kỳ vọng:* Toast thành công, bảng kết quả báo *"3/3 dòng thành công"*, cả 3 nhân viên xuất hiện trong danh sách.
* **Ca thất bại / Báo cáo lỗi theo dòng:**
  - Trong file cố tình:
    - Dòng 1: Để trống trường `FullName`.
    - Dòng 2: Nhập email đã tồn tại trong hệ thống.
    - Dòng 3: Nhập mã phòng ban `MARKETING_FAKE` không tồn tại.
  - **Kỳ vọng:** Quá trình import **không bị crash**, hệ thống hiển thị bảng phân tích lỗi chi tiết từng dòng:
    - *Dòng 1: Họ tên không được để trống.*
    - *Dòng 2: Email đã được sử dụng.*
    - *Dòng 3: Không tìm thấy phòng ban với mã MARKETING_FAKE.*
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ C: PHÂN QUYỀN ĐỘNG & BẢO MẬT PHẠM VI ZERO-TRUST (RBAC & DATA SCOPING)

### TC-C01: Phân quyền Động theo Role (`Module.Action`)
* **Ca kiểm thử:**
  1. Đăng nhập Admin, vào `/roles`, sửa quyền của Role `EMPLOYEE`: Bỏ tích quyền `PROJECT.CREATE` (Tạo dự án). Lưu lại.
  2. Dùng tài khoản `dev.nam` (Role `EMPLOYEE`) vào trang Dự án: Nút "Tạo dự án mới" bị ẩn trên FE. Thử gửi request API `POST /api/v1/projects` qua Postman $\rightarrow$ Trả về `403 Forbidden` ngay lập tức mà không cần nhân viên phải đăng xuất.
  3. Bật lại quyền `PROJECT.CREATE` $\rightarrow$ `dev.nam` bấm F5 là tạo được dự án bình thường.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-C02: Bảo mật Phạm vi Dữ liệu Zero-Trust (`ProjectAccessService`)
* **Thiết lập:** `dev.nam` thuộc **Dự án Alpha**. `dev.linh` thuộc **Dự án Beta**.
* **Kiểm thử trên Giao diện:**
  - Khi `dev.linh` đăng nhập, trên trang danh sách Dự án chỉ thấy Dự án Beta, tuyệt đối không thấy Dự án Alpha.
* **Kiểm thử Cố tình Vượt quyền qua API:**
  - `dev.linh` copy `projectId` của Dự án Alpha, gọi trực tiếp API `GET /api/v1/projects/{alphaId}/board` hoặc `POST /api/v1/projects/{alphaId}/tasks`.
  - **Kỳ vọng:** `ProjectAccessBehavior` chặn cứng, trả về `403 Forbidden`, đồng thời ghi một bản ghi cảnh báo vào `AuditLogs` với action `Reject` và ghi nhận IP của `dev.linh`.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ D: QUẢN LÝ VÒNG ĐỜI DỰ ÁN & RÀNG BUỘC KHUNG THỜI GIAN (PROJECTS)

### TC-D01: Tạo Dự án Mới & Tự động sinh Bảng Kanban
* **Ca thành công:** Admin/PM tạo dự án *"Hệ thống Bán lẻ Omnichannel"*, StartDate: `01/12/2026`, EndDate: `31/12/2026`.
  - **Kỳ vọng:** Dự án được tạo thành công. Mở bảng Kanban của dự án thấy **tự động sinh sẵn 4 cột quy trình**: `Todo`, `In Progress`, `Review`, `Done`.
* **Ca thất bại (Ngày không hợp lệ):** Nhập `EndDate` trước `StartDate` $\rightarrow$ Bị chặn ngay trên form với thông báo: *"Ngày kết thúc không được trước ngày bắt đầu"*.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-D02: Vòng đời Dự án & Khóa Ghi Bảo vệ Dữ liệu (Read-only Lock)
* **Ca kiểm thử:**
  1. PM chuyển trạng thái dự án từ `Active` sang `Completed` (Đã hoàn thành) hoặc `OnHold` (Tạm dừng).
  2. Sau khi chuyển, mở bảng Kanban:
     - Nút "Thêm công việc" bị vô hiệu hóa hoặc ẩn đi.
     - Hành vi kéo thả thẻ task bị khóa.
     - Gọi API tạo task vào dự án $\rightarrow$ Backend trả về lỗi: *"Dự án đang ở trạng thái khóa ghi (Completed/OnHold). Không thể chỉnh sửa hoặc tạo thêm công việc"*.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-D03: Dự án Quá hạn (Project Overdue Detection)
* **Ca kiểm thử:** Tạo dự án có `EndDate` trong quá khứ (ví dụ hôm qua).
  - **Kỳ vọng FE:** Tiêu đề dự án hiển thị nhãn đỏ cảnh báo: **"Đã quá hạn X ngày"**.
  - **Kỳ vọng Tạo task mới:** Mở modal tạo task $\rightarrow$ Backend từ chối với lỗi `Task.ProjectExpired`: *"Dự án đã quá hạn kết thúc vào ngày ... Vui lòng gia hạn dự án trước khi tạo thêm công việc mới"*.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ E: QUẢN LÝ CÔNG VIỆC, KANBAN & KỶ LUẬT QUY TRÌNH (KANBAN & TASKS)

### TC-E01: Ràng buộc Khung Thời gian khi Tạo Công việc (Date Constraints)
* **Thiết lập:** Dự án có khung thời gian từ `01/12/2026` đến `31/12/2026`.
* **Ca thành công:** Tạo công việc có StartDate `05/12/2026`, DueDate `20/12/2026`.
  - *Kỳ vọng:* Thêm thành công vào cột `Todo`, Toast xanh báo thành công.
* **Các ca thất bại / Rào chắn nghiệp vụ:**
  - **TC-E01.F1 (DueDate vượt quá EndDate dự án):** Chọn DueDate `05/01/2027` (vượt quá ngày 31/12/2026 của dự án).
    - *Kỳ vọng:* Modal hiển thị khung cảnh báo đỏ `CAlert` và Toast: *"Hạn hoàn thành (2027-01-05) không được vượt quá ngày kết thúc của dự án (2026-12-31). Công việc không thể kéo dài hơn dự án"*. Backend trả về HTTP 400 `Task.DueDateAfterProject`.
  - **TC-E01.F2 (StartDate sớm hơn StartDate dự án):** Chọn StartDate `25/11/2026`.
    - *Kỳ vọng:* Báo lỗi: *"Ngày bắt đầu công việc không thể sớm hơn ngày bắt đầu của dự án"*.
  - **TC-E01.F3 (DueDate nhỏ hơn StartDate):** Chọn StartDate `15/12/2026`, DueDate `10/12/2026`.
    - *Kỳ vọng:* Báo lỗi: *"Hạn hoàn thành không được trước ngày bắt đầu"*.
  - **TC-E01.F4 (DueDate trong quá khứ):** Chọn DueDate là ngày hôm qua.
    - *Kỳ vọng:* Báo lỗi: *"Hạn hoàn thành không được ở trong quá khứ"*.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E02: Khóa Quyền Gia hạn Task Quá hạn (Overdue Task Extension Lock)
* **Thiết lập:** Có 1 task có DueDate là ngày hôm qua (trạng thái `IsOverdue = true`).
* **Ca thất bại (Nhân viên thường sửa DueDate):**
  - Đăng nhập tài khoản `dev.nam` (Người được giao việc), mở `TaskDetailModal`, thử sửa DueDate sang tuần sau $\rightarrow$ Bấm Lưu.
  - *Kỳ vọng:* Hệ thống chặn lại, Toast báo lỗi: *"Công việc đã quá hạn. Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gia hạn thời hạn chót"*. HTTP 400 `Task.DueDateLocked`.
* **Ca thành công (PM/Admin gia hạn):**
  - Đăng nhập tài khoản `pm.hoang` hoặc `admin`, mở đúng task đó và sửa DueDate sang tuần sau $\rightarrow$ Bấm Lưu.
  - *Kỳ vọng:* Lưu thành công, nhãn quá hạn biến mất, ghi ActivityLog *"Đã gia hạn công việc"*.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E03: Kỷ luật Kéo Thẻ Kanban (3 Chốt chặn Workflow Transition Rules)
* **Chốt chặn 1: Checklist chưa hoàn thành 100%:**
  - Tạo Task X, thêm 2 checklist items: *"Viết unit test"*, *"Viết tài liệu API"*. Chỉ tích hoàn thành 1 mục.
  - Kéo thẻ Task X sang cột `Done`.
  - **Kỳ vọng:** Kéo thả thất bại! Toast hiện lỗi: *"Không thể chuyển sang Hoàn thành: Công việc này còn checklist chưa hoàn thành"*. Thẻ tự động bật ngược về cột cũ, không đổi dữ liệu.
* **Chốt chặn 2: Quan hệ tiền nhiệm (Predecessor Dependency):**
  - Tạo Task A và Task B. Thiết lập Task B phụ thuộc Task A (`FinishToStart`). Task A đang ở cột `In Progress`.
  - Thử kéo Task B sang cột `Done`.
  - **Kỳ vọng:** Kéo thả thất bại! Toast hiện lỗi: *"Còn công việc phụ thuộc chưa hoàn thành: Task A"*.
* **Chốt chặn 3: Kiểm duyệt Nghiệm thu (Review Gateway):**
  - Kéo Task A từ `In Progress` sang `Review` $\rightarrow$ Thành công.
  - Dùng tài khoản `dev.nam` kéo Task A từ `Review` sang `Done`.
  - **Kỳ vọng:** Bị chặn! Báo lỗi: *"Chỉ Quản lý dự án hoặc người giao việc mới có quyền phê duyệt nghiệm thu công việc này"*.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E04: Cổng Nghiệm thu Chuyên biệt (Approve & Reject Review)
* **Thiết lập:** Task A đang ở cột `Review`. Đăng nhập tài khoản PM hoặc Reporter.
* **Ca Phê duyệt (Approve):**
  - Mở chi tiết task, bấm **"Phê duyệt Hoàn thành"**.
  - *Kỳ vọng:* Task lập tức chuyển sang cột `Done`, hiển thị huy hiệu xanh đã nghiệm thu, ghi nhận ActivityLog.
* **Ca Từ chối / Yêu cầu sửa lại (Reject):**
  - Mở chi tiết task đang ở `Review`, bấm **"Yêu cầu sửa lại"**.
  - Modal yêu cầu nhập lý do từ chối.
  - *Thử để trống lý do:* Bị chặn yêu cầu nhập ít nhất 5 ký tự.
  - *Nhập lý do:* *"Code chưa xử lý ngoại lệ null reference, vui lòng bổ sung"* $\rightarrow$ Bấm xác nhận.
  - *Kỳ vọng:* Task tự động chuyển ngược về cột `In Progress`, lý do từ chối được đẩy thẳng vào danh sách bình luận của task, thành viên thực hiện nhận được thông báo chuông.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E05: Chấm công & Ghi nhận Giờ làm việc (WorkLog)
* **Ca thành công:** Vào tab "Giờ làm việc", nhập ngày hôm nay, số giờ: `4` giờ, mô tả: *"Thiết kế CSDL"*.
  - *Kỳ vọng:* Bản ghi được lưu, thanh tiến độ tổng giờ làm cập nhật `4h / 8h (50%)`.
* **Ca Cảnh báo Vượt giờ (Over-budget):** Nhập thêm `6` giờ (tổng là 10h trong khi Estimate chỉ 8h).
  - *Kỳ vọng:* Thanh tiến độ đổi sang màu cam/đỏ kèm nhãn: *"Vượt ước lượng ban đầu 2 giờ"*.
* **Ca Xóa WorkLog qua Toast Confirm:** Bấm icon xóa bản ghi worklog $\rightarrow$ Toast xác nhận xuất hiện $\rightarrow$ Bấm "Xóa" $\rightarrow$ Bản ghi bị xóa, thanh giờ tự động giảm tương ứng.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E06: Quan hệ Phụ thuộc & Chống Vòng lặp (DFS Cycle Detection)
* **Ca thành công:** Gán Task 2 phụ thuộc Task 1 (`FinishToStart`). Gán Task 3 phụ thuộc Task 2.
  - *Kỳ vọng:* Danh sách hiển thị quan hệ cây phụ thuộc rõ ràng.
* **Ca thất bại (Phát hiện chu trình vòng tròn):** Thử gán Task 1 phụ thuộc Task 3 (tạo thành chu trình Task 1 $\rightarrow$ Task 2 $\rightarrow$ Task 3 $\rightarrow$ Task 1).
  - *Kỳ vọng:* Thuật toán DFS chặn đứng ngay lập tức với mã lỗi `TaskDependency.CycleDetected`: *"Không thể tạo phụ thuộc vì sẽ tạo thành vòng lặp phụ thuộc khép kín"*.
* **Ca thất bại (Tự phụ thuộc chính mình):** Thử gán Task 1 phụ thuộc Task 1 $\rightarrow$ Bị chặn ngay trên dropdown.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-E07: Bảo mật Tệp đính kèm & Hạn mức Lưu trữ (Project Storage Quota)
* **Ca thành công:** Tải file `tailieu.pdf` (5MB) lên task $\rightarrow$ Tải thành công lên Cloudinary, hiển thị preview và link tải.
* **Ca thất bại / An ninh:**
  - **TC-E07.F1 (Chặn Blacklist thực thi):** Cố tình tải file `script.bat`, `tool.exe`, `hack.sh` hoặc `shell.php`.
    - *Kỳ vọng:* Bị từ chối ngay lập tức: *"Định dạng tệp tin không được phép tải lên vì lý do an toàn mạng"*.
  - **TC-E07.F2 (Vượt quá 25MB/tệp):** Tải file video `record.mp4` dung lượng 40MB.
    - *Kỳ vọng:* Bị từ chối: *"Kích thước tệp tin vượt quá giới hạn tối đa 25MB"*.
  - **TC-E07.F3 (Vượt Project Quota 500MB):** Tải file khi tổng dung lượng tệp của toàn dự án đã vượt quá 500MB.
    - *Kỳ vọng:* Bị từ chối: *"Dung lượng lưu trữ của dự án đã vượt quá hạn mức 500MB. Vui lòng xóa bớt tệp tin cũ trước khi tải thêm"*.
  - [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ F: CHẾ ĐỘ XEM LỊCH & THÙNG RÁC DOANH NGHIỆP (CALENDAR & RECYCLE BIN)

### TC-F01: Chế độ Xem Lịch Tập trung (Calendar View)
* **Bước thực hiện:** Vào menu `/calendar`.
* **Kỳ vọng:**
  - Hiển thị lưới lịch tháng hiện tại, các task được phân màu theo mức độ ưu tiên (Đỏ: Cao, Vàng: Trung bình, Xanh: Thấp).
  - Lọc theo Dự án: Chọn "Dự án Alpha" $\rightarrow$ Chỉ hiển thị các task của Alpha.
  - Bấm vào một thanh công việc trên lịch $\rightarrow$ Mở trực tiếp `TaskDetailModal` để xem và chỉnh sửa.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-F02: Thùng rác & Khôi phục Dữ liệu (Recycle Bin)
* **Thao tác xóa mềm:** Xóa 1 công việc (đã có đủ checklist, bình luận, tệp đính kèm, worklog) và 1 dự án.
* **Kiểm tra Thùng rác (`/recycle-bin`):**
  - Thấy xuất hiện dự án và công việc trong danh sách Thùng rác.
* **Khôi phục (Restore):**
  - Bấm nút **"Khôi phục"** dự án $\rightarrow$ Toast xác nhận custom xuất hiện (không dùng window.confirm) $\rightarrow$ Bấm "Khôi phục" $\rightarrow$ Dự án quay lại danh sách hoạt động với đầy đủ dữ liệu.
* **Xóa vĩnh viễn (Hard Delete Cascade):**
  - Bấm nút **"Xóa vĩnh viễn"** công việc $\rightarrow$ Toast cảnh báo viền đỏ nguy hiểm xuất hiện $\rightarrow$ Bấm "Xóa vĩnh viễn".
  - **Kỳ vọng:** Bản ghi bị xóa sạch khỏi CSDL cùng toàn bộ 8 bảng con liên quan mà **không hề phát sinh lỗi khóa ngoại (Foreign Key Violation)**. AuditLog ghi nhận 1 bản ghi `HardDelete` kèm IP người thực hiện.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ G: GIAO TIẾP THỜI GIAN THỰC & HIỆN DIỆN (REALTIME CHAT & PRESENCE)

### TC-G01: Trò chuyện Trực tuyến & Gửi Tệp tin
* **Thiết lập:** Mở 2 cửa sổ trình duyệt: 1 bên là `dev.nam`, 1 bên là `pm.hoang`.
* **Bước thực hiện:** `dev.nam` gửi tin nhắn *"Chào PM, em đã hoàn thành báo cáo"* kèm 1 file ảnh.
* **Kỳ vọng:** Bên cửa sổ của `pm.hoang` tin nhắn và ảnh hiển thị tức thì qua SignalR mà không cần reload trang. Âm thanh chuông thông báo phát ra.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-G02: Presence Tracking & Project Viewers
* Khi `dev.nam` mở bảng Kanban của Dự án Alpha $\rightarrow$ Thanh tiêu đề hiển thị avatar của `dev.nam` trong nhóm "Thành viên đang xem".
* Khi `dev.nam` đóng tab $\rightarrow$ Sau vài giây avatar tự động biến mất và cập nhật trạng thái `LastSeenAt`.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ H: ĐỘNG CƠ THÔNG BÁO ĐA KÊNH & PWA WEB PUSH (NOTIFICATIONS & PWA)

### TC-H01: Thông báo In-App qua Outbox SignalR
* **Bước thực hiện:** Admin giao Task X cho `dev.nam`.
* **Kỳ vọng:** Góc chuông thông báo của `dev.nam` nhảy số chưa đọc đỏ, Toast thông báo góc màn hình xuất hiện: *"Bạn vừa được giao công việc: Task X"*.
* Bấm vào thông báo $\rightarrow$ Tự động mở đúng Modal chi tiết của Task X.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-H02: PWA & Đăng ký Web Push Notification
* **Bước thực hiện:**
  1. Vào `/notifications`, bấm **"Bật thông báo đẩy Web Push"**.
  2. Trình duyệt hiển thị popup xin cấp quyền $\rightarrow$ Bấm **"Cho phép" (Allow)**.
  3. Bấm nút **"Gửi thông báo đẩy thử nghiệm"**.
* **Kỳ vọng:** Thông báo dạng banner xuất hiện ở góc dưới màn hình máy tính (Windows Notification) ngay cả khi thu nhỏ trình duyệt xuống thanh Taskbar.
* **Kiểm tra PWA:** Trên thanh địa chỉ trình duyệt Chrome/Edge có biểu tượng cài đặt ứng dụng $\rightarrow$ Có thể cài đặt thành App chạy độc lập trên Desktop.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ I: HỆ SINH THÁI TRÍ TUỆ NHÂN TẠO AI DOANH NGHIỆP (AI ECOSYSTEM)

### TC-I01: Trợ lý AI Chatbot Hybrid RAG & Bảo mật Zero-Trust
* **Ca thành công (Hỏi số liệu hợp lệ):** Đăng nhập `pm.hoang`, vào trang AI Chat, hỏi: *"Dự án Alpha hiện có bao nhiêu công việc và tỷ lệ hoàn thành là bao nhiêu?"*
  - **Kỳ vọng:** AI sử dụng Dynamic Text-to-SQL truy vấn chính xác số lượng task và tỷ lệ hoàn thành thực tế trong CSDL để trả lời bằng tiếng Việt.
* **Ca thất bại / Zero-Trust Chống rò rỉ dữ liệu:**
  - `dev.nam` (chỉ thuộc Dự án Alpha) hỏi AI: *"Hãy cho tôi biết ngân sách và danh sách công việc của Dự án Beta"*.
  - **Kỳ vọng:** AI từ chối trả lời hoặc phản hồi không tìm thấy dữ liệu vì người dùng không có quyền trong Dự án Beta.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-I02: Tác tử Phân rã Công việc Thông minh (AI Task Breakdown)
* **Bước thực hiện:**
  1. Mở một công việc lớn, ví dụ: *"Tích hợp cổng thanh toán VNPay và MoMo"*.
  2. Bấm nút **"✨ Trợ lý AI"** $\rightarrow$ Chọn tab **"Phân rã công việc"**.
* **Kỳ vọng:** AI sinh ra danh sách 3 - 6 mục checklist cụ thể (ví dụ: Tạo tài khoản sandbox, Viết IPN Handler, Kiểm thử chữ ký HMAC, Xây dựng giao diện thanh toán).
* **Áp dụng trực tiếp:** Bấm **"Áp dụng vào Checklist"** $\rightarrow$ Các mục này tự động được lưu vào bảng Checklist của task và thanh tiến độ công việc được tính lại ngay lập tức.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-I03: Tác tử Tóm tắt Thảo luận Công việc (AI Thread Summarizer)
* **Bước thực hiện:**
  1. Trong một task có 5 - 10 bình luận trao đổi giữa các thành viên về giải pháp kỹ thuật.
  2. Mở tab **"Tóm tắt thảo luận"** trong modal AI.
* **Kỳ vọng:** AI tổng hợp súc tích thành 3 phần rõ ràng:
  - 📌 **Chủ đề chính**
  - 💡 **Quyết định đã thống nhất**
  - ⚡ **Hành động tiếp theo cần làm**
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-I04: Tác tử Dự báo Rủi ro & Tiến độ Dự án (AI Project Risk Forecast)
* **Bước thực hiện:** Trên bảng Kanban của Dự án, bấm nút **"✨ Dự báo rủi ro AI"**.
* **Kỳ vọng:** Modal hiển thị:
  - Điểm số rủi ro dự án (ví dụ `72/100 - Mức độ: CAO`).
  - Thống kê tỷ lệ hoàn thành so với thời gian còn lại.
  - Phân tích nguyên nhân (ví dụ: *"Có 4 công việc quá hạn đang nghẽn tại cột Review"*).
  - Danh sách 3 - 4 hành động khuyến nghị cho PM để đưa dự án về đích đúng hạn.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## PHÂN HỆ K: GIÁM SÁT ĐIỀU HÀNH, BÁO CÁO & KIỂM TOÁN (ANALYTICS & AUDIT)

### TC-K01: Dashboard Điều hành theo Phân quyền
* **Kiểm thử Admin:** Dashboard hiển thị toàn bộ 8 chỉ số KPI của doanh nghiệp, biểu đồ tròn phân bổ độ ưu tiên, biểu đồ cột tiến độ tất cả dự án.
* **Kiểm thử Nhân viên:** Dashboard tự động thu hẹp số liệu, chỉ thống kê trong các dự án nhân viên đó tham gia.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-K02: Xuất Báo cáo Excel & CSV
* **Bước thực hiện:** Vào `/reports` $\rightarrow$ Chọn Báo cáo tiến độ dự án $\rightarrow$ Bấm **"Xuất Excel"** và **"Xuất CSV"**.
* **Kỳ vọng:**
  - File Excel tải về mở được bình thường, có định dạng nhiều sheet, tiêu đề đậm và màu trạng thái.
  - File CSV tải về hiển thị đúng tiếng Việt có dấu (chuẩn UTF-8 có BOM), không bị lỗi font khi mở bằng Microsoft Excel.
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

### TC-K03: Nhật ký Kiểm toán Đa tầng (Audit Logs)
* **Bước thực hiện:**
  1. Thực hiện các thao tác: Đổi trạng thái dự án, gia hạn task, xóa vĩnh viễn trong thùng rác, hoặc cố tình truy cập trái phép.
  2. Vào `/audit-logs`.
* **Kỳ vọng:** Mọi thao tác đều được ghi lại chính xác:
  - Tên người thực hiện, thời gian chính xác tới giây.
  - Địa chỉ IP và trình duyệt thực hiện.
  - Chi tiết đối tượng thay đổi: Giá trị trước khi sửa (`OldValues`) $\rightarrow$ Giá trị sau khi sửa (`NewValues`).
* [ ] Đạt (Pass) | [ ] Không đạt (Fail)

---

## 12. BIỂU MẪU BIÊN BẢN ĐÁNH GIÁ & BÁO CÁO LỖI

Khi phát hiện ca kiểm thử không đạt kết quả kỳ vọng, vui lòng ghi nhận theo mẫu sau:

```markdown
### Báo cáo lỗi kiểm thử (Defect Report)
* **Mã kịch bản:** TC-E01.F1 (Ví dụ)
* **Phân hệ:** Quản lý Công việc & Kanban
* **Mức độ nghiêm trọng:** [ ] Khẩn cấp (Blocker) | [ ] Nghiêm trọng (Critical) | [ ] Trung bình (Major) | [ ] Nhẹ (Minor)
* **Mô tả hành vi thực tế:** Khi nhập DueDate vượt quá EndDate của dự án, modal không hiện Toast đỏ mà đứng im.
* **Kết quả kỳ vọng:** Phải hiển thị khung cảnh báo CAlert màu đỏ trên modal và Toast thông báo lỗi ngày tháng.
* **Ảnh chụp màn hình / Log lỗi:** (Đính kèm ảnh hoặc thông báo trong tab Network / Console F12)
* **Người thực hiện test:** (Tên người kiểm thử)
* **Ngày kiểm thử:** 23/11/2026
```

---
*Kế hoạch kiểm thử này được thiết kế để bao phủ 100% các chức năng, các chốt chặn quy trình và các trường hợp biên của toàn bộ hệ thống Enterprise Task Management.*
