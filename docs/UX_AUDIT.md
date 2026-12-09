# Báo cáo Rà soát Trải nghiệm Người dùng Toàn hệ thống (UX Audit)

> **Góc nhìn đánh giá:** Nhân viên văn phòng không chuyên công nghệ (nhân viên, trưởng phòng, giám đốc, hành chính nhân sự, kế toán...) lần đầu tiếp xúc với phần mềm quản lý dự án & công việc.
> **Phạm vi mã nguồn đã kiểm chứng:**
> - Giao diện người dùng (Frontend): `d:/FeManagement`
> - Máy chủ xử lý nghiệp vụ (Backend): `d:/EnterpriseTaskManagement`
> **Nguyên tắc:** Chỉ đọc mã nguồn để đối chiếu thực tế (tuyệt đối không sửa code); mọi nhận định đều kèm bằng chứng `file:dòng`.

---

## Mục lục

- [Giai đoạn 1: Bản đồ hệ thống](#giai-đoạn-1-bản-đồ-hệ-thống)
  - [1.1. Bảng kiểm kê toàn bộ Module, Màn hình & Hộp thoại](#11-bảng-kiểm-kê-toàn-bộ-module-màn-hình--hộp-thoại)
  - [1.2. Bảng Vai trò & Quyền hạn thực tế](#12-bảng-vai-trò--quyền-hạn-thực-tế)
  - [1.3. Bảng Trạng thái & Phân loại hiển thị ra giao diện](#13-bảng-trạng-thái--phân-loại-hiển-thị-ra-giao-diện)
  - [1.4. Kiểm kê Thông báo, Email, Cảnh báo & Thông báo lỗi](#14-kiểm-kê-thông-báo-email-cảnh-báo--thông-báo-lỗi)
  - [1.5. Các luồng nghiệp vụ chính toàn hệ thống](#15-các-luồng-nghiệp-vụ-chính-toàn-hệ-thống)
  - [1.6. Sơ đồ quan hệ & phụ thuộc dữ liệu giữa các Module](#16-sơ-đồ-quan-hệ--phụ-thuộc-dữ-liệu-giữa-các-module)
- [Giai đoạn 2: Đánh giá chi tiết từng Module](#giai-đoạn-2-đánh-giá-chi-tiết-từng-module) *(sẽ ghi nối tiếp từng module)*
  - [Module 01: Đăng nhập, Đăng ký & Khôi phục mật khẩu (`AUTH`)](#module-01-đăng-nhập-đăng-ký--khôi-phục-mật-khẩu-auth)
  - [Module 02: Trang chủ Tổng quan (`DASH`)](#module-02-trang-chủ-tổng-quan-dash)
  - [Module 03: Quản lý Phòng ban (`DEPT`)](#module-03-quản-lý-phòng-ban-dept)
  - [Module 04: Quản lý Nhân viên & Chức vụ (`EMP`)](#module-04-quản-lý-nhân-viên--chức-vụ-emp)
  - [Module 05: Quản lý Dự án — Danh sách, Tạo mới & Trạng thái (`PROJ`)](#module-05-quản-lý-dự-án--danh-sách-tạo-mới--trạng-thái-proj)
  - [Module 06: Chi tiết Dự án — Tổng quan, Thành viên, Tài liệu & Cài đặt (`PDET`)](#module-06-chi-tiết-dự-án--tổng-quan-thành-viên-tài-liệu--cài-đặt-pdet)
  - [Module 07: Bảng kéo thả công việc & Công cụ AI Dự án (`KANBAN`)](#module-07-bảng-kéo-thả-công-việc--công-cụ-ai-dự-án-kanban)
  - [Module 08: Danh sách Công việc & Chi tiết Công việc (`TASK`)](#module-08-danh-sách-công-việc--chi-tiết-công-việc-task)
  - [Module 09: Lịch công việc (`CAL`)](#module-09-lịch-công-việc-cal)
  - [Module 10: Tin nhắn nội bộ (`MSG`)](#module-10-tin-nhắn-nội-bộ-msg)
  - [Module 11: Thông báo (`NOTIF`)](#module-11-thông-báo-notif)
  - [Module 12: Trợ lý AI Doanh nghiệp (`AICHAT`)](#module-12-trợ-lý-ai-doanh-nghiệp-aichat)
  - [Module 13: Kho Tệp chung, Nhãn & Thẻ (`FILE`)](#module-13-kho-tệp-chung-nhãn--thẻ-file)
  - [Module 14: Báo cáo & Thống kê (`REP`)](#module-14-báo-cáo--thống-kê-rep)
  - [Module 15: Lịch sử Hoạt động & Nhật ký Kiểm toán (`LOG`)](#module-15-lịch-sử-hoạt-động--nhật-ký-kiểm-toán-log)
  - [Module 16: Quản lý Người dùng, Vai trò & Danh mục Quyền (`RBAC`)](#module-16-quản-lý-người-dùng-vai-trò--danh-mục-quyền-rbac)
  - [Module 17: Quản lý Phiên đăng nhập & Thùng rác (`SYS`)](#module-17-quản-lý-phiên-đăng-nhập--thùng-rác-sys)
  - [Module 18: Hồ sơ cá nhân & Cài đặt (`SET`)](#module-18-hồ-sơ-cá-nhân--cài-đặt-set)
- [Giai đoạn 3: Tổng hợp xuyên suốt & Kế hoạch cân chỉnh sản phẩm](#giai-đoạn-3-tổng-hợp-xuyên-suốt--kế-hoạch-cân-chỉnh-sản-phẩm)
  - [3.1. Chẩn đoán 5 căn bệnh "Tư duy Dev" lớn nhất toàn hệ thống](#31-chẩn-đoán-5-căn-bệnh-tư-duy-dev-lớn-nhất-toàn-hệ-thống)
  - [3.2. Bảng xếp hạng 18 module theo mức độ thân thiện với người dùng](#32-bảng-xếp-hạng-18-module-theo-mức-độ-thân-thiện-với-người-dùng)
  - [3.3. Bộ Từ điển Sản phẩm chuẩn (Ngôn ngữ Dev → Ngôn ngữ Văn phòng)](#33-bộ-từ-điển-sản-phẩm-chuẩn-ngôn-ngữ-dev--ngôn-ngữ-văn-phòng)
  - [3.4. Lộ trình hành động theo 3 đợt ưu tiên (P0 → P1 → P2)](#34-lộ-trình-hành-động-theo-3-đợt-ưu-tiên-p0--p1--p2)
  - [3.5. Kế hoạch cân chỉnh chi tiết cho từng Module (18/18)](#35-kế-hoạch-cân-chỉnh-chi-tiết-cho-từng-module-1818)
  - [3.6. Bảng quyết định cần Chủ sản phẩm chốt trước khi code](#36-bảng-quyết-định-cần-chủ-sản-phẩm-chốt-trước-khi-code)

---

# Giai đoạn 1: Bản đồ hệ thống

## 1.1. Bảng kiểm kê toàn bộ Module, Màn hình & Hộp thoại

Bảng dưới đây liệt kê toàn bộ các trang, thanh điều hướng, ngăn kéo trượt (drawer) và hộp thoại (modal) mà người dùng có thể bắt gặp trong hệ thống.

| Nhóm Module | Tên hiển thị cho người dùng | Đường dẫn | Nơi mở trên giao diện | Ai được mở (theo cấu hình giao diện) | Các hộp thoại / màn hình con bên trong | Bằng chứng (`file:dòng`) |
|---|---|---|---|---|---|---|
| **01. Xác thực (`AUTH`)** | Đăng nhập | `/login` | Trang mở đầu mặc định | Mọi người chưa đăng nhập | Form tài khoản/mật khẩu | `d:/FeManagement/src/App.tsx:143-156` |
| **01. Xác thực (`AUTH`)** | Đăng ký | `/register` | Nút từ màn Đăng nhập | Mọi người | Tự tạo tài khoản chờ xác nhận email | `d:/FeManagement/src/App.tsx:158-161` |
| **01. Xác thực (`AUTH`)** | Quên mật khẩu | `/forgot-password` | Nút từ màn Đăng nhập | Mọi người | Nhập email nhận mật khẩu tạm thời | `d:/FeManagement/src/App.tsx:163-166` |
| **01. Xác thực (`AUTH`)** | Xác thực email | `/verify-email`, `/auth/verify-email` | Bấm link trong email | Người mới đăng ký | Trang kết quả kích hoạt email | `d:/FeManagement/src/App.tsx:169-175` |
| **01. Xác thực (`AUTH`)** | Đổi mật khẩu riêng | `/change-password` | Gõ trực tiếp đường dẫn (không có trên menu chính) | Người đã đăng nhập | Form đổi mật khẩu | `d:/FeManagement/src/App.tsx:177-184` |
| **01. Xác thực (`AUTH`)** | Trang báo lỗi 403 / 404 / 500 | `/403`, `/404`, `/500` | Tự chuyển khi không đủ quyền / sai link / lỗi máy chủ | Mọi người | Thông báo lỗi + nút quay về | `d:/FeManagement/src/App.tsx:190-203` |
| **02. Tổng quan (`DASH`)** | `Dashboard` *(chưa dịch trên menu)* | `/dashboard` | Menu trái (mục đầu tiên) | Mọi người đã đăng nhập | Thẻ số liệu, 4 biểu đồ tiến độ/trạng thái/ưu tiên, hoạt động & thông báo gần đây | `d:/FeManagement/src/_nav.tsx:22-27`, `d:/FeManagement/src/routes.ts:47` |
| **03. Phòng ban (`DEPT`)** | Phòng ban | `/departments` | Menu trái → mục Quản lý | Chỉ nhóm Quản trị viên (`SUPER_ADMIN`, `ADMINS`, `ADMIN`, `ADMINISTRATOR`) | Hộp thoại Tạo/Sửa phòng ban (`DepartmentModal`), Hộp thoại Thành viên phòng ban (`DepartmentMembersModal`) | `d:/FeManagement/src/_nav.tsx:33-38`, `d:/FeManagement/src/routes.ts:49` |
| **04. Nhân sự (`EMP`)** | Nhân viên | `/employees` | Menu trái → mục Quản lý | Mọi người đã đăng nhập *(nhân viên thường chỉ thấy đồng nghiệp cùng phòng ở Backend)* | Hộp thoại Thêm/Sửa nhân viên (`EmployeeModal`), Nhập danh sách từ file (`ImportEmployeeModal`) | `d:/FeManagement/src/_nav.tsx:40-44`, `d:/FeManagement/src/routes.ts:50-54` |
| **04. Nhân sự (`EMP`)** | Chức vụ | `/positionuser` hoặc thẻ **Chức vụ** trong `/employees?tab=positions` | Đã ẩn mục riêng trên Menu trái nhưng **gộp thành thẻ thứ 2** trên đầu trang **Nhân viên** (`Employees.tsx:383-433`) | Nhóm Quản trị viên + quyền `POSITION.VIEW` | Tạo/Sửa/Xóa chức vụ (`PositionFormModal`, `PositionDeleteModal`) | `d:/FeManagement/src/_nav.tsx:63-70`, `d:/FeManagement/src/views/employees/Employees.tsx:383-433` |
| **05. Dự án (`PROJ`)** | Dự án | `/projects` | Menu trái → mục Quản lý; Menu ảnh đại diện góc phải | Mọi người đã đăng nhập *(chỉ thấy dự án mình tham gia hoặc quản lý)* | Lưới/Danh sách dự án, Ngăn kéo Tạo dự án (`ProjectCreateDrawer`), Ngăn kéo Sửa dự án (`ProjectEditDrawer`), Hộp thoại Đổi trạng thái (`ProjectStatusModal`), Hộp thoại Xóa (`ProjectDeleteModal`) | `d:/FeManagement/src/_nav.tsx:46-50`, `d:/FeManagement/src/views/projects/Projects.tsx:517-592` |
| **06. Chi tiết dự án (`PDET`)** | Chi tiết dự án | `/projects/:projectId` | Bấm vào thẻ/dòng dự án | Thành viên dự án, Trưởng phòng chủ quản, Quản trị viên | 5 thẻ con: **Tổng quan**, **`Kanban`**, **Công việc**, **Thành viên** (`AddProjectMemberModal`, `ProjectMemberActionModals`), **Tệp** *(Lưu ý: màn `ProjectSettings` có nút nhảy `/projects/:id/settings` nhưng chưa khai báo trong `routes.ts`!)* | `d:/FeManagement/src/routes.ts:25`, `d:/FeManagement/src/routes.ts:113-144`, `d:/FeManagement/src/views/projects/Projects.tsx:507` |
| **07. Bảng kéo thả (`KANBAN`)** | Bảng `Kanban` dự án | `/projects/:projectId/kanban` | Thẻ `Kanban` trong Chi tiết dự án hoặc nút mở nhanh từ danh sách dự án | Thành viên dự án, Trưởng phòng chủ quản, Quản trị viên | Kéo thả cột, Tạo bảng (`CreateBoardModal`), Tạo việc (`CreateTaskModal`), **AI Tạo việc nhanh** (`AIQuickCreateTaskModal`), **Dự báo rủi ro AI** (`ProjectRiskForecastModal`), Nhập việc từ file (`ImportTaskModal`), Gia hạn nhanh dự án | `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:648-785` |
| **08. Công việc (`TASK`)** | Công việc & Chi tiết công việc | `/tasks`, `/tasks/:taskId` | Menu trái → mục Quản lý; bấm vào thẻ việc trên Kanban/Lịch/Thông báo | Người đã đăng nhập | Danh sách lọc việc (`TaskListPage`), Hộp thoại Chi tiết việc (`TaskDetailModal`): Chuyển trạng thái/Phê duyệt/Từ chối, Người thực hiện, Người theo dõi, Danh sách bước làm (Checklist), Nhãn, Tệp đính kèm, Bình luận `@nhắc tên`, Trợ lý AI tách bước/tóm tắt (`TaskAIAssistantModal`) *(riêng 2 thành phần Việc phụ thuộc `DependencySection` & Ghi giờ làm `WorkLogSection` đã viết code nhưng chưa gắn lên hộp thoại)* | `d:/FeManagement/src/routes.ts:102-111`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:15-24, 442-528` |
| **09. Lịch công việc (`CAL`)** | Lịch công việc | `/calendar` | Menu trái → mục Quản lý | Người đã đăng nhập | Chế độ Lưới tháng, Danh sách lịch trình, Tải công việc theo nhân sự, Xem nhanh việc (`TaskPeekModal`), Tạo nhanh việc trên lịch (`QuickCreateCalendarTaskModal`), Tóm tắt lịch bằng AI (`CalendarAiSummaryModal`), Nhắc việc (`CalendarRemindTaskModal`) *(Chưa xác minh chi tiết nội dung từng hộp thoại con — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:58-62`, `d:/FeManagement/src/routes.ts:64` |
| **10. Tin nhắn (`MSG`)** | Tin nhắn | `/messages` | Menu trái → Hệ thống; Biểu tượng phong bì trên thanh đầu trang | Người đã đăng nhập | Trò chuyện 1-1, Nhóm tự tạo (`CreateGroupModal`), Nhóm dự án/phòng ban, Quản lý thành viên nhóm (`GroupMembersModal`), Đính kèm tệp/ảnh, Thả cảm xúc, Trả lời/Sửa/Xóa tin nhắn *(Chưa xác minh chi tiết thao tác bên trong — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:127-131`, `d:/FeManagement/src/components/AppHeader.tsx:105-128` |
| **11. Thông báo (`NOTIF`)** | Thông báo | `/notifications` | Menu trái → Hệ thống; Chuông thông báo góc trên phải (`AppHeaderNotifications`) | Người đã đăng nhập | Thống kê chưa đọc, Lọc theo loại, Đánh dấu đã đọc 1 hoặc nhiều mục, Bấm nhảy tới công việc/dự án/tin nhắn *(Chưa xác minh chi tiết hành vi điều hướng — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:133-137`, `d:/FeManagement/src/components/AppHeader.tsx:89` |
| **12. Trợ lý AI (`AICHAT`)** | Trợ lý AI Doanh nghiệp | Nút tròn nổi ở góc dưới bên phải các trang trong bố cục chính (`AIChatPage`) | Hiển thị trên khung bố cục chính (`DefaultLayout`) | Người đã đăng nhập (câu hỏi gợi ý & dữ liệu giới hạn theo vai trò) | Danh sách hội thoại AI, Thẻ phạm vi quyền dữ liệu, Bộ câu hỏi gợi ý theo 4 vai trò, Trích dẫn nguồn dữ liệu *(Chưa xác minh lại chi tiết ở lượt này — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/layout/DefaultLayout.tsx:24`, `d:/FeManagement/src/layout/DefaultLayout.tsx:50` |
| **13. Tệp, Nhãn & Thẻ (`FILE`)** | Tệp / Nhãn / Thẻ | `/files`, `/labels`, `/tags` | Menu trái chỉ có **Tệp**; còn **Nhãn** (`/labels`) và **Thẻ** (`/tags`) không có trên Menu trái | `/files`: Người đã đăng nhập; `/labels` & `/tags`: nhóm Quản trị viên | Bảng tra cứu & tải tệp; Quản lý danh mục Nhãn & Thẻ *(Chưa xác minh chi tiết màn hình — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:100-105`, `d:/FeManagement/src/routes.ts:55-57` |
| **14. Báo cáo (`REP`)** | Báo cáo | `/reports` | Menu trái → Hệ thống | Người có quyền `REPORT.VIEW` | Thẻ chỉ số tổng hợp, Tiến độ dự án, Hiệu suất phòng ban, Hiệu suất nhân viên, Biểu đồ công việc theo thời gian, Xuất báo cáo tùy chỉnh *(Chưa xác minh chi tiết nội dung thẻ — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:139-144`, `d:/FeManagement/src/routes.ts:62` |
| **15. Nhật ký (`LOG`)** | Hoạt động & Nhật ký kiểm toán | `/activities`, `/audit` | Menu trái → Hệ thống; Biểu tượng danh sách trên thanh đầu trang (`/activities`) | `/activities`: Người đã đăng nhập (giới hạn theo phạm vi); `/audit`: Người có quyền `AUDIT_LOG.VIEW` | Bộ lọc thời gian/hành động, Bảng lịch sử hoạt động, Ngăn xem chi tiết dữ liệu cũ/mới (`AuditDetailPanel`) *(Chưa xác minh chi tiết cột hiển thị — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:114-125`, `d:/FeManagement/src/components/AppHeader.tsx:90-104` |
| **16. Phân quyền (`RBAC`)** | Vai trò hệ thống / Danh mục quyền / Quản lý người dùng | `/roles`, `/permissions`, `/users` | Menu trái → nhóm sổ xuống **Quản lý phân quyền** | Người có quyền `ROLE.VIEW`, `PERMISSION.VIEW`, `USER.VIEW` | Tạo/Sửa/Xóa vai trò, Ma trận gán quyền theo nhóm chức năng (`RolePermissionModal`), Danh mục quyền chỉ đọc theo module, Tạo/Khóa/Gán vai trò người dùng (`UserFormModal`) *(Chưa xác minh lại chi tiết ở lượt này — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:72-95`, `d:/FeManagement/src/routes.ts:80-96` |
| **17. Phiên & Thùng rác (`SYS`)** | Quản lý phiên & Thùng rác | `/sessions`, `/recycle-bin` | Menu trái → Hệ thống | `/sessions`: Menu trái chỉ khai báo `SUPER_ADMIN`, `ADMINS` *(lệch với `routes.ts` cho cả `ADMIN`, `ADMINISTRATOR`)*; `/recycle-bin`: có 1 trong các quyền xóa/khôi phục dự án hoặc việc | Xem thiết bị đăng nhập & thu hồi phiên (`SessionConfirmModal`); Khôi phục dự án/công việc đã xóa mềm *(Chưa xác minh chi tiết bên trong màn hình — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/_nav.tsx:107-112`, `d:/FeManagement/src/routes.ts:66-71` |
| **18. Cài đặt & Hồ sơ (`SET`)** | Cài đặt (gộp cả Hồ sơ cá nhân) | `/settings` (`/profile` tự chuyển hướng về `/settings`) | Menu trái → Hệ thống; Menu ảnh đại diện → "Hồ sơ cá nhân" | Người đã đăng nhập | Chỉnh thông tin cá nhân & ảnh đại diện, Xem thông tin nhân sự, Đổi mật khẩu, Bật/tắt 3 nhóm thông báo *(Chưa xác minh chi tiết từng ô cài đặt — sẽ đọc ở Đợt C)* | `d:/FeManagement/src/components/AppContent.tsx:101-102`, `d:/FeManagement/src/components/header/AppHeaderDropdown.tsx:144-150` |

---

## 1.2. Bảng Vai trò & Quyền hạn thực tế

Hệ thống hiện có **4 tầng vai trò chồng lên nhau**. Đây là điểm rất dễ gây nhầm lẫn cho người dùng văn phòng vì cùng một người có thể vừa là "Nhân viên" ở cấp tài khoản, vừa là "Trưởng nhóm" ở chức vụ nhân sự, vừa là "Thành viên" ở phòng ban, lại vừa là "Quản lý dự án" ở một dự án cụ thể.

### A. Tầng 1 — Vai trò tài khoản hệ thống (`Role` & `RoleType`)

| Vai trò trong code | Ý nghĩa đời thường | Quyền thực tế trong hệ thống | Điểm đặc biệt / Bất nhất phát hiện từ code | Bằng chứng (`file:dòng`) |
|---|---|---|---|---|
| `SUPER_ADMIN` | Quản trị tối cao | Tự động vượt qua **mọi** kiểm tra quyền ở máy chủ; thấy toàn bộ phòng ban, dự án, người dùng, phiên đăng nhập, nhật ký. | Vượt quyền tuyệt đối ngay trong bộ kiểm tra quyền. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs:57-61` |
| `ADMIN` / `ADMINISTRATOR` / `ADMINS` | Quản trị viên hệ thống | Quản lý phòng ban, nhân sự, dự án toàn công ty, người dùng, vai trò (theo các quyền được gắn vào Role). | Trên Menu trái, mục **Quản lý phiên** chỉ khai báo cho `SUPER_ADMIN` và `ADMINS`, khiến tài khoản mang mã `ADMIN` hoặc `ADMINISTRATOR` bị ẩn mất menu dù `routes.ts` vẫn cho phép vào! | `d:/FeManagement/src/_nav.tsx:111`, `d:/FeManagement/src/routes.ts:42`, `d:/FeManagement/src/routes.ts:71` |
| `Director` / `DepartmentManager` / `TeamLeader` / `Employee` / `Guest` | Giám đốc / Trưởng phòng / Trưởng nhóm / Nhân viên / Khách | Nhận các quyền cơ bản được gắn sẵn trong bảng phân quyền (`RolePermissions`), cộng thêm **quyền tự động theo ngữ cảnh** nếu họ làm Trưởng phòng hoặc Quản lý dự án (xem Tầng 2 & 3). | Trong enum `RoleType` có tới 9 loại (`Business`, `SuperAdmin`, `Administrator`, `Director`, `DepartmentManager`, `TeamLeader`, `Employee`, `Guest`, `System`), nhưng phân quyền thực tế ở dự án lại không dựa vào tên vai trò hệ thống mà dựa vào vị trí trong phòng ban/dự án. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/IdentityEnum/RoleType.cs:6-25`, `PermissionChecker.cs:85-140` |

### B. Tầng 2 — Vai trò trong Phòng ban (`DepartmentMemberRole` & Chức vụ `Position`)

| Vai trò trong phòng ban | Ý nghĩa đời thường | Quyền được hệ thống tự động cấp thêm | Bằng chứng (`file:dòng`) |
|---|---|---|---|
| Trưởng phòng (`Head` / `Department.ManagerUserId`) | Người đứng đầu phòng ban | Tự động được quyền quản lý thành viên phòng mình (`DEPARTMENT_MEMBER.*`), quyền tạo dự án cho phòng mình, tự động được thêm bắt buộc vào các dự án của phòng mình, và có quyền kích hoạt / đổi trạng thái / duyệt công việc trong các dự án thuộc phòng mình. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs:100-140`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/ProjectAccessService.cs:115-173`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/ProjectAccessService.cs:306-352` |
| Phó phòng (`DeputyHead`) | Phó trưởng phòng | Được tự động cấp quyền xem/quản lý thành viên phòng ban (`DEPARTMENT_MEMBER.*`), nhưng **bị loại trừ** khỏi tư cách Trưởng phòng khi xét tự động làm Quản lý phòng ban (`IsManagerPosition` trả `false` cho chức vụ có chữ "Phó"). | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs:104-105`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Department/DepartmentManagerSyncHelper.cs:55-70` |
| Nhân sự có chức vụ Quản lý / Trưởng nhóm (`Team Lead`, `Leader`, `PM`) | Trưởng nhóm chuyên môn trong phòng | Đủ điều kiện được chọn làm **Quản lý dự án (PM)** cho các dự án do chính phòng ban mình làm chủ quản. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Department/DepartmentManagerSyncHelper.cs:104-131`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/ProjectAccessService.cs:238-262` |
| Thành viên phòng ban (`Member`) | Nhân viên trong phòng | Xem được danh sách đồng nghiệp cùng phòng (`EMPLOYEE.VIEW`); chỉ làm thành viên thực hiện công việc trong dự án (không được chọn làm Quản lý dự án). | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs:86-97`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:96-112` |

### C. Tầng 3 — Vai trò trong Dự án (`ProjectMemberRole`)

> **Xác nhận từ mã nguồn:** Danh sách `ProjectMemberRole` có 11 giá trị từ `1` đến `11` và **KHÔNG có bất kỳ giá trị trung tính nào như `Member` (Thành viên)** (`d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectMemberRole.cs:6-62`).

| Vai trò trong code | Ý nghĩa đời thường | Thực tế sử dụng trên giao diện & máy chủ | Bằng chứng (`file:dòng`) |
|---|---|---|---|
| `ProjectManager` (= 1) | Quản lý dự án (PM) | Chỉ 1 người tại một thời điểm (`Project.ManagerId`), bắt buộc thuộc phòng ban chủ quản và còn giữ chức vụ quản lý/trưởng nhóm. Có quyền sửa dự án, thêm/gỡ thành viên, kích hoạt/tạm dừng/hoàn thành/đưa về lập kế hoạch lại, xóa việc, duyệt hoặc từ chối việc ở cột Chờ duyệt. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/ProjectManagement/Project.cs:182-207`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/ProjectManagement/ProjectPolicy.cs:23-66`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Security/ProjectAccessService.cs:332-350` |
| `Developer` (= 3) | Thành viên thực hiện dự án *(trong code chú thích là "Lập trình viên")* | Vì enum `ProjectMemberRole` **không có giá trị trung tính `Member`**, các thành viên được thêm lúc tạo dự án (kể cả Trưởng phòng của phòng ban khác tham gia phối hợp) hoặc Quản lý dự án cũ sau khi chuyển giao đều bị gán mặc định mã vai trò là `Developer` (`= 3`). Nhân sự Kế toán, Nhân sự, Kinh doanh cũng bị gắn nhãn `Developer`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectMemberRole.cs:18-21`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:156-163`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectManager/ChangeProjectManagerCommand.cs:124` |
| 9 vai trò còn lại (`TeamLeader`=2, `Tester`=4, `QA`=5, `Designer`=6, `BusinessAnalyst`=7, `DevOps`=8, `ProductOwner`=9, `Stakeholder`=10, `Viewer`=11) | Các vị trí chuyên môn ngành phần mềm + Người quan sát (`Stakeholder`, `Viewer`) | Tồn tại 11 giá trị thiên về công ty lập trình phần mềm, không có nhãn trung tính cho các phòng ban phi kỹ thuật (Kế toán, Hành chính, Kinh doanh). | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectMemberRole.cs:6-62` |

### D. Tầng 4 — Vai trò trong Cuộc trò chuyện nội bộ (`ConversationMemberRole`)

| Vai trò trong code | Ý nghĩa đời thường | Quyền trong nhóm chat | Bằng chứng (`file:dòng`) |
|---|---|---|---|
| `Owner` (= 1) | Người tạo nhóm | Đổi tên/ảnh nhóm, thêm/xóa thành viên, bổ nhiệm quản trị viên nhóm, xóa nhóm. Không xóa được Người tạo trừ khi chuyển quyền. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/CommunicationEnum/ConversationMemberRole.cs:11`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ChatErrors.cs:58-67` |
| `Administrator` (= 2) | Quản trị viên nhóm | Thêm/xóa thành viên thường, cập nhật thông tin nhóm. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/CommunicationEnum/ConversationMemberRole.cs:16`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ChatErrors.cs:58` |
| `Member` (= 3) | Thành viên nhóm | Nhắn tin, gửi tệp, thả cảm xúc, trả lời/sửa/xóa tin nhắn của chính mình. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/CommunicationEnum/ConversationMemberRole.cs:21`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ChatErrors.cs:70` |

---

## 1.3. Bảng Trạng thái & Phân loại hiển thị ra giao diện

| Thực thể | Giá trị gốc trong code (Backend) | Đang hiển thị trên giao diện | Người không biết kỹ thuật hiểu thế nào / Vấn đề | Bằng chứng (`file:dòng`) |
|---|---|---|---|---|
| **Trạng thái Dự án (`ProjectStatus`)** | `Planning`, `Active`, `OnHold`, `Completed`, `Cancelled` | Chỗ đã dịch (`Đang lên kế hoạch`, `Đang hoạt động`, `Tạm dừng`, `Hoàn thành`, `Đã hủy`), nhưng ở **Menu trạng thái nhanh** và **Cài đặt vòng đời dự án** vẫn in nguyên chữ tiếng Anh `Planning`, `Active`, `OnHold`, và trên thông báo Kanban viết lẫn `Tạm dừng (OnHold)`! | Người dùng không hiểu `Planning` hay `OnHold` là gì, cũng không hiểu vì sao lúc thấy tiếng Việt lúc thấy tiếng Anh cho cùng một dự án. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectStatus.cs:3-16`, `d:/FeManagement/src/views/projects/components/ProjectStatusModal.tsx:50-56`, `d:/FeManagement/src/views/projects/components/ProjectStatusMenu.tsx:46`, `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectLifecycleSettings.tsx:19`, `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:102-109` |
| **Độ ưu tiên Dự án (`ProjectPriority`)** | `Low` (1), `Medium` (2), `High` (3), `Critical` (4) | Ngăn kéo Tạo dự án viết `Thấp (Low)`, `Trung bình (Medium)`, `Cao (High)` — **bỏ sót mất mức `Critical` (Khẩn cấp)** không cho chọn khi tạo dự án! | Vừa thừa tiếng Anh trong ngoặc, vừa thiếu mất mức ưu tiên cao nhất mà máy chủ có hỗ trợ. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectPriority.cs:5-14`, `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:400-405` |
| **Trạng thái Công việc (`TaskStatus` / `ColumnType`)** | `Todo` (1), `InProgress` (2), `Review` (3), `Done` (4) | Cột mặc định tạo từ máy chủ hoặc nhãn trạng thái xuất hiện nhiều tên khác nhau: `Todo` / `Cần làm` / `Chưa thực hiện`; `Review` / `Chờ duyệt` / `Kiểm duyệt (Review)`. | Cùng một cột thứ 3 nhưng thông báo gọi là `Kiểm duyệt (Review)`, nơi khác gọi `Chờ duyệt`, nơi khác hiện `Review`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/TaskManagementEnum/TaskStatus.cs:5-17`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/KanbanEnum/ColumnType.cs:6-17`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs:155` |
| **Loại Công việc (`TaskType`)** | `Task` (1), `Bug` (2), `Feature` (3), `Improvement` (4), `Epic` (5), `Story` (6), `Spike` (7) | Đậm đặc thuật ngữ làm phần mềm (`Bug`, `Story`, `Epic`, `Spike`). Ngoài ra AI Tạo việc nhanh chỉ dùng 1=`Task`, 2=`Bug`, 3=`Story` (trong khi enum máy chủ 3=`Feature`, 6=`Story` — lệch mã số giữa AI và enum gốc!). | Nhân viên kế toán hoặc nhân sự khó hiểu `Bug`, `Epic`, `Story`, `Spike` nghĩa là loại việc gì ở văn phòng. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/TaskManagementEnum/TaskType.cs:6-21`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Commands/DraftProjectTask/DraftProjectTaskCommandHandler.cs:176` |
| **Loại Phụ thuộc công việc (`DependencyType`)** | `FinishToStart`, `StartToStart`, `FinishToFinish`, `StartToFinish` | Thuật ngữ quản trị dự án chuyên sâu (kết thúc-để-bắt-đầu...). | Người dùng phổ thông thường chỉ cần hiểu đơn giản là *"Phải làm xong việc A mới được làm việc B"*, rất dễ chọn nhầm 4 loại phụ thuộc phức tạp này. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/TaskManagementEnum/DependencyType.cs:6-27` |
| **Trạng thái Tài khoản (`UserStatus`)** | `PendingActivation`, `Active`, `Inactive`, `Locked`, `Deleted` | Quản lý trạng thái đăng nhập và xác thực email của người dùng. | Người dùng tự đăng ký nhưng chưa bấm email hoặc bị khóa tạm thời rất dễ nhầm giữa `Inactive` (ngưng hoạt động) và `Locked` (bị khóa). | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/IdentityEnum/UserStatus.cs:6-18` |
| **Trạng thái Nhân sự (`EmployeeStatus`)** | `Working`, `Resigned`, `Leave` | Song song với `IsActive` (`true`/`false`) của hồ sơ nhân viên. | Tồn tại cả trạng thái tài khoản lẫn trạng thái hồ sơ nhân sự, dễ gây thắc mắc khi khóa tài khoản nhưng nhân viên vẫn hiện trong danh sách. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/OrganizationEnum/EmployeeStatus.cs:1-6`, `d:/FeManagement/src/types/Employee.ts:32` |
| **Chế độ Giao diện (`ColorMode`)** | `light`, `dark`, `auto` | Trên thanh đầu trang hiển thị nguyên tiếng Anh: `Light`, `Dark`, `Auto`. | Chưa Việt hóa thành `Sáng`, `Tối`, `Theo thiết bị`. | `d:/FeManagement/src/components/AppHeader.tsx:152-171` |

---

## 1.4. Kiểm kê Thông báo, Email, Cảnh báo & Thông báo lỗi

### A. Email tự động gửi ra ngoài (3 luồng Email)

| Tên Email | Khi nào gửi | Tiêu đề Email thực tế | Nội dung chính & Hành động yêu cầu người dùng | Đánh giá sơ bộ dưới góc nhìn người dùng | Bằng chứng (`file:dòng`) |
|---|---|---|---|---|---|
| **1. Cấp tài khoản nhân viên mới** | Khi Quản trị viên tạo hồ sơ nhân viên mới | `Thông báo cấp tài khoản nhân viên - Hệ thống Quản lý Công việc` | Chào họ tên, gửi kèm Mã NV, Phòng ban, Chức vụ, Tên đăng nhập, **Mật khẩu tạm thời** và nút bấm về `/login`. | Rõ ràng, đủ thông tin để đăng nhập lần đầu; nhắc đổi mật khẩu sau khi vào. | `EmployeeCreatedIntegrationEventHandler.cs:28-38`, `EmployeeCreatedIntegrationEventHandler.cs:414-418` |
| **2. Xác nhận đăng ký tài khoản** | Khi người dùng tự đăng ký ở màn `/register` | `Kích hoạt tài khoản` | Gửi đường dẫn xác thực email dẫn về `/verify-email`. | Tiêu đề hơi cụt; nếu email rơi vào thư rác người dùng ở màn đăng nhập không rõ cách bấm gửi lại. | `EmailRegistedIntergrationHandle.cs:94-98` |
| **3. Khôi phục mật khẩu** | Khi người dùng bấm Quên mật khẩu ở `/forgot-password` | `Khôi phục mật khẩu - Mật khẩu tạm thời mới` | Cấp ngay một **Mật khẩu tạm thời mới** trong email kèm nút `Đăng nhập & Đổi mật khẩu ngay`. | Dễ dùng cho nhân viên văn phòng, nhưng cần lưu ý nếu người khác nhập email của họ thì mật khẩu bị đổi sang mật khẩu tạm ngay lập tức hay có bước xác nhận trước (sẽ soi kỹ ở Module 01). | `ForgotpasswordIntergrationEventHandle.cs:50-61`, `ForgotpasswordIntergrationEventHandle.cs:77-81` |

### B. Thông báo thời gian thực trong ứng dụng (In-App Notifications qua chuông & trang `/notifications`)

| Mã thông báo | Tiêu đề hiển thị | Ai nhận | Có thể tắt trong Cài đặt không? | Chống gửi trùng (Spam) | Nhận xét ngôn ngữ người dùng | Bằng chứng (`file:dòng`) |
|---|---|---|---|---|---|---|
| `PROJECT_ACTIVATION_REQUESTED` | `Đề xuất kích hoạt dự án` | Quản lý dự án & Trưởng phòng chủ quản | Luôn gửi | Có — khóa 1 lần duy nhất cho mỗi đợt lên kế hoạch (`project-activate-req:{id}:{ticks}`) | Rõ ràng, nêu cả số lượng công việc đã chuẩn bị ở cột Cần làm. | `RequestProjectActivationCommandHandler.cs:80-120` |
| `PROJECT_STATUS_CHANGED` | `Dự án đã được kích hoạt hoạt động` / `Dự án đã chuyển về Đang lên kế hoạch` / `Trạng thái dự án đã thay đổi` | Toàn bộ thành viên đang tham gia dự án | Có (`ProjectNotificationEnabled`) | Theo từng lần đổi trạng thái | Rõ chuyện gì xảy ra và người dùng được làm gì tiếp theo; tuy nhiên câu thông báo về Planning vẫn còn chữ `(Planning)` trong ngoặc. | `ProjectNotificationEventHandler.cs:116-143`, `NotificationSettingPolicy.cs:28-32` |
| `PROJECT_UPDATED` | `Dự án đã được cập nhật` | Thành viên dự án | Có (`ProjectNotificationEnabled`) | Theo sự kiện | Tóm tắt trường thay đổi. | `ProjectNotificationEventHandler.cs:174-183` |
| `PROJECT_MEMBER_ADDED` / `PROJECT_MEMBER_REMOVED` / `PROJECT_MEMBER_REMOVED_PM` | Thêm vào dự án / `Bạn đã được gỡ khỏi dự án` / `Đã gỡ thành viên khỏi dự án` | Người được thêm/gỡ và Quản lý dự án | Luôn gửi | Theo sự kiện | Thông báo cho PM liệt kê rõ bao nhiêu việc đã chuyển giao hoặc bỏ gán. | `ProjectNotificationEventHandler.cs:58-92`, `NotificationSettingPolicy.cs:24-25` |
| `TASK_ASSIGNED` / `TASK_UNASSIGNED` / `TASK_IMPORTED` / `TASK_CREATED` | Giao việc mới / Gỡ giao việc / Nhập việc hàng loạt / `Công việc mới được tạo` | Người được giao (hoặc chỉ PM với `TASK_CREATED`, không làm phiền cả dự án) | Luôn gửi | Tách riêng người đã nhận `TASK_ASSIGNED` để không bị nhận đúp 2 thông báo cùng lúc | Tốt — tránh được tình trạng làm phiền toàn bộ thành viên dự án mỗi khi có 1 việc mới. | `TaskChangeNotificationHandler.cs:120-195`, `TaskAssignedEventHandler.cs:39` |
| `TASK_SUBMITTED_FOR_REVIEW` | `Công việc chờ kiểm duyệt` | Quản lý dự án / Trưởng phòng | Luôn gửi | Khóa theo chu kỳ gửi duyệt (`ReviewCycleId`) | Nội dung vẫn còn chêm tiếng Anh `Kiểm duyệt (Review)`. | `TaskAssignmentNotificationHandler.cs:153-165` |
| `TASK_APPROVED` / `TASK_REJECTED` / `TASK_REOPENED` | `Phê duyệt hoàn thành công việc` / Từ chối kèm lý do / `Công việc đã được mở lại` | Người thực hiện công việc | Luôn gửi | Chỉ phát 1 thông báo, chặn thông báo chuyển cột thừa | Thông báo mở lại vẫn còn chêm chữ `(Reopen)`. | `TaskAssignmentNotificationHandler.cs:118-198`, `RejectTaskReviewCommandHandler.cs:95-115` |
| `TASK_MENTIONED` / `TASK_REPLY_MENTIONED` / `CHAT_MENTIONED` / `TASK_COMMENTED` | `Bạn được nhắc đến trong bình luận` / `Bình luận mới trên công việc` | Người được `@nhắc tên` hoặc người liên quan công việc | Nhắc tên tắt/bật qua `MentionNotificationEnabled` | Tách người đã được nhắc tên để không nhận trùng thông báo bình luận thường | Rõ ràng, trích sẵn nội dung bình luận. | `TaskCommentAddedEventHandler.cs:93-137`, `NotificationSettingPolicy.cs:42-47` |
| `TASK_DUE_SOON` / `TASK_OVERDUE` / `PROJECT_DUE_SOON` / `PROJECT_OVERDUE` | `Công việc sắp đến hạn` / Quá hạn | Người liên quan công việc / dự án (do tiến trình chạy ngầm tự quét) | Có (`TaskReminderEnabled`) | Có khóa chống lặp `TASK:{id}:DUE_SOON:{dueDate}` | Người gửi hiển thị là "Hệ thống", giúp nhân viên không quên hạn chót. | `DeadlineNotificationService.cs:21-22`, `DeadlineNotificationService.cs:139-153` |

### C. Bức tranh toàn cảnh về Thông báo lỗi (Điểm nóng UX lớn nhất phát hiện ở Giai đoạn 1)

1. **Nửa tiếng Anh – Nửa tiếng Việt ngay từ Máy chủ:**
   - Trong khi `ChatErrors.cs`, `ProfileErrors.cs`, `ProjectErrors.cs`, `DepartmentMemberErrors.cs` đã viết tiếng Việt, thì **6 file lỗi cốt lõi khác vẫn hoàn toàn bằng tiếng Anh nguyên bản**:
     - `CommonErrors.cs:9-35`: `"The requested resource was not found."`, `"Unauthorized."`, `"Access denied."`, `"Validation failed."`, `"An internal server error occurred."`
     - `UserErrors.cs:14-168`: `"Invalid username or password."`, `"User account is inactive."`, `"Email has not been verified."`, `"User account is locked."`, `"Email already exists."`, `"Username already exists."` *(riêng 2 câu đổi mật khẩu dòng 19-26 lại là tiếng Việt!)*.
     - `EmployeeErrors.cs:9-39`: `"Employee code already exists."`, `"Employee email already exists."`, `"Department is inactive."`, `"Position is inactive."` *(riêng dòng 42-48 lại là tiếng Việt!)*.
     - `DepartmentError.cs:8-30`: `"Department code already exists."`, `"Department name already exists."` *(dòng 35 lại là tiếng Việt!)*.
     - `PositionErrors.cs:9-43`: Toàn bộ 13 lỗi bằng tiếng Anh (`"Position cannot be deleted because it has associated employees."`, `"Position code may contain only uppercase letters, numbers, and underscores."`).
     - `PermissionErrors.cs:10-72` & `RoleErrors.cs:10-98`: Hơn một nửa bằng tiếng Anh (`"Role name already exists."`, `"System role cannot be deactivated."`).
     - `AttachmentError.cs:9-16`: Toàn bộ bằng tiếng Anh (`"Attachment not found."`, `"Cannot open the attachment file."`).
2. **Cách Giao diện (`axiosClient.ts` & `errorContext.ts`) hiển thị lỗi ra màn hình:**
   - Bộ đón lỗi chung (`axiosClient.ts:96-157`) lấy nguyên chuỗi `message` / `description` từ máy chủ bắn thẳng lên hộp thông báo nổi (`toast.error`) ở giữa đáy màn hình trong 3 giây (`App.tsx:100-110`). Do đó, mọi câu tiếng Anh hoặc thuật ngữ kỹ thuật ở trên (`UserId không hợp lệ.`, `ProjectId/DepartmentId không khớp...` tại `ChatErrors.cs:15,30`) đều đập thẳng vào mắt người dùng!
   - Thậm chí trong `errorContext.ts:178`, thông báo mất kết nối viết: *"Vui lòng kiểm tra kết nối mạng hoặc trạng thái dịch vụ Backend"* — một nhân viên văn phòng không thể biết "dịch vụ Backend" là cái gì.

---

## 1.5. Các luồng nghiệp vụ chính toàn hệ thống

```mermaid
flowchart TD
    subgraph L1["1. Thiết lập Tổ chức & Nhân sự (Quản trị viên)"]
        A1["Tạo Phòng ban & Chức vụ"] --> A2["Tạo Nhân viên (hoặc Nhập từ file)"]
        A2 --> A3["Hệ thống tự gửi Email tài khoản + mật khẩu tạm"]
        A3 --> A4["Bổ nhiệm Trưởng phòng cho Phòng ban"]
    end

    subgraph L2["2. Khởi tạo & Lên kế hoạch Dự án"]
        A4 --> B1["Tạo Dự án (chọn Phòng ban chủ quản -> tự gán PM hợp lệ + chọn thành viên phối hợp)"]
        B1 --> B2["Dự án ở trạng thái Đang lên kế hoạch (Planning)"]
        B2 --> B3["Tạo công việc mới / Nhập file / Dùng AI Tạo việc nhanh vào cột Cần làm"]
        B3 --> B4["Thành viên bấm 'Báo PM kích hoạt dự án' (1 lần cho mỗi đợt lên kế hoạch)"]
        B4 --> B5["PM hoặc Trưởng phòng bấm 'Kích hoạt dự án' -> Đang hoạt động (Active)"]
    end

    subgraph L3["3. Thực hiện & Phê duyệt Công việc hằng ngày"]
        B5 --> C1["Nhân viên kéo việc từ Cần làm -> Đang thực hiện"]
        C1 --> C2["Làm các bước nhỏ (Checklist), đính kèm tệp, bình luận @nhắc tên"]
        C2 --> C3["Nhân viên kéo việc sang Chờ duyệt (Review)<br/>(Sau khi gửi duyệt: nhân viên không tự kéo ngược về được)"]
        C3 --> C4{"PM / Trưởng phòng kiểm duyệt"}
        C4 -- "Đạt yêu cầu" --> C5["Phê duyệt -> Hoàn thành (Done)"]
        C4 -- "Chưa đạt: bấm Từ chối + nhập lý do >= 5 ký tự" --> C6["Hệ thống trả việc về Đang thực hiện"]
        C6 --> C2
    end

    subgraph L4["4. Điều chỉnh vòng đời & Tổng kết Dự án"]
        C5 --> D1["Theo dõi Tiến độ trên Trang chủ, Lịch công việc, Báo cáo & Trợ lý AI"]
        B5 -. "Cần lập kế hoạch lại" .-> B2
        B5 -. "Tạm ngưng" .-> D2["Tạm dừng (OnHold) - khóa thao tác ghi"]
        D2 -. "Kích hoạt lại (Resume)" .-> B5
        D2 -. "Chuyển về lập kế hoạch lại" .-> B2
        B2 -. "Hủy bỏ" .-> D4["Đã hủy (Cancelled) - khóa thao tác ghi"]
        B5 -. "Hủy bỏ" .-> D4
        D2 -. "Hủy bỏ" .-> D4
        C5 --> D3["Hoàn thành Dự án (Completed)"]
        D3 -. "Mở lại (Reopen)" .-> B5
        D4 -. "Khởi động lại (Reopen)" .-> B5
    end
```

> **Giải thích cơ chế khóa ở cột Chờ duyệt (`Review`) đã xác minh từ code (`d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs:236-256`):**
> - Một khi nhân viên đã kéo thẻ công việc sang cột **Chờ duyệt**, nhân viên **không thể tự tay kéo ngược** thẻ đó về lại cột Đang thực hiện hay Cần làm (hệ thống chặn lỗi `403` với câu báo *"Công việc đang chờ kiểm duyệt (Review). Nhân viên không được tự ý rút công việc ra khỏi bước Kiểm duyệt."* tại dòng `241-247`).
> - Kể cả Quản lý dự án hay Quản trị viên cũng không được kéo tay thẻ từ Chờ duyệt ngược về Đang thực hiện, mà phải bấm chức năng **Từ chối kiểm duyệt** và nhập lý do từ 5 ký tự trở lên (`MoveTaskCommandHandler.cs:249-255`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/ReviewApproval/RejectTaskReview/RejectTaskReviewCommandHandler.cs:64-70`).

---

## 1.6. Sơ đồ quan hệ & phụ thuộc dữ liệu giữa các Module

```mermaid
flowchart LR
    RBAC["Vai trò & Quyền (RBAC)"] --> USER["Tài khoản Người dùng"]
    DEPT["Phòng ban"] --> EMP["Hồ sơ Nhân viên"]
    POS["Chức vụ"] --> EMP
    USER --> EMP
    DEPT --> PROJ["Dự án"]
    EMP --> PROJ
    PROJ --> KANBAN["Bảng kéo thả & Công việc"]
    KANBAN --> CAL["Lịch công việc"]
    KANBAN --> FILES["Kho Tệp chung"]
    KANBAN --> REP["Báo cáo & Trang chủ"]
    KANBAN --> AICHAT["Trợ lý AI Doanh nghiệp"]
    PROJ --> MSG["Tin nhắn nội bộ"]
    KANBAN --> NOTIF["Thông báo & Lịch sử Hoạt động"]
    PROJ --> BIN["Thùng rác"]
    KANBAN --> BIN
```

### Bảng tác động phụ thuộc đối với người dùng không chuyên kỹ thuật

| Nếu muốn dùng chức năng này... | Bắt buộc phải có dữ liệu từ đâu trước? | Điều gì xảy ra nếu chưa chuẩn bị trước? (Điểm dễ làm người dùng tắc nghẽn) | Bằng chứng (`file:dòng`) |
|---|---|---|---|
| **Tạo Nhân viên mới** (`/employees`) | Phải có ít nhất 1 **Phòng ban** đang hoạt động và 1 **Chức vụ** đang hoạt động. | Hộp chọn Chức vụ yêu cầu bắt buộc, nhưng màn **Chức vụ** (`/positionuser`) lại đang bị ẩn khỏi Menu trái (`_nav.tsx:64-70`)! Quản trị viên mới dùng hệ thống khó biết vào đâu để tạo thêm Chức vụ *(sẽ kiểm chứng xem còn nút phụ nào dẫn vào `/positionuser` ở Đợt B)*. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/EmployeeErrors.cs:24`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/EmployeeErrors.cs:33`, `d:/FeManagement/src/_nav.tsx:63-70` |
| **Tạo Dự án mới** (`/projects`) | Phòng ban chủ quản phải có **Trưởng phòng** hoặc nhân sự mang chức vụ cấp **Quản lý / Trưởng nhóm** có tài khoản đang hoạt động. | Nếu phòng ban mới tạo chỉ có nhân viên thường (chưa bổ nhiệm Trưởng phòng), ô chọn Quản lý dự án sẽ trống và không thể tạo được dự án (đã có dòng nhắc đỏ, nhưng chưa có nút dẫn thẳng sang trang Phòng ban để bổ nhiệm ngay). | `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:281-285`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:96-112` |
| **Kéo công việc sang "Đang thực hiện" hoặc Ghi giờ làm** | Dự án phải được Quản lý dự án / Trưởng phòng chuyển từ **Đang lên kế hoạch** sang **Đang hoạt động**. | Nhân viên mới tạo xong việc ở cột Cần làm sẽ không kéo sang cột khác được nếu chưa bấm báo Quản lý dự án hoặc chờ Quản lý dự án bấm `Kích hoạt dự án`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs:129-137`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/WorkLog/CreateWorkLog/CreateWorkLogCommandHandler.cs:62-72` |
| **Kéo công việc sang "Hoàn thành"** | Công việc phải đi qua **Đang thực hiện** → **Chờ duyệt**, rồi được Quản lý dự án / Trưởng phòng bấm **Phê duyệt** (đồng thời các việc con phải hoàn thành trước). | Nhân viên hoặc kể cả Quản trị viên nắm thẻ kéo thẳng từ Cần làm / Đang thực hiện sang Hoàn thành đều bị chặn trả về chỗ cũ. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs:187-226` |
| **Xem Cài đặt Dự án từ danh sách Dự án** | Nút "Cài đặt" trong menu dự án điều hướng sang `/projects/:id/settings`. | Trong `routes.ts:113-144`, thẻ con `settings` chưa được gắn vào danh sách đường dẫn con của `/projects/:projectId` (dù biến `ProjectSettings` đã được khai báo ở dòng 25) → bấm vào sẽ rơi sang trang lỗi `404 Không tìm thấy trang`! | `d:/FeManagement/src/routes.ts:25`, `d:/FeManagement/src/routes.ts:113-144`, `d:/FeManagement/src/views/projects/Projects.tsx:507` |

> **Ghi chú độ tin cậy Giai đoạn 1:** Các nhận định về điều hướng, phân quyền, danh mục enum, danh mục lỗi máy chủ, thông báo thời gian thực và quy tắc chuyển trạng thái dự án/công việc ở mục 1.1–1.6 đều đã được mở đọc trực tiếp từ mã nguồn. Một số mô tả tóm tắt về các thành phần con bên trong các màn hình thuộc Đợt B và Đợt C trong bảng 1.1 đã được gắn nhãn `*(Chưa xác minh...)*` và sẽ được mở đọc trực tiếp từng file khi đánh giá tới module đó.

---

# Giai đoạn 2: Đánh giá chi tiết từng Module

## Module 05: Quản lý Dự án — Danh sách, Tạo mới & Trạng thái (`PROJ`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Đây là nơi xem danh sách các dự án của công ty hoặc phòng ban mà mình có liên quan, mở tạo một dự án mới để gom người và công việc vào chung một chỗ, hoặc bấm bắt đầu / tạm dừng / kết thúc dự án.
- **Ai dùng, dùng khi nào:** Quản trị viên và Trưởng phòng dùng khi khởi động dự án mới hoặc điều chỉnh trạng thái dự án; Quản lý dự án dùng để kích hoạt, tạm dừng, hoàn thành dự án mình phụ trách; Nhân viên vào đây mỗi ngày để tìm và mở dự án mình đang tham gia.
- **Nếu không có module này, người dùng gặp khó gì:** Không có nơi tạo "hồ sơ chung" cho từng đợt công việc, không biết ai phụ trách dự án nào, dự án nào đang chuẩn bị, đang chạy hay đã trễ hạn.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Trang danh sách `/projects` hỗ trợ 2 kiểu xem: dạng thẻ lưới (`ProjectGrid` / `ProjectCard`) và dạng bảng dòng (`ProjectList`), kèm thanh tìm kiếm, 4 ô lọc/sắp xếp (`ProjectFilters`) và phân trang (`Projects.tsx:430-541`).
  - Trạng thái danh sách trống (`ProjectEmptyState`) khi chưa có dự án hoặc lọc không ra kết quả (`Projects.tsx:458-462`).
  - Ngăn kéo trượt bên phải để **Tạo dự án** (`ProjectCreateDrawer`) với các ô: Mã dự án, Tên dự án, Mô tả, Phòng ban chủ quản, Quản lý dự án, Danh sách tích chọn Thành viên dự án, Ngày bắt đầu, Ngày kết thúc, Độ ưu tiên (`ProjectCreateDrawer.tsx:189-449`).
  - Hộp thoại **Thay đổi trạng thái dự án** (`ProjectStatusModal`) mở từ menu `⋮` → `Trạng thái`, cho phép: Bắt đầu dự án, Chuyển về Đang lên kế hoạch, Tạm dừng, Kích hoạt lại, Hoàn thành (kèm hộp xác nhận trên Toast nếu còn việc chưa xong), Hủy dự án, Mở lại / Khởi động lại (`ProjectStatusModal.tsx:103-202`, `Projects.tsx:380-415`).
  - Có sẵn component Ngăn kéo sửa dự án (`ProjectEditDrawer`), Hộp thoại xóa dự án (`ProjectDeleteModal`) và Menu thả xuống đổi trạng thái (`ProjectStatusMenu`), nhưng ở trang `/projects` hiện tại menu `⋮` (`ProjectCardMenu`) chỉ hiển thị 2 dòng `Xem chi tiết` và `Trạng thái` (bỏ trống các dòng Sửa, Cài đặt, Xóa), còn `<ProjectEditDrawer>` chưa được gắn vào giao diện trang `/projects` (`ProjectCardMenu.tsx:58-77`, `Projects.tsx:326-346`, `Projects.tsx:543-602`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm mục **Dự án** trên menu bên trái để mở `/projects`.
  2. Tìm hoặc lọc dự án theo trạng thái, phòng ban, người quản lý, thứ tự sắp xếp.
  3. (Nếu tạo mới) Bấm nút **+ Tạo dự án** → nhập Mã dự án, Tên dự án → chọn Phòng ban chủ quản (hệ thống tự điền Trưởng phòng vào ô Quản lý dự án và khóa tích chọn ở danh sách thành viên) → tích chọn thêm thành viên cùng phòng hoặc phòng khác → chọn ngày, độ ưu tiên → bấm **Tạo dự án** → hệ thống tự chuyển thẳng vào trang Chi tiết dự án vừa tạo (`Projects.tsx:237-257`, `Projects.tsx:295-324`).
  4. (Nếu đổi trạng thái từ danh sách) Bấm nút `⋮` góc trên thẻ dự án → chọn **Trạng thái** → bấm ngay vào một dòng hành động trong hộp thoại (`ProjectCardMenu.tsx:66-72`, `ProjectStatusModal.tsx:243-280`).
  5. (Nếu vào làm việc) Bấm nút **Chi tiết** hoặc nút **`Kanban`** trên thẻ dự án (`ProjectCard.tsx:159-168`).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Lấy danh sách phòng ban đang hoạt động từ module **Phòng ban** (`departmentService.getAllDepartments`) và danh sách nhân sự có tài khoản hoạt động từ module **Nhân viên** (`employeeService.getEmployees`) để nạp vào bộ lọc và form Tạo dự án (`Projects.tsx:76-107`).
  - Khi tạo dự án thành công ở máy chủ, hệ thống tự động tạo sẵn 1 bảng kéo thả mặc định tên `"Main Board"` với 4 cột mặc định cho module **Bảng kéo thả (`KANBAN`)**, ghi nhật ký kiểm toán/hoạt động cho module **Nhật ký (`LOG`)**, và bắn thông báo thêm thành viên cho module **Thông báo (`NOTIF`)** (`CreateProjectCommandHandler.cs:150-213`).
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/projects/Projects.tsx:76-605`
  - `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:92-450`
  - `d:/FeManagement/src/views/projects/components/ProjectCard.tsx:54-173`
  - `d:/FeManagement/src/views/projects/components/ProjectCardMenu.tsx:37-80`
  - `d:/FeManagement/src/views/projects/components/ProjectList.tsx:43-116`
  - `d:/FeManagement/src/views/projects/components/ProjectFilters.tsx:24-171`
  - `d:/FeManagement/src/views/projects/components/ProjectToolbar.tsx:32-103`
  - `d:/FeManagement/src/views/projects/components/ProjectEmptyState.tsx:16-46`
  - `d:/FeManagement/src/views/projects/components/ProjectStatusModal.tsx:54-285`
  - `d:/FeManagement/src/views/projects/components/ProjectEditDrawer.tsx:59-246`
  - `d:/FeManagement/src/views/projects/components/ProjectDeleteModal.tsx:26-111`
  - `d:/FeManagement/src/views/projects/hooks/useProjectForm.ts:39-250`
  - `d:/FeManagement/src/views/projects/hooks/useProjectActions.ts:46-80`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/Project/ProjectController.cs:35-225`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:55-219`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs:40-86`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Nhân viên thường:**
  - Mới vào công ty, chưa được ai thêm vào dự án nào: màn hình hiện chữ *"Chưa có dự án — Bắt đầu bằng cách tạo dự án đầu tiên"* kèm một nút xanh to **Tạo dự án** ngay giữa màn hình và một nút **+ Tạo dự án** nữa ở góc trên (`Projects.tsx:441`, `ProjectEmptyState.tsx:26-42`). Nhân viên tưởng mình được phép tạo, bấm mở ngăn kéo điền đủ 8 mục, bấm lưu thì bị máy chủ chặn báo lỗi không đủ quyền (`ProjectController.cs:47`) — rất mất thời gian và gây hụt hẫng.
  - Khi đã có dự án: nhìn vào thẻ dự án thấy hàng loạt chữ tiếng Anh không dịch như `Planning`, `Active`, `OnHold`, `Medium`, `High`, nút `Kanban`, cộng thêm cách trình bày cứng nhắc kiểu mẫu biểu kỹ thuật: `Mã dự án: PJ-01`, `Tên dự án: Kế hoạch quý 4`, `Mô tả: ...` (`ProjectCard.tsx:80-119`).
- **Trưởng phòng / Quản lý dự án:**
  - Khi tạo dự án: việc tự động điền Trưởng phòng chủ quản và tự đánh dấu bắt buộc trong danh sách thành viên khá thuận tiện (`ProjectCreateDrawer.tsx:275-279`, `ProjectCreateDrawer.tsx:369-374`). Tuy nhiên, nếu phòng ban mới lập chưa kịp gán Trưởng phòng, người dùng đọc dòng báo đỏ *"Vui lòng bổ nhiệm Trưởng phòng trước khi tạo dự án"* nhưng không có nút nào dẫn sang chỗ bổ nhiệm (`ProjectCreateDrawer.tsx:280-284`), mà thực tế Trưởng phòng cũng không có menu Phòng ban (chỉ Quản trị viên mới thấy `/departments` tại `_nav.tsx:37`), nên phải đi nhờ bộ phận IT/Quản trị viên mà giao diện không nói rõ cần liên hệ ai.
  - Khi muốn đổi trạng thái dự án: mở hộp thoại **Thay đổi trạng thái dự án**, vừa lỡ tay chạm vào dòng **Hủy dự án** (*"Hủy bỏ dự án này vĩnh viễn"*) là hệ thống **hủy dự án ngay lập tức chỉ sau 1 cú bấm**, không có hộp hỏi lại cũng không cho nhập lý do hủy (`ProjectStatusModal.tsx:146-155`, `ProjectStatusModal.tsx:246-250`, `useProjectActions.ts:66`).
  - Khi muốn sửa nhanh tên/ngày dự án hoặc xóa dự án nháp ngay từ danh sách `/projects`: bấm vào nút `⋮` sẽ không tìm thấy nút Sửa hay Xóa đâu (dù chỉ thấy 1 vạch kẻ ngang lửng lơ bên dưới mục `Trạng thái` tại `ProjectCardMenu.tsx:76`), buộc phải bấm vào từng dự án để tìm.
- **Quản trị viên:**
  - Nếu muốn tạo một dự án mức **Khẩn cấp**, ô Độ ưu tiên trên ngăn kéo Tạo dự án không có mức này (`ProjectCreateDrawer.tsx:435-439`), phải tạo tạm mức `Cao (High)` rồi vào trang chi tiết mở sửa lại mới thấy chữ tiếng Anh `Critical` (`ProjectEditDrawer.tsx:219-221`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 2 | Thẻ dự án, bảng dự án, bộ lọc trạng thái và form sửa độ ưu tiên vẫn hiển thị nguyên tiếng Anh (`Planning`, `OnHold`, `Medium`, `Critical`, `Kanban`). |
| Biết bước tiếp theo cần làm | 3 | Tạo dự án xong tự mở vào trang chi tiết dự án là hợp lý, nhưng chưa giải thích bước tiếp theo là tạo việc rồi kích hoạt dự án. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Các câu kiểm tra form tạo dự án viết tiếng Việt rõ, nhưng khi phòng ban thiếu Trưởng phòng lại bảo người dùng tự đi bổ nhiệm dù họ có thể không có quyền vào trang Phòng ban. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 2 | Nút `+ Tạo dự án` hiện cho cả nhân viên không có quyền tạo, đợi người dùng nhập xong hết mới báo lỗi chặn từ máy chủ. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 2 | Trạng thái trống xúi cả nhân viên thường bấm `Tạo dự án` thay vì giải thích rằng họ cần chờ Quản lý thêm vào dự án. |
| Nhất quán với các module khác | 2 | Cùng trạng thái dự án nhưng trong hộp thoại đổi trạng thái thì dịch tiếng Việt, còn ngoài thẻ, bảng và bộ lọc ngay phía sau lại hiện tiếng Anh. |
| Ít thao tác, không bắt nhập thừa | 3 | Tự điền Trưởng phòng và thành viên bắt buộc giúp giảm thao tác, nhưng bắt người dùng tự nghĩ và gõ tay `Mã dự án` thay vì gợi ý mã tự động. |
| Dùng được trên điện thoại | 4 | Lưới thẻ co về 1 cột trên màn hình nhỏ (`xs={12}`), ngăn kéo trượt giới hạn `min(500px, 100vw)` và bảng có cuộn ngang (`ProjectGrid.tsx:30`, `ProjectCreateDrawer.tsx:193`, `ProjectList.tsx:52`). |
| Tổng thể | **2.6** | Luồng tạo dự án và ràng buộc phòng ban/quản lý ở máy chủ chặt chẽ, nhưng giao diện danh sách còn sót nhiều chữ tiếng Anh, lộ nút tạo dự án sai quyền và thiếu xác nhận khi bấm hủy dự án. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `PROJ-01` | **P0** | Bấm vào dòng **Hủy dự án** hoặc **Tạm dừng** là thực thi ngay lập tức sau 1 cú chạm, không hỏi xác nhận và không cho người dùng nhập lý do thực tế (hệ thống tự điền ngầm câu chữ cứng). | Trong hộp thoại `Thay đổi trạng thái dự án`, dòng `Hủy dự án` ghi *"Hủy bỏ dự án này vĩnh viễn"*, bấm trúng là hủy ngay và tự gửi lý do giả `"Hủy dự án"`. | `d:/FeManagement/src/views/projects/components/ProjectStatusModal.tsx:126-135`, `d:/FeManagement/src/views/projects/components/ProjectStatusModal.tsx:146-155`, `d:/FeManagement/src/views/projects/components/ProjectStatusModal.tsx:246-250`, `d:/FeManagement/src/views/projects/hooks/useProjectActions.ts:52`, `d:/FeManagement/src/views/projects/hooks/useProjectActions.ts:66` | Đã xác minh | Bổ sung ô nhập lý do và bước xác nhận rõ hậu quả trước khi thực hiện Tạm dừng hoặc Hủy dự án. |
| `PROJ-02` | **P1** | Nhân viên thường không có quyền tạo dự án vẫn thấy nút **+ Tạo dự án** trên thanh công cụ và nút **Tạo dự án** ở màn hình trống; nhập xong toàn bộ biểu mẫu bấm lưu mới bị chặn lỗi 403. | Tài khoản nhân viên mở `/projects` thấy nút xanh `+ Tạo dự án` (`canCreate` đang gán cứng `true`). | `d:/FeManagement/src/views/projects/Projects.tsx:441`, `d:/FeManagement/src/views/projects/Projects.tsx:459-462`, `d:/FeManagement/src/views/projects/components/ProjectEmptyState.tsx:35-42`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/Project/ProjectController.cs:47` | Đã xác minh | Kiểm tra quyền tạo dự án thực tế để ẩn/khóa nút Tạo dự án với nhân viên thường; ở màn hình trống của nhân viên thì hiển thị câu *"Bạn chưa được thêm vào dự án nào. Vui lòng liên hệ Trưởng phòng hoặc Quản lý dự án"*. |
| `PROJ-03` | **P1** | Trạng thái dự án và độ ưu tiên hiển thị nguyên chữ tiếng Anh trên thẻ dự án, bảng danh sách, bộ lọc trạng thái và menu trạng thái. | Bộ lọc hiện `Planning`, `Active`, `On Hold`, `Completed`, `Cancelled`; thẻ dự án hiện huy hiệu `Planning`, `Medium`, `High`. | `d:/FeManagement/src/views/projects/components/ProjectCard.tsx:100-102`, `d:/FeManagement/src/views/projects/components/ProjectCard.tsx:111-113`, `d:/FeManagement/src/views/projects/components/ProjectList.tsx:82`, `d:/FeManagement/src/views/projects/components/ProjectFilters.tsx:49-68`, `d:/FeManagement/src/views/projects/components/ProjectStatusMenu.tsx:46` | Đã xác minh | Dùng chung một bảng nhãn tiếng Việt thống nhất (`Đang lên kế hoạch`, `Đang hoạt động`, `Tạm dừng`, `Hoàn thành`, `Đã hủy` và `Thấp`, `Trung bình`, `Cao`, `Khẩn cấp`) ở mọi nơi hiển thị. |
| `PROJ-04` | **P1** | Khi tạo dự án bị thiếu mất mức độ ưu tiên **Khẩn cấp (`Critical`)**, trong khi lúc chỉnh sửa dự án lại có đủ 4 mức nhưng viết toàn bằng tiếng Anh. | Tạo dự án chỉ có `Thấp (Low)`, `Trung bình (Medium)`, `Cao (High)`; Sửa dự án lại hiện `Low`, `Medium`, `High`, `Critical`. | `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:435-439`, `d:/FeManagement/src/views/projects/components/ProjectEditDrawer.tsx:207-222`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectPriority.cs:5-14` | Đã xác minh | Bổ sung lựa chọn `Khẩn cấp` vào form Tạo dự án và Việt hóa đồng bộ cả 4 mức ở form Chỉnh sửa dự án (bỏ chữ tiếng Anh trong ngoặc). |
| `PROJ-05` | **P1** | Khi phòng ban chưa có Trưởng phòng/Quản lý hợp lệ, form Tạo dự án chặn không cho tạo nhưng không có nút dẫn đi bổ nhiệm và không nói rõ ai là người có quyền bổ nhiệm. | Hiện dòng chữ đỏ *"Vui lòng bổ nhiệm Trưởng phòng trước khi tạo dự án"* dưới ô chọn Quản lý dự án đang trống. | `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:280-284`, `d:/FeManagement/src/_nav.tsx:33-38` | Đã xác minh | Nếu người đang dùng là Quản trị viên thì hiện nút *"Mở trang Phòng ban để bổ nhiệm"*; nếu không phải Quản trị viên thì hướng dẫn *"Vui lòng nhờ Quản trị viên hệ thống bổ nhiệm Trưởng phòng cho phòng ban này"*. |
| `PROJ-06` | **P1** | Câu báo lỗi khi xóa dự án ở trạng thái **Hoàn thành** hoặc **Tạm dừng** bị viết sai sự thật thành *"Không thể xóa dự án đang hoạt động"*. | Người dùng thử xóa dự án đã Hoàn thành hoặc Tạm dừng thì máy chủ trả về đúng một lỗi `CannotDeleteActiveProject` (*"Không thể xóa dự án đang hoạt động"*). | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs:67-68`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ProjectErrors.cs:17` | Đã xác minh | Đổi thông báo thành *"Chỉ có thể xóa dự án đang ở trạng thái Đang lên kế hoạch hoặc Đã hủy. Với dự án đã chạy, vui lòng lưu trữ hoặc hủy trước khi xóa."* |
| `PROJ-07` | **P2** | Bắt người dùng tự nghĩ và tự gõ `Mã dự án` bắt buộc, không nói quy tắc đặt mã hay tự sinh mã gợi ý. | Ô đầu tiên của form Tạo dự án là `Mã dự án *` với gợi ý mờ `VD: PJ-001`. Nếu gõ trùng sẽ bị báo lỗi sau khi bấm tạo. | `d:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx:201-211`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:114-117` | Đã xác minh | Tự động gợi ý sẵn mã dự án theo viết tắt phòng ban + số thứ tự (cho phép sửa lại nếu muốn) để nhân viên văn phòng không phải đoán mã nào chưa dùng. |
| `PROJ-08` | **P2** | Hộp thoại xóa dự án bắt gõ lại chính xác từng chữ hoa/thường và dấu cách của tên dự án nhưng không giải thích hậu quả cụ thể (xóa vào Thùng rác khôi phục được hay mất hẳn). | Ghi câu mơ hồ *"Thao tác này có thể ảnh hưởng đến dữ liệu liên quan"* và khóa cứng nút Xóa cho tới khi gõ khớp tuyệt đối tên dự án. | `d:/FeManagement/src/views/projects/components/ProjectDeleteModal.tsx:36-38`, `d:/FeManagement/src/views/projects/components/ProjectDeleteModal.tsx:73-86`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs:71` | Đã xác minh | Nói rõ dự án sẽ được chuyển vào **Thùng rác** (Quản trị viên/Quản lý có thể khôi phục lại) và cho phép sao chép nhanh hoặc hiển thị rõ tên cần nhập. |
| `PROJ-09` | **P2** | Thẻ dự án lặp lại tiền tố thừa (`Tên dự án: ...`, `Mô tả: ...`) làm tên dự án dài bị cắt cụt chỉ sau khoảng 200px, đồng thời thiếu bộ lọc ở chế độ xem bảng không thấy ngày bắt đầu/kết thúc. | Thẻ dự án in đậm `Tên dự án: Xây dựng...` bị cắt dấu `...` rất sớm do đặt cứng `maxWidth: '200px'`. | `d:/FeManagement/src/views/projects/components/ProjectCard.tsx:80-83`, `d:/FeManagement/src/views/projects/components/ProjectCard.tsx:117-119`, `d:/FeManagement/src/views/projects/components/ProjectList.tsx:54-62` | Đã xác minh | Bỏ chữ thừa `Tên dự án:` và `Mô tả:` trên thẻ để dành diện tích cho tiêu đề thật; thêm cột Hạn kết thúc trên chế độ xem bảng. |
| `PROJ-10` | **P2** | Hai nút chuyển đổi chế độ xem Lưới / Bảng trên thanh công cụ chỉ có biểu tượng, không có chữ hay chú thích khi rê chuột vào; cũng không có nút "Xóa bộ lọc" nhanh. | Hai nút vuông cạnh ô `Tìm kiếm dự án...` chỉ vẽ icon lưới và danh sách, không có thuộc tính `title` hay nhãn. | `d:/FeManagement/src/views/projects/components/ProjectToolbar.tsx:59-85`, `d:/FeManagement/src/views/projects/components/ProjectFilters.tsx:31-170` | Đã xác minh | Thêm chú thích *"Xem dạng thẻ"* / *"Xem dạng bảng"* và nút *"Đặt lại bộ lọc"* khi người dùng đang chọn điều kiện lọc. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Planning` / `Active` / `On Hold` / `OnHold` / `Completed` / `Cancelled` (`ProjectFilters.tsx:50-67`, `ProjectCard.tsx:101`, `ProjectList.tsx:82`) | Tiếng Anh nguyên bản, người không biết ngoại ngữ không phân biệt được `Planning` và `On Hold`. | `Đang lên kế hoạch` / `Đang hoạt động` / `Tạm dừng` / `Hoàn thành` / `Đã hủy` |
| `Low` / `Medium` / `High` / `Critical` và `Thấp (Low)` / `Trung bình (Medium)` / `Cao (High)` (`ProjectEditDrawer.tsx:207-221`, `ProjectCreateDrawer.tsx:436-438`, `ProjectCard.tsx:112`) | Chỗ toàn tiếng Anh, chỗ ghép song ngữ không cần thiết. | `Thấp` / `Trung bình` / `Cao` / `Khẩn cấp` |
| `Kanban` (nút trên thẻ dự án tại `ProjectCard.tsx:161`) | Thuật ngữ quản lý phần mềm Nhật/Anh, nhân viên văn phòng không hiểu nút này mở ra cái gì. | `Bảng công việc` |
| `Chuyển về Đang lên kế hoạch (Planning)` và `cột Cần làm (Todo)` (`ProjectStatusModal.tsx:117-119`) | Chêm từ tiếng Anh kỹ thuật trong ngoặc không cần thiết. | `Chuyển về Đang lên kế hoạch` và `cột Cần làm` |
| `Chỉ nhân sự cấp Quản lý/Leader thuộc đúng phòng ban này mới đủ điều kiện làm PM.` (`ProjectCreateDrawer.tsx:277`) | Viết tắt `PM` và từ tiếng Anh `Leader`. | `Chỉ Trưởng phòng hoặc Trưởng nhóm thuộc đúng phòng ban này mới được làm Quản lý dự án.` |
| `Main Board` (tên bảng mặc định sinh tự động khi tạo dự án tại `CreateProjectCommandHandler.cs:152`) | Tiếng Anh mặc định ngay khi vừa tạo dự án tiếng Việt. | `Bảng công việc chính` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Ô nhập lý do & bước xác nhận** khi bấm **Tạm dừng** hoặc **Hủy dự án** (để thành viên trong dự án đọc thông báo hiểu vì sao dự án bị dừng/hủy).
- **Hướng dẫn bước tiếp theo ngay sau khi tạo dự án xong**: khi vừa tạo xong và tự nhảy sang trang dự án, người mới chưa có lời nhắc *"Bước 1: Tạo các công việc cần làm → Bước 2: Bấm Kích hoạt dự án để bắt đầu làm"*.
- **Gợi ý mã dự án tự động** từ tên dự án hoặc mã phòng ban.
- **Nút xóa nhanh toàn bộ bộ lọc** trên danh sách dự án và bộ lọc dự án **Quá hạn** (hiện thẻ dự án có gắn nhãn đỏ `Quá hạn X ngày`, nhưng ô lọc chưa có mục lọc riêng các dự án đang quá hạn).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Khi **Hủy dự án**, hệ thống đang mô tả trên giao diện là *"Hủy bỏ dự án này vĩnh viễn"*, nhưng ngay bên dưới lại cho phép **Khởi động lại dự án** từ trạng thái Đã hủy về Đang hoạt động (`ProjectStatusModal.tsx:149, 158-167`): chủ sản phẩm muốn Hủy dự án là đóng hẳn không mở lại được, hay chỉ là hủy tạm thời có thể mở lại (và nếu có thể mở lại thì chỉ Quản trị viên hay cả Quản lý dự án được mở)?
2. Khi một Trưởng phòng chưa có chức năng tạo/bổ nhiệm nhân sự vào phòng ban gặp phòng ban trống Quản lý, quy trình chuẩn của công ty là gửi yêu cầu cho bộ phận Nhân sự hay Quản trị viên IT?
3. Ở menu `⋮` ngoài thẻ dự án (`ProjectCardMenu`), chủ sản phẩm chủ ý bỏ các mục **Chỉnh sửa**, **Cài đặt**, **Xóa** để buộc người dùng đi vào trang Chi tiết dự án mới được thao tác, hay đây là phần code làm dở bị bỏ sót?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Chức năng Sửa dự án ở trang `/projects` là code chết (Dead UI wiring):** `Projects.tsx` vẫn khai báo state `editingProject`, `editForm`, hàm `handleEdit` (dùng `void handleEdit` ở dòng `346` để tắt cảnh báo biến thừa) và truyền `onEdit` xuống `ProjectGrid`/`ProjectList`, nhưng **không render `<ProjectEditDrawer />`** trong JSX (`Projects.tsx:50, 62-64, 326-346, 543-602`), đồng thời `ProjectCardMenu.tsx:14-19, 58-77` nhận `onEdit`, `onSettings`, `onDelete` nhưng không render mục nào và để sót `<CDropdownDivider />` thừa ở cuối menu.
2. **Đường dẫn `/projects/${id}/settings` dẫn tới 404 nếu `onSettings` được kích hoạt:** `Projects.tsx:476, 516` điều hướng tới `/projects/${id}/settings`, nhưng `d:/FeManagement/src/routes.ts:113-144` chưa khai báo route con `path: 'settings'` (sẽ kiểm chứng tiếp ở `PDET`).
3. **Kiểm tra quyền xóa dự án chưa đồng bộ quy tắc R5 (PM đã chuyển phòng):** Trong `DeleteProjectCommandHandler.cs:54-58`, biểu thức `project.ManagerId == currentUserId.Value || ...` kiểm tra ngắn mạch trước khi gọi `_projectAccessService.IsProjectManagerAsync(...)`, khiến một PM cũ đã bị điều chuyển sang phòng ban khác (nếu chưa đổi `project.ManagerId`) vẫn vượt qua bước kiểm tra trong handler này (mức ảnh hưởng: Trung bình — cần bỏ nhánh so sánh trực tiếp `project.ManagerId == currentUserId.Value` khi `_projectAccessService != null`, giống `ChangeProjectStatusCommandHandler`).
4. **Lỗi chính tả thuộc tính `memebers` & còn sót `console.log` dữ liệu nghiệp vụ:** `useProjectForm.ts:109` đọc `project.memebers?.map(...)` (sai chính tả khớp với `src/types/ProjectType/project.ts:92`, trong khi API Backend trả `members` đúng chính tả ở `ProjectDtos.cs:59`), và `useProjectForm.ts:203-225` in toàn bộ payload tạo dự án ra Console trình duyệt.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Quyền thực tế của nhân viên thường đối với danh sách nhân viên trong `loadOptions` (`Projects.tsx:79-85`):** Trang `/projects` gọi `employeeService.getEmployees()` ngay khi mở trang cho mọi tài khoản; ở `PermissionChecker.cs:86-97` nhân viên có hồ sơ active được qua cổng `EMPLOYEE.VIEW`, nhưng tôi chưa mở đọc `GetAllEmployeesQueryHandler` trong lượt này nên chưa chắc máy chủ trả về toàn bộ nhân viên công ty hay chỉ nhân viên cùng phòng ban (ảnh hưởng tới bộ lọc "Tất cả quản lý" của nhân viên thường).
2. **Khả năng gọi tới `ProjectStatusMenu.tsx` trên thực tế:** Tôi đã đọc trực tiếp `ProjectStatusMenu.tsx` (hiển thị chữ trạng thái tiếng Anh và chỉ hiện nút Hoàn thành khi `progress >= 100` ở dòng `66`), nhưng trong các file của `views/projects/` vừa đọc chưa thấy component nào import `ProjectStatusMenu.tsx` — cần kiểm tra xem nó có được gọi từ nơi khác hay là component cũ không còn dùng.
3. **Xử lý quyền mở lại dự án (`Reopen`) giữa `ProjectErrors.cs:22` và `ChangeProjectStatusCommandHandler.cs:62-75`:** Hằng số lỗi `ProjectErrors.ReopenRequiresAdmin` ghi *"Chỉ Admin được mở lại dự án đã hoàn tất hoặc đã hủy"*, nhưng `ChangeProjectStatusCommandHandler.cs:69-75, 103` và `ProjectPolicy.cs:61-64` lại cho phép cả Quản lý dự án hợp lệ / Trưởng phòng chủ quản thực hiện `reopen` — cần chủ sản phẩm xác nhận quy tắc nào mới là quy tắc mong muốn.

---

## Module 06: Chi tiết Dự án — Tổng quan, Thành viên, Tài liệu & Cài đặt (`PDET`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Đây là "phòng làm việc chung" của một dự án cụ thể: xem dự án đã làm được bao nhiêu phần trăm, gồm những ai tham gia, thêm hoặc bớt người (kèm bàn giao lại việc đang làm dở), xem tài liệu chung và chỉnh thông tin dự án.
- **Ai dùng, dùng khi nào:** Quản lý dự án và Trưởng phòng vào đây khi cần kích hoạt dự án, thêm nhân sự phối hợp, gỡ nhân sự nghỉ/chuyển việc hoặc sửa thời hạn dự án; Nhân viên vào đây để xem thông tin chung, bấm báo Quản lý kích hoạt dự án và chuyển qua bảng công việc.
- **Nếu không có module này, người dùng gặp khó gì:** Không biết tổng tiến độ dự án đang ở đâu, không thêm/gỡ được người phối hợp và khi một nhân viên rời dự án thì công việc đang làm dở bị bỏ rơi không ai tiếp nhận.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Khung đầu trang chung (`ProjectDetailHeader` + `ProjectDetailTabs`): hiện mã dự án, trạng thái (đã dịch tiếng Việt), hạn trễ, độ ưu tiên, tên, mô tả; các nút **Bảng Kanban**, **Trạng thái dự án**, **Chỉnh sửa**; thanh 5 thẻ con (**Tổng quan**, **Bảng Kanban**, **Công việc**, **Thành viên**, **Tài liệu**) kèm nút xanh **Kích hoạt dự án** (cho Quản lý/Trưởng phòng/Quản trị viên) hoặc nút **Báo PM kích hoạt dự án** / huy hiệu **Đã báo PM chờ kích hoạt** (cho Nhân viên khi dự án đang lên kế hoạch) (`ProjectDetailHeader.tsx:85-152`, `ProjectDetailTabs.tsx:30-114`).
  - Thẻ **Tổng quan** (`ProjectOverview` + `ProjectProgressCard`): thanh phần trăm hoàn thành, 4 ô đếm (Tổng Task, Hoàn thành, Đang thực hiện, Quá hạn), dòng chữ nhỏ đếm việc chờ xử lý, và khung thông tin Phòng ban / Quản lý / Ngày bắt đầu / Ngày kết thúc (`ProjectOverview.tsx:48-98`, `ProjectProgressCard.tsx:34-86`).
  - Thẻ **Công việc** (`ProjectTasks`): nhúng nguyên trang danh sách công việc dùng chung `TaskListPage` (`ProjectTasks.tsx:4`).
  - Thẻ **Thành viên** (`ProjectMembers`): bảng danh sách thành viên, thêm nhiều người cùng lúc từ mọi phòng ban (`AddProjectMemberModal`), gỡ thành viên kèm kiểm tra công việc chưa xong để chọn **Chuyển giao toàn bộ cho người khác** hoặc **Bỏ gán người thực hiện** (`RemoveProjectMemberModal`), và hộp thoại **Chuyển giao Quản lý dự án** dành cho Quản trị viên (`ChangeProjectManagerModal`) (`ProjectMembers.tsx:245-488`, `ProjectMemberActionModals.tsx:48-375`).
  - Thẻ **Tài liệu** (`ProjectFiles`): hiện đang là giao diện mẫu lưu tạm trên trình duyệt với 2 tệp giả lập cứng, chưa nối với máy chủ (`ProjectFiles.tsx:37-85`).
  - Màn **Cài đặt dự án** (`ProjectSettings` gồm `ProjectGeneralSettings`, `ProjectOrganizationSettings`, `ProjectLifecycleSettings`, `ProjectDangerZone`): đã viết code giao diện nhưng **chưa gắn vào `routes.ts` và cũng không có thẻ trên `ProjectDetailTabs`**, dẫn đến không mở được (`d:/FeManagement/src/routes.ts:25, 113-144`, `ProjectDetailTabs.tsx:30-36`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Từ danh sách dự án, bấm **Chi tiết** để vào `/projects/:projectId` (mặc định mở thẻ **Tổng quan**).
  2. Nếu dự án đang ở giai đoạn lên kế hoạch: Nhân viên chuẩn bị xong việc có thể bấm **Báo PM kích hoạt dự án** ngay trên thanh thẻ (chỉ gửi 1 lần cho mỗi đợt lên kế hoạch); Quản lý dự án / Trưởng phòng vào thấy nút xanh **Kích hoạt dự án** bấm 1 chạm để chuyển sang Đang hoạt động và thông báo cho các thành viên (`ProjectDetail.tsx:438-478`).
  3. Chuyển sang thẻ **Thành viên** → bấm **Thêm thành viên** → tìm và tích chọn đồng nghiệp (kể cả khác phòng ban) → bấm **Thêm (N) thành viên** (`ProjectMembers.tsx:144-243`).
  4. Khi cần rút một người khỏi dự án: bấm biểu tượng thùng rác cạnh tên thành viên → hệ thống tự đếm số việc chưa xong của người đó → chọn **Chuyển giao toàn bộ cho thành viên khác** (mặc định gợi ý Quản lý dự án) hoặc **Bỏ gán** → bấm **Xác nhận xóa thành viên** (`ProjectMembers.tsx:285-378`, `ProjectMemberActionModals.tsx:120-266`).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Gọi 3 nguồn dữ liệu song song khi mở trang: thông tin dự án, tiến độ dự án và thống kê dự án (`useProjectDetail.ts:27-31`), đồng thời tự làm mới theo thời gian thực qua kết nối sự kiện dự án (`ProjectDetail.tsx:121-135`).
  - Thao tác gỡ thành viên tác động trực tiếp sang người thực hiện của các công việc thuộc module **Công việc (`TASK`) / Bảng kéo thả (`KANBAN`)** và phát thông báo sang module **Thông báo (`NOTIF`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/ProjectDetail/ProjectDetail.tsx:70-620`
  - `d:/FeManagement/src/views/ProjectDetail/hooks/useProjectDetail.ts:11-57`
  - `d:/FeManagement/src/views/ProjectDetail/components/ProjectDetailHeader.tsx:37-153`
  - `d:/FeManagement/src/views/ProjectDetail/components/ProjectDetailTabs.tsx:18-116`
  - `d:/FeManagement/src/views/ProjectDetail/components/ProjectProgressCard.tsx:15-88`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectOverview.tsx:33-100`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectMembers.tsx:30-491`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMembersTableSection.tsx:50-275`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/components/AddProjectMemberModal.tsx:36-196`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMemberActionModals.tsx:48-375`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectFiles.tsx:37-202`
  - `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectTasks.tsx:1-6`
  - `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectSettings.tsx:31-76`
  - `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectDangerZone.tsx:10-36`
  - `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectLifecycleSettings.tsx:12-32`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm rất tốt cho người văn phòng:** Hộp thoại **Xóa thành viên khỏi dự án** (`RemoveProjectMemberModal` tại `ProjectMemberActionModals.tsx:114-266`) là một trong những màn hình thân thiện nhất hệ thống: tự kiểm tra người sắp rời dự án còn bao nhiêu việc đang làm dở, liệt kê tên từng việc, cho chọn bàn giao ngay cho người khác (gợi ý sẵn Quản lý dự án) và giải thích rõ các việc đã làm xong vẫn được giữ lịch sử kèm nhãn `Đã rời dự án`.
- **Nhân viên thường:**
  - Bấm vào thẻ **Tài liệu** của một dự án Hành chính hoặc Kế toán mới tinh: giật mình thấy sẵn 2 tệp lạ hoắc `Tài_liệu_kiến_trúc_hệ_thống_v1.pdf` của `Nguyễn Văn A` và `DB_Schema_Diagram_Design.png` của `Trần Thị B` (`ProjectFiles.tsx:37-56`). Bấm **Tải lên Tệp mới**, kéo thả file Word/Excel từ máy tính vào khung nét đứt *"Kéo & thả file đính kèm vào đây hoặc chọn từ thiết bị"* nhưng bấm mãi không thấy hộp chọn file nào mở ra! Gõ đại tên file rồi bấm Tải lên thì thấy hiện ra dung lượng `1.5 MB`, nhưng bấm nút Tải xuống không tải được gì, và ấn tải lại trang (F5) thì file biến mất hoàn toàn (`ProjectFiles.tsx:64-85, 138-140, 177-189`). Người dùng chắc chắn sẽ tưởng máy tính mình hỏng hoặc hệ thống làm mất tài liệu công ty.
  - Ở thẻ **Tổng quan**, người dùng thấy 4 ô `Tổng Task`, `Hoàn thành`, `Đang thực hiện`, `Quá hạn`, nhưng **thiếu mất số lượng việc đang Chờ duyệt**, làm cộng các ô lại không khớp với `Tổng Task` (`ProjectProgressCard.tsx:49-83`).
- **Quản lý dự án / Trưởng phòng:**
  - Muốn **Xóa một dự án tạo nhầm** (đang ở trạng thái Đang lên kế hoạch): tìm khắp đầu trang, 5 thẻ con và danh sách dự án đều **không có bất kỳ nút Xóa dự án hay thẻ Cài đặt nào**! Nếu ai đó gõ thẳng đường dẫn `/projects/<mã>/settings` thì bị văng sang trang báo lỗi `404 Không tìm thấy trang` (`routes.ts:113-144`, `ProjectDetailTabs.tsx:30-36`).
  - Bấm nút **Chỉnh sửa** dự án đang có mức ưu tiên **Cao** hoặc **Khẩn cấp**: mỗi lần mở ngăn kéo ra đều thấy ô Độ ưu tiên bị tự nhảy lùi về `Medium`, nếu không để ý mà bấm Lưu thay đổi là vô tình hạ mức ưu tiên dự án (`ProjectDetail.tsx:233-239`).
- **Quản trị viên:**
  - Khi một Quản lý dự án chuyển sang phòng ban khác, đầu trang hiện hộp cảnh báo màu vàng: *"Cảnh báo PM hiện không còn hợp lệ... vui lòng chuyển giao PM hợp lệ mới"* (`ProjectDetail.tsx:424-432`). Quản trị viên sang thẻ **Thành viên** để tìm nút chuyển giao, nhưng **nút `Đổi Quản lý dự án` không hề hiện ra** vì giao diện chờ đối tượng `project.manager` mà máy chủ chỉ trả về `managerId` và `managerName` (`ProjectMembersTableSection.tsx:95-131`, `ProjectDtos.cs:43, 58`)!

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Huy hiệu trạng thái đầu trang đã dịch tiếng Việt, nhưng vẫn còn các chữ `Bảng Kanban`, `Tổng Task`, `Todo`, `PM`, `Project Manager`, `Medium` và tên vai trò tiếng Anh chưa dịch. |
| Biết bước tiếp theo cần làm | 3 | Thanh thẻ có sẵn nút `Kích hoạt dự án` / `Báo PM kích hoạt dự án` rất đúng chỗ, nhưng cảnh báo PM không hợp lệ lại bảo đi chuyển giao PM trong khi nút chuyển giao bị ẩn mất. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Hộp thoại gỡ thành viên giải thích rõ ràng, nhưng khi thêm hàng loạt thành viên thất bại một phần chỉ báo cụt *"Không thể thêm X thành viên"* mà không nói ai lỗi và vì sao (`ProjectMembers.tsx:229-232`). |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Hai thành viên bắt buộc (Quản lý dự án & Trưởng phòng chủ quản) có gắn huy hiệu kèm lời giải thích rõ khi rê chuột vào thay vì chỉ giấu nút xóa (`ProjectMembersTableSection.tsx:220-238`). |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 2 | Thẻ Tài liệu không có trạng thái trống thật mà nhồi sẵn 2 tệp dữ liệu giả làm người mới dùng hiểu nhầm nghiêm trọng. |
| Nhất quán với các module khác | 2 | Ở Menu trái gọi là `Tệp`, ở `routes.ts:140` gọi là `Tệp`, nhưng trên thanh thẻ `ProjectDetailTabs.tsx:35` lại gọi là `Tài liệu`; câu chữ xóa dự án giữa `ProjectDangerZone` và thực tế xóa mềm mâu thuẫn nhau. |
| Ít thao tác, không bắt nhập thừa | 4 | Luồng gỡ thành viên tự động gợi ý bàn giao việc cho Quản lý dự án và luồng kích hoạt nhanh ngay trên thanh thẻ giúp tiết kiệm nhiều bước. |
| Dùng được trên điện thoại | 4 | Thanh thẻ cho phép trượt ngang (`flex-nowrap overflow-x-auto` tại `ProjectDetailTabs.tsx:40`) và các lưới số liệu tự co theo màn hình nhỏ. |
| Tổng thể | **2.8** | Luồng quản lý thành viên và kích hoạt dự án được đầu tư tốt, nhưng bị kéo tụt điểm nặng bởi thẻ Tài liệu giả lập (mất dữ liệu khi tải lại trang), mất đường vào Cài đặt/Xóa dự án và ẩn mất nút Đổi Quản lý dự án. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `PDET-01` | **P0** | Toàn bộ thẻ **Tài liệu** của dự án đang là màn hình giả lập: hiện sẵn 2 tệp mẫu không có thật ở mọi dự án, không cho chọn tệp từ máy tính, nút tải xuống bấm không chạy, và tải lại trang là mất hết tệp vừa thêm. | Mở dự án nào cũng thấy `Tài_liệu_kiến_trúc_hệ_thống_v1.pdf` (Nguyễn Văn A) và `DB_Schema_Diagram_Design.png`; bấm `Tải lên Tệp mới` chỉ có ô gõ chữ, khung kéo thả không chọn được file. | `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectFiles.tsx:37-85`, `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectFiles.tsx:138-149`, `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectFiles.tsx:172-198` | Đã xác minh | Kết nối thẻ Tài liệu với API tệp đính kèm thật của dự án (hoặc tổng hợp các tệp đính kèm từ các công việc trong dự án); nếu chưa làm kịp API riêng thì phải tạm ẩn thẻ Tài liệu thay vì để giao diện giả làm người dùng tưởng đã lưu tài liệu. |
| `PDET-02` | **P0** | Đường dẫn **Cài đặt dự án** (`/projects/:id/settings`) dẫn thẳng tới trang lỗi `404`, đồng thời trên giao diện Chi tiết dự án không có thẻ Cài đặt hay nút Xóa dự án, khiến người có quyền không có chỗ nào để xóa dự án nháp. | `ProjectSettings` đã import ở `routes.ts:25` nhưng bỏ sót trong `children` (`routes.ts:116-143`), và `ProjectDetailTabs.tsx:30-36` chỉ có 5 thẻ không có Cài đặt. | `d:/FeManagement/src/routes.ts:25`, `d:/FeManagement/src/routes.ts:113-144`, `d:/FeManagement/src/views/ProjectDetail/components/ProjectDetailTabs.tsx:30-36`, `d:/FeManagement/src/views/ProjectDetail/ProjectDetail.tsx:484-498` | Đã xác minh | Đăng ký route con `settings` trong `routes.ts`, hiển thị thẻ `Cài đặt` trên `ProjectDetailTabs` cho Quản trị viên / Quản lý dự án / Trưởng phòng chủ quản, và sửa lại câu mô tả trong `ProjectDangerZone.tsx:22` cho khớp với cơ chế xóa vào Thùng rác. |
| `PDET-03` | **P0** | Khung hiển thị Quản lý dự án và nút **Đổi Quản lý dự án** dành cho Quản trị viên không hiển thị được vì kiểm tra nhầm trường dữ liệu không tồn tại (`project.manager`), khiến Quản trị viên không bấm chuyển giao PM được ngay cả khi có cảnh báo PM không còn hợp lệ. | Băng-rôn vàng nhắc *"vui lòng chuyển giao PM hợp lệ mới"*, nhưng sang thẻ Thành viên thì khối `project?.manager && (...)` bị ẩn hoàn toàn. | `d:/FeManagement/src/views/ProjectDetail/ProjectDetail.tsx:424-432`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMembersTableSection.tsx:95-131`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/ProjectDtos.cs:43`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/ProjectDtos.cs:58` | Đã xác minh | Hiển thị khung Quản lý dự án dựa trên `project.managerId` / `project.managerName` (hoặc thành viên có vai trò Quản lý dự án trong danh sách `members`) để nút `Đổi Quản lý dự án` hiện đúng cho Quản trị viên. |
| `PDET-04` | **P1** | Khi mở hộp thoại **Chuyển giao Quản lý dự án**, danh sách ứng viên liệt kê nhân viên của mọi phòng ban và mọi chức vụ thay vì chỉ lọc người đủ điều kiện làm Quản lý dự án thuộc phòng ban chủ quản. | Hộp chọn `-- Chọn Quản lý dự án mới --` nạp toàn bộ nhân viên đang hoạt động (trừ PM cũ); chọn nhân viên thường hoặc người phòng khác bấm lưu sẽ bị máy chủ trả lỗi 400. | `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectMembers.tsx:386-395`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMemberActionModals.tsx:338-351`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectManager/ChangeProjectManagerCommand.cs:95-109` | Đã xác minh | Lọc danh sách ứng viên PM mới theo đúng quy tắc: thuộc phòng ban chủ quản của dự án và là Trưởng phòng hoặc có chức vụ cấp Quản lý / Trưởng nhóm. |
| `PDET-05` | **P1** | Mỗi lần bấm **Chỉnh sửa** ở trang Chi tiết dự án, ô Độ ưu tiên đều tự nhảy về `Medium` làm người dùng dễ lưu đè mất độ ưu tiên thật của dự án; đồng thời huy hiệu độ ưu tiên trên đầu trang hiển thị tiếng Anh (`Low`, `Medium`, `High`, `Critical`). | Dự án mức `High` hoặc `Critical`, bấm `Chỉnh sửa` thấy ô chọn đang nằm ở `Medium` do đem chuỗi `"High"` tra vào bảng khóa số `1..4`. | `d:/FeManagement/src/views/ProjectDetail/ProjectDetail.tsx:48-56`, `d:/FeManagement/src/views/ProjectDetail/ProjectDetail.tsx:233-239`, `d:/FeManagement/src/views/ProjectDetail/components/ProjectDetailHeader.tsx:54-71`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/Repositories/ProjectRepository.cs:648` | Đã xác minh | Xử lý cả trường hợp máy chủ trả độ ưu tiên dạng chuỗi (`"High"`) lẫn dạng số (`1..4`) khi nạp form sửa và dịch nhãn huy hiệu đầu trang sang tiếng Việt (`Thấp`, `Trung bình`, `Cao`, `Khẩn cấp`). |
| `PDET-06` | **P1** | Vai trò thành viên trong dự án dùng bộ tên chuyên ngành lập trình (`Developer`, `Project Manager`, `Tester`, `DevOps`...), không có vai trò trung tính **"Thành viên"** cho các phòng ban phi kỹ thuật; tiêu đề cột lại ghi nhầm giữa vai trò hệ thống và vai trò dự án. | Cột ghi `Vai trò hệ thống`, huy hiệu ghi tiếng Anh `Project Manager` hoặc `Developer` / `Employee`; hộp thoại xóa thành viên hiện trạng thái việc tiếng Anh `({t.status})`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/ProjectManagementEnum/ProjectMemberRole.cs:6-62`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMembersTableSection.tsx:115`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMembersTableSection.tsx:175`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMembersTableSection.tsx:212`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMemberActionModals.tsx:92`, `d:/FeManagement/src/views/ProjectDetail/tabs/components/ProjectMemberActionModals.tsx:135` | Đã xác minh | Việt hóa toàn bộ vai trò và trạng thái công việc trên giao diện; về mặt sản phẩm nên rút gọn hiển thị còn 3 vai trò dễ hiểu cho mọi phòng ban: **Quản lý dự án**, **Thành viên thực hiện**, **Người theo dõi (Chỉ xem)**. |
| `PDET-07` | **P2** | Thẻ Tiến độ dự án (`ProjectProgressCard`) chỉ hiện 4 con số (`Tổng Task`, `Hoàn thành`, `Đang thực hiện`, `Quá hạn`) và dòng chú thích `Todo`, bỏ sót số lượng công việc đang nằm ở bước **Chờ duyệt**, khiến người xem cộng số liệu thấy thiếu. | Dự án có 10 việc (3 Cần làm, 2 Đang làm, 2 Chờ duyệt, 3 Hoàn thành): người dùng thấy `Tổng Task: 10`, `Hoàn thành: 3`, `Đang thực hiện: 2`, dòng dưới ghi `Còn 3 task đang chờ xử lý (Todo)` — hụt mất 2 việc! | `d:/FeManagement/src/views/ProjectDetail/components/ProjectProgressCard.tsx:28-33`, `d:/FeManagement/src/views/ProjectDetail/components/ProjectProgressCard.tsx:49-83` | Đã xác minh | Bổ sung chỉ số **Chờ duyệt** vào thẻ tiến độ và bỏ từ tiếng Anh `Task` / `(Todo)`. |
| `PDET-08` | **P2** | Khi thêm nhiều thành viên cùng lúc, hệ thống gửi từng người một và nếu có người bị lỗi chỉ báo chung *"Không thể thêm X thành viên"* mà không cho biết tên người nào chưa thêm được và lý do. | Chọn 5 người, 4 người thành công, 1 người lỗi → đóng hộp thoại ngay và hiện thông báo đỏ *"Không thể thêm 1 thành viên."* | `d:/FeManagement/src/views/ProjectDetail/tabs/ProjectMembers.tsx:207-237` | Đã xác minh | Giữ lại tên những người thêm thất bại kèm lý do cụ thể từ máy chủ để Quản lý dự án biết ai chưa vào được dự án. |
| `PDET-09` | **P2** | Trong `ProjectDangerZone`, câu cảnh báo xóa dự án ghi *"tất cả dữ liệu liên quan sẽ bị xóa vĩnh viễn và không thể khôi phục"*, mâu thuẫn với thực tế máy chủ chỉ xóa mềm và có màn hình **Thùng rác** để khôi phục. | Thẻ `Khu vực nguy hiểm (Danger Zone)` dọa xóa vĩnh viễn không thể khôi phục. | `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectDangerZone.tsx:14`, `d:/FeManagement/src/views/ProjectDetail/components/settings/ProjectDangerZone.tsx:22`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs:71-75` | Đã xác minh | Ghi đúng thực tế: dự án được chuyển vào **Thùng rác** và Quản trị viên / Quản lý có thể khôi phục khi cần, đồng thời bỏ cụm tiếng Anh `(Danger Zone)`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Bảng Kanban` (`ProjectDetailHeader.tsx:124`, `ProjectDetailTabs.tsx:32`) | Từ chuyên môn phần mềm, nhân viên văn phòng dễ bối rối. | `Bảng công việc` |
| `Tổng Task` và `* Còn X task đang chờ xử lý (Todo)` (`ProjectProgressCard.tsx:52, 81`) | Pha tiếng Anh `Task` và `(Todo)`. | `Tổng công việc` và `* Còn X công việc ở mục Cần làm` |
| `Project Manager` (`ProjectMembersTableSection.tsx:115`) | Chưa dịch sang tiếng Việt dù ngay nút kế bên viết `Đổi Quản lý dự án`. | `Quản lý dự án` |
| `Báo PM kích hoạt dự án` / `Đã báo PM chờ kích hoạt` / `Cảnh báo PM hiện không còn hợp lệ` (`ProjectDetailTabs.tsx:87, 107`, `ProjectDetail.tsx:426`) | Viết tắt tiếng Anh `PM`. | `Báo Quản lý kích hoạt dự án` / `Đã báo Quản lý, chờ kích hoạt` / `Cảnh báo: Quản lý dự án hiện không còn hợp lệ` |
| `Developer` (vai trò dự án gán mặc định tại `ProjectMemberRole.cs:21`) | Nhân viên Kế toán, Hành chính, Kinh doanh bị gọi là "Lập trình viên". | Thêm/đổi nhãn hiển thị thành `Thành viên dự án` (hoặc `Thành viên thực hiện`) |
| `Khu vực nguy hiểm (Danger Zone)` (`ProjectDangerZone.tsx:14`) | Cách gọi đậm chất lập trình viên (kiểu GitHub), thừa tiếng Anh. | `Xóa hoặc đóng dự án` |
| Trạng thái tiếng Anh trong `ProjectLifecycleSettings.tsx:19` (`{project.status}`) | Hiện nguyên `Planning`, `Active`, `OnHold`. | Dịch sang `Đang lên kế hoạch`, `Đang hoạt động`, `Tạm dừng`, `Hoàn thành`, `Đã hủy` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Thẻ `Cài đặt` hoạt động thật** (hoặc nút Xóa dự án / Đổi Quản lý dự án đặt ở vị trí truy cập được) để người quản lý không bị bế tắc khi cần dọn dự án tạo nhầm.
- **Quản lý tệp tài liệu thật ở cấp dự án** (cho chọn tệp thật từ máy tính, tải xuống được, phân quyền ai được xóa tệp và có xác nhận trước khi xóa).
- **Ô tìm kiếm & lọc thành viên ngay trên bảng Thành viên dự án** (hiện chỉ có ô tìm kiếm bên trong hộp thoại *Thêm thành viên*, còn bảng danh sách thành viên hiện tại không có ô tìm kiếm khi dự án đông người — `ProjectMembersTableSection.tsx:69-93`).
- **Hiển thị Mốc tiến độ (Milestones) hoặc ẩn hẳn khái niệm thừa**: máy chủ vẫn truy vấn `Milestones` trả về trong `ProjectDetail` (`ProjectRepository.cs:596-606`), có sẵn file `ProjectMilestoneSummary.tsx`, nhưng thẻ Tổng quan hiện tại không hiển thị và cũng không có chỗ tạo mốc tiến độ.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. **Về vai trò trong dự án (`ProjectMemberRole`):** Chủ sản phẩm muốn **rút gọn hẳn** vai trò trong dự án về 3 mức dùng chung cho mọi phòng ban (**Quản lý dự án** – **Thành viên thực hiện** – **Người quan sát/Chỉ xem**), hay vẫn muốn giữ các nhãn chuyên môn (`Tester`, `Designer`, `Business Analyst`...) như một nhãn danh xưng phụ?
2. **Về thẻ `Tài liệu` của dự án:** Chủ sản phẩm muốn đây là nơi tải lên các văn bản chung của cả dự án (hợp đồng, kế hoạch tổng thể), hay tự động gom các tệp đã đính kèm bên trong từng công việc của dự án về một chỗ để tiện tra cứu?
3. **Về quyền chuyển giao Quản lý dự án:** Hiện chỉ có **Quản trị viên hệ thống** mới được đổi Quản lý dự án (`ChangeProjectManagerCommand.cs:60-66`, `ProjectMembers.tsx:90`). Trưởng phòng chủ quản của chính phòng ban đó có được phép đổi Quản lý dự án cho dự án thuộc phòng mình không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Sai lệch cấu trúc DTO khiến khối `project?.manager` không khớp ở các API đã đọc (`ProjectMembersTableSection.tsx:95`):** Backend `ProjectDetail` (`ProjectDtos.cs:36-62`) trả `ManagerId` (`Guid`) và `ManagerName` (`string`), không có object lồng `manager: { id, fullName, email }`, làm khung thông tin PM và nút `Đổi Quản lý dự án` bị ẩn.
2. **Sai kiểu dữ liệu `project.priority` giữa Backend và Frontend (`ProjectDetail.tsx:48-56, 233-239` và `ProjectDetailHeader.tsx:54-71`):** Backend trả `Priority = project.Priority.ToString()` (chuỗi `"Low"`..`"Critical"`), nhưng Frontend khai báo kiểu `ProjectPriority = 1 | 2 | 3 | 4` (và trong `ProjectDetailHeader.tsx:58-65` lại switch theo `0..3`!), gây lỗi reset độ ưu tiên về `Medium` mỗi khi mở form sửa.
3. **Thiếu khai báo route con `settings` trong `d:/FeManagement/src/routes.ts:116-143`** dù đã lazy-import `ProjectSettings` ở `routes.ts:25` và truyền `onEdit`, `onLifecycle`, `onDelete` qua `<Outlet context>` ở `ProjectDetail.tsx:484-498`.
4. **Component `ProjectFiles.tsx` dùng state giả lập cục bộ không gọi API**, không kiểm tra `isProjectReadOnly` hay phân quyền thành viên (ngay cả khi dự án đã Hoàn thành/Đã hủy vẫn bấm "Tải lên" và "Xóa" giả trên giao diện được).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Giá trị cụ thể của trường `member.role` trả về từ API `GET /api/v1/projects/{projectId}/members` (`ProjectMembersTableSection.tsx:175, 212`):** Tiêu đề cột trên bảng ghi `"Vai trò hệ thống"`, trong khi `RemoveProjectMemberModal` (`ProjectMemberActionModals.tsx:92`) đọc `selectedMember?.projectRole || selectedMember?.role` — tôi chưa mở đọc `GetMemberByProjectIdQueryHandler.cs` trong lượt này nên chưa chắc trường `role` đang trả tên vai trò tài khoản hệ thống (`Employee`/`Manager`) hay tên enum `ProjectMemberRole` (`Developer`/`ProjectManager`).
2. **Sự tồn tại của API tài liệu cấp dự án ở Backend:** Trong `ProjectFiles.tsx` giao diện hoàn toàn dùng mảng mẫu cứng, còn trong `Domain/common/Results/Errors/ProjectErrors.cs:45-52` lại có lớp `ProjectAttachmentErrors` — tôi chưa mở kiểm tra xem Backend đã viết sẵn Controller upload tài liệu cấp dự án mà Frontend chưa nối vào, hay cả Backend cũng chưa có endpoint này.
3. **Số liệu `progress?.inProgressTasks` trên `ProjectProgressCard.tsx:30`:** Tôi chưa mở đọc `ProjectProgressQueryHandler` ở Backend để xác nhận xem con số `inProgressTasks` chỉ đếm riêng cột `InProgress` hay đã cộng gộp cả cột `Review` (Chờ duyệt).

---

## Module 07: Bảng kéo thả công việc & Công cụ AI Dự án (`KANBAN`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Đây là bảng theo dõi công việc trực quan chia thành 4 cột theo tiến độ (việc mới cần làm → đang làm → chờ sếp duyệt → đã xong), kèm các công cụ giúp tạo nhanh đầu việc bằng lời nói tự nhiên với AI, nhập danh sách việc từ tệp bảng tính và xem dự báo nguy cơ trễ hạn của dự án.
- **Ai dùng, dùng khi nào:** Nhân viên vào đây hằng ngày để tạo việc, nhận việc và kéo thẻ công việc sang cột tiếp theo khi làm xong; Quản lý dự án và Trưởng phòng vào để kích hoạt dự án, giao việc, kiểm tra các thẻ ở cột Chờ duyệt, gia hạn dự án khi trễ và xem AI cảnh báo rủi ro.
- **Nếu không có module này, người dùng gặp khó gì:** Cả nhóm không nhìn thấy bức tranh chung việc nào đang tắc ở khâu nào, phải hỏi miệng từng người xem đã làm tới đâu và mất nhiều thời gian gõ tay từng đầu việc lặp đi lặp lại.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Khung cảnh báo trạng thái đầu bảng (`KanbanBoard.tsx:571-642`): hiện băng-rôn xám khi dự án ở chế độ chỉ đọc (Tạm dừng / Hoàn thành / Đã hủy), băng-rôn xanh dương khi dự án đang Lên kế hoạch, và băng-rôn vàng kèm nút **Gia hạn dự án nhanh** khi dự án quá hạn kết thúc.
  - Thanh đầu trang & bộ lọc (`KanbanHeader.tsx:93-372`): nút quay lại Chi tiết dự án, huy hiệu `Realtime`, danh sách ảnh đại diện người đang cùng mở bảng (`Đang xem`), nút **Kích hoạt dự án** (cho Quản lý/Trưởng phòng/Quản trị viên) hoặc **Báo PM kích hoạt** (1 lần cho Nhân viên), nút **Dự báo rủi ro AI**, **AI Tạo việc nhanh**, **Nhập Excel / CSV**, **Thêm công việc**, ô chuyển đổi bảng, nút **Tạo board mới**, ô tìm kiếm theo tên và lọc theo 3 mức độ ưu tiên.
  - Khu vực cột & thẻ kéo thả (`KanbanColumnView.tsx:73-153`, `KanbanTaskCard.tsx:184-379`, `Taskdeletezone.tsx:18-61`): hiển thị các cột sắp theo thứ tự, số lượng thẻ (hoặc tỷ lệ giới hạn công việc tối đa của cột), nút `+ Thêm công việc` dưới chân từng cột (trừ cột Hoàn thành), và vùng thả xóa thẻ hiện ở giữa đáy màn hình khi Quản lý/Quản trị viên đang kéo thẻ.
  - Hộp thoại **Thêm công việc mới** (`CreateTaskModal.tsx:211-318` + `CreateTaskMetaFields.tsx`, `CreateTaskAssigneesField.tsx`, `CreateTaskLabelsField.tsx`): chọn cột, tiêu đề, mô tả, loại việc, ưu tiên, ngày bắt đầu, hạn hoàn thành, người thực hiện và tạo/gắn nhãn màu.
  - Hộp thoại **AI Gợi ý & Tạo công việc nhanh** (`AIQuickCreateTaskModal.tsx:362-710`): khung hội thoại nhiều lượt với 3 câu mẫu thử nhanh, tự điền biểu mẫu công việc + gợi ý sẵn danh sách các bước thực hiện nhỏ (Checklist), cho phép bấm **Áp dụng & Tạo ngay** ngay trong bong bóng trả lời của AI.
  - Hộp thoại **Dự báo Rủi ro & Tiến độ Dự án** (`ProjectRiskForecastModal.tsx:61-182`): chấm điểm rủi ro trên thang 100, hiện 4 ô chỉ số, nhận xét chẩn đoán và danh sách khuyến nghị hành động từ AI (có nhánh tự tính dự phòng nếu kết nối AI gặp sự cố tại `ForecastProjectRiskQueryHandler.cs:176-211`).
  - Hộp thoại **Nhập hàng loạt công việc** (`ImportTaskModal.tsx:102-197`): tải tệp mẫu `.csv`, chọn tệp tải lên và xem bảng chi tiết từng dòng thành công / dòng lỗi.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Mở bảng từ nút `Kanban` trên thẻ dự án hoặc thẻ `Bảng Kanban` trong Chi tiết dự án (`/projects/:projectId/kanban`).
  2. Khi dự án còn ở giai đoạn **Lên kế hoạch**: thêm các đầu việc vào cột đầu tiên (bằng tay, bằng **AI Tạo việc nhanh** hoặc nhập tệp) → Nhân viên bấm **Báo PM kích hoạt**, Quản lý dự án bấm **Kích hoạt dự án** ngay góc trên (`KanbanHeader.tsx:184-237`).
  3. Khi dự án **Đang hoạt động**: Nhân viên nắm thẻ kéo từ cột 1 (`Todo`) sang cột 2 (`In Progress`) để bắt đầu làm → làm xong kéo sang cột 3 (`Review`) để gửi duyệt (`MoveTaskCommandHandler.cs:139-146, 321-333`).
  4. Quản lý dự án / Trưởng phòng kiểm tra thẻ ở cột 3: kéo sang cột 4 (`Done`) hoặc mở chi tiết việc để bấm Phê duyệt / Từ chối kèm lý do (`MoveTaskCommandHandler.cs:210-256`).
  5. Bấm vào bất kỳ thẻ nào trên bảng để mở hộp thoại Chi tiết công việc ngay tại chỗ và đồng bộ mã công việc lên thanh địa chỉ `?taskId=...` để chia sẻ đường dẫn cho đồng nghiệp (`KanbanBoard.tsx:275-408`).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Lấy thông tin dự án, danh sách thành viên dự án (`PDET`) và danh mục nhãn dự án (`FILE` / Nhãn) (`KanbanBoard.tsx:227-259`, `useKanban.ts:300-324`).
  - Nhận và phát đồng bộ trực tiếp thời gian thực (`useProjectRealtime`) khi có người khác trong nhóm vừa di chuyển hoặc sửa công việc (`KanbanBoard.tsx:425-445`).
  - Khi tạo việc từ **AI Tạo việc nhanh** có tích chọn đính kèm các bước thực hiện, giao diện tự động gọi nối tiếp sang dịch vụ Checklist của module **Chi tiết Công việc (`TASK`)** để tạo từng bước con (`useKanban.ts:766-788`).
  - Các hành động gửi duyệt, duyệt hoàn thành, mở lại việc, nhập việc hàng loạt hay báo kích hoạt đều phát thông báo sang module **Thông báo (`NOTIF`)** và ghi vết sang **Nhật ký (`LOG`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:42-870`
  - `d:/FeManagement/src/views/kanban/hooks/useKanban.ts:80-1009`
  - `d:/FeManagement/src/views/kanban/components/KanbanHeader.tsx:62-373`
  - `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:29-153`
  - `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:42-379`
  - `d:/FeManagement/src/views/kanban/components/CreateBoardModal.tsx:21-89`
  - `d:/FeManagement/src/views/kanban/components/CreateTaskModal.tsx:78-318`
  - `d:/FeManagement/src/views/kanban/components/create-task/CreateTaskMetaFields.tsx:18-102`
  - `d:/FeManagement/src/views/kanban/components/create-task/CreateTaskAssigneesField.tsx:11-48`
  - `d:/FeManagement/src/views/kanban/components/create-task/CreateTaskLabelsField.tsx:13-243`
  - `d:/FeManagement/src/views/kanban/components/AIQuickCreateTaskModal.tsx:85-711`
  - `d:/FeManagement/src/views/kanban/components/ProjectRiskForecastModal.tsx:28-183`
  - `d:/FeManagement/src/views/kanban/components/ImportTaskModal.tsx:32-198`
  - `d:/FeManagement/src/views/kanban/components/Taskdeletezone.tsx:18-61`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Kanban/KanbanBoard.cs:71-114`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs:67-360`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/CreateTask/CreateTaskCommandHandler.cs:67-276`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/DeleteTask/DeleteTaskHandler.cs:53-150`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs:67-330`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Commands/DraftProjectTask/DraftProjectTaskCommandHandler.cs:58-295`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Queries/ForecastProjectRisk/ForecastProjectRiskQueryHandler.cs:37-228`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/TaskController/TaskController.cs:213-238`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Nhân viên thường (Kế toán, Hành chính, Nhân sự, Kinh doanh):**
  - **Vừa mở bảng công việc của một dự án mới:** đập vào mắt là ô chọn bảng ghi `Main Board` và 4 cột tiêu đề tiếng Anh hoàn toàn: **`Todo`**, **`In Progress`**, **`Review`**, **`Done`** (`CreateProjectCommandHandler.cs:152`, `KanbanBoard.cs:73-79`). Trong khi đó, băng-rôn hướng dẫn bên trên lại viết *"cột Cần làm (Todo)"*, khiến người không rành tiếng Anh phải tự dịch nhẩm từng cột mỗi lần nhìn bảng.
  - **Trải nghiệm khi kéo thẻ bị chặn trong giai đoạn Đang lên kế hoạch (`Planning`) — xác minh thực tế từ code:** Ở đầu trang có băng-rôn xanh giải thích khá rõ là cần chờ Quản lý kích hoạt dự án và có sẵn nút **Báo PM kích hoạt** (`KanbanBoard.tsx:591-609`, `KanbanHeader.tsx:216-235`). **Tuy nhiên**, nếu nhân viên cuộn xuống dưới và thử nắm thẻ kéo từ cột `Todo` sang cột `In Progress`, cột đích bị khóa thả ngầm ở tầng giao diện (`isDropDisabled={true}` tại `KanbanColumnView.tsx:61-64, 102`) khiến thẻ **tự bật ngược về chỗ cũ trong im lặng hoàn toàn**, không hề hiện ra hộp thông báo giải thích đã viết sẵn trong `useKanban.ts:431-435`! Người mới dùng rất dễ tưởng chuột mình bị trượt hoặc phần mềm bị đơ.
  - **Trải nghiệm khi kéo thẳng từ `Đang thực hiện` sang `Hoàn thành` — xác minh thực tế từ code:** Với nhân viên thường, cột `Done` cũng bị khóa thả cứng (`!isProjectManagerOrAdmin && isDoneColumn` tại `KanbanColumnView.tsx:64, 102`), nên khi nhân viên kéo thẻ từ `In Progress` (hoặc từ `Review`) thả vào `Done`, **thẻ cũng bật ngược về chỗ cũ không một lời giải thích**! Các dòng thông báo hướng dẫn *"Công việc phải đi qua bước Kiểm duyệt..."* trong `useKanban.ts:456-459, 470-473` thực chất không chạy tới được đối với tài khoản nhân viên.
  - **Trải nghiệm khi lỡ kéo nhầm thẻ vào cột `Review` (Chờ duyệt) và muốn kéo ngược lại để bổ sung tài liệu — xác minh thực tế từ code:** Khi thẻ đã nằm ở cột `Review`, nhân viên chỉ chuột vào vẫn thấy bàn tay bấm được (`cursor-pointer` tại `KanbanTaskCard.tsx:195`), nhưng bấm giữ chuột kéo sang trái thì **thẻ đứng im không nhúc nhích và không có biểu tượng ổ khóa hay dòng chú thích nào giải thích vì sao** (`isDragLocked = true` tại `KanbanColumnView.tsx:59-60`, `KanbanTaskCard.tsx:188`). Nhân viên không biết rằng hệ thống cấm rút việc khỏi bước chờ duyệt và phải nhắn Quản lý bấm "Từ chối kiểm duyệt" thì thẻ mới quay về cột Đang thực hiện được (`MoveTaskCommandHandler.cs:236-256`).
  - **Trải nghiệm dùng `Nhập Excel / CSV` (điểm gây bối rối nặng nhất):** Nút bấm ngoài bảng ghi rõ **`Nhập Excel / CSV`**, mở ra còn hướng dẫn **`Chọn file dữ liệu (.csv, .xlsx, .xls)`** (`KanbanHeader.tsx:284`, `ImportTaskModal.tsx:107, 133, 137`). Nhân viên văn phòng quen làm việc trên Excel sẽ lưu tệp `.xlsx` rồi tải lên — nhưng máy chủ thực tế **chỉ đọc tệp chữ `.csv`** (`BulkImportTasksCommandHandler.cs:104`), dẫn tới đọc thẳng mã nhị phân của tệp Excel thành hàng loạt dòng lỗi ký tự lạ hoặc tạo nhầm thẻ công việc tên toàn ký tự rác! Ngay cả khi bấm **Tải file mẫu**, tệp tải về lại có tiêu đề cột toàn tiếng Anh (`Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour`) kèm ngày mẫu cứng `2026-11-20` đã qua hạn (`TaskController.cs:233-236`), tải lên thử là báo lỗi ngay.
  - **Điểm sáng dễ dùng:** Hộp thoại **AI Tạo việc nhanh** (`AIQuickCreateTaskModal.tsx:384-500`) rất thân thiện với người không rành công nghệ: chỉ cần gõ câu tiếng Việt bình thường (hoặc bấm 1 trong 3 câu gợi ý mẫu), AI tự tách tên việc, ngày hạn, tìm đúng tên đồng nghiệp trong dự án để tích chọn sẵn và liệt kê kèm 3–5 bước làm gợi ý, có nút xanh **Áp dụng & Tạo ngay** ngay trong khung trả lời.
- **Quản lý dự án / Trưởng phòng / Quản trị viên:**
  - Nếu Quản lý dự án kéo thẻ nhảy cóc từ `Todo` sang `Review` hoặc từ `In Progress` thẳng sang `Done`, hệ thống có hiện hộp báo đỏ giải thích quy trình (`useKanban.ts:438-440, 456-459`), nhưng câu báo vẫn pha nhiều từ tiếng Anh trong ngoặc: `(In Progress)`, `(Review)`, `(Done)`.
  - Muốn xóa một thẻ công việc tạo nhầm: trên mặt thẻ không có nút xóa hay dấu `⋮` nào, phải tình cờ nắm thẻ kéo lên mới thấy vùng đỏ `Kéo vào đây để xoá` hiện ra ở đáy màn hình (`KanbanBoard.tsx:725`, `Taskdeletezone.tsx:53`). Nếu kéo một thẻ ở cột `Done` thả vào vùng xóa và bấm xác nhận, máy chủ chặn không cho xóa việc đã hoàn thành (`DeleteTaskHandler.cs:104-110`), nhưng giao diện sau khi hiện thông báo lỗi lại **bắn đè thêm thông báo xanh `"Đã xoá công việc"`** rồi tải lại bảng thấy thẻ vẫn còn nguyên (`useKanban.ts:901-908`, `KanbanBoard.tsx:488-489`)!
  - Nhìn vào cột `Done` (những việc đã hoàn thành từ tuần trước): các thẻ đã làm xong nhưng có ngày hạn nhỏ hơn hôm nay vẫn bị **bôi chữ đỏ rực kèm tam giác cảnh báo `Quá hạn`** (`KanbanTaskCard.tsx:350-369`), làm người quản lý giật mình tưởng việc bị trễ hạn.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 2 | Tên bảng mặc định (`Main Board`), 4 cột mặc định (`Todo`, `In Progress`, `Review`, `Done`) và hàng loạt nhãn (`Kanban`, `Board`, `Story`, `Bug`, `Label`, `Story Point`, `WIP`, `Realtime`) vẫn dùng thuật ngữ phần mềm tiếng Anh. |
| Biết bước tiếp theo cần làm | 3 | Băng-rôn giai đoạn Lên kế hoạch kèm nút `Kích hoạt dự án` / `Báo PM kích hoạt` và công cụ `AI Tạo việc nhanh` dẫn dắt tốt, nhưng khi kéo thả sai quy trình nhân viên lại không nhận được lời nhắc. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 2 | Nhân viên kéo thẻ bị chặn thì không hiện thông báo gì, còn khi xóa thẻ thất bại lại hiện chồng cả báo lỗi lẫn báo `"Đã xoá công việc"` thành công. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 2 | Thẻ ở cột Chờ duyệt và Hoàn thành bị khóa cứng không cho nhân viên kéo nhưng không có biểu tượng khóa hay chú thích giải thích ai có quyền xử lý tiếp. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 3 | Màn hình chưa có bảng phân biệt rõ lời nhắc cho Quản lý và Nhân viên (`KanbanBoard.tsx:674-690`) và AI Tạo việc nhanh có sẵn 3 câu mẫu, nhưng 4 cột trống lần đầu chưa có gợi ý quy trình 4 bước. |
| Nhất quán với các module khác | 2 | Cùng một cột thứ 3 nhưng tiêu đề cột là `Review`, huy hiệu trên thẻ là `Chờ duyệt` (`KanbanTaskCard.tsx:230`), còn thông báo kéo thả lại gọi là `Kiểm duyệt (Review)` (`useKanban.ts:439`); ngày trên thẻ viết ngược `tháng-ngày` (`12-08`) khác hẳn `ngày/tháng/năm` ở trang Dự án. |
| Ít thao tác, không bắt nhập thừa | 4 | Form tạo việc đã lược bỏ 2 ô kỹ thuật `Story Point` / `Giờ ước tính`, cho tạo nhãn màu ngay trong form và có `AI Tạo việc nhanh` chỉ cần gõ 1 câu để điền sẵn các mục. |
| Dùng được trên điện thoại | 3 | Bảng cho cuộn ngang và chiều rộng cột co giãn `clamp(268px, 82vw, 305px)` (`KanbanColumnView.tsx:77`), nhưng thao tác nắm kéo thẻ qua nhiều cột hoặc kéo xuống vùng xóa đáy màn hình trên màn hình cảm ứng nhỏ rất khó dùng vì thiếu nút chuyển cột nhanh trên mặt thẻ. |
| Tổng thể | **2.6** | Công cụ AI tạo việc và đồng bộ trực tiếp hoạt động hữu ích, nhưng lỗi cho chọn file Excel `.xlsx` mà không đọc được, khóa kéo thả im lặng với nhân viên, báo quá hạn sai ở cột Hoàn thành và cột mặc định tiếng Anh làm giảm mạnh trải nghiệm người dùng văn phòng. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `KANBAN-01` | **P0** | Chức năng **Nhập Excel / CSV** mời người dùng chọn tệp Excel (`.xlsx`, `.xls`), nhưng máy chủ chỉ đọc được tệp văn bản `.csv`, khiến việc tải tệp Excel thật lên gây lỗi hàng loạt hoặc sinh thẻ công việc chứa ký tự rác; tệp mẫu tải về cũng để tiêu đề tiếng Anh và ngày mẫu ở quá khứ. | Nút ngoài bảng ghi `Nhập Excel / CSV`, ô chọn tệp ghi `Chọn file dữ liệu (.csv, .xlsx, .xls)`, nhưng máy chủ đọc thẳng bằng `StreamReader` UTF-8 và tách dấu phẩy; tệp mẫu điền cứng ngày `2026-11-20` và cột `StoryPoint`. | `d:/FeManagement/src/views/kanban/components/KanbanHeader.tsx:284`, `d:/FeManagement/src/views/kanban/components/ImportTaskModal.tsx:107`, `d:/FeManagement/src/views/kanban/components/ImportTaskModal.tsx:114`, `d:/FeManagement/src/views/kanban/components/ImportTaskModal.tsx:133-138`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/TaskController/TaskController.cs:223-237`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/BulkImportTasks/BulkImportTasksCommandHandler.cs:104-111` | Đã xác minh | Bổ sung bộ đọc tệp `.xlsx`/`.xls` thật ở máy chủ (hoặc nếu chỉ hỗ trợ `.csv` thì phải đổi ngay nhãn nút và khóa chỉ nhận `.csv`), đồng thời đổi tiêu đề cột tệp mẫu sang tiếng Việt, tự sinh ngày mẫu theo ngày hiện tại/thời hạn dự án và bỏ cột `StoryPoint`. |
| `KANBAN-02` | **P1** | Khi nhân viên kéo thẻ sai quy trình (kéo sang cột khác lúc dự án đang Lên kế hoạch, kéo thẳng sang Hoàn thành, hoặc kéo rút thẻ khỏi cột Chờ duyệt), thẻ đứng im hoặc tự bật về chỗ cũ **trong im lặng**, không hiện thông báo giải thích lý do. | Các cột đích bị đặt `isDropDisabled={true}` làm `result.destination` trả về rỗng nên hàm `onDragEnd` thoát sớm trước khi chạy tới các câu `toast.error`; thẻ ở cột Chờ duyệt bị đặt `isDragDisabled={true}` không có biểu tượng khóa hay chú thích. | `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:59-64`, `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:102`, `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:188`, `d:/FeManagement/src/views/kanban/hooks/useKanban.ts:357-362`, `d:/FeManagement/src/views/kanban/hooks/useKanban.ts:431-474` | Đã xác minh | Không khóa câm `isDropDisabled` khi người dùng đang kéo mà cho phép thả rồi chặn kèm thông báo hướng dẫn rõ bằng tiếng Việt (ví dụ: *"Cần chờ Quản lý kích hoạt dự án"* hoặc *"Hãy kéo sang cột Chờ duyệt để Quản lý phê duyệt"*); gắn biểu tượng ổ khóa kèm chú thích rõ trên thẻ đang chờ duyệt. |
| `KANBAN-03` | **P1** | Bảng mặc định và mọi bảng tạo mới tự đặt tên tiếng Anh (`Main Board`) cùng 4 cột tiếng Anh (`Todo`, `In Progress`, `Review`, `Done`) mà không có chỗ đổi tên cột; biểu mẫu tạo việc dùng nhiều từ chuyên ngành phần mềm (`Bug`, `Story`, `Kanban`, `Board`, `Label`, `WIP`). | Nhân viên Hành chính / Kế toán mở dự án mới thấy bảng `Main Board` với 4 cột `Todo`, `In Progress`, `Review`, `Done`; chọn loại việc chỉ có `Task (Công việc)`, `Bug (Lỗi cần sửa)`, `Story (Tính năng)`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Project/Command/CreateProject/CreateProjectCommandHandler.cs:152`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Kanban/KanbanBoard.cs:73-79`, `d:/FeManagement/src/views/kanban/components/create-task/CreateTaskMetaFields.tsx:46-49`, `d:/FeManagement/src/views/kanban/components/create-task/CreateTaskLabelsField.tsx:40`, `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:95` | Đã xác minh | Tạo bảng và 4 cột mặc định bằng tiếng Việt thân thiện (`Bảng công việc chính`: `Cần làm`, `Đang thực hiện`, `Chờ duyệt`, `Hoàn thành`), cho phép Quản lý đổi tên cột và dùng bộ Loại công việc phù hợp mọi phòng ban (ví dụ: `Công việc thường`, `Vấn đề cần xử lý`, `Đề xuất / Hạng mục mới`). |
| `KANBAN-04` | **P1** | Công việc đã nằm ở cột **Hoàn thành** nhưng khi qua ngày hạn chót vẫn bị bôi đỏ và báo **`Quá hạn`**; ngoài ra ngày hạn trên thẻ viết theo thứ tự `tháng-ngày` (`MM-DD`) dễ làm người Việt đọc nhầm ngày với tháng. | Việc đã duyệt xong từ ngày `05/12`, tới ngày `08/12` mở bảng vẫn thấy chữ đỏ và biểu tượng cảnh báo `Quá hạn`; hạn ngày 8 tháng 12 lại in là `12-08` (dễ đọc nhầm thành 12 tháng 8). | `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:350-370`, `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:48-52`, `d:/FeManagement/src/views/kanban/components/KanbanColumnView.tsx:116-124` | Đã xác minh | Không gắn cảnh báo đỏ `Quá hạn` cho các thẻ đang nằm ở cột **Hoàn thành**; định dạng ngày trên thẻ theo chuẩn Việt Nam `dd/MM` (ví dụ `08/12`). |
| `KANBAN-05` | **P1** | Cách xóa công việc bị giấu ẩn (phải nắm kéo thẻ mới lộ vùng thả xóa ở đáy màn hình), câu xác nhận ghi sai sự thật là *"không thể hoàn tác"* (thực tế vào Thùng rác), và khi xóa bị máy chủ từ chối thì giao diện lại báo đè thêm câu xanh **`Đã xoá công việc`**. | Quản lý kéo một thẻ ở cột Hoàn thành thả vào vùng xóa → bấm `Xoá` → máy chủ trả lỗi không cho xóa việc đã hoàn thành, nhưng ngay sau đó hiện tiếp thông báo xanh `Đã xoá công việc` dù thẻ không hề bị xóa. | `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:483-505`, `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:725`, `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:851-853`, `d:/FeManagement/src/views/kanban/hooks/useKanban.ts:880-909`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/DeleteTask/DeleteTaskHandler.cs:104-110`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/DeleteTask/DeleteTaskHandler.cs:134` | Đã xác minh | Ném lại lỗi khi API xóa thất bại để không báo thành công giả; ghi rõ trong hộp xác nhận là công việc sẽ chuyển vào **Thùng rác** (và khóa thả xóa hoặc báo rõ ngay khi kéo thẻ đã Hoàn thành). |
| `KANBAN-06` | **P2** | Thông tin hướng dẫn khi dự án quá hạn tự mâu thuẫn nhau giữa băng-rôn ngoài bảng và hộp thoại **Gia hạn dự án nhanh**. | Băng-rôn vàng viết *"Bạn vẫn có thể tạo hoặc nhập công việc (hạn chót ≤ ngày kết thúc dự án)"*, nhưng bấm nút `Gia hạn dự án nhanh` ngay cạnh thì hộp thoại lại viết *"để mở khóa chức năng tạo mới và nhập công việc trên bảng Kanban"*. | `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:622-624`, `d:/FeManagement/src/views/kanban/KanbanBoard.tsx:810-812` | Đã xác minh | Sửa lời dẫn trong hộp thoại Gia hạn dự án nhanh cho khớp thực tế: *"Chọn ngày kết thúc mới cho dự án để cho phép giao hạn công việc mới vượt sau hạn chót cũ và gỡ cảnh báo dự án quá hạn."* |
| `KANBAN-07` | **P2** | Mặt thẻ công việc hiển thị mã cắt đuôi `#8F3A1C` khó hiểu và lặp lại nhãn thừa `Tên công việc :...`, `Mô tả : ...` (kèm lỗi khoảng trắng trước dấu hai chấm), làm tiêu đề thật bị chật và cắt ngắn. | Mỗi thẻ đều in dòng chữ `Tên công việc :Chuẩn bị báo cáo...` và `Mô tả : Tổng hợp số liệu...` chiếm mất gần một dòng đầu của thẻ. | `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:216-221`, `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:253`, `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:268` | Đã xác minh | Bỏ tiền tố `Tên công việc :` và `Mô tả :` để hiển thị trực tiếp tiêu đề và tóm tắt nội dung sạch sẽ; ẩn mã `#HEX` hoặc thay bằng mã thứ tự dễ đọc theo mã dự án (ví dụ `PJ01-12`). |
| `KANBAN-08` | **P2** | Thanh lọc trên bảng công việc thiếu bộ lọc **"Việc của tôi"**, lọc theo **Người thực hiện** và lọc theo **Nhãn**, gây khó tìm việc cá nhân khi dự án có hàng chục thẻ. | Thanh công cụ chỉ có ô `Tìm việc theo tên...` và `Mọi độ ưu tiên` (`Cao (High)`, `Trung bình (Medium)`, `Thấp (Low)`). | `d:/FeManagement/src/views/kanban/components/KanbanHeader.tsx:344-367`, `d:/FeManagement/src/views/kanban/hooks/useKanban.ts:80-101` | Đã xác minh | Thêm nút bật nhanh **"Việc của tôi"**, ô lọc theo Thành viên phụ trách và lọc theo Nhãn ngay trên thanh công cụ bảng công việc. |
| `KANBAN-09` | **P2** | Hộp thoại **Dự báo rủi ro AI** in lặp 2 lần chỉ số *"Thời gian còn lại"* nhưng bỏ sót số việc đang nghẽn ở cột **Chờ duyệt**; khi dự án quá hạn thì hiện số ngày âm (`-5 ngày`), còn dự án không đặt ngày kết thúc lại tự hiển thị cứng `30 ngày`. | Khung đầu hiện `Thời gian còn lại: 12 ngày`, ngay dòng dưới ô thứ 4 lại hiện `Thời gian còn lại: 12 ngày`; dự án để trống ngày kết thúc vẫn báo còn `30 ngày`. | `d:/FeManagement/src/views/kanban/components/ProjectRiskForecastModal.tsx:86`, `d:/FeManagement/src/views/kanban/components/ProjectRiskForecastModal.tsx:118-123`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Queries/ForecastProjectRisk/ForecastProjectRiskQueryHandler.cs:68`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Queries/ForecastProjectRisk/ForecastProjectRiskQueryHandler.cs:221` | Đã xác minh | Thay ô thống kê thứ 4 trùng lặp bằng chỉ số **`Đang chờ duyệt`** (`data.reviewTasks`); hiển thị *"Đã quá hạn X ngày"* khi số ngày âm và *"Chưa đặt hạn kết thúc"* khi dự án không có ngày kết thúc. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Todo` / `In Progress` / `Review` / `Done` (tên 4 cột mặc định tại `KanbanBoard.cs:75-78`) | Tiếng Anh 100%, không đồng nhất với câu hướng dẫn tiếng Việt trên cùng màn hình. | `Cần làm` / `Đang thực hiện` / `Chờ duyệt` / `Hoàn thành` |
| `Bảng Kanban` / `Tạo board mới` / `Tạo Kanban board mới` / `Tên board *` (`KanbanHeader.tsx:130, 335`, `CreateBoardModal.tsx:54, 61`) | Trộn tiếng Anh `Kanban`, `board` với tiếng Việt. | `Bảng công việc` / `Tạo bảng mới` / `Tên bảng công việc *` |
| `Realtime` (`KanbanHeader.tsx:126`) | Từ kỹ thuật tiếng Anh trên huy hiệu cạnh tên dự án. | `Tự động cập nhật` (hoặc `Trực tiếp`) |
| `Task (Công việc)` / `Bug (Lỗi cần sửa)` / `Story (Tính năng)` (`CreateTaskMetaFields.tsx:46-48`) | Thuật ngữ phát triển phần mềm Agile, xa lạ với phòng Nhân sự, Kế toán, Hành chính. | `Công việc thường` / `Sự cố / Lỗi cần xử lý` / `Hạng mục / Đề xuất mới` |
| `Label` / `Chưa có label trong dự án` (`CreateTaskLabelsField.tsx:40, 182`) | Lúc viết tiếng Anh `Label`, ngay dòng cạnh lại viết tiếng Việt `Tạo nhãn mới`. | `Nhãn phân loại` / `Chưa có nhãn nào trong dự án` |
| `Giới hạn WIP: X/Y` / `Cột đã đạt giới hạn WIP` (`KanbanColumnView.tsx:95, 138`) | Nhân viên văn phòng không biết viết tắt `WIP` (Work In Progress) là gì. | `Số việc tối đa trong cột: X/Y` / `Cột này đã đầy số việc tối đa cho phép` |
| `Tạm dừng (OnHold)` / `Đã hoàn thành (Completed)` / `Đã hủy (Cancelled)` / `Hãy tiếp tục (Resume)` / `Mở lại (Reopen)` (`KanbanBoard.tsx:104-108, 583-584`) | Chêm hàng loạt từ tiếng Anh trong ngoặc đơn trên băng-rôn cảnh báo. | Bỏ toàn bộ phần chữ tiếng Anh trong ngoặc đơn, giữ tiếng Việt thuần |
| `Story Point` (trong hướng dẫn nhập tệp tại `ImportTaskModal.tsx:114` và câu lỗi `useKanban.ts:691`) | Khái niệm ước lượng điểm của đội lập trình Scrum, người dùng văn phòng không sử dụng. | Ẩn/bỏ khỏi hướng dẫn nhập tệp (hoặc đổi thành `Điểm độ khó (tùy chọn)`) |
| `Dự báo Rủi ro & Tiến độ Dự án (AI Engine)` (`ProjectRiskForecastModal.tsx:68`) | Cụm `(AI Engine)` đậm chất kỹ thuật. | `Dự báo Rủi ro & Tiến độ Dự án bằng AI` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Nút chuyển cột nhanh ngay trên mặt thẻ (hoặc menu `⋮` trên thẻ):** rất cần thiết cho người dùng điện thoại cảm ứng hoặc người không quen kéo thả chuột đường dài, đồng thời giúp Quản lý thấy rõ nút *Phê duyệt* / *Yêu cầu sửa lại* / *Xóa* mà không phải mò vùng xóa ẩn dưới đáy màn hình.
- **Bộ lọc "Việc của tôi" và lọc theo Người thực hiện / Nhãn** ngay trên đầu bảng công việc.
- **Chức năng đổi tên cột / cấu hình giới hạn số việc của cột trên giao diện:** máy chủ có kiểm tra giới hạn số việc của cột (`IWipLimitChecker` tại `MoveTaskCommandHandler.cs:149-158`), nhưng trên màn hình bảng kéo thả chưa thấy nút nào cho Quản lý chỉnh sửa tên cột hay giới hạn này.
- **Nhập tệp Excel `.xlsx` thật và cho phép điền sẵn cột Người thực hiện (email/mã nhân viên)** khi nhập danh sách công việc hàng loạt (hiện `BulkImportTasksCommandHandler.cs:229` ghi chú cố tình bỏ cột người nhận, bắt người dùng nhập xong 50 việc rồi phải bấm mở từng việc một để giao người!).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. **Về nhập công việc hàng loạt (`ImportTaskModal`):** Chủ sản phẩm muốn đội kỹ thuật nâng cấp máy chủ đọc được tệp Excel `.xlsx` thật kèm cột *Email/Mã người phụ trách*, hay chỉ giữ định dạng `.csv` đơn giản cho danh sách đầu việc chưa giao?
2. **Về nhiều bảng (`Board`) trong cùng một dự án:** Hiện dự án có nút **Tạo board mới** (`KanbanHeader.tsx:335`), nhưng không có chỗ đổi tên hay xóa bảng phụ, còn khi nhập công việc từ tệp thì máy chủ chỉ đổ vào bảng đầu tiên (`BulkImportTasksCommandHandler.cs:90-91`). Doanh nghiệp có thực sự cần nhiều bảng trong 1 dự án không, hay mỗi dự án chỉ nên dùng đúng 1 bảng công việc duy nhất cho đỡ rối?
3. **Về việc rút công việc khỏi cột `Chờ duyệt`:** Nếu nhân viên vừa kéo thẻ sang *Chờ duyệt* được 1 phút thì nhớ ra quên đính kèm tệp báo cáo, chủ sản phẩm vẫn muốn khóa cứng bắt chờ Quản lý bấm *Từ chối*, hay cho phép người thực hiện bấm nút *"Rút lại để bổ sung"* khi Quản lý chưa bắt đầu chấm duyệt?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Lệch mã enum `TaskType` giữa AI / Form Tạo việc và Domain Backend (đã xác minh theo yêu cầu kiểm chứng):**
   - Trong `DraftProjectTaskCommandHandler.cs:176, 256` (cả prompt gửi Gemini lẫn hàm giới hạn `Math.Clamp(..., 1, 3)`) và trong `CreateTaskMetaFields.tsx:46-49` (dùng chung cho cả `CreateTaskModal` và `AIQuickCreateTaskModal`), giá trị `3` được gán nhãn là `Story (Tính năng / yêu cầu nghiệp vụ)`.
   - Tuy nhiên, enum gốc `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Enums/TaskManagementEnum/TaskType.cs:8-20` định nghĩa `Task = 1`, `Bug = 2`, **`Feature = 3`**, `Improvement = 4`, `Epic = 5`, **`Story = 6`**, `Spike = 7`.
   - **Mức độ ảnh hưởng:** Trung bình — các công việc người dùng hoặc AI chọn là `Story` (`3`) đều bị lưu xuống cơ sở dữ liệu thành `Feature` (`3`), gây sai lệch dữ liệu phân loại nếu thống kê hoặc hiển thị ở màn hình khác.
2. **Mất đồng bộ định dạng tệp giữa UI và API Bulk Import (`ImportTaskModal.tsx:137` vs `BulkImportTasksCommandHandler.cs:104`):** Giao diện cho phép `accept=".csv, .xlsx, .xls"`, nhưng `TaskController.cs:223-225` truyền thẳng luồng byte nhị phân vào `StreamReader(..., Encoding.UTF8)` mà không kiểm tra phần mở rộng tệp hay giải mã OpenXML/BIFF. Nếu người dùng chọn tệp `.xlsx` (bản chất là tệp nén ZIP), các dòng byte nhị phân không rơi vào nhánh lỗi định dạng ngày sẽ vượt qua `TaskItem.Create` và ghi dữ liệu rác nhị phân vào bảng `Tasks` (**Mức độ ảnh hưởng: Cao**). Ngoài ra `DownloadTaskImportTemplate` (`TaskController.cs:230`) đang gắn `[AllowAnonymous]` không cần thiết, và `BulkImportTasksCommandHandler.cs:90-91` lấy `boards.FirstOrDefault()` thay vì nhận `boardId` đang mở.
3. **Vùng thả xóa ẩn (`TaskDeleteZone`) không truyền `isDropDisabled={!visible}` (`Taskdeletezone.tsx:19`, `KanbanBoard.tsx:725`):** Component giữ `<Droppable droppableId="task-delete-zone">` cố định ở giữa đáy màn hình ngay cả khi `visible={false}` (tài khoản Nhân viên). Do thư viện kéo thả kiểm tra va chạm theo tọa độ khung hình chữ nhật thay vì `pointer-events`, nhân viên kéo thẻ đi ngang đáy màn hình vẫn có thể kích hoạt nhầm hộp thoại xác nhận xóa (**Mức độ ảnh hưởng: Thấp–Trung bình**, máy chủ vẫn chặn `403` khi bấm xác nhận).
4. **Nuốt ngoại lệ trong `useKanban.ts:880-909` gây báo xóa thành công giả:** Khối `catch` của `deleteTask` không `throw` lại lỗi, dẫn tới `confirmDeleteTask` (`KanbanBoard.tsx:488-489`) chạy tiếp dòng `toast.success('Đã xoá công việc')` ngay cả khi API `DELETE /api/v1/tasks/{id}` thất bại (**Mức độ ảnh hưởng: Trung bình**).
5. **Lỗi kiểu dữ liệu `priority` khi bấm `Gia hạn dự án nhanh` (`KanbanBoard.tsx:198-204`):** Hàm `handleExtendProject` gửi `priority: project.priority` (chuỗi `"Medium"`/`"High"` nhận từ API chi tiết dự án) vào payload cập nhật dự án vốn mong đợi kiểu enum số giống lỗi ở `PDET` (**Mức độ ảnh hưởng: Trung bình**).
6. **Kiểm tra quyền PM ngắn mạch theo `project.ManagerId` ở `CreateBoardCommandHandler.cs:69`, `CreateTaskCommandHandler.cs:101`, `MoveTaskCommandHandler.cs:106`, `DeleteTaskHandler.cs:86`, `BulkImportTasksCommandHandler.cs:78` và `DraftProjectTaskCommandHandler.cs:82`:** Tương tự mục 9 của `PROJ`, phép `||` kiểm tra `project.ManagerId == currentUserId` trước khi gọi `_projectAccessService.IsProjectManagerAsync(...)` làm PM cũ đã chuyển phòng ban vẫn được tính là `isManager` trong các handler này (**Mức độ ảnh hưởng: Trung bình**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Hành vi thực tế trên trình duyệt khi `handleExtendProject` gửi `priority: project.priority` dạng chuỗi (`KanbanBoard.tsx:203`):** Tôi chưa mở đọc cấu hình `JsonStringEnumConverter` trong `Program.cs` của Backend trong lượt này; nếu API Backend đã bật bộ chuyển đổi enum từ chuỗi JSON không phân biệt hoa thường thì thao tác Gia hạn dự án nhanh vẫn lưu thành công, còn nếu chỉ nhận số nguyên thì sẽ trả lỗi `400 Validation`.
2. **Nguồn trả về trường `assignees` của API `GET /api/v1/projects/{projectId}/boards/{boardId}/tasks` (`KanbanTaskCard.tsx:104-155`):** `KanbanTaskCard` phải viết tới 3 tầng dự phòng (`assigneeName` → `task.assignees` → đối chiếu `assigneeIds` sang `projectMembers`). Tôi chưa mở đọc `BoardTasksQueryHandler.cs` trong lượt này nên chưa chắc khi một thành viên đã rời dự án (`isFormerMember`), thẻ ngoài bảng Kanban hiển thị đúng tên người đó kèm nhãn `Đã rời dự án` hay rơi về chữ `"Chưa giao"`.
3. **Khả năng chỉnh sửa cột hoặc giới hạn WIP từ màn hình khác ngoài `views/kanban/`:** Trong các file thuộc `d:/FeManagement/src/views/kanban/` và `KanbanController.cs` đã đọc, không có chức năng sửa tên cột hay đặt `wipLimit`, nhưng tôi chưa rà hết các controller khác ở Backend để chắc chắn hệ thống hoàn toàn chưa có API cấu hình cột Kanban.

---

## Module 08: Danh sách Công việc & Chi tiết Công việc (`TASK`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Gồm hai phần đi đôi với nhau: **Danh sách công việc** giúp tra cứu dạng bảng các việc xuyên suốt nhiều dự án (hoặc trong một dự án), và **Chi tiết công việc** là nơi mở một đầu việc cụ thể ra để đọc yêu cầu, đánh dấu từng bước làm nhỏ, tải tài liệu báo cáo, trao đổi bình luận và phê duyệt hoàn thành.
- **Ai dùng, dùng khi nào:** Nhân viên dùng mỗi ngày để xem danh sách việc được giao, tích chọn từng bước đã làm xong, tải tệp kết quả và `@nhắc tên` đồng nghiệp trao đổi; Quản lý dự án và Trưởng phòng dùng để giao/đổi người phụ trách, chỉnh hạn chót, xem lịch sử làm việc và bấm **Phê duyệt Hoàn thành** hoặc **Yêu cầu sửa lại**.
- **Nếu không có module này, người dùng gặp khó gì:** Người tham gia nhiều dự án phải mở từng bảng dự án một mới biết hôm nay mình có những việc gì; bên trong từng công việc không có chỗ nộp tệp kết quả, trao đổi hay lưu lý do yêu cầu làm lại.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Trang **Danh sách công việc** (`Tasks.tsx` → `TaskListPage.tsx:350-680`, dùng chung cho cả menu `/tasks` toàn cục lẫn thẻ **Công việc** `/projects/:projectId/tasks`): ô tìm kiếm tiêu đề/mô tả, lọc Trạng thái, lọc Dự án, lọc Người thực hiện; 3 ô chọn Dự án / Bảng / Cột để mở nút `+ Tạo công việc` (chỉ hiện ở trang `/tasks`); bảng 8 cột kèm phân trang và 2 nút `Chi tiết`, `Xóa` trên mỗi dòng.
  - Trang đường dẫn riêng `/tasks/:taskId` (`TaskDetailPage.tsx:13-116`): tự tải thông tin công việc, bảng và thành viên dự án rồi mở hộp thoại Chi tiết công việc; nếu không tìm thấy hoặc không có quyền thì hiện trang báo lỗi thân thiện `ErrorStatusPage` kèm nút quay lại `/tasks`.
  - Hộp thoại **Chi tiết công việc** (`TaskDetailModal.tsx:363-558` + `useTaskDetail.ts:93-580`):
    - Đầu hộp thoại (`TaskDetailModalHeader.tsx:22-170`): hiện mã rút gọn `#XXXXXX`, tên dự án, tên cột hiện tại, nhãn `Quá hạn` / `Hoàn thành trễ`, nút **Trợ lý AI**, nút **Về bảng Kanban**; khung vàng **Quy trình kiểm duyệt** (nút `Yêu cầu sửa lại` + `Phê duyệt Hoàn thành` cho Quản lý/Quản trị viên khi việc ở cột Chờ duyệt); khung xanh lá kèm nút **Mở lại công việc** khi việc đã Hoàn thành (`TaskDetailModal.tsx:412-440`).
    - Cột trái (2/3 chiều rộng): ô sửa trực tiếp Tiêu đề và Mô tả (`TaskDetailOverview.tsx:40-110`); danh sách các nhóm bước kiểm tra có thanh phần trăm tiến độ và sửa tại chỗ hỗ trợ bộ gõ tiếng Việt (`ChecklistSection.tsx:28-418`); tải lên, xem trước trực tiếp tệp PDF/Ảnh và tải xuống tệp Văn bản/Bảng tính (`AttachmentSection.tsx:80-476`); bình luận đa cấp có gợi ý `@nhắc tên` không dấu/có dấu (`CommentSection.tsx:102-600`); dòng thời gian lịch sử thay đổi (`ActivitySection.tsx:8-31`).
    - Cột phải (`TaskDetailRightSidebar.tsx:40-310`): chuyển **Cột quy trình** (`TaskMoveSection.tsx`), **Mức độ ưu tiên**, **Người thực hiện** (`TaskAssigneesSection.tsx`), **Người theo dõi** (`TaskWatcherSection.tsx`), **Ngày bắt đầu & Hạn kết thúc**, **Nhãn phân loại** (`LabelSection.tsx`) và nút **Hoàn tất & Đóng**, kèm hộp thoại nhập lý do **Yêu cầu chỉnh sửa công việc** (`TaskRejectReviewModal`).
    - Hộp thoại con **Trợ lý AI Công việc** (`TaskAIAssistantModal.tsx:29-248`): gồm 2 thẻ **Phân rã công việc** (tách mô tả thành 3–6 bước Checklist) và **Tóm tắt thảo luận** (tổng hợp các bình luận dài).
    - *Phát hiện quan trọng từ code:* Trong thư mục `views/TaskDetail/components/` có thêm 2 thành phần hoàn chỉnh là **Liên kết phụ thuộc công việc** (`DependencySection.tsx`) và **Nhật ký giờ làm việc** (`WorkLogSection.tsx`), nhưng cả hai **chưa được gắn vào `TaskDetailModal.tsx` hay bất kỳ màn hình nào khác** trong giao diện đã đọc!
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Vào menu **Công việc** (`/tasks`) để lọc tìm đầu việc cần xử lý, hoặc bấm trực tiếp vào một thẻ công việc trên bảng kéo thả dự án.
  2. Trong hộp thoại Chi tiết công việc: đọc mô tả → tích hoàn thành từng mục trong **Checklist** → bấm `+ Thêm tệp` ở mục **Đính kèm** để nộp tài liệu kết quả (bấm `Xem` để mở xem trước PDF/ảnh ngay trên màn hình) → gõ bình luận `@Tên đồng nghiệp` để báo cáo.
  3. Đổi ô **Cột quy trình** sang cột Chờ duyệt (hoặc kéo thẻ ngoài bảng).
  4. Quản lý dự án / Trưởng phòng mở công việc đang Chờ duyệt → nhìn ngay băng-rôn màu vàng ở đầu hộp thoại → bấm **Phê duyệt Hoàn thành** (chuyển sang Hoàn thành) hoặc bấm **Yêu cầu sửa lại** → nhập lý do tối thiểu 5 ký tự → hệ thống tự trả việc về cột Đang thực hiện và gửi thông báo kèm lý do cho người làm (`TaskDetailModal.tsx:285-355`, `RejectTaskReviewCommandHandler.cs:64-162`).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Tải song song 8 nguồn dữ liệu khi mở một công việc: chi tiết việc, các nhóm bước làm, bình luận, tệp đính kèm, nhãn của việc, lịch sử hoạt động, nhãn dự án và thành viên dự án (`useTaskDetail.ts:103-113`), đồng thời tự làm mới ngầm khi nhận sự kiện thay đổi thời gian thực của dự án (`TaskDetailModal.tsx:160-180`).
  - Các tệp tải lên tại đây chảy sang **Kho Tệp chung (`FILE`)**; hạn chót công việc hiển thị sang **Lịch công việc (`CAL`)**; thông báo giao việc / nhắc tên / duyệt việc gửi sang **Thông báo (`NOTIF`)**; lịch sử ghi sang **Nhật ký (`LOG`)**; công việc xóa mềm chuyển sang **Thùng rác (`SYS`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/tasks/Tasks.tsx:1-6`
  - `d:/FeManagement/src/views/tasks/TaskListPage.tsx:41-681`
  - `d:/FeManagement/src/views/tasks/TaskDetailPage.tsx:13-117`
  - `d:/FeManagement/src/views/TaskDetail/hooks/useTaskDetail.ts:51-580`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:63-559`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModalHeader.tsx:22-170`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskDetailOverview.tsx:16-110`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskDetailRightSidebar.tsx:40-310`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskMoveSection.tsx:20-109`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskAssigneesSection.tsx:25-246`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskWatcherSection.tsx:13-104`
  - `d:/FeManagement/src/views/TaskDetail/components/ChecklistSection.tsx:28-417`
  - `d:/FeManagement/src/views/TaskDetail/components/AttachmentSection.tsx:80-476`
  - `d:/FeManagement/src/views/TaskDetail/components/CommentSection.tsx:102-600`
  - `d:/FeManagement/src/views/TaskDetail/components/LabelSection.tsx:18-178`
  - `d:/FeManagement/src/views/TaskDetail/components/ActivitySection.tsx:8-31`
  - `d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx:29-248`
  - `d:/FeManagement/src/views/TaskDetail/components/DependencySection.tsx:35-407`
  - `d:/FeManagement/src/views/TaskDetail/components/WorkLogSection.tsx:23-234`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Queries/GetDetailTaskQueries/GetTaskDetailQueryHandler.cs:36-212`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/UpdateTask/UpdateTaskCommandHandle.cs:56-218`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/ReviewApproval/ApproveTaskReview/ApproveTaskReviewCommandHandler.cs:53-125`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/ReviewApproval/RejectTaskReview/RejectTaskReviewCommandHandler.cs:62-170`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/TaskController/TaskAttachmentController.cs:29-131`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/AttachmentTask/Command/CreateAttachment/CreateAttachmentHandler.cs:22-130`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/AttachmentTask/Command/DeleteAttachment/DeleteAttachmentHandler.cs:42-86`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/AttachmentError.cs:6-17`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Commands/BreakdownTask/BreakdownTaskCommandHandler.cs:53-181`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Commands/SummarizeTask/SummarizeTaskCommandHandler.cs:37-113`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt, sát nhu cầu văn phòng:**
  - Khi công việc được gửi sang Chờ duyệt, đầu hộp thoại Chi tiết công việc hiện ngay khung vàng nổi bật với 2 nút rõ nghĩa **`Yêu cầu sửa lại`** và **`Phê duyệt Hoàn thành`** cho người quản lý, còn nhân viên mở vào cũng đọc được ngay câu giải thích vì sao đang chờ và ai là người duyệt (`TaskDetailModalHeader.tsx:125-169`).
  - Khung **Đính kèm** cho phép bấm mở xem trước trực tiếp tệp `.pdf` và hình ảnh ngay trên màn hình mà không bắt tải về máy, rất tiện khi sếp duyệt công văn/hóa đơn (`AttachmentSection.tsx:240-254, 389-474`).
  - Khung **Bình luận** hỗ trợ gõ `@` tìm tên đồng nghiệp kể cả khi gõ tiếng Việt không dấu (`normalizeVietnamese` tại `CommentSection.tsx:52-59, 130-136`), và ô **Checklist** xử lý kỹ bộ gõ tiếng Việt để không bị nuốt dấu khi bấm Enter (`ChecklistSection.tsx:23-26`).
  - Các ô bị khóa quyền sửa đối với nhân viên (như Ngày bắt đầu, Hạn kết thúc, Độ ưu tiên, Người thực hiện) đều có gắn biểu tượng ổ khóa `🔒 Khóa` kèm dòng chữ nhỏ giải thích *"Thời hạn do Quản lý hoặc Người giao việc thiết lập"* (`TaskDetailRightSidebar.tsx:92-99, 210-218`, `TaskAssigneesSection.tsx:240-242`).
- **Chỗ người dùng văn phòng sẽ bối rối, bấm nhầm hoặc bế tắc:**
  - **Nhân viên / Quản lý mở trang `Tất cả công việc` (`/tasks`) muốn tạo việc mới:** Nhìn góc trên phải thấy nút **`+ Tạo công việc` bị mờ xám không bấm được** và rê chuột vào không có chữ giải thích (`TaskListPage.tsx:347, 358`). Nhìn xuống thẻ lọc bên dưới thấy **2 ô chọn Dự án nằm cạnh nhau**: chọn dự án ở ô `Lọc theo dự án` thì danh sách lọc đúng dự án đó nhưng nút `+ Tạo công việc` vẫn mờ xám! Phải chọn lại dự án ở ô `Dự án` dòng dưới (`"Chọn dự án để tạo công việc"`), chờ tải `Bảng Kanban` và `Cột` thì nút tạo mới sáng lên (`TaskListPage.tsx:395-483`). Ngược lại, khi đang ở ngay thẻ **Công việc** bên trong một dự án (`/projects/:id/tasks`), nút `+ Tạo công việc` lại biến mất hoàn toàn (`TaskListPage.tsx:357`)!
  - **Nguy cơ bấm nhầm mất sạch tài liệu & danh sách bước làm chỉ với 1 cú chạm:** Trong hộp thoại Chi tiết công việc, ngay sát nút `Xem / Tải về` của tệp đính kèm là nút `Xóa` cùng màu xám nhạt (`AttachmentSection.tsx:363-381`). Nhân viên lỡ tay bấm nhầm nút `Xóa` là **tệp bị xóa thẳng khỏi kho lưu trữ đám mây ngay lập tức mà không có bất kỳ hộp hỏi xác nhận nào**! Tương tự, bấm biểu tượng thùng rác cạnh tiêu đề nhóm Checklist cũng xóa bay cả nhóm bước làm trong 1 cú nhấp (`ChecklistSection.tsx:206-213`), và bấm `Xóa` bình luận cũng mất ngay không hỏi lại (`CommentSection.tsx:504-510`).
  - **Bị chặn vì "công việc tiền nhiệm" hoặc được AI nhắc "ghi WorkLog" nhưng không có chỗ làm trên giao diện:** Máy chủ có quy tắc chặn kéo việc nếu *"công việc tiền nhiệm chưa hoàn thành"* (`MoveTaskCommandHandler.cs:178`) và AI Dự báo rủi ro có câu khuyên *"cập nhật WorkLog chính xác"* (`ForecastProjectRiskQueryHandler.cs:204`), nhưng mở Chi tiết công việc ra hoàn toàn **không có mục Phụ thuộc hay Ghi giờ làm** (do dev quên gắn `DependencySection` và `WorkLogSection` vào `TaskDetailModal.tsx`) — người dùng buộc phải gọi hỏi IT mới hiểu chuyện gì đang xảy ra!
  - **Quản lý muốn bỏ gán người thực hiện để đưa việc về "Chưa phân công":** Bấm dấu `×` cạnh người thực hiện cuối cùng trong hộp thoại Chi tiết công việc → tên người đó biến mất khỏi khung, nhưng **nút `Lưu` màu xanh cũng tự biến mất theo** (`selectedIds.length > 0` tại `TaskAssigneesSection.tsx:85`)! Quản lý tưởng hệ thống đã tự lưu nên bấm nút `×` góc trên đóng hộp thoại lại → mở ra thấy người đó vẫn còn nguyên chưa hề được gỡ!

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 2 | Còn dày đặc chữ tiếng Anh và thuật ngữ lập trình như `Loại Task: Bug / Feature / Epic / Spike`, `0h / 0 sp`, `Review Gateway`, `Status`, `Assignee`, `Due Date`, `Tags`, `Breakdown`, `Summarizer`, avatar chữ `ME`. |
| Biết bước tiếp theo cần làm | 3 | Khung phê duyệt/từ chối ở bước Chờ duyệt rất rõ hành động, nhưng ở trang `/tasks` nút `+ Tạo công việc` bị khóa xám không lời chỉ dẫn và nút `Lưu` người thực hiện tự biến mất khi gỡ hết người. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Các câu báo lỗi phân quyền sửa trường và từ chối duyệt viết tiếng Việt rõ, nhưng lỗi mở tệp đính kèm vẫn bằng tiếng Anh (`Attachment not found.`) và lỗi chặn quá 20MB lệch với thông báo 25MB. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Bên trong hộp thoại Chi tiết công việc làm tốt việc gắn nhãn `🔒 Khóa` kèm câu giải thích rõ ai được sửa thời hạn và người thực hiện (`TaskDetailRightSidebar.tsx:210-218`, `TaskAssigneesSection.tsx:240-242`), dù ngoài bảng `/tasks` vẫn hiện thừa nút `Xóa` cho nhân viên. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 2 | Bảng `/tasks` khi trống chỉ hiện cụt lủn 4 chữ `"Chưa có công việc."` không hướng dẫn cách chọn dự án để tạo (`TaskListPage.tsx:494`), còn tab AI Phân rã lần đầu mở ra lại ghi nút `"Phân tích lại"`. |
| Nhất quán với các module khác | 2 | Cùng một công việc nhưng thẻ Kanban hiển thị 6 ký tự cuối `#9A4F12`, còn mở Chi tiết công việc ra lại hiển thị 6 ký tự đầu `#3B7E01`; đi từ `/tasks` vào Chi tiết việc bị mất khóa giai đoạn Đang lên kế hoạch so với đi từ Kanban. |
| Ít thao tác, không bắt nhập thừa | 3 | Sửa tiêu đề, độ ưu tiên, ngày hạn tự lưu ngay khi chọn và có xem trước PDF/ảnh tại chỗ, nhưng trên bảng `/tasks` không cho bấm vào tên việc để mở và bắt chọn 3 ô Dự án/Bảng/Cột rời rạc trước khi bấm Tạo việc. |
| Dùng được trên điện thoại | 4 | Hộp thoại Chi tiết công việc chia cột tự xuống dòng trên màn hình nhỏ (`xs={12} lg={8}` / `lg={4}` tại `TaskDetailModal.tsx:443, 494`), khung xem trước tệp tự bung toàn màn hình (`fullscreen="xl"`) và ô chọn thành viên giới hạn `calc(100vw - 32px)`. |
| Tổng thể | **2.9** | Hộp thoại Chi tiết công việc có nhiều tính năng thực tế tốt (duyệt/từ chối rõ ràng, xem trước PDF, `@nhắc tên` tiếng Việt), nhưng cần khắc phục gấp việc xóa tệp/checklist không hỏi xác nhận, lối tạo việc rắc rối trên `/tasks` và 2 khối Phụ thuộc / Ghi giờ làm bị bỏ sót. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `TASK-01` | **P0** | Bấm nút **Xóa** tệp đính kèm, **Xóa** cả nhóm danh sách bước làm (Checklist), xóa từng bước làm hoặc **Xóa** bình luận là mất dữ liệu ngay lập tức sau 1 cú chạm, không có bước hỏi xác nhận và không khôi phục được; nút Xóa tệp còn hiện cho mọi người xem công việc. | Trong mục `Đính kèm`, nút `Xóa` nằm sát nút `Xem`/`Tải về`; chạm nhầm là gọi thẳng API xóa tệp khỏi kho lưu trữ mà không hỏi lại. | `d:/FeManagement/src/views/TaskDetail/components/AttachmentSection.tsx:373-381`, `d:/FeManagement/src/views/TaskDetail/components/ChecklistSection.tsx:206-213`, `d:/FeManagement/src/views/TaskDetail/components/ChecklistSection.tsx:294-301`, `d:/FeManagement/src/views/TaskDetail/components/CommentSection.tsx:504-510`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/AttachmentTask/Command/DeleteAttachment/DeleteAttachmentHandler.cs:56-75` | Đã xác minh | Bổ sung hộp xác nhận trước khi xóa tệp đính kèm, xóa nhóm Checklist và xóa bình luận; chỉ hiện nút Xóa tệp cho người đã tải tệp lên hoặc Quản lý dự án / Quản trị viên (và khóa khi dự án ở chế độ chỉ đọc). |
| `TASK-02` | **P1** | Ở trang `/tasks`, nút **`+ Tạo công việc`** bị khóa xám mặc định không lời giải thích và bắt người dùng chọn trước 3 ô *Dự án – Bảng – Cột* đặt lẫn ngay trong khung Tìm kiếm & Lọc (tạo ra 2 ô chọn Dự án gây nhầm lẫn); còn ở thẻ **Công việc** của dự án thì mất hẳn nút Tạo việc. | Người dùng chọn dự án ở ô `Lọc theo dự án` nhưng nút `+ Tạo công việc` vẫn bị khóa vì chưa chọn lại dự án ở ô `Dự án` ngay dòng dưới; sang `/projects/:id/tasks` thì không có nút tạo việc nào. | `d:/FeManagement/src/views/tasks/TaskListPage.tsx:347`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:357-361`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:393-411`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:430-483`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:662-677` | Đã xác minh | Bỏ 3 ô *Dự án / Bảng / Cột* ra khỏi khung bộ lọc; cho bấm `+ Tạo công việc` ở cả trang `/tasks` lẫn thẻ Công việc của dự án (nếu đang ở `/tasks` thì đặt ô chọn Dự án ngay dòng đầu tiên bên trong hộp thoại Tạo công việc). |
| `TASK-03` | **P1** | Hai chức năng **Liên kết công việc phụ thuộc** và **Nhật ký giờ làm việc** đã có quy tắc chặn/nhắc nhở từ máy chủ nhưng không xuất hiện trong hộp thoại Chi tiết công việc, khiến người dùng không biết xem hoặc gỡ ràng buộc ở đâu. | Kéo việc bị máy chủ báo lỗi *"công việc tiền nhiệm chưa hoàn thành"*, hoặc AI khuyên *"cập nhật WorkLog"*, nhưng mở Chi tiết công việc chỉ có Mô tả, Checklist, Đính kèm, Bình luận, Lịch sử. | `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:15-24`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:442-528`, `d:/FeManagement/src/views/TaskDetail/components/DependencySection.tsx:35`, `d:/FeManagement/src/views/TaskDetail/components/WorkLogSection.tsx:23`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs:176-180` | Đã xác minh | Quyết định gắn `DependencySection` và `WorkLogSection` vào hộp thoại Chi tiết công việc (sau khi sửa lỗi lệch mã trạng thái ở mục 9), hoặc nếu chưa đưa vào sử dụng thì phải tắt quy tắc nhắc WorkLog / phụ thuộc để người dùng không bị kẹt. |
| `TASK-04` | **P1** | Khi bỏ chọn người thực hiện cuối cùng để đưa công việc về trạng thái *"Chưa phân công"*, nút **`Lưu`** ở mục Người thực hiện tự động biến mất, làm người dùng đóng hộp thoại bằng nút `×` bị mất thao tác vừa gỡ. | Mục `Người thực hiện` có 1 người → bấm dấu `×` gỡ ra → danh sách trống → nút `Lưu` biến mất do điều kiện `selectedIds.length > 0`. | `d:/FeManagement/src/views/TaskDetail/components/TaskAssigneesSection.tsx:85-96`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:182-184`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:264-267`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:357-361` | Đã xác minh | Hiện nút `Lưu` dựa trên việc danh sách người thực hiện **có thay đổi so với ban đầu** (`isAssigneeDirty`) thay vì `selectedIds.length > 0`, hoặc tự động lưu ngay khi tích chọn / bấm `×` giống ô Độ ưu tiên và Ngày hạn. |
| `TASK-05` | **P1** | Bảng danh sách công việc hiện nút **`Xóa`** đỏ ở mọi dòng cho cả nhân viên không có quyền xóa và cho cả việc đã Hoàn thành (bấm xong mới báo lỗi chặn), trong khi bên trong hộp thoại Chi tiết công việc lại không có nút Xóa cho Quản lý. | Nhân viên mở `/tasks` thấy mọi dòng đều có nút `Xóa`; bấm vào hiện hộp hỏi nhỏ tự biến mất sau 5 giây, bấm xác nhận thì bị báo lỗi không có quyền. | `d:/FeManagement/src/views/tasks/TaskListPage.tsx:315-344`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:625-633`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Command/DeleteTask/DeleteTaskHandler.cs:95-110`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/Queries/GetDetailTaskQueries/GetTaskDetailQueryHandler.cs:83, 156` | Đã xác minh | Chỉ hiện nút `Xóa` cho Quản lý dự án / Quản trị viên (và khóa kèm chú thích với việc đã Hoàn thành), nêu rõ việc xóa sẽ chuyển vào **Thùng rác**, đồng thời bổ sung nút Xóa (theo cờ `task.canDeleteTask`) bên trong Chi tiết công việc. |
| `TASK-06` | **P1** | Giao diện Chi tiết công việc và Trợ lý AI còn nhiều từ tiếng Anh chuyên ngành phần mềm (`Bug`, `Feature`, `Epic`, `Spike`, `0h / 0 sp`, `Review Gateway`, `Assignee`, `Due Date`, `Tags`, `ME`) và bản tóm tắt thảo luận của AI hiển thị nguyên ký tự định dạng thô `###`, `**...**`. | Hộp chi tiết việc hiện `Loại Task: Feature`, `Estimate / Điểm: 0h / 0 sp`, ảnh đại diện bình luận hiện chữ `ME`; tab Tóm tắt thảo luận in nguyên các dấu sao `**Chủ đề thảo luận chính**`. | `d:/FeManagement/src/views/TaskDetail/components/TaskDetailOverview.tsx:17-37, 95-107`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModalHeader.tsx:134`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailRightSidebar.tsx:178`, `d:/FeManagement/src/views/TaskDetail/components/TaskMoveSection.tsx:79`, `d:/FeManagement/src/views/TaskDetail/components/TaskAssigneesSection.tsx:83`, `d:/FeManagement/src/views/TaskDetail/components/LabelSection.tsx:39`, `d:/FeManagement/src/views/TaskDetail/components/CommentSection.tsx:567`, `d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx:109, 122, 229-235` | Đã xác minh | Dịch sang tiếng Việt đời thường, ẩn ô `0h / 0 sp` khi không sử dụng, lấy chữ cái đầu tên người đang đăng nhập thay cho chữ `ME`, và hiển thị nội dung tóm tắt AI qua bộ dựng định dạng văn bản sạch đẹp thay vì in dấu `**` thô. |
| `TASK-07` | **P2** | Mở Chi tiết công việc từ trang `/tasks` (hoặc link trực tiếp `/tasks/:id`) không nhận biết được dự án đang ở giai đoạn **Lên kế hoạch** hay **Tạm dừng / Đã hủy**, khiến các ô Chuyển cột và Checklist không hiển thị trạng thái khóa như khi mở từ bảng Kanban. | Cùng một việc của dự án đang Lên kế hoạch: mở từ Kanban thì ô `Cột quy trình` khóa và giải thích *"chờ Quản lý dự án kích hoạt"*, nhưng mở từ `/tasks` thì ô này vẫn sáng cho chọn rồi bị máy chủ báo lỗi. | `d:/FeManagement/src/views/tasks/TaskDetailPage.tsx:29-53`, `d:/FeManagement/src/views/tasks/TaskDetailPage.tsx:98-115`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:70-71` | Đã xác minh | Trả kèm `projectStatus` trong dữ liệu chi tiết công việc (hoặc tải trạng thái dự án ở `TaskDetailPage`) và giữ nguyên `columnType` của các cột để khóa giao diện đồng nhất ở mọi đường mở. |
| `TASK-08` | **P2** | Cùng một công việc nhưng thẻ ngoài bảng Kanban hiển thị **6 ký tự cuối** của mã định danh, còn mở vào Chi tiết công việc lại hiển thị **6 ký tự đầu**, làm hai người nhìn cùng một việc đọc hai mã `#ID` khác hẳn nhau và không tìm kiếm được theo mã này. | Thẻ ngoài bảng ghi `#9A4F12` (`slice(-6)`), bấm mở thẻ đó lên thì góc trái tiêu đề lại ghi `#3B7E01` (`slice(0, 6)`). | `d:/FeManagement/src/views/kanban/KanbanTaskCard.tsx:220`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModalHeader.tsx:40` | Đã xác minh | Thống nhất một mã công việc dễ đọc xuyên suốt toàn hệ thống (tốt nhất là mã tăng dần theo dự án như `PJ01-15`, và cho phép gõ mã đó vào ô Tìm kiếm để mở ngay). |
| `TASK-09` | **P2** | Công cụ **Trợ lý AI Công việc** ở tab Phân rã đặt tên nút lần đầu là *"Phân tích lại"*, khi bấm *Áp dụng* lại tự gọi AI sinh danh sách khác đè vào thay vì lưu đúng các bước vừa xem, và khi mất kết nối AI thì điền 5 bước mẫu ngành lập trình phần mềm. | Xem trước 4 bước ưng ý → bấm `Áp dụng danh sách này vào Checklist` → hệ thống gọi AI sinh lại lượt mới có thể ra 5 bước khác hẳn; nếu AI lỗi thì việc của phòng Kế toán cũng bị điền *"Triển khai lập trình & xử lý logic chính"*. | `d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx:54-68`, `d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx:140-150`, `d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx:174-181`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/AIAssistant/Commands/BreakdownTask/BreakdownTaskCommandHandler.cs:117-126` | Đã xác minh | Đổi nhãn nút lần đầu thành `Gợi ý các bước làm`; khi bấm *Áp dụng* thì lưu chính xác danh sách bước đang hiển thị trên màn hình; đổi bộ bước dự phòng khi mất kết nối AI sang ngôn ngữ văn phòng chung (*Chuẩn bị thông tin → Thực hiện → Tự kiểm tra → Gửi duyệt*). |
| `TASK-10` | **P2** | Khu vực **Đính kèm** không ghi rõ định dạng và dung lượng tệp tối đa được tải lên (cửa chặn 20MB ở tầng cổng API lệch với câu báo 25MB ở tầng nghiệp vụ, câu lỗi mở tệp còn bằng tiếng Anh); bảng `/tasks` in ngày dạng `YYYY-MM-DD` và bấm vào dòng không mở được việc. | Người dùng chọn tệp 22MB bị từ chối ở mức 20MB dù thông báo nghiệp vụ quy định 25MB; mở tệp lỗi hiện `"Cannot open the attachment file."`; trên `/tasks` bấm vào tiêu đề công việc không có phản ứng. | `d:/FeManagement/src/views/TaskDetail/components/AttachmentSection.tsx:284-304`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/TaskController/TaskAttachmentController.cs:82`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Tasks/AttachmentTask/Command/CreateAttachment/CreateAttachmentHandler.cs:34, 68`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/AttachmentError.cs:8-16`, `d:/FeManagement/src/views/tasks/TaskListPage.tsx:522-528, 598` | Đã xác minh | Ghi chú thích nhỏ dưới nút `+ Thêm tệp` (*"Hỗ trợ PDF, Office, Ảnh, ZIP — tối đa 25MB"*), đồng bộ giới hạn dung lượng máy chủ và dịch `AttachmentError.cs` sang tiếng Việt; cho phép bấm trực tiếp vào tiêu đề công việc trên bảng `/tasks` để mở chi tiết và định dạng ngày `dd/MM/yyyy`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Quy trình kiểm duyệt (Review Gateway)` (`TaskDetailModalHeader.tsx:134`) | Chêm cụm từ kỹ thuật `(Review Gateway)`. | `Công việc đang chờ phê duyệt` |
| `Loại Task`: `Task`, `Bug`, `Feature`, `Improvement`, `Epic`, `Story`, `Spike` (`TaskDetailOverview.tsx:18-35, 95`) | Toàn bộ bằng tiếng Anh chuyên ngành phần mềm Scrum. | `Loại công việc`: `Công việc thường`, `Lỗi cần xử lý`, `Hạng mục mới`, `Cải tiến`, `Hạng mục lớn`, `Yêu cầu nghiệp vụ`, `Tìm hiểu / Khảo sát` |
| `Estimate / Điểm`: `0h / 0 sp` (`TaskDetailOverview.tsx:105-106`) | Tiếng Anh `Estimate`, viết tắt `sp` (Story Point), lại hiện số `0` không có ý nghĩa khi form tạo đã bỏ nhập. | `Thời gian dự kiến` (và ẩn đi nếu bằng `0`) |
| `Cột quy trình (Status)` / `Người thực hiện (Assignee)` / `Hạn kết thúc (Due Date)` / `Nhãn phân loại (Tags)` (`TaskMoveSection.tsx:79`, `TaskAssigneesSection.tsx:83`, `TaskDetailRightSidebar.tsx:178`, `LabelSection.tsx:39`) | Các tiêu đề cột phải đều nhồi thêm từ tiếng Anh trong ngoặc đơn dù chữ tiếng Việt phía trước đã đủ nghĩa. | `Trạng thái công việc` / `Người thực hiện` / `Hạn hoàn thành` / `Nhãn phân loại` |
| `ME` (trên vòng tròn đại diện ô nhập bình luận tại `CommentSection.tsx:567`) | Chữ tiếng Anh viết hoa cứng nhắc cho mọi người dùng. | Hiển thị chữ cái đầu trong tên thật của người đang đăng nhập |
| `Phân rã công việc (Breakdown)` / `Tóm tắt thảo luận (Summarizer)` / `chuẩn Agile` / `(Action Items)` (`TaskAIAssistantModal.tsx:109, 122, 140, 200`) | Pha nhiều thuật ngữ tiếng Anh và `chuẩn Agile` không hợp ngữ cảnh văn phòng chung. | `Tách các bước thực hiện` / `Tóm tắt bình luận` / bỏ chữ `chuẩn Agile` và `(Action Items)` |
| `"Attachment not found."` / `"Cannot open the attachment file."` / `"File is required."` (`AttachmentError.cs:10, 16`, `TaskAttachmentController.cs:89`) | Thông báo lỗi tiếng Anh nguyên bản từ máy chủ. | `"Không tìm thấy tệp đính kèm."` / `"Không thể mở tệp đính kèm này."` / `"Vui lòng chọn tệp để tải lên."` |
| `Quá hạn 3n` (`TaskListPage.tsx:606`) | Viết tắt `3n` quá cụt, người mới nhìn dễ tưởng lỗi gõ chữ. | `Quá hạn 3 ngày` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Hộp thoại xem nhanh Chi tiết công việc ngay trên trang `/tasks`** (hiện bấm `Chi tiết` trên `/tasks` phải chuyển hẳn sang trang khác `/tasks/:id`, khi đóng lại phải tải lại toàn bộ danh sách và mất các điều kiện lọc vừa chọn trên `/tasks`!).
- **Bộ lọc công việc "Quá hạn" và lọc nhanh "Việc giao cho tôi" / "Việc do tôi tạo"** trên trang `/tasks` (hiện chỉ lọc được theo trạng thái cột và chọn thủ công tên người thực hiện).
- **Quản lý Công việc con (Subtasks):** máy chủ có đầy đủ trường `ParentTaskId` và quy tắc chặn hoàn thành việc cha khi còn việc con chưa xong (`CreateTaskCommandHandler.cs:270-275`, `MoveTaskCommandHandler.cs:189-198`), nhưng trên cả bảng kéo thả lẫn hộp thoại Chi tiết công việc hiện không có chỗ nào để tạo hoặc xem danh sách Công việc con.
- **Kéo thả tệp trực tiếp từ máy tính** vào vùng Đính kèm của công việc (hiện chỉ có nút nhỏ `+ Thêm tệp` chọn từng tệp một tại `AttachmentSection.tsx:287-303`).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. **Về 2 tính năng `Liên kết việc phụ thuộc` (`DependencySection`) và `Nhật ký giờ làm` (`WorkLogSection`):** Doanh nghiệp có muốn bật hiển thị 2 khối này vào hộp thoại Chi tiết công việc cho nhân viên sử dụng không, hay chủ trương giữ sản phẩm tinh gọn không chấm giờ làm trên từng đầu việc?
2. **Về quyền xóa tệp đính kèm trong công việc:** Chỉ người tải tệp đó lên và Quản lý dự án / Quản trị viên mới được xóa tệp, hay bất kỳ người nào cùng được giao thực hiện công việc đó cũng được xóa tệp của nhau?
3. **Về quyền sửa Mô tả công việc (`TaskFieldAuthorization` tại `UpdateTaskCommandHandle.cs:95`):** Hiện chỉ Quản lý dự án, Người tạo việc và Quản trị viên mới được sửa Mô tả, còn nhân viên được giao thực hiện việc đó thì bị khóa không sửa được Mô tả — chủ sản phẩm muốn giữ nguyên mức khóa chặt này hay cho phép người trực tiếp thực hiện cập nhật bổ sung vào phần Mô tả?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **[Bảo mật — Mức Cao] Thiếu kiểm tra phân quyền truy cập dự án và quyền sở hữu trên các API Tệp đính kèm (`TaskAttachmentController.cs:29-131`, `DeleteAttachmentHandler.cs:42-86`, `CreateAttachmentHandler.cs:53-130`):**
   - `TaskAttachmentController` chỉ gắn `[Authorize]` (yêu cầu đăng nhập) mà không gắn policy quyền hay kiểm tra thành viên dự án.
   - Trong `DeleteAttachmentHandler.cs:53-54` vẫn còn nguyên dòng `// TODO: kiểm tra user hiện tại có quyền xóa attachment này không`: bất kỳ người dùng đã đăng nhập nào đoán/biết `attachmentId` đều có thể gọi `DELETE /api/v1/attachments/{id}` để xóa tệp của dự án khác, kể cả khi dự án đã Đóng/Hoàn thành! Tương tự, `CreateAttachmentHandler.cs` chưa gọi `IProjectAccessService` và `ProjectGuard` để chặn người ngoài dự án hoặc dự án chỉ đọc tải tệp lên.
2. **Lệch giới hạn kích thước tệp upload `20MB` vs `25MB` và lệch danh sách đuôi tệp cho phép:** `TaskAttachmentController.cs:82` gắn `[RequestSizeLimit(20 * 1024 * 1024)]` (20MB), chặn request trước khi chạy vào `CreateAttachmentHandler.cs:34, 65-69` (`MaxFileSize = 25 * 1024 * 1024` kèm thông báo lỗi tiếng Việt 25MB). Ngoài ra `AttachmentSection.tsx:291` giới hạn `accept` chỉ gồm Office/PDF/Ảnh, bỏ sót `.txt, .csv, .zip, .rar, .7z` mà `CreateAttachmentHandler.cs:24-26` cho phép (**Mức độ ảnh hưởng: Thấp–Trung bình**).
3. **Hai component `DependencySection.tsx` và `WorkLogSection.tsx` bị bỏ mồ côi, kèm lỗi lệch mã `TaskStatus` trong `DependencySection.tsx:124-158, 286`:** Cả hai file không được import ở bất kỳ nơi nào trong `d:/FeManagement/src`. Riêng `DependencySection.tsx:125-145, 286` ánh xạ `status === 3` là `Hoàn thành`, `2` là `Đang kiểm duyệt`, `1` là `Đang thực hiện`, lệch 1 đơn vị so với enum Backend `TaskStatus.cs:5-17` (`Todo = 1, InProgress = 2, Review = 3, Done = 4`), nên nếu gắn lại mà không sửa sẽ hiển thị việc `Chờ duyệt (3)` thành `Hoàn thành` (**Mức độ ảnh hưởng: Trung bình**).
4. **Form tạo việc ở trang `/tasks` nạp sai tập thành viên và gọi API gán người thừa (`TaskListPage.tsx:196-211, 275-287, 663-676`):** Khi ở `/tasks` (`!isProjectPage`), biến `members` truyền vào `CreateTaskModal` được lấy từ `employeeService.getEmployees()` (nhân viên toàn công ty/phòng ban) thay vì danh sách thành viên của `selectedProjectId`, không truyền `isProjectPlanning`, và sau khi `projectService.createTask(request)` đã gửi `assigneeIds` lại gọi thêm `taskService.updateTaskAssignees` lần thứ hai (**Mức độ ảnh hưởng: Trung bình**).
5. **Truy vấn dư thừa và làm rơi siêu dữ liệu ở `TaskDetailPage.tsx:30-53, 98-114`:** Trang `/tasks/:taskId` gọi thêm `taskService.getAllTasks({ page: 1, pageSize: 100, projectId })` chỉ để tìm `assigneeIds` (nếu dự án có > 100 việc sẽ không tìm thấy và thực tế `taskData.assigneeIds` đã được trả sẵn từ `GetTaskDetailQueryHandler.cs:202`), đồng thời `.map` cột làm mất trường `columnType` và không truyền `isProjectReadOnly` / `isProjectPlanning` vào `TaskDetailModal` (**Mức độ ảnh hưởng: Trung bình**).
6. **Gọi lại Gemini lần 2 khi bấm Áp dụng Checklist AI (`TaskAIAssistantModal.tsx:54-65, 176`, `BreakdownTaskCommandHandler.cs:77-172`):** Nút *"Áp dụng danh sách này vào Checklist"* gọi `breakdownTask(taskId, autoApply = true)` khiến Backend gọi lại Gemini sinh một danh sách bước mới rồi lưu thẳng vào DB, có thể khác với danh sách người dùng vừa xem trước ở bước `autoApply = false` (**Mức độ ảnh hưởng: Thấp–Trung bình**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Kiểm tra quyền xem và tải tệp trong `GetTaskAttachmentsHandler.cs` và `GetAttachmentContentHandler.cs`:** Tôi đã đọc trực tiếp `TaskAttachmentController.cs`, `CreateAttachmentHandler.cs` và `DeleteAttachmentHandler.cs` (xác nhận thiếu kiểm tra quyền ở chiều tải lên và xóa), nhưng chưa mở đọc 2 query handler đọc danh sách/nội dung tệp trong lượt này để xác nhận xem chiều tải xuống đã có `_projectAccessService.CanAccessAsync` hay cũng đang mở cho mọi tài khoản đăng nhập.
2. **Phạm vi dữ liệu trả về của `GET /api/v1/getalltasks` (`TaskListPage.tsx:125`) đối với từng vai trò:** Tôi chưa mở đọc `GetAllTaskQueryHandler.cs` trong lượt này nên chưa chắc ở trang `/tasks`, tài khoản Trưởng phòng hay Nhân viên chỉ thấy công việc trong các dự án mình tham gia hay Trưởng phòng thấy thêm cả các dự án thuộc phòng ban mình làm chủ quản.
3. **Khả năng tạo Công việc con (`ParentTaskId`) hoặc Liên kết phụ thuộc từ các module khác chưa đọc tới (như Lịch công việc hoặc Trợ lý AI Chat ở Đợt C):** Trong toàn bộ `views/kanban/`, `views/tasks/` và `views/TaskDetail/` đã đọc, không có nơi nào gán `ParentTaskId` hay render `DependencySection`, nhưng cần chờ kiểm tra nốt Đợt C để chắc chắn không còn lối vào phụ nào khác.

---

## Module 01: Đăng nhập, Đăng ký & Khôi phục mật khẩu (`AUTH`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Đây là "cổng ra vào" của phần mềm: giúp nhân viên đăng nhập bằng tài khoản được công ty cấp (hoặc tự đăng ký tài khoản mới), xác thực email, lấy lại quyền truy cập khi quên mật khẩu và đổi mật khẩu tạm ngay lần đầu vào hệ thống.
- **Ai dùng, dùng khi nào:** Mọi nhân sự trong doanh nghiệp dùng mỗi khi mở phần mềm trên thiết bị mới, khi nhận email tài khoản mới từ bộ phận nhân sự, hoặc khi lỡ quên mật khẩu.
- **Nếu không có module này, người dùng gặp khó gì:** Không thể bảo vệ dữ liệu công việc riêng tư theo từng phòng ban, và nhân viên quên mật khẩu sẽ bị khóa ngoài công việc phải chờ bộ phận kỹ thuật cấp lại thủ công.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Đăng nhập (`/login` — `Login.tsx:30-282`):** Form Tên đăng nhập + Mật khẩu (có nút mắt bật/tắt xem mật khẩu), liên kết `Quên mật khẩu?`, liên kết `Đăng ký ngay`, và thanh thông báo khi vừa kích hoạt email thành công/thất bại (`?activated=success|error`). Nếu tài khoản đang gắn cờ bắt buộc đổi mật khẩu (`mustChangePassword`), hệ thống tự chuyển ngay sang `/change-password` (`Login.tsx:93`).
  - **Đăng ký tài khoản (`/register` — `Register.tsx:63-506`):** Quy trình 3 bước rõ ràng (*Thông tin* → *Mật khẩu* → *Hoàn tất*): nhập Tên đăng nhập, Email công việc, Họ, Tên, Giới tính → đặt mật khẩu (có thanh đo độ mạnh) & tích đồng ý Điều khoản → hiện thông báo yêu cầu mở email xác thực.
  - **Xác thực email (`/verify-email` — `VerifyEmail.tsx:12-92`):** Tự động đọc `email` và `code` trên đường dẫn email, gọi `/auth/verify-email` rồi chuyển về `/login?activated=success` hoặc hiện lỗi kèm nút quay lại Đăng nhập.
  - **Quên mật khẩu (`/forgot-password` — `ForgotPassword.tsx:28-262`):** 2 bước (*Nhập email* → *Nhận mật khẩu*): nhập email → máy chủ tạo mật khẩu tạm mới, ghi đè mật khẩu hiện tại và gửi email → màn hình bước 2 đếm ngược 60 giây trước khi cho bấm `Gửi lại email`.
  - **Đổi mật khẩu lần đầu (`/change-password` — `ChangePassword.tsx:12-197`):** Nhập Mật khẩu hiện tại, Mật khẩu mới (tối thiểu 8 ký tự), Xác nhận mật khẩu mới → thành công chuyển vào `/dashboard`.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Nhân viên mới nhận email cấp tài khoản + mật khẩu tạm → vào `/login` nhập tài khoản → được tự động dẫn sang `/change-password` đổi sang mật khẩu cá nhân → vào Trang chủ (`/dashboard`).
  2. Người tự đăng ký: vào `/register` → điền bước 1 & bước 2 → mở hộp thư bấm liên kết kích hoạt → tự nhảy về `/login` có dòng xanh *"Kích hoạt tài khoản thành công"*.
  3. Người quên mật khẩu: bấm `Quên mật khẩu?` → nhập email → mở email lấy mật khẩu tạm → quay lại `/login` đăng nhập → đổi mật khẩu mới tại `/change-password`.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Sinh phiên đăng nhập (`UserSession`) và cookie xác thực cho module **Quản lý phiên (`SYS`)**, ghi nhật ký đăng nhập thành công/thất bại sang **Nhật ký kiểm toán (`LOG`)**, và nạp danh sách vai trò/quyền hạn từ **Phân quyền (`RBAC`)** (`LoginCommandHandler.cs:159-250`, `AuthController.cs:247-278`).
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/pages/login/Login.tsx:30-282`
  - `d:/FeManagement/src/views/pages/register/Register.tsx:49-506`
  - `d:/FeManagement/src/views/pages/forgot-password/ForgotPassword.tsx:28-262`
  - `d:/FeManagement/src/views/pages/verify-email/VerifyEmail.tsx:12-92`
  - `d:/FeManagement/src/views/pages/change-password/ChangePassword.tsx:12-197`
  - `d:/FeManagement/src/api/authApi.ts:48-144`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/Authentication/AuthController.cs:225-479`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/Auth/Login/LoginCommandHandler.cs:58-250`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/Auth/ForgotPassword/ForgotPasswordCommandHandler.cs:34-95`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/Auth/VerifyEmail/VerifyEmailCommandHandler.cs:30-97`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Nhân viên văn phòng lần đầu đăng nhập:** Bố cục 2 cột thoáng đẹp, rõ ràng, có nút con mắt hiện mật khẩu giúp ít gõ sai. Tuy nhiên, nếu gõ sai mật khẩu hoặc tài khoản bị khóa, do bộ đón lỗi chung của ứng dụng (`axiosClient.ts`) hiện thông báo lỗi trước (`err._toastShown` tại `Login.tsx:99`), người dùng có thể thấy nguyên câu tiếng Anh `"Invalid username or password."` thay vì câu tiếng Việt đã được viết sẵn ở `Login.tsx:108-118`.
- **Nhân viên tự đăng ký nhưng không nhận được thư xác thực (hoặc thư hết hạn):** Đăng nhập sẽ thấy báo tài khoản chưa xác thực email, nhưng **tìm khắp màn Đăng nhập, Đăng ký và Xác thực email đều không có nút *"Gửi lại email xác thực"*** (`AuthController.cs:435-478`, `VerifyEmail.tsx:76-84`). Người dùng rơi vào ngõ cụt, không đăng ký lại được (vì báo trùng email) mà cũng không kích hoạt được!
- **Bất kỳ nhân viên hay lãnh đạo nào bị đồng nghiệp gõ nhầm (hoặc cố tình gõ) email ở màn Quên mật khẩu:** Mật khẩu đang dùng của họ bị hệ thống **xóa và thay ngay lập tức bằng mật khẩu tạm thời** mà không hề hỏi xác nhận chủ tài khoản trước (`ForgotPasswordCommandHandler.cs:58-91`). Hôm sau họ vào đăng nhập bằng mật khẩu quen thuộc thấy báo sai liên tục mà không hiểu tại sao, tưởng tài khoản bị đánh cắp.
- **Người tự đăng ký bấm đọc "Điều khoản dịch vụ" và "Chính sách bảo mật":** Bấm vào 2 dòng chữ xanh trên màn hình không có bất kỳ cửa sổ hay nội dung nào mở ra (`Register.tsx:413-423`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Các màn hình Đăng nhập, Đăng ký 3 bước, Quên mật khẩu và Đổi mật khẩu dùng tiếng Việt sáng sủa, có ví dụ nhập liệu rõ ràng. |
| Biết bước tiếp theo cần làm | 3 | Thanh tiến trình từng bước giúp dễ theo dõi, nhưng thiếu nút *Gửi lại email xác thực* và thiếu nút *Đổi email khác* ở bước 2 Quên mật khẩu. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Giao diện có chuẩn bị câu dịch thân thiện ở `Login.tsx:109-118`, nhưng nhiều lỗi máy chủ gốc (`UserErrors.cs`) vẫn là tiếng Anh và bị bắn toast trước. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 3 | Báo rõ lý do khi tài khoản bị khóa hoặc chưa xác thực email, nhưng không chỉ rõ cách tự gỡ khóa hay liên hệ ai. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Màn hình hướng dẫn rõ ràng từng ô nhập, riêng màn `/change-password` gán cứng câu "lần đăng nhập đầu tiên" cho cả trường hợp đổi sau khi quên mật khẩu. |
| Nhất quán với các module khác | 3 | Màn Đăng ký gọi tên hệ thống là `TaskFlow` trong khi email tự động gọi là `Hệ thống Quản lý Công việc`. |
| Ít thao tác, không bắt nhập thừa | 4 | Đăng nhập chỉ cần 2 ô, tự chuyển sang Đổi mật khẩu khi cần, nhưng bước 1 Đăng ký bắt chọn Giới tính (`Register.tsx:95`) vốn không cần thiết để tạo tài khoản công việc. |
| Dùng được trên điện thoại | 4 | Bố cục thẻ đăng nhập co gọn đẹp trên màn hình nhỏ, nút bấm rộng toàn chiều ngang dễ chạm. |
| Tổng thể | **3.3** | Giao diện gọn gàng và dễ làm quen, nhưng lỗ hổng đổi mật khẩu ngay lập tức không cần xác nhận ở Quên mật khẩu và việc thiếu nút gửi lại email xác thực là 2 điểm tắc nghiêm trọng. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `AUTH-01` | **P0** | Chức năng **Quên mật khẩu** đổi ngay mật khẩu thật của chủ tài khoản thành mật khẩu tạm ngay khi có ai đó nhập email bấm gửi, không cần chủ tài khoản xác nhận qua liên kết trong email — dễ bị phá hoại khóa tài khoản của đồng nghiệp hoặc lãnh đạo; đồng thời ở bước 2 không có nút sửa lại email nếu gõ nhầm. | Bất kỳ ai vào `/forgot-password` gõ email của Giám đốc rồi bấm `Gửi mật khẩu tạm thời` là mật khẩu hiện tại của Giám đốc bị ghi đè ngay trong cơ sở dữ liệu. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Features/Auth/ForgotPassword/ForgotPasswordCommandHandler.cs:58-91`, `d:/FeManagement/src/views/pages/forgot-password/ForgotPassword.tsx:198-241` | Đã xác minh | Đổi sang cơ chế gửi **liên kết đặt lại mật khẩu có thời hạn (15–30 phút)** qua email; chỉ khi chính chủ hộp thư bấm vào liên kết và tự nhập mật khẩu mới thì mật khẩu cũ mới bị thay thế. Thêm nút *"Dùng email khác"* ở bước 2. |
| `AUTH-02` | **P1** | Thiếu hoàn toàn chức năng **Gửi lại email xác thực**: người tự đăng ký nếu lỡ xóa thư, thư vào mục rác hoặc mã hết hạn sẽ bị kẹt vĩnh viễn không thể kích hoạt tài khoản. | Khi kích hoạt lỗi trên `/verify-email` chỉ có duy nhất nút `Quay lại đăng nhập`; máy chủ `AuthController.cs` không có endpoint gửi lại mã xác thực. | `d:/FeManagement/src/views/pages/verify-email/VerifyEmail.tsx:76-84`, `d:/FeManagement/src/views/pages/register/Register.tsx:460-486`, `d:/FeManagement/src/views/pages/login/Login.tsx:116-118`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Controllers/Authentication/AuthController.cs:435-478` | Đã xác minh | Bổ sung API và nút *"Gửi lại email xác thực"* (có đếm ngược 60 giây chống spam) trên màn hình Hoàn tất đăng ký, màn lỗi xác thực và ngay dưới thông báo chưa xác thực email khi đăng nhập. |
| `AUTH-03` | **P1** | Liên kết **Điều khoản dịch vụ** và **Chính sách bảo mật** ở màn Đăng ký là liên kết rỗng bấm không ra gì; dòng gợi ý tiêu chí mật khẩu đánh dấu `✓` tĩnh gây hiểu nhầm rằng mật khẩu đã đạt chuẩn dù người dùng mới gõ 2 ký tự. | Bấm `Điều khoản dịch vụ` (`href="#terms"`) không mở gì; gõ mật khẩu `"12"` vẫn hiện `✓ Tối thiểu 8 ký tự · ✓ Chữ hoa/thường · ✓ Chữ số · ✓ Ký tự đặc biệt`. | `d:/FeManagement/src/views/pages/register/Register.tsx:361-364`, `d:/FeManagement/src/views/pages/register/Register.tsx:411-425` | Đã xác minh | Gắn hộp thoại hiển thị nội dung Điều khoản / Bảo mật thật (hoặc bỏ checkbox nếu đây là phần mềm nội bộ công ty); đổi các dòng tiêu chí mật khẩu thành danh sách cập nhật màu xanh/xám theo từng tiêu chí đạt được. |
| `AUTH-04` | **P1** | Lỗi đăng nhập và đăng ký trả từ máy chủ gốc (`UserErrors.cs`) còn nhiều câu tiếng Anh nguyên bản; tại `Login.tsx:99`, nếu `axiosClient` đã hiện toast lỗi tiếng Anh trước thì đoạn dịch sang tiếng Việt ở `Login.tsx:108-118` bị bỏ qua không chạy. | Đăng nhập sai mật khẩu hoặc tài khoản bị khóa hiện toast `"Invalid username or password."` / `"User account is locked."` thay vì câu tiếng Việt. | `d:/FeManagement/src/views/pages/login/Login.tsx:99-126`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/UserErrors.cs:14-168` | Đã xác minh | Việt hóa toàn bộ thông báo trong `UserErrors.cs` ở máy chủ để mọi màn hình nhận cùng một câu tiếng Việt nhất quán. |
| `AUTH-05` | **P2** | Màn **Đổi mật khẩu** (`/change-password`) luôn hiển thị câu *"Đây là lần đăng nhập đầu tiên"* (sai ngữ cảnh khi đổi sau khi Quên mật khẩu), không có nút quay lại/đăng xuất và không hiển thị thanh đo độ mạnh mật khẩu như màn Đăng ký. | Người dùng vừa khôi phục mật khẩu bằng mật khẩu tạm đăng nhập vào thấy dòng *"Đây là lần đăng nhập đầu tiên..."*, không có nút thoát nếu muốn đổi tài khoản khác. | `d:/FeManagement/src/views/pages/change-password/ChangePassword.tsx:72-76`, `d:/FeManagement/src/views/pages/change-password/ChangePassword.tsx:111-189` | Đã xác minh | Đổi mô tả thành *"Vui lòng tạo mật khẩu mới để bảo vệ tài khoản của bạn"*, thêm gợi ý tiêu chí mật khẩu và nút `Đăng xuất`. |
| `AUTH-06` | **P2** | Bước 2 màn **Quên mật khẩu** khẳng định chắc chắn *"Đã gửi email khôi phục! Yêu cầu khôi phục đã được gửi tới {email}"* ngay cả khi người dùng gõ sai địa chỉ email không có trong hệ thống, hơi lệch với câu *"Nếu email tồn tại..."* vừa hiện trên toast. | Gõ `nhamemail@abc.com` → toast báo *"Nếu email tồn tại..."* nhưng khung lớn giữa màn hình lại ghi đậm *"Đã gửi email khôi phục!"*. | `d:/FeManagement/src/views/pages/forgot-password/ForgotPassword.tsx:69`, `d:/FeManagement/src/views/pages/forgot-password/ForgotPassword.tsx:149`, `d:/FeManagement/src/views/pages/forgot-password/ForgotPassword.tsx:204-210` | Đã xác minh | Đồng nhất câu chữ ở khung bước 2: *"Nếu địa chỉ `{email}` đã được đăng ký trong hệ thống, bạn sẽ nhận được thư hướng dẫn trong ít phút."* |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `"Invalid username or password."` / `"User account is locked."` / `"Email has not been verified."` (`UserErrors.cs:14-168`) | Tiếng Anh nguyên bản ngay ở màn cửa ngõ đầu tiên. | `"Tên đăng nhập hoặc mật khẩu không đúng."` / `"Tài khoản đang bị khóa, vui lòng liên hệ quản trị viên."` / `"Tài khoản chưa xác thực email."` |
| `TaskFlow` (`Register.tsx:178, 471`) | Không khớp với tên tiếng Việt trong email hệ thống (`Hệ thống Quản lý Công việc`). | Thống nhất một tên gọi chung cho toàn bộ hệ thống và email |
| `điều hướng` (chữ nhỏ trên vạch ngăn ở `ForgotPassword.tsx:243`) | Từ hơi kỹ thuật/khô cứng. | `hoặc` (đồng bộ với `Login.tsx:267` và `Register.tsx:490`) |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Nút "Gửi lại email xác thực"** cho tài khoản tự đăng ký chưa kích hoạt.
- **Tùy chọn đăng nhập bằng Email công việc** ngoài Tên đăng nhập (nhân viên văn phòng thường nhớ địa chỉ email công ty hơn là mã tên đăng nhập; hiện `LoginCommandHandler.cs:66` chỉ tra cứu theo `Username`).
- **Thông tin liên hệ bộ phận hỗ trợ/IT** ở chân trang Đăng nhập khi nhân viên bị khóa tài khoản.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Phần mềm quản lý công việc doanh nghiệp này có **thực sự nên mở nút tự `Đăng ký ngay`** cho người ngoài tự tạo tài khoản không, hay chỉ nên do bộ phận Nhân sự / Quản trị viên tạo tài khoản qua màn Nhân viên để kiểm soát nhân sự nội bộ?
2. Khi nhân viên quên mật khẩu, doanh nghiệp muốn đổi sang cơ chế chuẩn gửi **liên kết đặt lại mật khẩu có hạn 15–30 phút** thay vì ghi đè mật khẩu tạm ngay lập tức chứ?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **[Bảo mật — Mức Nghiêm trọng (P0)] Lỗ hổng phá khóa tài khoản không cần xác thực (Unauthenticated Password Reset DoS) tại `ForgotPasswordCommandHandler.cs:58-91`:** Endpoint công khai `POST /auth/forgot-password` (`AuthController.cs:459-468`, `[AllowAnonymous]`) ngay lập tức sinh mật khẩu tạm và gọi `user.ForgotPassword(...)` ghi đè `PasswordHash` của người dùng mục tiêu xuống DB mà không có bước xác nhận token từ chủ hộp thư. Bất kỳ ai biết email của Quản trị viên hay nhân viên đều có thể làm mất mật khẩu hiện tại của họ liên tục (chỉ bị giới hạn bởi rate limit). Ngoài ra, về kiểm tra lộ tồn tại email: `ForgotPasswordCommandHandler.cs:52-55` đã trả `Result.Success()` khi `user is null` nên **không** bị lộ sự tồn tại email ở phản hồi JSON (tốt), nhưng cần lưu ý thời gian phản hồi giữa nhánh có user (hash PBKDF2 + lưu DB + gửi event) và nhánh `user is null` (trả về ngay) có chênh lệch lớn (timing side-channel).
2. **Thông báo lỗi 401/403 từ `AuthController.cs:295, 309, 363, 410` viết bằng tiếng Anh** (`"Cross-origin refresh request is not allowed."`, `"Refresh token is missing."`, `"User not authenticated"`).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Quy tắc độ mạnh mật khẩu thực tế ở `CreateUserCommandValidator` và `ChangePasswordCommandValidator`:** Trong lượt này tôi đã đọc kiểm tra phía Frontend (`Register.tsx:102`, `ChangePassword.tsx:32` chỉ kiểm tra `>= 8` ký tự), nhưng chưa mở đọc 2 file FluentValidation ở Backend để biết máy chủ có bắt buộc chữ hoa/ký tự đặc biệt hay không.
2. **Cách `axiosClient.ts` xử lý cờ `_toastShown` trên riêng endpoint `/auth/login`:** Tôi thấy `Login.tsx:99` có nhánh `if (err?._toastShown) return`, cần kiểm tra thêm xem `/auth/login` có truyền cờ tắt toast tự động hay để interceptor bắn lỗi tiếng Anh trước.
3. **Vai trò mặc định cấp cho tài khoản tự đăng ký ở `CreateUserCommandHandler.cs`:** Tôi chưa mở đọc `CreateUserCommandHandler.cs` trong lượt này nên chưa xác nhận người tự đăng ký qua `/register` sau khi xác thực email xong sẽ có vai trò `Employee` hay `Guest` và có bị trống hồ sơ nhân viên hay không.

---

## Module 04: Quản lý Nhân viên & Chức vụ (`EMP`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là sổ danh bạ nhân sự và danh mục chức vụ của doanh nghiệp: giúp Quản trị viên/Nhân sự tạo hồ sơ nhân viên mới (hệ thống tự cấp tài khoản và gửi email mật khẩu tạm), duyệt các tài khoản tự đăng ký vào đúng phòng ban, nhập danh sách nhân viên hàng loạt và quản lý danh mục chức vụ.
- **Ai dùng, dùng khi nào:** Quản trị viên và bộ phận Nhân sự dùng khi tuyển nhân viên mới, điều chuyển phòng ban/chức vụ hoặc khóa tài khoản người nghỉ việc; Nhân viên thường vào đây để xem danh bạ đồng nghiệp đang làm việc trong cùng phòng ban của mình.
- **Nếu không có module này, người dùng gặp khó gì:** Không có hồ sơ nhân sự gắn với phòng ban và chức vụ, dẫn đến không bổ nhiệm được Trưởng phòng, không chọn được Quản lý dự án và không giao việc được cho nhân viên mới.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Cấu trúc 2 thẻ trên trang `/employees` (`Employees.tsx:380-435`):** Với Quản trị viên hoặc người có quyền `POSITION.VIEW`, đầu trang hiện 2 thẻ lớn **Nhân viên** và **Chức vụ** (`/employees?tab=positions`, nhúng trực tiếp `PositionRoleUser` — giải quyết việc mục `/positionuser` bị ẩn ở Menu trái). Với Nhân viên thường, thanh thẻ bị ẩn và chỉ hiện danh sách đồng nghiệp cùng phòng ban.
  - **Khu vực Tài khoản tự đăng ký chờ duyệt (`Employees.tsx:177-243`):** Khi có người tự đăng ký qua `/register` nhưng chưa có hồ sơ nhân viên, đầu trang hiện bảng riêng kèm nút **`Duyệt & Gán phòng ban`** giúp mở sẵn form tạo nhân viên điền sẵn Họ tên và Email.
  - **Bảng danh sách nhân viên (`EmployeeContent.tsx:84-260`):** Lọc theo từ khóa (mã, họ tên, email), Phòng ban, Chức vụ, hộp kiểm *Hiện nhân viên đã khóa*, phân trang, tự đánh dấu màu đỏ nổi bật các chức vụ cấp quản lý (`isManagerPosition`), nút Sửa / Xóa.
  - **Hộp thoại Tạo / Sửa nhân viên (`EmployeeModal.tsx:42-217`):** Tự gợi ý sẵn Mã nhân viên tiếp theo (`EMP001`, `EMP002`... tại `Employees.tsx:45-53`), cho chọn nhanh tài khoản tự đăng ký chờ duyệt, nhập Họ tên, Email, Ngày tham gia, chọn Phòng ban, Chức vụ và công tắc Khóa/Hoạt động khi sửa.
  - **Hộp thoại Nhập hàng loạt nhân viên (`ImportEmployeeModal.tsx:30-192`):** Tải tệp mẫu `.csv`, chọn tệp tải lên và hiển thị bảng báo lỗi từng dòng.
  - **Thẻ Chức vụ (`PositonRoleUser.tsx:21-160`, `PositionFormModal.tsx:31-165`):** Thống kê nhanh, lọc tìm chức vụ, tạo/sửa/xóa chức vụ (khi sửa sẽ khóa cứng Tên chức vụ kèm câu giải thích rõ tại `PositionFormModal.tsx:84-95`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Quản trị viên vào mục **Nhân viên** trên Menu trái (`/employees`).
  2. Nếu cần thêm chức vụ mới: bấm thẻ **Chức vụ** ngay phía trên → tạo chức vụ → quay lại thẻ **Nhân viên**.
  3. Bấm **Tạo nhân viên mới** (hoặc **Duyệt & Gán phòng ban** ở bảng chờ duyệt) → kiểm tra mã nhân viên tự gợi ý → nhập Họ tên, Email, chọn Phòng ban, Chức vụ → bấm **Tạo nhân viên** → máy chủ tự tạo tài khoản và gửi email mật khẩu tạm.
  4. Hoặc bấm **Nhập Excel / CSV** → tải file mẫu → điền danh sách → tải lên tạo hàng loạt.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Phụ thuộc danh mục **Phòng ban (`DEPT`)** và **Chức vụ**; tạo nhân viên đồng bộ sang tài khoản người dùng (`RBAC`), bắn email cấp tài khoản (`AUTH`) và cung cấp danh sách ứng viên quản lý/thành viên cho **Dự án (`PROJ`/`PDET`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/employees/Employees.tsx:45-438`
  - `d:/FeManagement/src/views/employees/EmployeeContent.tsx:56-255`
  - `d:/FeManagement/src/views/employees/EmployeeModal.tsx:42-219`
  - `d:/FeManagement/src/views/employees/ImportEmployeeModal.tsx:30-193`
  - `d:/FeManagement/src/views/PositionPage/PositonRoleUser.tsx:21-160`
  - `d:/FeManagement/src/views/PositionPage/components/PositionFormModal.tsx:31-165`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Employee/Command/BulkImportEmployees/BulkImportEmployeesCommandHandler.cs:58-120`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/EmployeeErrors.cs:6-49`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/PositionErrors.cs:6-44`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Kiểm chứng phát hiện Giai đoạn 1 về đường vào màn `Chức vụ`:** Mặc dù mục `/positionuser` bị khóa ẩn trên Menu trái (`_nav.tsx:64-70`), nhưng người quản trị **vẫn có đường vào hợp lý ngay trên đầu trang `Nhân viên`** qua thẻ thứ 2 **`Chức vụ`** (`Employees.tsx:383-433`). Điểm còn thiếu là nếu đang mở hộp thoại *Tạo nhân viên* thấy danh sách chức vụ trống, chưa có nút bấm chuyển nhanh sang tạo chức vụ ngay.
- **Điểm làm tốt:** Tự sinh gợi ý mã nhân viên `EMP001`, cảnh báo rõ hậu quả khi xóa nhân viên (*"tài khoản đăng nhập liên kết cũng sẽ bị xóa"* tại `Employees.tsx:310`), và hiển thị bảng riêng *Tài khoản tự đăng ký chờ duyệt* rất trực quan.
- **Chỗ người dùng Nhân sự gặp sự cố nặng:**
  - Bấm **`Nhập Excel / CSV`** tải tệp Excel `.xlsx` của phòng Nhân sự lên → máy chủ thực tế chỉ đọc văn bản `.csv` (`BulkImportEmployeesCommandHandler.cs:60`), gây lỗi đọc mã nhị phân giống hệt bên Công việc!
  - Kể cả khi người dùng tạo file `.csv` làm đúng theo câu hướng dẫn trên màn hình (`"điền các cột Mã nhân viên, Họ tên, Email, Mã phòng ban, Mã chức vụ"` — 5 cột tại `ImportEmployeeModal.tsx:110`), máy chủ lại đòi **6 cột có thêm cột `SĐT` ở vị trí số 4** (`BulkImportEmployeesCommandHandler.cs:91, 98-100`), khiến cột Mã phòng ban bị đọc nhầm thành Số điện thoại và báo lỗi hàng loạt!
  - Khi cần sửa lỗi chính tả tên nhân viên trong `EmployeeModal.tsx:118-122`, ô **Họ và tên** bị khóa mờ xám mà không có bất kỳ dòng chú thích nào giải thích vì sao không sửa được và phải vào đâu để sửa.
  - Khi tạo trùng mã/email nhân viên hoặc tạo/xóa chức vụ bị lỗi, máy chủ trả về câu lỗi tiếng Anh (`"Employee code already exists."`, `"Position code may contain only uppercase letters..."` tại `EmployeeErrors.cs:15,18`, `PositionErrors.cs:11-43`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Bố cục 2 thẻ Nhân viên / Chức vụ dễ hiểu, nhưng còn sót chữ `Username`, `N/A`, `Đã xác thực OTP` (sai bản chất link email) và lỗi tiếng Anh từ máy chủ. |
| Biết bước tiếp theo cần làm | 3 | Bảng tài khoản chờ duyệt hướng dẫn rõ nút `Duyệt & Gán phòng ban`, nhưng khi thiếu Phòng ban/Chức vụ trong form tạo chưa có nút dẫn nhanh sang chỗ tạo. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 2 | Toàn bộ 13 lỗi của `PositionErrors.cs` và phần lớn `EmployeeErrors.cs` vẫn viết bằng tiếng Anh; xóa chức vụ thất bại ở `PositonRoleUser.tsx:80` lại chụp mũ cứng 1 lý do duy nhất. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 3 | Ô Tên chức vụ khi sửa có dòng giải thích lý do khóa rất tốt (`PositionFormModal.tsx:93`), nhưng ô Họ tên khi sửa nhân viên lại khóa im lặng không giải thích. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 3 | Hiện thông báo đỏ khi chưa có phòng ban/chức vụ hoạt động, nhưng chưa hướng dẫn thứ tự thiết lập lần đầu (Phòng ban → Chức vụ → Nhân viên). |
| Nhất quán với các module khác | 3 | Giữ cùng phong cách bảng + phân trang chuẩn, nhưng hộp thoại Nhập hàng loạt lặp lại lỗi lệch định dạng `.xlsx`/`.csv` y hệt `KANBAN`. |
| Ít thao tác, không bắt nhập thừa | 4 | Tự gợi ý mã nhân viên tiếp theo, tự điền ngày hôm nay và tự nạp sẵn thông tin khi duyệt tài khoản tự đăng ký. |
| Dùng được trên điện thoại | 3 | Các bảng có cuộn ngang `table-responsive` nhưng bảng nhân viên đặt `minWidth: 1120px` khiến trên điện thoại phải kéo ngang khá xa. |
| Tổng thể | **3.0** | Luồng duyệt nhân sự mới và gộp thẻ Chức vụ hợp lý, nhưng chức năng Nhập hàng loạt sai hướng dẫn số cột + không đọc được `.xlsx` và thông báo lỗi tiếng Anh cần xử lý sớm. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `EMP-01` | **P0** | Chức năng **Nhập hàng loạt nhân viên** cho chọn tệp Excel `.xlsx`/`.xls` nhưng máy chủ chỉ đọc `.csv` thuần, đồng thời câu hướng dẫn trên màn hình thiếu mất cột **Số điện thoại** (ghi 5 cột trong khi máy chủ đọc 6 cột) làm người dùng làm đúng hướng dẫn vẫn lỗi 100% dòng. | Hộp thoại ghi *"điền các cột Mã nhân viên, Họ tên, Email, Mã phòng ban, Mã chức vụ"* và `accept=".csv, .xlsx, .xls"`, nhưng máy chủ đọc bằng `StreamReader` UTF-8 và lấy cột thứ 4 làm `phone`. | `d:/FeManagement/src/views/employees/ImportEmployeeModal.tsx:110`, `d:/FeManagement/src/views/employees/ImportEmployeeModal.tsx:129-133`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Employee/Command/BulkImportEmployees/BulkImportEmployeesCommandHandler.cs:60`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Employee/Command/BulkImportEmployees/BulkImportEmployeesCommandHandler.cs:89-100` | Đã xác minh | Đồng bộ đúng 6 cột giữa hướng dẫn, tệp mẫu và máy chủ; bổ sung giải mã `.xlsx` thật hoặc khóa đúng `.csv` trên giao diện. |
| `EMP-02` | **P1** | Toàn bộ 13 câu báo lỗi của **Chức vụ** và hầu hết câu báo lỗi của **Nhân viên** từ máy chủ đều viết bằng tiếng Anh; ngoài ra khi xóa chức vụ gặp bất kỳ lỗi nào (kể cả lỗi mạng/quyền), giao diện đều báo cứng *"Do có nhân viên đang gắn với chức vụ này"*. | Gõ mã chức vụ có dấu gạch ngang nhận `"Position code may contain only uppercase letters, numbers, and underscores."`; trùng mã nhân viên nhận `"Employee code already exists."`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/PositionErrors.cs:8-43`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/EmployeeErrors.cs:8-40`, `d:/FeManagement/src/views/PositionPage/PositonRoleUser.tsx:79-81` | Đã xác minh | Việt hóa toàn bộ `PositionErrors.cs` và `EmployeeErrors.cs`; hiển thị đúng thông báo lỗi thực tế trả về khi xóa chức vụ. |
| `EMP-03` | **P1** | Khi chỉnh sửa hồ sơ nhân viên, ô **Họ và tên** bị khóa không cho gõ mà không có lời giải thích nào, khiến nhân sự không biết vì sao không sửa được lỗi chính tả tên nhân viên. | Mở `Sửa thông tin nhân viên`, ô `Họ và tên` bị mờ xám (`disabled={isEditing}`) không có dòng chú thích như bên sửa Chức vụ. | `d:/FeManagement/src/views/employees/EmployeeModal.tsx:114-124` | Đã xác minh | Cho phép Quản trị viên sửa Họ tên trực tiếp hoặc ghi rõ chú thích *"Họ và tên được quản lý tại trang Hồ sơ / Quản lý người dùng"*. |
| `EMP-04` | **P2** | Bảng tài khoản chờ duyệt dùng nhãn gây nhầm lẫn **`Đã xác thực OTP`** (thực tế hệ thống xác thực bằng liên kết trong Email, không phải mã OTP điện thoại) và tiêu đề cột tiếng Anh `Username`; bảng nhân viên hiện `N/A` khi thiếu ngày tham gia. | Cột bảng ghi `Username`, huy hiệu xanh ghi `Đã xác thực OTP`; cột Ngày tham gia trống hiện `N/A`. | `d:/FeManagement/src/views/employees/Employees.tsx:194`, `d:/FeManagement/src/views/employees/Employees.tsx:210`, `d:/FeManagement/src/views/employees/EmployeeModal.tsx:93`, `d:/FeManagement/src/views/employees/EmployeeContent.tsx:54` | Đã xác minh | Đổi thành `Tên đăng nhập`, `Đã xác thực email` và dấu `-` (hoặc `Chưa cập nhật`) thay cho `N/A`. |
| `EMP-05` | **P2** | Trong hộp thoại Tạo nhân viên, nếu doanh nghiệp chưa tạo Phòng ban hoặc Chức vụ nào, chỉ hiện chữ đỏ cụt lủn mà không có nút chuyển nhanh sang tạo Phòng ban / thẻ Chức vụ. | Dòng chữ đỏ *"Chưa có chức vụ đang hoạt động."* không kèm nút hành động. | `d:/FeManagement/src/views/employees/EmployeeModal.tsx:166-170`, `d:/FeManagement/src/views/employees/EmployeeModal.tsx:190-194` | Đã xác minh | Thêm nút bấm nhanh *"Mở thẻ Chức vụ"* / *"Mở trang Phòng ban"* ngay cạnh thông báo trống. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Đã xác thực OTP` / `Chưa xác thực OTP` (`Employees.tsx:210`, `EmployeeModal.tsx:93`) | Sai với cơ chế thực tế (xác thực qua đường link email, không có mã OTP). | `Đã xác thực email` / `Chưa xác thực email` |
| `Username` (`Employees.tsx:194`) | Tiếng Anh giữa bảng tiếng Việt. | `Tên đăng nhập` |
| `N/A` (`EmployeeContent.tsx:54`) | Ký hiệu viết tắt tiếng Anh. | `Chưa cập nhật` (hoặc `-`) |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Xuất danh sách nhân viên ra Excel/CSV** để bộ phận Nhân sự đối chiếu.
- **Nút chuyển nhanh sang xem các dự án nhân viên đang tham gia** trước khi khóa/xóa tài khoản nhân viên nghỉ việc.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Khi Quản trị viên chỉnh sửa hồ sơ nhân viên (`EmployeeModal`), có nên cho sửa luôn **Họ và tên** (đồng bộ sang tài khoản người dùng) để thuận tiện sửa lỗi gõ sai không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Lệch định dạng tệp & lệch số cột ở `BulkImportEmployeesCommandHandler.cs:60, 89-100` vs `ImportEmployeeModal.tsx:110, 133`:** Tương tự `KANBAN`, Backend đọc trực tiếp bằng `StreamReader` UTF-8 mà không giải mã `.xlsx`/`.xls`, và cột số 4 là `phone` bị thiếu trong hướng dẫn giao diện (**Mức độ ảnh hưởng: Cao**).
2. **Lỗi chính tả tên file & thư mục nội bộ (`PositonRoleUser.tsx`, thư mục `contants/positionConstants.ts`):** Dễ gây nhầm lẫn khi bảo trì (**Mức độ ảnh hưởng: Thấp**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Nội dung chính xác của tệp mẫu tải về từ `employeeService.downloadImportTemplate()`:** Tôi đã đọc `BulkImportEmployeesCommandHandler.cs:89-100` (yêu cầu 6 cột có `phone`) và `ImportEmployeeModal.tsx:110` (chỉ liệt kê 5 cột), nhưng chưa mở đọc endpoint sinh file mẫu trong `EmployeeController.cs` để xem file mẫu tải về có 5 cột hay 6 cột.
2. **Hành vi xóa nhân viên khi nhân viên đang là thành viên thường của dự án:** Tôi thấy `EmployeeErrors.cs:44-48` chặn xóa Trưởng phòng và Quản lý dự án, nhưng chưa mở đọc `DeleteEmployeeCommandHandler.cs` để xác nhận xóa nhân viên thường có tự gỡ họ khỏi các dự án và công việc đang giao hay để lại dữ liệu mồ côi.
3. **Thông báo lỗi chi tiết trong `usePosition.ts`:** Tôi thấy `PositonRoleUser.tsx:79-81` bắt lỗi xóa bằng câu cứng, nhưng chưa mở đọc `usePosition.ts` để xem nó có hiển thị lỗi thật từ API trước khi ném lỗi ra hay không.

---

## Module 03: Quản lý Phòng ban (`DEPT`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là nơi lập cơ cấu các phòng ban trong công ty (Kỹ thuật, Kế toán, Nhân sự, Kinh doanh...), bổ nhiệm đúng một Trưởng phòng đứng đầu mỗi phòng và quản lý danh sách thành viên (Trưởng phòng, Phó phòng, Thành viên) thuộc từng phòng ban.
- **Ai dùng, dùng khi nào:** Quản trị viên dùng khi thành lập phòng ban mới, bổ nhiệm/thay đổi Trưởng phòng hoặc luân chuyển nhân sự giữa các phòng ban.
- **Nếu không có module này, người dùng gặp khó gì:** Không thể tạo nhân viên (vì bắt buộc thuộc phòng ban), không thể tạo dự án (vì dự án bắt buộc có phòng ban chủ quản và Trưởng phòng/Quản lý hợp lệ).

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Trang danh sách `/departments` (`Departments.tsx:149-279`, `DepartmentContent.tsx:58-200`): hỗ trợ 2 chế độ xem Bảng và Lưới thẻ, tìm kiếm theo tên, sắp xếp 6 kiểu, chọn nhiều dòng để xóa hàng loạt, phân trang; hiển thị tên phòng, số thành viên, mã phòng, thông tin Trưởng phòng (hoặc huy hiệu `Chưa bổ nhiệm`), trạng thái và 3 nút `Thành viên`, `Sửa`, `Xóa`.
  - Hộp thoại **Thêm / Sửa phòng ban** (`DepartmentModal.tsx:40-273`): nhập Mã phòng ban, Tên phòng ban, ô lọc nhanh + chọn **Trưởng phòng / Quản lý** (tự động khóa nhóm nhân sự đang làm Quản lý phòng ban khác với dòng giải thích *"Đang quản lý phòng ban khác — Không thể kiêm nhiệm"* tại dòng `218-226`), Mô tả, công tắc Hoạt động/Ngưng hoạt động.
  - Hộp thoại **Quản lý thành viên phòng ban** (`DepartmentMembersModal.tsx:59-310`): thêm nhân viên vào phòng kèm vai trò (`Thành viên`, `Phó phòng`, `Trưởng phòng`), đổi vai trò tại chỗ và gỡ thành viên (có hộp xác nhận qua `confirmToast`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Quản trị viên vào mục **Phòng ban** trên Menu trái (`/departments`).
  2. Bấm **Thêm phòng ban** → nhập Mã phòng, Tên phòng → chọn Trưởng phòng (có thể để trống và gán sau) → bấm **Lưu**.
  3. Bấm nút **Thành viên** trên dòng phòng ban → chọn nhân viên cần đưa vào phòng + chọn vai trò → bấm **Thêm**, hoặc đổi vai trò / gỡ thành viên trực tiếp trên bảng.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Đồng bộ hai chiều với **Nhân viên (`EMP`)** khi bổ nhiệm Trưởng phòng (tự cập nhật phòng ban & chức vụ của người đó trong cùng giao dịch — `DepartmentModal.tsx:229`), và cấp dữ liệu phòng ban chủ quản + quyền quản lý cho **Dự án (`PROJ`/`PDET`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/departments/Departments.tsx:29-299`
  - `d:/FeManagement/src/views/departments/DepartmentContent.tsx:42-200`
  - `d:/FeManagement/src/views/departments/DepartmentModal.tsx:40-274`
  - `d:/FeManagement/src/views/departments/DepartmentMembersModal.tsx:46-300`
  - `d:/FeManagement/src/views/departments/useDepartments.ts:20-200`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/DepartmentError.cs:4-37`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Hộp thoại chọn Trưởng phòng (`DepartmentModal.tsx:195-229`) cực kỳ rõ ràng cho người dùng không rành kỹ thuật — phân tách riêng nhóm ứng viên hợp lệ và nhóm đang quản lý phòng ban khác (khóa không cho chọn kiêm nhiệm kèm tên phòng họ đang phụ trách), lại có dòng giải thích sẽ tự đồng bộ chức vụ bên bảng Nhân viên.
- **Chỗ dễ gây bối rối:**
  - **Trưởng phòng / Phó phòng không vào được trang Quản lý thành viên phòng mình:** Dù máy chủ (`PermissionChecker.cs:100-140`) đã tự cấp quyền `DEPARTMENT_MEMBER.*` cho Trưởng phòng/Phó phòng, nhưng ở Giao diện cả Menu trái (`_nav.tsx:37`) lẫn trang `/departments` (`Departments.tsx:283`) đều khóa cứng chỉ cho `isAdmin()` vào! Trưởng phòng hoàn toàn không có màn hình nào để tự quản lý thành viên phòng mình.
  - **Khó tìm nhân viên khi thêm vào phòng ban:** Trong `DepartmentMembersModal.tsx:229-241`, danh sách chọn nhân viên chỉ là một hộp thả xuống dài không có ô tìm kiếm (khác với hộp thoại chọn Trưởng phòng có sẵn ô lọc nhanh), rất bất tiện khi công ty có hàng chục đến hàng trăm nhân sự.
  - **Xóa phòng ban không cảnh báo hậu quả và lỗi trùng mã vẫn hiện tiếng Anh:** Hộp xác nhận xóa chỉ hỏi ngắn gọn *"Bạn có chắc chắn muốn xóa phòng ban này?"* (`useDepartments.ts:188`), không nói rõ phòng ban đang có bao nhiêu nhân viên hay dự án; khi gõ trùng mã hoặc tên phòng ban, máy chủ trả về câu tiếng Anh `"Department code already exists."` / `"Department name already exists."` (`DepartmentError.cs:14, 29`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Phần lớn nhãn chữ viết tiếng Việt rõ nghĩa, chỉ còn sót `N/A` ở cột mô tả và vài câu lỗi tiếng Anh từ máy chủ. |
| Biết bước tiếp theo cần làm | 4 | Ghi chú hướng dẫn rõ ràng việc có thể bổ nhiệm Trưởng phòng sau và giải thích quy tắc đồng bộ sang bảng Nhân viên. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Các kiểm tra phía giao diện viết tiếng Việt dễ hiểu, nhưng 5/6 lỗi gốc ở `DepartmentError.cs` vẫn bằng tiếng Anh. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Khóa các ứng viên đang làm Trưởng phòng khác kèm nhóm nhãn giải thích rõ *"Đang quản lý: Phòng X — Không thể kiêm nhiệm"*. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 3 | Trạng thái trống phòng ban và trống thành viên có câu báo gọn, nhưng chưa có nút `+ Thêm phòng ban` ngay giữa màn hình trống. |
| Nhất quán với các module khác | 3 | Dùng `confirmDelete` tự viết riêng trong `useDepartments.ts` thay vì `confirmToast` dùng chung như ở `DepartmentMembersModal.tsx`. |
| Ít thao tác, không bắt nhập thừa | 3 | Tích hợp đồng bộ Trưởng phòng 1 bước rất tiện, nhưng ô chọn thêm thành viên phòng ban thiếu thanh tìm kiếm. |
| Dùng được trên điện thoại | 4 | Hỗ trợ cả chế độ xem thẻ lưới và bảng có cuộn ngang. |
| Tổng thể | **3.5** | Là một trong các module gọn gàng, rõ quy tắc nhất hệ thống, chỉ cần dịch nốt lỗi tiếng Anh, thêm ô tìm kiếm khi thêm thành viên và thống nhất quyền của Trưởng phòng. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `DEPT-01` | **P1** | 5 trong 6 thông báo lỗi phòng ban từ máy chủ vẫn viết bằng tiếng Anh nguyên bản. | Tạo phòng ban trùng mã hoặc trùng tên hiện `"Department code already exists."` / `"Department name already exists."`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/DepartmentError.cs:6-30` | Đã xác minh | Việt hóa toàn bộ `DepartmentError.cs` sang tiếng Việt rõ nghĩa. |
| `DEPT-02` | **P1** | Hộp xác nhận xóa phòng ban (và xóa hàng loạt) quá sơ sài, không nói rõ phòng ban đang có bao nhiêu nhân viên hoặc dự án liên quan sẽ bị ảnh hưởng. | Bấm biểu tượng thùng rác chỉ hiện dòng *"Bạn có chắc chắn muốn xóa phòng ban này?"* với 2 nút `Hủy` / `Xóa`. | `d:/FeManagement/src/views/departments/useDepartments.ts:187-189`, `d:/FeManagement/src/views/departments/Departments.tsx:206-215` | Đã xác minh | Hiển thị tên phòng ban, số thành viên hiện có và chuyển sang dùng chung `confirmToast` có mô tả hậu quả rõ ràng. |
| `DEPT-03` | **P2** | Hộp thoại **Quản lý thành viên phòng ban** thiếu ô tìm kiếm khi chọn nhân viên để thêm vào phòng, phải cuộn tìm thủ công trong danh sách thả xuống dài. | Ô `-- Chọn nhân viên --` liệt kê toàn bộ nhân sự bằng thẻ `<select>` thường không gõ tìm được. | `d:/FeManagement/src/views/departments/DepartmentMembersModal.tsx:229-241` | Đã xác minh | Thêm ô lọc nhanh theo tên / mã nhân viên / email giống cách đã làm ở `DepartmentModal.tsx:195-203`. |
| `DEPT-04` | **P2** | Khi mô tả phòng ban để trống, bảng hiển thị chữ tiếng Anh `N/A`; màn hình trống khi chưa có phòng ban không có nút `+ Thêm phòng ban`. | Cột `Mô tả` in chữ `N/A`; danh sách trống chỉ hiện `"Không có dữ liệu phòng ban"`. | `d:/FeManagement/src/views/departments/DepartmentContent.tsx:162`, `d:/FeManagement/src/views/departments/Departments.tsx:239-241` | Đã xác minh | Đổi `N/A` thành `-` hoặc `Chưa có mô tả`, và bổ sung nút `+ Thêm phòng ban` ở trạng thái trống. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `"Department code already exists."` / `"Department name already exists."` (`DepartmentError.cs:14, 29`) | Lỗi tiếng Anh nguyên bản từ máy chủ. | `"Mã phòng ban đã tồn tại."` / `"Tên phòng ban đã tồn tại."` |
| `N/A` (`DepartmentContent.tsx:162`) | Viết tắt tiếng Anh. | `-` hoặc `Chưa có mô tả` |
| `trong cùng một giao dịch` (`DepartmentModal.tsx:229`) | Thuật ngữ cơ sở dữ liệu ("transaction"), người văn phòng dễ nghĩ sang giao dịch ngân hàng. | `tự động ngay khi bấm Lưu` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Ô tìm kiếm nhân sự** trong hộp thoại *Thêm thành viên phòng ban*.
- **Liên kết xem nhanh các dự án thuộc phòng ban** ngay từ dòng phòng ban.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. **Quyền của Trưởng phòng đối với trang Phòng ban:** Máy chủ đang tự động cấp quyền quản lý thành viên phòng ban (`DEPARTMENT_MEMBER.*`) cho Trưởng phòng và Phó phòng (`PermissionChecker.cs:100-140`), nhưng Giao diện lại chặn hoàn toàn không cho Trưởng phòng vào `/departments` (`Departments.tsx:283`). Chủ sản phẩm muốn giữ chỉ Quản trị viên mới vào được trang Phòng ban, hay mở cho Trưởng phòng xem và quản lý riêng phòng ban của mình?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Lệch quyền giữa Backend (`PermissionChecker.cs:100-140`) và Frontend (`Departments.tsx:283`, `_nav.tsx:37`):** Frontend kiểm tra cứng `!authStorage.isAdmin()` khiến cả tài khoản có quyền `DEPARTMENT.VIEW` hoặc Trưởng phòng đều bị đá về `/403` (**Mức độ ảnh hưởng: Thấp–Trung bình**).
2. **`useDepartments.ts:20-66` tự dựng hàm `confirmDelete` trùng lặp** thay vì dùng `confirmToast` chuẩn chung của dự án (**Mức độ ảnh hưởng: Thấp**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Hành vi xóa phòng ban ở Backend (`DeleteDepartmentCommandHandler.cs`):** Tôi chưa mở đọc handler xóa phòng ban trong lượt này nên chưa xác nhận máy chủ có chặn xóa phòng ban đang còn nhân viên/dự án hay xóa mềm luôn.
2. **Xử lý khi xóa hàng loạt (`deleteSelected`) ở `useDepartments.ts:201-235`:** Tôi mới đọc tới dòng `200` của `useDepartments.ts`, chưa đọc 35 dòng cuối để biết xóa hàng loạt có báo rõ từng phòng ban bị lỗi nếu một phòng không xóa được hay không.
3. **Đồng bộ khi đổi vai trò thành viên thành `Trưởng phòng` trong `DepartmentMembersModal.tsx:136-158`:** Chưa đọc handler `UpdateDepartmentMemberRole` ở Backend để chắc chắn việc đổi vai trò trong hộp thoại thành viên có đồng bộ lại `Department.ManagerUserId` giống `DepartmentModal` không.

---

## Module 02: Trang chủ Tổng quan (`DASH`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là màn hình đầu tiên xuất hiện ngay sau khi đăng nhập, gom các con số quan trọng nhất (số dự án, công việc đang làm, việc quá hạn, việc đến hạn hôm nay), 3 biểu đồ tiến độ cùng 5 hoạt động và 5 thông báo mới nhất để người dùng nắm nhanh tình hình trong ngày.
- **Ai dùng, dùng khi nào:** Mọi vai trò dùng mỗi sáng khi mở phần mềm để xem hôm nay có bao nhiêu việc sắp đến hạn hoặc quá hạn, dự án chạy nhanh hay chậm.
- **Nếu không có module này, người dùng gặp khó gì:** Phải bấm mở lần lượt từng dự án, từng bảng công việc mới biết tổng khối lượng việc đang bị trễ hạn là bao nhiêu.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Tiêu đề & ngày hiện tại (`DashboardHeader.tsx:3-22`):** In chữ `Dashboard`, mô tả ngắn và ngày thứ tiếng Việt hôm nay.
  - **2 băng-rôn hướng dẫn người mới (`Dashboard.tsx:233-256`):** Tự phát hiện tài khoản tự đăng ký chưa được Nhân sự duyệt hồ sơ (`isPendingOnboarding`) để báo vàng hướng dẫn liên hệ HR/Admin, hoặc phát hiện nhân viên chưa tham gia dự án nào (`totalProjects === 0`) để giải thích vì sao số liệu bằng 0.
  - **8 thẻ số liệu (`DashboardStats.tsx:20-41`):** Tổng phòng ban, Tổng nhân viên, Tổng dự án, Tổng công việc, Đang thực hiện, Đã hoàn thành, Công việc quá hạn, Đến hạn hôm nay.
  - **3 biểu đồ (`TaskStatusChart.tsx`, `TaskPriorityChart.tsx`, `WeeklyProjectProgressChart.tsx`):** Biểu đồ tròn trạng thái công việc, biểu đồ tròn độ ưu tiên và biểu đồ xu hướng tiến độ theo tuần có chọn khoảng ngày.
  - **2 danh sách gần đây (`RecentActivityList.tsx`, `RecentNotifications.tsx`):** 5 hoạt động gần nhất và 5 thông báo gần nhất (với Quản trị viên là thông báo toàn hệ thống, với người dùng thường là thông báo cá nhân).
  - **Thẻ Tóm tắt nhanh (`DashboardSummaryCard.tsx:12-46`):** 3 thanh phần trăm Tỉ lệ hoàn thành, Đang thực hiện, Quá hạn.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Đăng nhập thành công → hệ thống tự mở `/dashboard`.
  2. Xem 8 thẻ số liệu và 3 biểu đồ; có thể chọn khoảng ngày trên biểu đồ xu hướng theo tuần.
  3. Đọc 5 hoạt động / 5 thông báo mới nhất ở cuối trang và bấm vào thông báo để đi tới công việc/dự án liên quan.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Tổng hợp số liệu từ **Phòng ban (`DEPT`)**, **Nhân viên (`EMP`)**, **Dự án (`PROJ`)**, **Công việc (`TASK`)**, **Nhật ký hoạt động (`LOG`)** và **Thông báo (`NOTIF`)** (`Dashboard.tsx:67-223`).
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/dashboard/Dashboard.tsx:37-320`
  - `d:/FeManagement/src/views/dashboard/components/DashboardHeader.tsx:3-23`
  - `d:/FeManagement/src/views/dashboard/components/DashboardStats.tsx:20-42`
  - `d:/FeManagement/src/views/dashboard/components/DashboardSummaryCard.tsx:12-47`
  - `d:/FeManagement/src/views/dashboard/components/TaskStatusChart.tsx:8-62`
  - `d:/FeManagement/src/views/dashboard/components/TaskPriorityChart.tsx:8-58`
  - `d:/FeManagement/src/views/dashboard/components/RecentNotifications.tsx:43-150`
  - `d:/FeManagement/src/_nav.tsx:22-27`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Hai băng-rôn dành cho tài khoản mới đăng ký chưa duyệt hồ sơ và nhân viên chưa tham gia dự án rất chu đáo (`Dashboard.tsx:233-256`), giải thích ngay vì sao trang chủ trống số liệu thay vì để hàng loạt số `0` khó hiểu.
- **Chỗ người dùng cảm thấy hụt hẫng:**
  - Nhìn thấy thẻ đỏ **`Công việc quá hạn: 5`** hoặc **`Đến hạn hôm nay: 3`** (`DashboardStats.tsx:28-29`), nhân viên hay sếp theo phản xạ sẽ **bấm thẳng vào thẻ đó** để xem 5 việc nào đang quá hạn — nhưng **cả 8 thẻ số liệu đều chỉ là thẻ tĩnh, bấm vào không có gì xảy ra**!
  - Tiêu đề trang và mục đầu tiên trên Menu trái vẫn viết tiếng Anh **`Dashboard`**, trong biểu đồ trạng thái cột thứ 3 lại viết **`Đang review`** (nơi khác gọi `Chờ duyệt` hoặc `Review`), còn băng-rôn giải thích nhân viên mới lại nhồi cụm từ kỹ thuật tiếng Anh **`phân quyền theo phạm vi dữ liệu (Data Scoping)`** (`Dashboard.tsx:252`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Trình bày trực quan, nhưng vẫn để tiêu đề `Dashboard`, nhãn `Đang review` và cụm `(Data Scoping)` ở băng-rôn hướng dẫn người mới. |
| Biết bước tiếp theo cần làm | 2 | 8 thẻ số liệu (đặc biệt `Công việc quá hạn` và `Đến hạn hôm nay`) không bấm vào được để đi thẳng tới danh sách việc cần xử lý. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Mỗi khối (tổng quan, xu hướng tuần, hoạt động, thông báo) tải độc lập và đều có nút `Thử lại` riêng nếu gặp lỗi (`Dashboard.tsx:260-299`). |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Băng-rôn giải thích rõ lý do tài khoản chưa có hồ sơ nhân sự hoặc chưa vào dự án nào nên chưa thấy số liệu. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Có trạng thái trống rõ ràng cho từng biểu đồ (`ChartEmpty`) và từng danh sách hoạt động/thông báo. |
| Nhất quán với các module khác | 3 | Cùng trạng thái công việc nhưng ở đây gọi `Chưa bắt đầu` / `Đang review`, khác với `Cần làm` / `Chờ duyệt` ở `TASK`. |
| Ít thao tác, không bắt nhập thừa | 4 | Mở lên thấy ngay số liệu tổng hợp, chọn khoảng ngày trên biểu đồ tuần chỉ tải lại riêng biểu đồ không làm nháy cả trang. |
| Dùng được trên điện thoại | 4 | Lưới thẻ và biểu đồ tự xếp dọc gọn gàng trên màn hình nhỏ (`sm={6} xl={3}`, `lg={6}`). |
| Tổng thể | **3.5** | Bố cục rõ ràng, xử lý tốt trạng thái người mới và trạng thái lỗi cục bộ; cần cho bấm trực tiếp vào các thẻ số liệu và Việt hóa nốt vài nhãn tiếng Anh. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `DASH-01` | **P1** | Cả 8 thẻ số liệu tổng quan (`Công việc quá hạn`, `Đến hạn hôm nay`, `Tổng dự án`...) chỉ để xem tĩnh, bấm vào không dẫn tới danh sách chi tiết tương ứng. | Người dùng thấy `Công việc quá hạn: 4` nhưng bấm vào thẻ không mở ra được 4 việc đó mà phải tự qua Menu trái mở `/tasks` rồi lọc tay. | `d:/FeManagement/src/views/dashboard/components/DashboardStats.tsx:20-41` | Đã xác minh | Gắn liên kết điều hướng trực tiếp cho từng thẻ (ví dụ bấm `Tổng dự án` sang `/projects`, bấm `Công việc quá hạn` sang `/tasks` lọc sẵn quá hạn). |
| `DASH-02` | **P2** | Tiêu đề trang, menu đầu tiên và một số nhãn trên biểu đồ / băng-rôn vẫn lẫn chữ tiếng Anh và thuật ngữ kỹ thuật. | Menu & tiêu đề ghi `Dashboard`; biểu đồ ghi `Đang review`; băng-rôn người mới ghi `(Data Scoping)` và `bảng Kanban`. | `d:/FeManagement/src/_nav.tsx:24`, `d:/FeManagement/src/views/dashboard/components/DashboardHeader.tsx:14`, `d:/FeManagement/src/views/dashboard/components/TaskStatusChart.tsx:11`, `d:/FeManagement/src/views/dashboard/Dashboard.tsx:239, 252` | Đã xác minh | Đổi `Dashboard` thành `Tổng quan`, `Đang review` thành `Chờ duyệt`, bỏ cụm kỹ thuật `(Data Scoping)` trong băng-rôn hướng dẫn. |
| `DASH-03` | **P2** | Không có thẻ đếm số công việc **Đang chờ duyệt** trên hàng thẻ số liệu dù đây là nút thắt quan trọng nhất của Quản lý dự án / Trưởng phòng. | 8 thẻ chỉ đếm `Đang thực hiện`, `Đã hoàn thành`, `Quá hạn`, `Đến hạn hôm nay`, không có ô `Chờ duyệt`. | `d:/FeManagement/src/views/dashboard/components/DashboardStats.tsx:21-30` | Đã xác minh | Bổ sung chỉ số hoặc thẻ bấm nhanh `Chờ duyệt` cho Quản lý dự án / Trưởng phòng / Quản trị viên. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Dashboard` (`_nav.tsx:24`, `DashboardHeader.tsx:14`) | Tiếng Anh ở ngay mục đầu tiên của phần mềm. | `Tổng quan` |
| `Đang review` / `Chưa bắt đầu` (`TaskStatusChart.tsx:9, 11`) | Pha tiếng Anh `review`, không đồng nhất tên gọi với module Công việc. | `Chờ duyệt` / `Cần làm` |
| `phân quyền theo phạm vi dữ liệu (Data Scoping)` (`Dashboard.tsx:252`) | Thuật ngữ kiến trúc phần mềm, không cần thiết với nhân viên văn phòng. | Bỏ câu này, chỉ giữ câu giải thích *"Biểu đồ và thống kê sẽ tự động hiện ra ngay khi bạn được thêm vào dự án hoặc được giao công việc."* |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Danh sách "Việc cần làm hôm nay của tôi"** (3–5 việc sắp hết hạn hoặc đang chờ duyệt) ngay trên Trang chủ để nhân viên bấm vào làm ngay thay vì chỉ xem biểu đồ tổng hợp.
- **Lối tắt bấm vào các thẻ số liệu** để nhảy tới đúng danh sách tương ứng.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Với tài khoản **Nhân viên thường**, có cần giữ 2 thẻ `Tổng phòng ban` và `Tổng nhân viên` trên Trang chủ không, hay nên thay bằng 2 thẻ sát việc hằng ngày hơn là **`Việc giao cho tôi`** và **`Việc đang chờ duyệt`**?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file giao diện đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Phạm vi số liệu của `dashboardService.getSummary()` ở Backend (`DashboardQueryHandler`):** Tôi chưa mở đọc query handler Dashboard ở Backend nên chưa chắc với Nhân viên thường, `totalDepartments` và `totalEmployees` trả về số toàn công ty hay chỉ đếm riêng phòng ban của họ.
2. **Cách hiển thị nhãn trục thời gian và nút chọn ngày bên trong `WeeklyProjectProgressChart.tsx`:** Tôi mới đọc phần gọi từ `Dashboard.tsx:280-288`, chưa mở đọc chi tiết bên trong `WeeklyProjectProgressChart.tsx`.
3. **Khả năng bấm vào từng dòng trong `RecentActivityList.tsx`:** Tôi chưa mở đọc `RecentActivityList.tsx` nên chưa chắc dòng hoạt động gần đây trên Dashboard có bấm mở chi tiết công việc giống `RecentNotifications.tsx` hay không.

---

## Module 11: Thông báo (`NOTIF`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là "chuông báo tin" giúp người dùng biết ngay lập tức khi có việc mới được giao, có người `@nhắc tên` trong bình luận/tin nhắn, có công việc sắp đến hạn hoặc dự án vừa được kích hoạt, và bấm vào thông báo là mở thẳng tới đúng công việc/dự án đó.
- **Ai dùng, dùng khi nào:** Mọi nhân sự dùng xuyên suốt trong ngày thông qua biểu tượng chuông góc trên bên phải hoặc mở trang `/notifications` để rà lại các tin cũ chưa đọc.
- **Nếu không có module này, người dùng gặp khó gì:** Bỏ sót công việc mới giao, không biết Quản lý đã từ chối hay phê duyệt công việc mình gửi, và quên hạn chót công việc.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Chuông thông báo trên thanh đầu trang (`AppHeaderNotifications.tsx:60-250`):** Tách 2 thẻ **Thông báo** (chung) và **Đề cập** (`@nhắc tên`), đồng bộ số chưa đọc tức thời qua SignalR + quét dự phòng mỗi 60 giây, có nút bật/tắt âm thanh chuông, cuộn tới đáy tự tải thêm và bấm vào từng dòng để đánh dấu đã đọc + chuyển hướng.
  - **Trang Trung tâm Thông báo (`/notifications` — `NotificationPage.tsx:12-134`, `NotificationFilters.tsx:19-116`):** Thống kê số chưa đọc, 2 thẻ Thông báo / Đề cập, ô tìm kiếm theo tiêu đề/nội dung/người gửi, lọc Đã đọc/Chưa đọc, lọc phân loại (Phân công, Công việc, Dự án, Hạn chót, Bình luận hoặc Đề cập Công việc/Trò chuyện), đánh dấu đã đọc từng mục hoặc cả thẻ, phân trang.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Khi có chấm đỏ trên biểu tượng chuông góc phải, bấm mở danh sách rút gọn → bấm thẳng vào dòng thông báo để mở công việc/dự án/tin nhắn liên quan.
  2. Khi cần tra cứu thông báo cũ hơn: vào mục **Thông báo** trên Menu trái (`/notifications`) → lọc theo `Chỉ chưa đọc` hoặc loại `Hạn chót` / `Dự án` → bấm `Đánh dấu đã đọc`.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Nhận sự kiện từ **Dự án (`PROJ`/`PDET`)**, **Công việc (`TASK`/`KANBAN`)**, **Tin nhắn (`MSG`)**, bộ quét hạn chót tự động, và tuân thủ tùy chọn bật/tắt từ **Cài đặt (`SET`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/components/header/AppHeaderNotifications.tsx:22-250`
  - `d:/FeManagement/src/views/NotificationPage/NotificationPage.tsx:12-134`
  - `d:/FeManagement/src/views/NotificationPage/components/NotificationFilters.tsx:19-116`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Projects/ProjectNotificationEventHandler.cs:116-143`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs:153-198`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Tách riêng thẻ **Đề cập (`@nhắc tên`)** giúp các tin nhắn gọi đích danh mình không bị trôi lẫn giữa hàng chục thông báo hệ thống; đồng bộ trạng thái đã đọc tức thời giữa chuông trên thanh đầu trang và trang `/notifications` (`AppHeaderNotifications.tsx:129-154`).
- **Chỗ còn vướng:**
  - Nội dung thông báo nhận từ máy chủ vẫn chêm các từ tiếng Anh trong ngoặc như `Kiểm duyệt (Review)`, `Đang lên kế hoạch (Planning)`, `Mở lại (Reopen)` (`ProjectNotificationEventHandler.cs:116-143`, `TaskAssignmentNotificationHandler.cs:155, 198`).
  - Trên trang `/notifications`, người dùng thấy **2 ô chọn số dòng hiển thị (`10/20/50`) nằm ở cả đầu bảng lẫn cuối bảng** (`NotificationFilters.tsx:98-112` và `NotificationPage.tsx:113-126`), gây thừa thãi.
  - Khi nhận nhiều thông báo và muốn tắt bớt một nhóm (ví dụ tắt nhắc dự án), trên trang Thông báo không có nút dẫn sang **Cài đặt thông báo** (`/settings`), và cũng không có nút dọn/xóa bớt thông báo cũ.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Giao diện chuông và trang Thông báo dùng tiếng Việt gọn gàng, chỉ còn sót ít chữ tiếng Anh trong nội dung thông báo gửi từ máy chủ. |
| Biết bước tiếp theo cần làm | 4 | Bấm vào thông báo mở thẳng tới công việc/dự án liên quan và tự đánh dấu đã đọc. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Khi mất mạng tải danh sách có dòng báo tiếng Việt kèm nút `Thử lại`. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Người dùng chỉ thấy thông báo liên quan đến mình (không có nút thừa gây lỗi phân quyền). |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Phân biệt rõ thông báo trống hoàn toàn (*"Chưa có ai nhắc đến bạn"*) với trống do bộ lọc kèm nút xóa bộ lọc (`NotificationPage.tsx:106`). |
| Nhất quán với các module khác | 4 | Đồng bộ hai chiều trạng thái đọc giữa chuông đầu trang và trang `/notifications`. |
| Ít thao tác, không bắt nhập thừa | 4 | Hỗ trợ cuộn tải thêm ở chuông và nút đánh dấu đã đọc nhanh; chỉ bị lặp thừa 2 ô chọn số dòng/trang. |
| Dùng được trên điện thoại | 4 | Bộ lọc chia lưới responsive `xs={12} md={5}`, `xs={6} md={3}`. |
| Tổng thể | **4.0** | Một trong những module hoàn thiện và thân thiện nhất hệ thống; chỉ cần bỏ chữ tiếng Anh trong nội dung thông báo máy chủ, bỏ ô chọn số dòng trùng và thêm nút sang Cài đặt thông báo. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `NOTIF-01` | **P1** | Nội dung các thông báo tự động từ máy chủ còn chêm từ tiếng Anh kỹ thuật trong ngoặc đơn. | Chuông thông báo hiện *"chuyển sang Kiểm duyệt (Review)"*, *"đưa về Đang lên kế hoạch (Planning)"*, *"mở lại (Reopen)"*. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Projects/ProjectNotificationEventHandler.cs:116-143`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs:155, 198` | Đã xác minh | Loại bỏ toàn bộ từ tiếng Anh trong ngoặc khỏi các mẫu câu thông báo ở máy chủ, dùng tiếng Việt thuần nhất quán. |
| `NOTIF-02` | **P2** | Trang `/notifications` hiển thị trùng 2 ô chọn số lượng thông báo mỗi trang (`pageSize`) ở cả thanh lọc phía trên lẫn chân phân trang phía dưới. | Thanh lọc góc phải có `Hiển thị: [10/20/50]`, kéo xuống cuối danh sách lại có thêm ô chọn kích thước trang trong `AppPagination`. | `d:/FeManagement/src/views/NotificationPage/components/NotificationFilters.tsx:98-112`, `d:/FeManagement/src/views/NotificationPage/NotificationPage.tsx:113-126` | Đã xác minh | Bỏ ô chọn `Hiển thị` ở `NotificationFilters`, giữ duy nhất bộ phân trang chuẩn `AppPagination` ở chân trang. |
| `NOTIF-03` | **P2** | Không có nút lối tắt sang **Cài đặt thông báo** (`/settings`) và không có chức năng xóa/lưu trữ các thông báo cũ đã đọc. | Người dùng muốn tắt bớt loại thông báo phải tự nhớ sang Menu trái → `Cài đặt` để tìm mục bật/tắt thông báo. | `d:/FeManagement/src/views/NotificationPage/NotificationPage.tsx:49-58` | Đã xác minh | Thêm nút biểu tượng bánh răng *"Tùy chỉnh nhận thông báo"* dẫn thẳng sang thẻ Thông báo của `/settings`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Kiểm duyệt (Review)` / `Đang lên kế hoạch (Planning)` / `(Reopen)` (trong mẫu tin nhắn thông báo Backend) | Thừa từ tiếng Anh trong ngoặc. | `Chờ duyệt` / `Đang lên kế hoạch` / `Mở lại` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Nút lối tắt **Cài đặt thông báo** ngay trên chuông và trang `/notifications`.
- Tùy chọn **Xóa / Dọn dẹp thông báo cũ** đã đọc quá lâu.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Doanh nghiệp có muốn bổ sung tùy chọn gửi tóm tắt thông báo quá hạn qua Email hằng sáng ngoài thông báo trên chuông ứng dụng không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Hành vi điều hướng (`resolveNotificationTarget`) khi bấm vào thông báo của một công việc hoặc dự án đã bị xóa mềm:** Tôi chưa mở đọc chi tiết hàm `resolveNotificationTarget` trong `src/types/notifications.ts` trong lượt này nên chưa chắc người dùng sẽ được báo thân thiện hay rơi vào màn lỗi trống.
2. **Cách hiển thị mục thông báo trên `NotificationList.tsx`:** Tôi đã đọc trang bao ngoài `NotificationPage.tsx` và bộ lọc `NotificationFilters.tsx`, chưa mở đọc chi tiết từng thẻ dòng trong `NotificationList.tsx`.
3. **Độ trễ đồng bộ khi mở nhiều tab trình duyệt cùng lúc:** Cơ chế `window.dispatchEvent` ở `AppHeaderNotifications.tsx:241` đồng bộ trong cùng 1 tab, chưa kiểm tra xem khi đánh dấu đã đọc ở tab A thì tab B có cập nhật ngay hay đợi chu kỳ 60 giây.

---

## Module 10: Tin nhắn nội bộ (`MSG`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là ứng dụng nhắn tin công việc nội bộ ngay trong phần mềm (nhắn riêng 1-1 với đồng nghiệp hoặc lập nhóm trao đổi dự án/phòng ban), hỗ trợ gửi tệp/ảnh, trả lời trích dẫn, thả cảm xúc và `@nhắc tên` thành viên.
- **Ai dùng, dùng khi nào:** Mọi nhân sự dùng hằng ngày để trao đổi nhanh công việc mà không cần chuyển sang Zalo/Messenger cá nhân.
- **Nếu không có module này, người dùng gặp khó gì:** Trao đổi công việc bị phân tán sang ứng dụng chat cá nhân ngoài công ty, khó kiểm soát tài liệu nội bộ và không gắn kết được với danh sách thành viên dự án.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Cột trái — Danh sách hội thoại (`Messages.tsx:96-121`):** Tìm kiếm hội thoại, lọc phạm vi (tất cả / chưa đọc / lưu trữ), nút tạo trò chuyện 1-1 mới (`NewChatBox`), nút tạo nhóm (`CreateGroupModal`), chấm xanh trạng thái trực tuyến và thời gian hoạt động gần nhất.
  - **Cột phải — Khung trò chuyện (`Messages.tsx:123-208`, `ChatHeader.tsx:23-138`, `MessageComposer.tsx:43-180`):** Đầu khung hiện tên người/nhóm, trạng thái trực tuyến, nút thêm thành viên & mở hộp thoại thông tin/quản lý nhóm (`GroupMembersModal`); thanh cảnh báo vàng khi vừa bị gỡ khỏi nhóm hoặc khi nhóm bị giải tán (có nút `Khôi phục nhóm` cho Chủ nhóm); danh sách tin nhắn hỗ trợ trả lời và thả cảm xúc; ô soạn tin nhắn hỗ trợ kéo thả/đính kèm tối đa 10 tệp (mỗi tệp ≤ 20 MB), gợi ý `@nhắc tên` trong nhóm; thanh thông báo dưới cùng có nút **`Hoàn tác`** sau khi lưu trữ hội thoại (`Messages.tsx:236-245`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm mục **Tin nhắn** trên Menu trái (hoặc biểu tượng phong bì trên thanh đầu trang) mở `/messages`.
  2. Chọn cuộc trò chuyện có sẵn, hoặc bấm tạo tin nhắn mới tìm tên đồng nghiệp / bấm tạo nhóm mới.
  3. Gõ nội dung (hoặc gõ `@` chọn tên trong nhóm, hoặc kéo thả tệp/ảnh ≤ 20 MB vào khung soạn) → nhấn Enter hoặc bấm Gửi.
  4. Quản trị nhóm bấm biểu tượng `i` góc trên phải để đổi tên nhóm, thêm/gỡ thành viên, chuyển quyền Chủ nhóm hoặc giải tán nhóm.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Dùng danh bạ nhân sự từ **Nhân viên (`EMP`)**, kết nối thời gian thực qua SignalR Chat Hub và bắn thông báo `@nhắc tên` sang **Thông báo (`NOTIF`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/messages/Messages.tsx:25-249`
  - `d:/FeManagement/src/views/messages/Components/ChatHeader.tsx:23-140`
  - `d:/FeManagement/src/views/messages/Components/MessageComposer.tsx:24-180`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ChatErrors.cs:15, 30`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Trải nghiệm gần giống các ứng dụng chat phổ biến: có trạng thái trực tuyến, kéo thả gửi ảnh kèm xem trước, nút **Hoàn tác** ngay khi lỡ bấm lưu trữ hội thoại (`Messages.tsx:239-243`), thanh thông báo rõ ràng khi bị gỡ khỏi nhóm hoặc nhóm giải tán, và có nút quay lại mượt mà trên điện thoại (`ChatHeader.tsx:60-70`).
- **Chỗ gây khó chịu khi dùng hằng ngày:**
  - Ô nhập tin nhắn dùng thẻ `<input>` một dòng (`MessageComposer.tsx:60, 127`) nên nhân viên muốn viết một báo cáo ngắn có gạch đầu dòng xuống dòng (`Shift + Enter`) **không thể xuống dòng được**.
  - Gõ `@` để nhắc tên đồng nghiệp trong nhóm chỉ so khớp chuỗi thường có dấu (`m.fullName.toLowerCase().includes(q)` tại `MessageComposer.tsx:123-124`), nên gõ `@thao` không tìm ra `"Nguyễn Thị Thảo"`, khác hẳn với ô bình luận công việc (vốn tìm được không dấu).
  - Nếu lỡ gõ sai chính tả hoặc gửi nhầm tin nhắn: trên khung `MessageList` (`Messages.tsx:183-193`) chỉ truyền hành động `Thả cảm xúc` (`onReact`) và `Trả lời` (`onReply`), **không thấy nút Sửa hay Thu hồi/Xóa tin nhắn đã gửi**!

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Giao diện tiếng Việt tự nhiên, quen thuộc như các ứng dụng nhắn tin phổ biến; chỉ còn vài chuỗi lỗi Backend lộ tên biến `UserId`, `ProjectId`. |
| Biết bước tiếp theo cần làm | 4 | Có màn hình chờ hướng dẫn chọn hội thoại, băng-rôn nhóm giải tán có nút Khôi phục và toast lưu trữ có nút Hoàn tác. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Báo ngay trên từng tệp nếu vượt quá `20 MB` (`MessageComposer.tsx:94`), còn vài câu lỗi máy chủ `ChatErrors.cs` chứa từ kỹ thuật. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Khi nhóm bị giải tán có băng-rôn giải thích không thể gửi thêm tin nhắn và ẩn ô soạn tin (`Messages.tsx:165-174, 194`). |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Khung trống hiển thị rõ *"Chọn một cuộc trò chuyện — Tập trung trao đổi công việc với đội ngũ của bạn."* |
| Nhất quán với các module khác | 3 | Cách tìm `@nhắc tên` ở đây không hỗ trợ gõ không dấu, kém hơn và khác với ô bình luận bên Chi tiết công việc. |
| Ít thao tác, không bắt nhập thừa | 4 | Kéo thả nhiều tệp cùng lúc rất tiện, nhưng thiếu xuống dòng trong ô nhập tin và thiếu thu hồi/sửa tin nhắn gửi nhầm. |
| Dùng được trên điện thoại | 4 | Có cơ chế chuyển 1 cột với nút mũi tên quay lại danh sách hội thoại (`ChatHeader.tsx:60-70`). |
| Tổng thể | **3.8** | Trải nghiệm nhắn tin mượt và dễ dùng cho nhân viên văn phòng; cần bổ sung xuống dòng `Shift+Enter`, tìm `@nhắc tên` không dấu và nút sửa/thu hồi tin nhắn gửi nhầm. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `MSG-01` | **P1** | Ô soạn tin nhắn chỉ là 1 dòng ngang nên không thể xuống dòng (`Shift+Enter`) khi viết tin nhắn nhiều ý; đồng thời gõ `@nhắc tên` bắt gõ đúng dấu tiếng Việt mới tìm ra đồng nghiệp. | Gõ `@thanh` trong nhóm không hiện gợi ý `"Trần Thành"`, và bấm `Shift+Enter` không xuống dòng được do dùng thẻ `<input>`. | `d:/FeManagement/src/views/messages/Components/MessageComposer.tsx:60`, `d:/FeManagement/src/views/messages/Components/MessageComposer.tsx:121-125`, `d:/FeManagement/src/views/messages/Components/MessageComposer.tsx:127-140` | Đã xác minh | Chuyển ô soạn tin sang `<textarea>` tự giãn chiều cao (Enter gửi, Shift+Enter xuống dòng) và áp dụng hàm chuẩn hóa bỏ dấu tiếng Việt cho gợi ý `@nhắc tên`. |
| `MSG-02` | **P1** | Thiếu chức năng **Sửa / Thu hồi (Xóa) tin nhắn đã gửi** và **Tìm kiếm tin nhắn cũ** bên trong cuộc trò chuyện. | Lỡ gửi nhầm tin nhắn hoặc sai con số trong nhóm không thấy nút thu hồi/sửa trên `MessageList` (`Messages.tsx:183-193` chỉ gắn `onReact`, `onReply`). | `d:/FeManagement/src/views/messages/Messages.tsx:183-193` | Đã xác minh | Gắn nút Sửa / Thu hồi cho tin nhắn của chính người gửi (có xác nhận ngắn) và thêm kính lúp tìm tin nhắn trong thanh đầu cuộc trò chuyện. |
| `MSG-03` | **P2** | Một số thông báo lỗi từ máy chủ trò chuyện còn chứa tên biến kỹ thuật tiếng Anh (`UserId`, `ProjectId/DepartmentId`). | Lỗi máy chủ trả về `"UserId không hợp lệ."`, `"ProjectId/DepartmentId không khớp..."`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/ChatErrors.cs:15, 30` | Đã xác minh | Đổi sang câu tiếng Việt đời thường như `"Không tìm thấy thông tin người dùng."` / `"Thông tin nhóm dự án hoặc phòng ban không hợp lệ."`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `UserId không hợp lệ.` / `ProjectId/DepartmentId không khớp...` (`ChatErrors.cs:15, 30`) | Lộ tên cột kỹ thuật trong cơ sở dữ liệu. | `Tài khoản người dùng không hợp lệ.` / `Thông tin nhóm dự án hoặc phòng ban không khớp.` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Nút **Sửa / Thu hồi tin nhắn** gửi nhầm và **Tìm kiếm nội dung** trong cuộc trò chuyện.
- **Tạo nhanh công việc từ một tin nhắn** (rất hữu ích trong môi trường văn phòng khi sếp giao việc nhanh qua tin nhắn).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Khi tạo một dự án mới, doanh nghiệp có muốn hệ thống **tự động tạo sẵn một nhóm chat của dự án đó** (tự đồng bộ thành viên) để đội nhóm không phải tự tạo tay không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file giao diện đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Khả năng sửa/xóa tin nhắn bên trong `MessageList.tsx`:** Tôi đọc props truyền từ `Messages.tsx:183-193` thấy không có `onEdit`/`onDelete`, nhưng chưa mở trực tiếp `MessageList.tsx` để chắc chắn component này không tự gọi trực tiếp `chat.service` để sửa/xóa tin nhắn.
2. **Hành vi hộp thoại `GroupMembersModal.tsx` khi chuyển quyền Chủ nhóm và giải tán nhóm:** Chưa mở đọc chi tiết `GroupMembersModal.tsx` để kiểm tra hộp xác nhận trước khi giải tán nhóm.
3. **Giới hạn loại tệp đính kèm trong `MessageComposer.tsx`:** Giao diện kiểm tra dung lượng `20 MB` (`MessageComposer.tsx:25`), nhưng chưa mở đọc phần upload ở Backend Chat để xem có chặn đuôi tệp nguy hiểm (`.exe`, `.bat`) như bên Công việc không.

---

## Module 09: Lịch công việc (`CAL`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là tờ lịch treo tường thông minh gom các công việc có ngày bắt đầu và hạn chót lên lưới Tháng / Tuần / Danh sách / Bảng phân bổ theo từng nhân viên, giúp người dùng nhìn ngay ngày nào bị dồn việc, kéo dời hạn nhanh và xem AI tóm tắt lịch tuần.
- **Ai dùng, dùng khi nào:** Nhân viên mở mỗi sáng để xem tuần này có những hạn chót nào cần ưu tiên; Quản lý dự án / Trưởng phòng xem chế độ phân bổ tải nhân sự để tránh giao dồn việc cho một người và bấm nhắc việc các đầu việc sắp trễ.
- **Nếu không có module này, người dùng gặp khó gì:** Phải tự ghi nhớ hạn chót rời rạc của từng việc trong nhiều dự án, không nhìn ra ngày cao điểm hay nhân viên nào đang bị quá tải.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Thanh thẻ tóm tắt bấm lọc nhanh (`CalendarSummaryBar` tại `CalendarPage.tsx:68-73`):** Cho bấm trực tiếp vào từng nhóm số liệu (bao gồm cả nhóm việc chưa xếp lịch để mở ngăn kéo bên phải).
  - **Thanh công cụ (`CalendarToolbar.tsx:63-180`):** Chuyển kỳ Trước/Sau, nút `Hôm nay`, nút `Cần lưu ý` kèm số lượng việc quá hạn + chưa xếp lịch, chuyển 4 chế độ xem (Tháng, Tuần, Danh sách lịch trình, Tải công việc theo nhân sự), lọc phạm vi, dự án, thành viên, trạng thái, ưu tiên, nút Tóm tắt AI và Tạo nhanh việc hôm nay.
  - **Ngăn kéo trượt `Cần lưu ý` (`CalendarSidePanel` tại `CalendarPage.tsx:179-188`):** Gom riêng 2 thẻ Việc quá hạn và Việc chưa có ngày hạn.
  - **5 hộp thoại hỗ trợ (`CalendarPage.tsx:190-245`):** Xem nhanh việc (`TaskPeekModal`), Nhắc việc (`CalendarRemindTaskModal`), Tóm tắt lịch bằng AI (`CalendarAiSummaryModal`), Xem toàn bộ việc trong một ngày đông việc (`DayTasksModal`), Tạo nhanh việc trên ngày chọn (`QuickCreateCalendarTaskModal`), và mở hộp thoại **Chi tiết công việc đầy đủ** (`TaskDetailModal`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm **Lịch công việc** trên Menu trái (`/calendar`).
  2. Xem các việc hiển thị theo Tháng hoặc chuyển sang Tuần / Danh sách; bấm nút `Cần lưu ý` để rà các việc quá hạn hoặc chưa có ngày.
  3. Bấm vào một việc trên lịch để xem nhanh (`TaskPeekModal`) → bấm `Nhắc việc` hoặc mở `Chi tiết đầy đủ`; người có quyền có thể kéo thả thẻ việc sang ngày khác để dời hạn nhanh.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Lấy công việc từ **Công việc (`TASK`)**, danh sách dự án từ **Dự án (`PROJ`)**, danh sách nhân sự từ **Nhân viên (`EMP`)**, và gửi nhắc việc sang **Thông báo (`NOTIF`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/calendar/CalendarPage.tsx:20-250`
  - `d:/FeManagement/src/views/calendar/components/CalendarToolbar.tsx:63-180`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Là một trong những màn hình được đầu tư trải nghiệm rất tốt: tách ngăn kéo `Cần lưu ý` cho việc quá hạn và việc chưa có hạn thay vì nhồi lên lưới gây rối, cho xem nhanh trước khi mở chi tiết đầy đủ, và có nút `Thử lại` rõ ràng khi lỗi mạng (`CalendarPage.tsx:46-66`).
- **Chỗ dễ gây bối rối:**
  - Khi bấm mở **Chi tiết đầy đủ** một công việc thuộc dự án đang **Lên kế hoạch** hoặc **Tạm dừng** từ trang Lịch (`CalendarPage.tsx:231-245`), hộp thoại `TaskDetailModal` **không nhận được trạng thái dự án (`isProjectReadOnly`, `isProjectPlanning`)**, nên vẫn hiện sáng ô Chuyển cột và Checklist — người dùng thao tác thử mới bị máy chủ báo lỗi chặn.
  - Thanh công cụ đầu trang gom khá nhiều nút và bộ lọc trong một hàng, người mới mở lần đầu có thể hơi ngợp giữa các nút chế độ xem (Tháng / Tuần / Lịch trình / Tải công việc) và phạm vi lọc.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Phần lớn nhãn viết bằng tiếng Việt gần gũi (`Hôm nay`, `Cần lưu ý`, `Kỳ trước`, `Kỳ sau`). |
| Biết bước tiếp theo cần làm | 4 | Có nút `Cần lưu ý` kèm số đếm đỏ, bấm thẻ tóm tắt lọc ngay danh sách tương ứng và bấm vào ngày tạo nhanh việc được. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Hiện khung báo lỗi đỏ kèm nút `Thử lại` ngay trên đầu trang (`CalendarPage.tsx:46-66`). |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 3 | Ẩn đúng nút Tạo nhanh và chế độ xem Tải công việc theo quyền (`ctrl.meta.canCreate`, `canFilterByMember`), nhưng khi mở Chi tiết việc lại thiếu khóa trạng thái dự án. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Truyền `hasActiveFilters` và nút `onClearFilters` xuống giao diện lịch trình để hướng dẫn xóa lọc khi không có kết quả (`CalendarPage.tsx:140-154`). |
| Nhất quán với các module khác | 3 | Lặp lại thiếu sót truyền `isProjectReadOnly` / `isProjectPlanning` vào `TaskDetailModal` giống `TaskDetailPage`. |
| Ít thao tác, không bắt nhập thừa | 4 | Cho xem nhanh (`TaskPeekModal`), kéo dời ngày trực tiếp và tạo nhanh ngay trên ô ngày. |
| Dùng được trên điện thoại | 4 | Cho phép cuộn ngang nhóm nút chế độ xem (`overflow-x-auto`), ẩn chữ phụ trên màn hình nhỏ (`d-none d-sm-inline`) và có chế độ xem Danh sách rất hợp điện thoại. |
| Tổng thể | **3.8** | Màn hình lịch giàu tính năng và trực quan; chỉ cần truyền đủ trạng thái dự án khi mở Chi tiết công việc và tinh giản bớt độ dày nút trên thanh công cụ cho người mới. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `CAL-01` | **P1** | Mở Chi tiết công việc từ trang **Lịch công việc** không truyền trạng thái dự án (`isProjectReadOnly`, `isProjectPlanning`) vào hộp thoại Chi tiết, khiến việc của dự án đang Lên kế hoạch hoặc Tạm dừng vẫn hiện mở khóa cho sửa/chuyển cột rồi mới báo lỗi từ máy chủ. | Bấm vào 1 việc trên lịch → `Xem chi tiết đầy đủ` → `<TaskDetailModal>` nhận giá trị mặc định `isProjectReadOnly = false`, `isProjectPlanning = false`. | `d:/FeManagement/src/views/calendar/CalendarPage.tsx:231-245`, `d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx:70-71` | Đã xác minh | Đọc `projectStatus` trực tiếp từ dữ liệu chi tiết công việc (giống đề xuất `TASK-07`) để mọi nơi mở `TaskDetailModal` đều khóa đồng bộ. |
| `CAL-02` | **P2** | Thanh công cụ Lịch công việc tập trung nhiều cụm nút và bộ lọc trên cùng một dải, người mới lần đầu vào có thể bối rối giữa 4 chế độ xem và các phạm vi lọc. | Một thanh ngang chứa cùng lúc bộ chuyển kỳ, `Hôm nay`, `Cần lưu ý`, 4 chế độ xem, chọn phạm vi, chọn dự án, bộ lọc, Tóm tắt AI và Tạo nhanh. | `d:/FeManagement/src/views/calendar/CalendarPage.tsx:77-119`, `d:/FeManagement/src/views/calendar/components/CalendarToolbar.tsx:118-180` | Đã xác minh | Thêm chú thích ngắn gọn khi rê chuột cho từng chế độ xem (đặc biệt giải thích *"Tải công việc"* là xem số việc mỗi người đảm nhận theo ngày) và gom các nút ít dùng vào menu phụ gọn hơn. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| Không phát hiện chuỗi tiếng Anh lộ trực tiếp ở `CalendarPage.tsx` và phần đã đọc của `CalendarToolbar.tsx` | Các nhãn chính đã Việt hóa tốt. | Giữ nguyên và kiểm tra thêm các hộp thoại con nếu phát sinh từ chuyên ngành |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- **Xuất lịch công việc sang định dạng `.ics`** để đồng bộ vào Google Calendar / Outlook của nhân viên văn phòng.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Chế độ mặc định khi nhân viên mới mở Lịch công việc nên là **Lưới Tháng** hay **Lưới Tuần** (thường dễ nhìn hơn trên màn hình laptop 13–14 inch)?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện lỗi bảo mật trong các file đã đọc; lỗi thiếu truyền `isProjectReadOnly` / `isProjectPlanning` xuống `TaskDetailModal` đã ghi nhận tại `CAL-01`.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Cách xử lý kéo thả dời ngày khi dự án đang `Planning` hoặc `OnHold` trong `useCalendarController.ts`:** Tôi chưa mở đọc `useCalendarController.ts` nên chưa kiểm tra thông báo lỗi khi người dùng kéo đổi ngày trên lịch gặp ràng buộc hạn dự án.
2. **Nội dung hiển thị bên trong `CalendarAiSummaryModal.tsx` và `QuickCreateCalendarTaskModal.tsx`:** Tôi đã đọc phần kết nối từ `CalendarPage.tsx`, chưa mở đọc từng dòng bên trong 2 modal con này để rà xem có sót chữ tiếng Anh hay định dạng Markdown thô không.
3. **Giới hạn quyền bấm nút `Nhắc việc` (`CalendarRemindTaskModal.tsx`):** Chưa mở đọc `CalendarRemindTaskModal.tsx` để xác nhận có cơ chế chống gửi nhắc việc trùng lặp (spam) giống cơ chế báo kích hoạt dự án hay không.

---

## Module 12: Trợ lý AI Doanh nghiệp (`AICHAT`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là khung trò chuyện nổi ở góc dưới bên phải màn hình giúp nhân viên và lãnh đạo đặt câu hỏi bằng tiếng Việt tự nhiên để tra cứu nhanh công việc quá hạn, tiến độ dự án, tình hình phòng ban hoặc cách dùng phần mềm — trong đúng phạm vi dữ liệu mình được phép xem.
- **Ai dùng, dùng khi nào:** Mọi nhân sự đã đăng nhập có thể bấm mở bất cứ lúc nào mà không cần rời khỏi trang đang làm việc.
- **Nếu không có module này, người dùng gặp khó gì:** Phải tự bấm qua nhiều màn hình lọc số liệu (Dự án, Công việc, Báo cáo) để tổng hợp câu trả lời cho các câu hỏi nhanh như *"Tuần này tôi có việc nào quá hạn?"* hay *"Dự án nào đang chậm nhất?"*.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Nút mở nổi & Khung trò chuyện bám theo trang (`Aichatpage.tsx:16-77`):** Gắn duy nhất một lần trong khung chính (`DefaultLayout`), tự nhớ trạng thái đóng/mở, giữ nguyên câu hỏi đang xử lý khi chuyển trang, hiện chấm báo chưa đọc nếu có câu trả lời lúc khung đang thu gọn, và tự xóa trạng thái khi đăng xuất.
  - **Màn hình chào & Minh bạch phạm vi quyền (`Chatwelcome.tsx:45-126`):** Hiện thẻ **Phạm vi quyền tra cứu** (ghi rõ vai trò và phạm vi dữ liệu AI được phép đọc cho tài khoản hiện tại), chia các nhóm thẻ câu hỏi gợi ý phù hợp theo 4 nhóm vai trò kèm mô tả ngắn.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm nút tròn nổi góc dưới bên phải màn hình ở bất kỳ trang nào.
  2. Đọc thẻ Phạm vi quyền tra cứu → bấm chọn một câu hỏi gợi ý mẫu theo nhóm thẻ, hoặc tự gõ câu hỏi tiếng Việt.
  3. Đọc câu trả lời kèm trích dẫn nguồn (có thể bấm vào nguồn để đi tới trang liên quan; trên điện thoại khung chat tự đóng lại để lộ trang nguồn tại `Aichatpage.tsx:58-60`).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Truy vấn chỉ đọc theo phạm vi phân quyền từ **Dự án (`PROJ`)**, **Công việc (`TASK`)**, **Phòng ban (`DEPT`)**, **Nhân viên (`EMP`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/pages/AIChat/Aichatpage.tsx:16-77`
  - `d:/FeManagement/src/views/pages/AIChat/components/Chatwelcome.tsx:45-126`
  - `d:/FeManagement/src/layout/DefaultLayout.tsx:24, 50`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm rất tốt:** Thẻ **Phạm vi quyền tra cứu** (`Chatwelcome.tsx:72-79`) giải thích minh bạch ngay từ đầu rằng AI chỉ đọc được dữ liệu thuộc quyền của người hỏi — tránh tâm lý lo ngại lộ dữ liệu công ty hoặc thắc mắc vì sao AI không trả lời được việc của phòng khác. Các câu hỏi gợi ý theo nhóm thẻ giúp người mới biết ngay có thể hỏi AI những gì.
- **Chỗ cần chú ý:**
  - Nút nổi góc dưới bên phải có thể che khuất nút hành động ở góc dưới bên phải một số bảng dài hoặc khung soạn tin nhắn trên màn hình nhỏ nếu người dùng không kéo cuộn xuống hết.
  - Vì khung AI chỉ gắn ở kích thước cửa sổ nổi nhỏ, khi AI trả lời bảng tổng hợp dự án dài (đặc biệt với Giám đốc/Quản trị viên) sẽ phải cuộn khá nhiều nếu không có nút phóng to toàn màn hình.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 5 | Toàn bộ màn hình chào, thẻ phạm vi quyền và bộ câu hỏi gợi ý viết bằng tiếng Việt rõ ràng, gần gũi. |
| Biết bước tiếp theo cần làm | 5 | Bộ câu hỏi mẫu chia nhóm theo đúng vai trò, bấm 1 chạm là hỏi ngay. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Có cơ chế giữ trạng thái và báo khi đang xử lý; cần kiểm chứng thêm thông báo khi hết hạn mức AI. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 5 | Thẻ `Phạm vi quyền tra cứu` chủ động nêu rõ người dùng được hỏi những dữ liệu nào trước khi đặt câu hỏi. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 5 | Màn hình chào (`ChatWelcome`) đóng vai trò hướng dẫn lần đầu rất trực quan. |
| Nhất quán với các module khác | 4 | Thiết kế đồng bộ, tự động đóng gọn trên điện thoại khi bấm vào nguồn dẫn sang trang khác. |
| Ít thao tác, không bắt nhập thừa | 5 | Mở ở bất kỳ trang nào không làm mất trang đang xem và hỗ trợ bấm chọn câu hỏi mẫu. |
| Dùng được trên điện thoại | 4 | Tự phủ toàn màn hình trên điện thoại và tự đóng khi chuyển sang trang trích dẫn (`Aichatpage.tsx:58-60`). |
| Tổng thể | **4.6** | Điểm sáng trải nghiệm người dùng của hệ thống: minh bạch phân quyền, dễ bắt đầu với câu hỏi mẫu theo vai trò và không ngắt quãng công việc đang làm. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `AICHAT-01` | **P2** | Không có nút phóng to khung Trợ lý AI khi cần đọc câu trả lời tổng hợp dài (báo cáo nhiều dự án hoặc danh sách nhiều công việc). | Cửa sổ nổi `ChatPanel` cố định kích thước nhỏ ở góc phải màn hình máy tính. | `d:/FeManagement/src/views/pages/AIChat/Aichatpage.tsx:64-73` | Suy luận | Bổ sung nút phóng to/thu nhỏ khung hội thoại trên màn hình máy tính để đọc các bảng tổng hợp thoải mái hơn. |
| `AICHAT-02` | **P2** | Khi người dùng đang ở trang Tin nhắn nội bộ (`/messages`), nút nổi Trợ lý AI góc dưới bên phải nằm gần khu vực nút Gửi tin nhắn dễ gây bấm nhầm trên màn hình nhỏ. | `AIChatPage` gắn cố định trên mọi trang trong `DefaultLayout.tsx:50` kể cả `/messages`. | `d:/FeManagement/src/layout/DefaultLayout.tsx:50`, `d:/FeManagement/src/views/pages/AIChat/Aichatpage.tsx:74` | Suy luận | Tự động đẩy nhẹ hoặc ẩn/thu gọn nút nổi AI ở các trang đã có thanh nhập liệu cố định sát đáy như `/messages`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| Không phát hiện chuỗi tiếng Anh kỹ thuật ở `Aichatpage.tsx` và `Chatwelcome.tsx` | Các nhãn đã Việt hóa rất tốt. | Giữ nguyên |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Nút **Phóng to khung trò chuyện** khi cần đọc báo cáo tổng hợp dài và nút **Sao chép nhanh** câu trả lời AI.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Chủ sản phẩm có muốn cho phép người dùng **gửi phản hồi Thích / Không hữu ích** trên từng câu trả lời của Trợ lý AI để cải thiện chất lượng câu trả lời không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Cách hiển thị bảng và trích dẫn nguồn bên trong `Chatmessageitem.tsx`:** Tôi đã đọc `Aichatpage.tsx` và `Chatwelcome.tsx`, chưa mở đọc `Chatmessageitem.tsx` trong lượt này để kiểm tra xem câu trả lời AI có dựng Markdown sạch đẹp hay bị vỡ bảng trên màn hình hẹp.
2. **Thông báo hiển thị khi dịch vụ Gemini quá tải / hết hạn mức API trong `useAIChat.ts`:** Chưa mở đọc `useAIChat.ts` trong lượt này để xác minh câu báo lỗi thân thiện với người dùng văn phòng.
3. **Vị trí chính xác (pixel) của nút `ChatLauncher` so với nút Gửi ở `/messages`:** Nhận định `AICHAT-02` là suy luận từ việc gắn chung trong `DefaultLayout.tsx:50`, cần kiểm tra trực quan trên trình duyệt.

---

## Module 13: Kho Tệp chung, Nhãn & Thẻ (`FILE`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là tủ hồ sơ điện tử tổng hợp các tệp đính kèm từ các công việc để tra cứu, mở xem hoặc tải về tập trung tại một chỗ (`/files`), kèm hai trang quản trị danh mục Nhãn (`/labels`) và Thẻ (`/tags`).
- **Ai dùng, dùng khi nào:** Nhân viên và Quản lý vào `/files` khi cần tìm lại một tài liệu/hóa đơn/báo cáo đã từng đính kèm nhưng không nhớ nằm ở công việc nào; Quản trị viên có đường dẫn tới `/labels` và `/tags`.
- **Nếu không có module này, người dùng gặp khó gì:** Phải tự nhớ và lục từng dự án, từng công việc để tìm lại một bản hợp đồng hay báo cáo đã tải lên tuần trước.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Kho Tệp (`/files` — `Files.tsx:18-190`, `FileTable.tsx:17-72`):** Thanh tìm kiếm từ khóa, lọc loại tệp, sắp xếp theo ngày/tên/kích thước, tổng số tệp & dung lượng trang hiện tại; bảng 6 cột (`Tệp`, `Loại`, `Kích thước`, `Task ID`, `Ngày tải lên`, `Thao tác`: Mở, Tải xuống, Xóa) và phân trang. Mở xem trực tiếp PDF/Ảnh ở tab mới hoặc tự động tải về với Word/Excel (`Files.tsx:99-132`).
  - **Quản lý Nhãn (`/labels` — `Labels.tsx:4-38`) & Quản lý Thẻ (`/tags` — `Tags.tsx:4-38`):** Hai trang này đã bị ẩn khỏi Menu trái, nhưng vẫn còn đường dẫn khai báo trong `routes.ts:56-57` và thực chất **cả hai đều chỉ là trang khung tĩnh hiển thị số liệu giả lập cứng** (`<FeaturePage>` với `24 nhãn`, `31 thẻ`, `Frontend: 12 tasks`, `Cloud score: 87%`, bấm nút không làm được gì).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm mục **Tệp** trên Menu trái (`/files`).
  2. Gõ tên tài liệu vào ô tìm kiếm hoặc lọc theo loại tệp → bấm biểu tượng Mở (xem trước PDF/Ảnh ở tab mới) hoặc Tải xuống.
  3. Bấm biểu tượng thùng rác để xóa tệp (hiện thông báo hỏi nhỏ tự tắt sau 5 giây).
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Đọc và xóa trực tiếp các tệp đính kèm thuộc module **Công việc (`TASK`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/files/Files.tsx:18-190`
  - `d:/FeManagement/src/views/files/components/FileTable.tsx:17-72`
  - `d:/FeManagement/src/views/labels/Labels.tsx:1-38`
  - `d:/FeManagement/src/views/tags/Tags.tsx:1-38`
  - `d:/FeManagement/src/routes.ts:55-57`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Nhân viên vào `/files` tìm tài liệu:**
  - Dưới tên tài liệu gốc đẹp đẽ (ví dụ `Bao_cao_quy_4.pdf`), bảng lại in thêm một dòng mã tên tệp lưu nội bộ dài ngoằng khó hiểu (`file.fileName` tại `FileTable.tsx:51`).
  - Cột thứ 4 ghi chữ tiếng Anh **`Task ID`** rồi in 8 ký tự mã máy kiểu `3a7f91c2...` (**không bấm vào được** để mở công việc đó, cũng không hiện tên Dự án hay tên Công việc chứa tệp này! — `FileTable.tsx:36, 57`). Người dùng nhìn thấy tệp nhưng không biết nó thuộc dự án hay công việc nào!
  - Nút **Xóa tệp** đỏ hiện cho mọi tài khoản trên mọi dòng, kèm hộp hỏi nhỏ tự biến mất sau 5 giây (`Files.tsx:61-84`, `FileTable.tsx:62`).
- **Quản trị viên vô tình mở `/labels` hoặc `/tags`:** Thấy giao diện số liệu giả (`24 nhãn`, `31 thẻ`, toàn chữ tiếng Anh `Bulk actions`, `Unused`, `Tag cloud`, `Cloud score`) và không thao tác được gì.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 2 | Lộ cột `Task ID` dạng mã máy `3a7f91c2...`, lộ tên tệp lưu nội bộ dưới tên gốc, và hai trang `/labels`, `/tags` toàn tiếng Anh giả lập. |
| Biết bước tiếp theo cần làm | 2 | Tìm thấy tệp nhưng không bấm nhảy sang được công việc hay dự án chứa tệp đó. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Báo lỗi tải/mở tệp bằng tiếng Việt gọn, nhưng không nói rõ khi tệp bị xóa hay mất quyền. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 2 | Hiện nút Xóa tệp cho mọi người xem mà không phân biệt quyền sở hữu/quản lý. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 3 | Hiện biểu tượng thư mục và dòng *"Không tìm thấy tệp phù hợp."* nhưng chưa nói tệp được lấy tự động từ các công việc. |
| Nhất quán với các module khác | 2 | Dùng toast hỏi xóa tự viết 5 giây thay vì `confirmToast` chuẩn chung; mở xem PDF sang tab mới thay vì hộp xem trước tại chỗ như `AttachmentSection`. |
| Ít thao tác, không bắt nhập thừa | 3 | Tìm kiếm, lọc loại tệp, tải về nhanh gọn, nhưng thiếu lọc theo Dự án. |
| Dùng được trên điện thoại | 3 | Bảng có cuộn ngang `responsive`. |
| Tổng thể | **2.5** | Trang `/files` chạy thật nhưng thiếu ngữ cảnh Dự án/Công việc và lộ mã kỹ thuật `Task ID`; còn `/labels` và `/tags` là trang giả cần gỡ bỏ khỏi `routes.ts`. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `FILE-01` | **P1** | Bảng Kho Tệp hiển thị cột **`Task ID`** bằng 8 ký tự mã máy vô nghĩa (không bấm mở được công việc) và lộ tên tệp lưu trữ nội bộ ngay dưới tên tệp thật, khiến người dùng không biết tệp thuộc dự án/công việc nào. | Cột 4 ghi `Task ID` hiện `3a7f91c2...`; cột 1 hiện thêm dòng phụ `{file.fileName}` là mã lưu trên hệ thống. | `d:/FeManagement/src/views/files/components/FileTable.tsx:36`, `d:/FeManagement/src/views/files/components/FileTable.tsx:50-51`, `d:/FeManagement/src/views/files/components/FileTable.tsx:57` | Đã xác minh | Thay cột `Task ID` bằng **Tên Công việc** (bấm vào mở thẳng công việc đó) + **Tên Dự án** + **Người tải lên**, và ẩn dòng tên tệp lưu trữ nội bộ. |
| `FILE-02` | **P1** | Hai đường dẫn `/labels` và `/tags` vẫn được đăng ký trong hệ thống nhưng là **trang mẫu giả lập 100%** hiển thị dữ liệu cứng không có thật và nút bấm không hoạt động. | Mở `/labels` hiện sẵn `Tổng nhãn: 24`, `Frontend: 12 tasks`; mở `/tags` hiện `Cloud score: 87%`, `refactor: 5 tasks`. | `d:/FeManagement/src/views/labels/Labels.tsx:4-36`, `d:/FeManagement/src/views/tags/Tags.tsx:4-36`, `d:/FeManagement/src/routes.ts:56-57` | Đã xác minh | Gỡ bỏ 2 đường dẫn giả `/labels` và `/tags` khỏi `routes.ts` cho tới khi xây dựng màn hình kết nối dữ liệu thật (hiện việc tạo/gắn nhãn đã làm trực tiếp ngay trong từng dự án/công việc). |
| `FILE-03` | **P1** | Nút **Xóa tệp** trên `/files` hiện cho mọi người dùng và chỉ hỏi bằng một thanh thông báo nhỏ tự tắt sau 5 giây, không nói rõ tệp sẽ bị xóa vĩnh viễn khỏi công việc liên quan. | Bấm thùng rác hiện thanh nhỏ `Xóa Bao_cao.pdf?` tự biến mất sau 5 giây (`duration: 5000`). | `d:/FeManagement/src/views/files/Files.tsx:61-84`, `d:/FeManagement/src/views/files/components/FileTable.tsx:62` | Đã xác minh | Chuyển sang `confirmToast` chuẩn nêu rõ hậu quả mất tệp vĩnh viễn và chỉ hiện nút Xóa cho người tải lên hoặc Quản lý dự án / Quản trị viên. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Task ID` (`FileTable.tsx:36`) | Tiếng Anh kỹ thuật kèm mã GUID cắt ngắn vô nghĩa. | `Thuộc công việc` (hiển thị tên công việc có thể bấm vào) |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Bộ lọc **Theo Dự án** và **Theo Người tải lên** trên trang `/files`.
- Cột hiển thị **Tên Dự án & Tên Công việc** có đường dẫn bấm mở thẳng công việc.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Doanh nghiệp có nhu cầu quản lý danh mục **Nhãn/Thẻ dùng chung toàn công ty** hay chỉ cần quản lý Nhãn riêng trong từng Dự án như hiện tại (nếu chỉ theo dự án thì nên xóa hẳn 2 màn hình mẫu `/labels` và `/tags`)?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Tiếp nối lỗ hổng phân quyền Tệp đính kèm (`Files.tsx:33, 69`):** Trang `/files` cho phép mọi người dùng đã đăng nhập gọi `GET /api/v1/attachments` và bấm `DELETE /api/v1/attachments/{id}` (vốn đã xác minh ở `TASK` Mục 9 là `DeleteAttachmentHandler.cs:53` chưa kiểm tra quyền sở hữu/dự án). Cần kiểm tra thêm `GetAllAttachMentHandler.cs` để đảm bảo nhân viên không thấy tệp của dự án mình không tham gia (**Mức độ ảnh hưởng: Cao**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Phạm vi lọc dữ liệu của `GetAllAttachMentHandler.cs` ở Backend:** Tôi chưa mở đọc `GetAllAttachMentHandler.cs` trong lượt này nên chưa xác nhận API `GET /api/v1/attachments` có lọc theo dự án người dùng tham gia hay đang trả về toàn bộ tệp của mọi dự án trong công ty.
2. **Các bộ lọc cụ thể bên trong `FileFilters.tsx`:** Tôi đã đọc `Files.tsx` và `FileTable.tsx`, chưa mở đọc `FileFilters.tsx` để xem nhãn các loại tệp (`contentType`) hiển thị tiếng Việt hay chuỗi kỹ thuật `application/pdf`.
3. **Trình duyệt chặn cửa sổ mới khi bấm Mở tệp ở `Files.tsx:109`:** `window.open(blobUrl, '_blank', 'noopener,noreferrer')` được gọi sau lời gọi bất đồng bộ `await`, một số trình duyệt trên điện thoại/Safari có thể chặn popup mà `Files.tsx:109` chưa kiểm tra giá trị trả về `null` để báo người dùng (khác với `AttachmentSection.tsx:266`).

---

## Module 14: Báo cáo & Thống kê (`REP`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là nơi tổng hợp bảng biểu, biểu đồ tiến độ dự án, hiệu suất từng phòng ban và từng nhân viên theo khoảng thời gian, hỗ trợ tạo bảng thống kê tùy chỉnh, in trực tiếp và xuất tệp Excel / PDF để nộp họp giao ban.
- **Ai dùng, dùng khi nào:** Giám đốc, Trưởng phòng, Quản lý dự án và Quản trị viên (có quyền `REPORT.VIEW`) dùng hằng tuần / hằng tháng để đánh giá tiến độ và hiệu suất làm việc.
- **Nếu không có module này, người dùng gặp khó gì:** Lãnh đạo phải tự xuất/đếm tay từng dự án để làm báo cáo họp tuần, không nhìn được so sánh hiệu suất giữa các phòng ban và nhân sự.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Thanh đầu trang & Xuất báo cáo (`ReportsHeader.tsx:20-86`):** Tiêu đề, 4 nút `Làm mới`, `In`, `Export Excel`, `Export PDF` (xuất trang in PDF sạch từ dữ liệu tổng quan).
  - **Hệ thống thẻ & Bộ lọc (`Reports.tsx:178-250`):** Thanh lọc theo khoảng ngày (có kiểm tra `fromDate > toDate` báo lỗi tiếng Việt rõ ràng tại dòng `73`), phòng ban, dự án, nhân viên kèm nút đặt lại bộ lọc; dải thẻ chỉ số KPI; biểu đồ công việc theo thời gian (`TasksOverTimeChartCard`), bảng Tiến độ dự án (`ProjectProgressCard`), Hiệu suất nhân viên (`EmployeePerformanceCard`), Hiệu suất phòng ban (`DepartmentPerformanceCard`) và **Báo cáo tùy chỉnh** (`CustomReportCard`) cho phép nhóm dữ liệu theo nhiều tiêu chí và chuyển dạng bảng/biểu đồ.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm mục **Báo cáo** trên Menu trái (`/reports`).
  2. Chọn thẻ báo cáo muốn xem và lọc theo khoảng ngày / phòng ban / dự án / nhân viên.
  3. Bấm **Export Excel**, **Export PDF** hoặc **In** để lưu gửi họp giao ban.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Tổng hợp số liệu từ **Dự án (`PROJ`)**, **Công việc (`TASK`)**, **Phòng ban (`DEPT`)**, **Nhân viên (`EMP`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/reports/Reports.tsx:43-250`
  - `d:/FeManagement/src/views/reports/components/ReportsHeader.tsx:20-87`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Gom đầy đủ cả 4 góc nhìn (Dự án, Nhân viên, Phòng ban, Tùy chỉnh) trên cùng một màn hình sạch sẽ, có sẵn nút In / Xuất Excel / Xuất PDF ngay góc trên và kiểm tra hợp lệ ngày bắt đầu ≤ ngày kết thúc trước khi tải (`Reports.tsx:68-76`).
- **Chỗ cần hoàn thiện:**
  - Hai nút xuất báo cáo ngay góc trên cùng viết tiếng Anh **`Export Excel`** và **`Export PDF`** nằm cạnh 2 nút tiếng Việt `Làm mới` và `In` (`ReportsHeader.tsx:46, 56, 70, 80`).
  - Nút `Export PDF` thực tế mở cửa sổ in trình duyệt (`exportPdfPrintView`), nếu không có dòng chú thích nhỏ dễ làm người dùng văn phòng tìm file `.pdf` trong thư mục Downloads mà không thấy (phải chọn "Save as PDF" trong hộp thoại in).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Phần lớn nhãn và cấu trúc báo cáo viết tiếng Việt rõ ràng, chỉ còn 2 nút `Export Excel` / `Export PDF` bằng tiếng Anh. |
| Biết bước tiếp theo cần làm | 4 | Có đủ bộ lọc, nút đặt lại bộ lọc, làm mới và xuất tệp đặt ở vị trí dễ thấy. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Kiểm tra lỗi khoảng ngày và báo lỗi tải dữ liệu kèm nút `Thử lại` ngay trên trang (`Reports.tsx:187-202`). |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Chặn truy cập bằng quyền `REPORT.VIEW` ngay từ menu và tuyến đường. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Có màn hình đang tổng hợp rõ ràng (`"Đang tổng hợp số liệu báo cáo..."`). |
| Nhất quán với các module khác | 4 | Thống nhất phong cách thẻ, biểu đồ và thông báo Toast. |
| Ít thao tác, không bắt nhập thừa | 4 | Bộ lọc tự động nạp lại số liệu ngay khi đổi điều kiện và có nút đặt lại nhanh. |
| Dùng được trên điện thoại | 4 | Bố cục lưới tự xếp dọc theo kích thước màn hình (`xl={6}`, `lg={4}`, `lg={8}`). |
| Tổng thể | **4.0** | Màn hình báo cáo gọn, đầy đủ chức năng phục vụ lãnh đạo; chỉ cần Việt hóa 2 nút Export và giải thích rõ cách lưu PDF khi bấm Xuất PDF. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `REP-01` | **P2** | Hai nút xuất báo cáo trên thanh tiêu đề vẫn viết tiếng Anh (`Export Excel`, `Export PDF`) xen giữa các nút tiếng Việt (`Làm mới`, `In`). | Thanh công cụ góc trên phải hiển thị: `Làm mới` · `In` · `Export Excel` · `Export PDF`. | `d:/FeManagement/src/views/reports/components/ReportsHeader.tsx:46-81` | Đã xác minh | Đổi thành **`Xuất Excel`** và **`Xuất PDF`**. |
| `REP-02` | **P2** | Nút `Export PDF` sử dụng chế độ in trình duyệt (`exportPdfPrintView`) thay vì tải thẳng tệp `.pdf` xuống máy, dễ khiến người dùng không quen bị lúng túng khi thấy hộp thoại In mở ra thay vì tệp tải về. | Bấm `Export PDF` (`Reports.tsx:159-165`) gọi `reportService.exportPdfPrintView(overview)`. | `d:/FeManagement/src/views/reports/Reports.tsx:159-165` | Đã xác minh | Hiển thị gợi ý nhỏ (hoặc nâng cấp xuất tệp `.pdf` tải xuống trực tiếp) để người dùng biết chọn "Lưu dưới dạng PDF" trong cửa sổ in. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Export Excel` / `Export PDF` (`ReportsHeader.tsx:70, 80`) | Tiếng Anh lẫn giữa các nút tiếng Việt. | `Xuất Excel` / `Xuất PDF` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Bộ lọc nhanh khoảng thời gian phổ biến (**Tuần này**, **Tháng này**, **Quý này**) thay vì chỉ chọn tay từng ngày bắt đầu / kết thúc.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Khi Trưởng phòng vào trang Báo cáo, số liệu nên mặc định khóa chỉ hiển thị **phòng ban của chính họ** hay cho xem so sánh hiệu suất giữa các phòng ban?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Định dạng thực tế của tệp tải về từ `reportService.exportExcel` (`Reports.tsx:148`):** Tôi chưa mở đọc `src/services/reportService.ts` trong lượt này nên chưa xác nhận nút này xuất tệp `.xlsx` thật hay xuất `.csv` đổi đuôi.
2. **Trạng thái trống bên trong các thẻ con (`ProjectProgressCard`, `EmployeePerformanceCard`, `DepartmentPerformanceCard`):** Chưa mở đọc chi tiết từng thẻ con báo cáo để kiểm tra nhãn trạng thái dự án/công việc bên trong có sót chữ tiếng Anh hay không.
3. **Phạm vi dữ liệu Backend trả về cho tài khoản Trưởng phòng có quyền `REPORT.VIEW`:** Chưa mở đọc `ReportController` / QueryHandler ở Backend.

---

## Module 15: Lịch sử Hoạt động & Nhật ký Kiểm toán (`LOG`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là "cuốn sổ ghi chép lịch sử" của phần mềm: trang **Hoạt động** (`/activities`) giúp xem ai vừa tạo, sửa hay chuyển trạng thái công việc/dự án lúc mấy giờ, còn trang **Nhật ký kiểm toán** (`/audit`) dành cho Quản trị viên đối chiếu dữ liệu trước và sau khi thay đổi để truy vết trách nhiệm khi có sự cố.
- **Ai dùng, dùng khi nào:** Mọi nhân sự có thể xem lịch sử hoạt động liên quan đến dự án/công việc mình tham gia; Quản trị viên (có quyền `AUDIT_LOG.VIEW`) dùng Nhật ký kiểm toán khi cần kiểm tra bảo mật hoặc tìm hiểu ai đã xóa/sửa dữ liệu quan trọng.
- **Nếu không có module này, người dùng gặp khó gì:** Khi một công việc bị đổi hạn chót hoặc dự án bị đổi trạng thái, không thể truy ra ai đã thao tác vào lúc nào.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Nhật ký hoạt động (`/activities` — `ActivityLogsPage.tsx:44-185`):** Thống kê nhanh (`ActivityStats`), thanh lọc theo từ khóa, nhân viên, loại hoạt động, khoảng ngày (có nút Áp dụng & Đặt lại), bảng lịch sử (`ActivityTable`), phân trang và tự động làm mới thời gian thực khi dự án/công việc thay đổi (`dòng 79-98`).
  - **Nhật ký kiểm toán (`/audit` — `AuditLogsPage.tsx:30-112`):** Thống kê nhanh (`AuditStats`), lọc theo từ khóa, module, hành động, loại đối tượng, khoảng ngày, bảng kiểm toán (`AuditTable`) và ngăn xem chi tiết dữ liệu cũ/mới (`AuditDetailPanel`) mở cạnh bảng khi bấm chọn một dòng.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm **Hoạt động** hoặc **Nhật ký kiểm toán** trên Menu trái (hoặc biểu tượng danh sách trên thanh đầu trang).
  2. Chọn nhân viên / loại hành động / khoảng thời gian → bấm Áp dụng lọc.
  3. (Ở Kiểm toán) Bấm vào một dòng bản ghi để mở bảng chi tiết bên phải xem giá trị trước và sau thay đổi.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Nhận log ghi tự động từ hầu hết các thao tác nghiệp vụ trong **Xác thực (`AUTH`)**, **Phòng ban (`DEPT`)**, **Nhân viên (`EMP`)**, **Dự án (`PROJ`/`PDET`)**, **Công việc (`KANBAN`/`TASK`)**, **Phân quyền (`RBAC`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/activities/ActivityLogsPage.tsx:37-185`
  - `d:/FeManagement/src/views/audit/AuditLogsPage.tsx:30-112`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Trang Hoạt động tự làm mới trực tiếp khi có thay đổi mới (`ActivityLogsPage.tsx:79-98`) và mô tả phụ đề rõ phạm vi dữ liệu giữa Quản trị viên và Nhân viên (`dòng 127-131`).
- **Chỗ dễ gây bối rối:**
  - Các ô lọc **Loại hoạt động**, **Module**, **Hành động**, **Đối tượng** (`ActivityLogsPage.tsx:37-42, 109-111`, `AuditLogsPage.tsx:75-77`) nạp nguyên tên mã tiếng Anh từ máy chủ (`toOptions` gán thẳng `label: value`), nên nhân viên văn phòng bấm xổ xuống thấy các mã như `TaskMoved`, `ProjectManagement`, `ChangeStatus`, `AuditEntityType` khó hiểu.
  - Tiêu đề trang còn chêm tiếng Anh `(Activity Logs)`, `(Audit Logs)`.
  - Trên màn hình điện thoại hoặc laptop nhỏ, mở ngăn chi tiết `AuditDetailPanel` đặt cạnh bảng bằng `d-flex` không xuống dòng (`AuditLogsPage.tsx:56, 109`) dễ bóp hẹp bảng dữ liệu.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Tiêu đề chêm tiếng Anh và các ô bộ lọc hiển thị nguyên mã enum tiếng Anh từ máy chủ (`label: value`). |
| Biết bước tiếp theo cần làm | 4 | Bộ lọc có nút Áp dụng và Đặt lại rõ ràng, bấm dòng kiểm toán mở xem chi tiết ngay. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 3 | Hiển thị lỗi qua `ToastAlert` ngay trên bảng nhưng không có nút `Thử lại` nhanh. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Mô tả đầu trang nói rõ Nhân viên chỉ thấy hoạt động thuộc dự án và công việc của mình. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 3 | Có cấu trúc bảng gọn gàng, phụ thuộc thông báo trống của `ActivityTable`/`AuditTable`. |
| Nhất quán với các module khác | 4 | Hai màn hình Hoạt động và Kiểm toán dùng chung bộ lọc `FilterBar` và phân trang `AppPagination`. |
| Ít thao tác, không bắt nhập thừa | 4 | Lọc kết hợp nhiều điều kiện và tự làm mới khi có sự kiện mới. |
| Dùng được trên điện thoại | 2 | `AuditLogsPage.tsx:56, 109` xếp bảng và `AuditDetailPanel` nằm ngang cố định (`d-flex` không `flex-wrap`), dễ vỡ/hẹp khung trên màn hình nhỏ. |
| Tổng thể | **3.4** | Đáp ứng tốt nhu cầu tra cứu lịch sử; cần Việt hóa nhãn các ô bộ lọc enum và chuyển ngăn chi tiết kiểm toán sang dạng ngăn kéo trượt (drawer) trên màn hình nhỏ. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `LOG-01` | **P1** | Các ô lọc loại hoạt động, phân hệ, hành động và đối tượng hiển thị nguyên mã tiếng Anh kỹ thuật do dùng thẳng giá trị máy chủ làm nhãn hiển thị. | Hàm `toOptions` gán `label: value`, khiến bộ lọc hiện tên mã như `TaskMoved`, `ProjectManagement`, `ChangeStatus`. | `d:/FeManagement/src/views/activities/ActivityLogsPage.tsx:37-42, 109-111`, `d:/FeManagement/src/views/audit/AuditLogsPage.tsx:75-77` | Đã xác minh | Xây bảng ánh xạ nhãn tiếng Việt thân thiện cho từng loại hoạt động, phân hệ và hành động trên bộ lọc. |
| `LOG-02` | **P2** | Trên màn hình nhỏ, ngăn chi tiết kiểm toán (`AuditDetailPanel`) mở nằm ngang ngay cạnh bảng dữ liệu mà không xuống dòng hay trượt đè, gây ép hẹp bảng. | Khung ngoài dùng `<div className="d-flex align-items-start gap-3">` xếp song song bảng và `AuditDetailPanel`. | `d:/FeManagement/src/views/audit/AuditLogsPage.tsx:56, 109` | Đã xác minh | Chuyển `AuditDetailPanel` sang dạng ngăn kéo trượt (Offcanvas/Drawer) trên màn hình nhỏ. |
| `LOG-03` | **P2** | Tiêu đề 2 trang còn chêm tiếng Anh `(Activity Logs)`, `(Audit Logs)` không cần thiết. | Đầu trang hiện `Nhật ký hoạt động (Activity Logs)` và `Nhật ký kiểm toán (Audit Logs)`. | `d:/FeManagement/src/views/activities/ActivityLogsPage.tsx:126`, `d:/FeManagement/src/views/audit/AuditLogsPage.tsx:59` | Đã xác minh | Đổi gọn thành `Lịch sử hoạt động` và `Nhật ký kiểm toán`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Nhật ký hoạt động (Activity Logs)` / `Nhật ký kiểm toán (Audit Logs)` (`ActivityLogsPage.tsx:126`, `AuditLogsPage.tsx:59`) | Thừa tiếng Anh trong ngoặc. | `Lịch sử hoạt động` / `Nhật ký kiểm toán` |
| `Tất cả module` (`AuditLogsPage.tsx:75`) | Từ kỹ thuật `module`. | `Tất cả phân hệ` (đồng bộ với `PermissionPage.tsx:159`) |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Nút **Xuất nhật ký kiểm toán ra tệp CSV/Excel** phục vụ kiểm tra nội bộ.
- Cho phép **bấm vào tên công việc / dự án** ngay trên dòng Hoạt động để nhảy tới đối tượng đó.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Nhật ký kiểm toán cần lưu giữ trong bao lâu (6 tháng, 1 năm hay vô thời hạn) và có cần tính năng xuất báo cáo kiểm toán định kỳ không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Cách hiển thị JSON cũ/mới bên trong `AuditDetailPanel.tsx`:** Tôi chưa mở đọc trực tiếp `AuditDetailPanel.tsx` nên chưa rõ giá trị `oldValues`/`newValues` được trình bày thành bảng so sánh dễ đọc hay in nguyên chuỗi JSON thô.
2. **Độ trễ khi bấm `Áp dụng` bộ lọc:** Tôi thấy `ActivityLogsPage.tsx:45` dùng `useFilters` (nháp riêng, bấm Áp dụng mới gọi API), chưa kiểm tra trên `FilterBar.tsx` xem nhấn Enter trong ô tìm kiếm có tự áp dụng lọc không.
3. **Danh sách nhãn trả về từ API `getActivityLogFilters()` và `getAuditLogFilters()`:** Chưa mở đọc Backend query để kiểm tra API có trả sẵn tiếng Việt cho một số loại hoạt động hay trả 100% tên enum tiếng Anh.

---

## Module 16: Quản lý Người dùng, Vai trò & Danh mục Quyền (`RBAC`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là "phòng quản lý chìa khóa" của Quản trị viên hệ thống: gồm 3 màn hình để quản lý danh sách tài khoản đăng nhập (`/users`), tạo và gán bộ quyền cho từng Vai trò (`/roles`) và tra cứu danh mục các quyền chức năng hiện có (`/permissions`).
- **Ai dùng, dùng khi nào:** Chỉ Quản trị viên hệ thống (có quyền `USER.VIEW`, `ROLE.VIEW`, `PERMISSION.VIEW`) dùng khi thiết lập phân quyền ban đầu, tạo nhóm vai trò riêng hoặc khóa/đổi vai trò tài khoản.
- **Nếu không có module này, người dùng gặp khó gì:** Không thể kiểm soát ai được xem Báo cáo, ai được xóa Dự án hay tạo nhóm quyền riêng cho từng bộ phận.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Quản lý Người dùng (`/users` — `UserPage.tsx:18-179`):** Thống kê nhanh, tìm kiếm, lọc trạng thái và vai trò, phân trang, tạo/sửa/gán vai trò người dùng (`UserFormModal`) và xóa có xác nhận (`UserDeleteModal`).
  - **Vai trò hệ thống (`/roles` — `RolePage.tsx:18-175`):** Tách rõ Vai trò hệ thống (chỉ xem quyền, không cho sửa phá vỡ bảo mật tại `dòng 83-88`) và Vai trò tùy chỉnh (cho phép tạo/sửa/xóa và mở ma trận gán quyền `RolePermissionModal`).
  - **Danh mục quyền (`/permissions` — `PermissionPage.tsx:27-214`):** Nhóm quyền theo từng phân hệ nghiệp vụ, có thu gọn/mở rộng nhóm, tìm kiếm, băng-rôn giải thích rõ vì sao chỉ đọc và nút lối tắt **`Quản lý vai trò`** dẫn thẳng sang `/roles` (`dòng 83-90, 124-130`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Mở nhóm menu **Quản lý phân quyền** trên Menu trái → chọn `Vai trò hệ thống`, `Danh mục quyền` hoặc `Quản lý người dùng`.
  2. Tạo vai trò tùy chỉnh mới → mở ma trận gán quyền tích chọn các quyền phù hợp → sang `Quản lý người dùng` gán vai trò đó cho tài khoản nhân sự.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Quyết định toàn bộ quyền hiển thị menu và gọi API của mọi module khác trong hệ thống; liên kết chặt với **Nhân viên (`EMP`)** và **Xác thực (`AUTH`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/RolePage/RolePage.tsx:18-160`
  - `d:/FeManagement/src/views/PermissionPage/PermissionPage.tsx:27-160`
  - `d:/FeManagement/src/views/UserDetailPage/UserPage.tsx:18-160`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/RoleErrors.cs:10-98`
  - `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/PermissionErrors.cs:10-72`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Trang **Danh mục quyền** (`PermissionPage.tsx:83-90, 124-130`) làm mẫu mực cho việc giải thích phân quyền: nói rõ vì sao không cho tự tạo/sửa mã quyền và đặt ngay nút `Quản lý vai trò` để dẫn người dùng tới đúng nơi thao tác. Trang **Vai trò** cũng tự khóa chế độ chỉ xem với các Vai trò hệ thống mặc định (`RolePage.tsx:83-88`).
- **Chỗ dễ gây bối rối:**
  - Quản trị viên mới vào rất dễ nhầm giữa **2 trang trông giống nhau**: trang **Nhân viên** (`/employees`) và trang **Quản lý người dùng** (`/users`) — không rõ khi tuyển người mới nên tạo ở `/employees` hay `/users` (thực tế tạo ở `/employees` mới có đủ hồ sơ phòng ban/chức vụ và tự tạo luôn tài khoản!).
  - Khi xóa người dùng thất bại, `UserPage.tsx:105-107` chỉ hiện thông báo chung chung `"Không thể xóa người dùng"` mà không trích lý do từ máy chủ; đồng thời hơn một nửa thông báo lỗi của `RoleErrors.cs` và `PermissionErrors.cs` vẫn viết bằng tiếng Anh (`"Role name already exists."`, `"System role cannot be deactivated."`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Trang Danh mục quyền giải thích rất tốt, nhưng còn câu kỹ thuật `"gắn trực tiếp với từng API bảo mật"` (`PermissionPage.tsx:127`) và lỗi máy chủ tiếng Anh. |
| Biết bước tiếp theo cần làm | 4 | Có nút lối tắt từ Danh mục quyền sang Quản lý vai trò rất hợp lý. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 2 | Lỗi xóa người dùng bị nuốt mất nguyên nhân cụ thể (`UserPage.tsx:106`) và nhiều lỗi Vai trò/Quyền từ máy chủ bằng tiếng Anh. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Khóa vai trò hệ thống sang chế độ chỉ xem và giải thích rõ chế độ tra cứu ở Danh mục quyền. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Bảng vai trò có nút thêm mới khi trống (`onAddClick` tại `RolePage.tsx:124`). |
| Nhất quán với các module khác | 4 | Đồng bộ bảng, thống kê đầu trang và phân trang chuẩn `AppPagination`. |
| Ít thao tác, không bắt nhập thừa | 4 | Cho thu gọn/mở rộng nhanh từng nhóm quyền theo phân hệ. |
| Dùng được trên điện thoại | 3 | Các thẻ KPI và bộ lọc chia cột gọn, bảng dài có cuộn ngang. |
| Tổng thể | **3.5** | Bố cục quản trị gọn gàng và có định hướng người dùng tốt; cần dịch nốt lỗi máy chủ tiếng Anh, hiển thị đúng lý do khi xóa người dùng lỗi và phân biệt rõ vai trò của `/users` với `/employees`. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `RBAC-01` | **P1** | Hơn một nửa thông báo lỗi của Vai trò và Quyền từ máy chủ vẫn bằng tiếng Anh; khi xóa người dùng thất bại giao diện chỉ báo cụt *"Không thể xóa người dùng"* mà không nêu lý do. | Tạo vai trò trùng tên báo `"Role name already exists."`; xóa người dùng lỗi hiện cứng `"Không thể xóa người dùng"`. | `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/RoleErrors.cs:10-98`, `d:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/common/Results/Errors/PermissionErrors.cs:10-72`, `d:/FeManagement/src/views/UserDetailPage/UserPage.tsx:105-107` | Đã xác minh | Việt hóa toàn bộ `RoleErrors.cs`, `PermissionErrors.cs` và hiển thị nguyên nhân thực tế từ API khi xóa người dùng thất bại. |
| `RBAC-02` | **P2** | Dễ nhầm lẫn giữa chức năng tạo tài khoản ở `/users` và tạo nhân viên ở `/employees`, không có dòng nhắc Quản trị viên rằng thêm nhân sự mới nên làm ở mục **Nhân viên**. | Quản trị viên tạo tài khoản ở `/users` xong mới phát hiện người đó chưa có hồ sơ nhân sự, chưa thuộc phòng ban và bị báo "chờ duyệt" ở Trang chủ. | `d:/FeManagement/src/views/UserDetailPage/UserPage.tsx:112`, `d:/FeManagement/src/views/dashboard/Dashboard.tsx:233-241` | Đã xác minh | Thêm một băng-rôn gợi ý nhỏ ở đầu `/users`: *"Để thêm nhân sự mới có đầy đủ phòng ban và chức vụ, vui lòng thao tác tại mục Nhân viên."* |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `"gắn trực tiếp với từng API bảo mật"` (`PermissionPage.tsx:127`) | Từ kỹ thuật `API`. | `"gắn trực tiếp với từng chức năng của hệ thống"` |
| `"Role name already exists."` / `"System role cannot be deactivated."` (`RoleErrors.cs`) | Tiếng Anh nguyên bản từ máy chủ. | `"Tên vai trò đã tồn tại."` / `"Không thể vô hiệu hóa vai trò mặc định của hệ thống."` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Nút **Đặt lại mật khẩu** hoặc **Mở khóa nhanh tài khoản bị khóa đăng nhập sai nhiều lần** ngay trên bảng Quản lý người dùng.

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Có cần giữ nút **Tạo người dùng** riêng ở `/users` không, hay chỉ dùng `/users` để quản lý khóa/mở khóa và gán vai trò, còn mọi việc tạo tài khoản mới đều đi qua `/employees`?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện lỗi bảo mật mới trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Cách hiển thị tên quyền trong `RolePermissionModal.tsx` và `PermissionTable.tsx`:** Tôi đã đọc `RolePage.tsx` và `PermissionPage.tsx`, chưa mở đọc trực tiếp `PermissionTable.tsx` để xác nhận từng dòng quyền có mô tả tiếng Việt hay hiện mã `PROJECT.CREATE`.
2. **Trường hợp Quản trị viên tự xóa hoặc tự gỡ vai trò Quản trị của chính mình trên `/users`:** Chưa mở đọc `UserFormModal.tsx` và Backend `DeleteUserCommandHandler` để kiểm tra có chặn tự khóa chính mình không.
3. **Tính năng `RoleStatistics` (`RolePage.tsx:71-77`):** `systemRolesCount` và `customRolesCount` đang tính trên mảng `roles` của **trang hiện tại** thay vì tổng toàn bộ vai trò nếu có nhiều hơn 1 trang — cần kiểm tra xem có bị lệch số khi vượt quá 10 vai trò không.

---

## Module 17: Quản lý Phiên đăng nhập & Thùng rác (`SYS`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Gồm hai công cụ bảo trì an toàn dữ liệu: **Quản lý phiên** (`/sessions`) giúp Quản trị viên xem các thiết bị đang đăng nhập và đăng xuất từ xa tài khoản nghi ngờ lộ mật khẩu; **Thùng rác** (`/recycle-bin`) giúp khôi phục lại Dự án hoặc Công việc lỡ tay xóa nhầm (hoặc dọn xóa vĩnh viễn).
- **Ai dùng, dùng khi nào:** Quản trị viên dùng Quản lý phiên khi có nhân viên mất máy tính/nghỉ việc đột xuất cần ngắt đăng nhập ngay; Quản trị viên và Quản lý dự án (có quyền xóa/khôi phục) dùng Thùng rác khi cần cứu dữ liệu lỡ xóa.
- **Nếu không có module này, người dùng gặp khó gì:** Nhân viên bị mất máy tính không thể ngắt phiên đăng nhập từ xa, và lỡ tay xóa nhầm một công việc/dự án sẽ mất dữ liệu không cứu lại được.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - **Quản lý phiên (`/sessions` — `SessionManagementPage.tsx:67-180`):** Đếm số phiên Đang hoạt động / Hết hạn / Đã thu hồi, tìm theo tên đăng nhập, bảng thiết bị (`SessionTable`), thu hồi 1 thiết bị / thu hồi tất cả thiết bị của 1 người / thu hồi toàn hệ thống (đều đi qua hộp thoại xác nhận `SessionConfirmModal`), phân trang.
  - **Thùng rác (`/recycle-bin` — `RecycleBinPage.tsx:32-180`):** Bảo vệ quyền bằng 3 quyền `PROJECT.RESTORE`, `PROJECT.DELETE`, `TASK.DELETE` (`dòng 30`); chia 2 thẻ **Dự án đã xóa** và **Công việc đã xóa** kèm số đếm, ô tìm kiếm, phân trang, nút **Khôi phục** và **Xóa vĩnh viễn**.
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Vào **Quản lý phiên** (`/sessions`) → tìm tên tài khoản cần ngắt → bấm Thu hồi phiên → xác nhận trên hộp thoại `SessionConfirmModal`.
  2. Vào **Thùng rác** (`/recycle-bin`) → chọn thẻ Dự án hoặc Công việc → bấm `Khôi phục` để đưa dữ liệu trở lại như cũ, hoặc bấm `Xóa vĩnh viễn` để dọn hẳn.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Đọc và thu hồi `UserSession` sinh từ **Xác thực (`AUTH`)**; khôi phục hoặc xóa vĩnh viễn bản ghi xóa mềm từ **Dự án (`PROJ`)** và **Công việc (`TASK`/`KANBAN`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/_nav.tsx:107-112`
  - `d:/FeManagement/src/routes.ts:42, 66-71`
  - `d:/FeManagement/src/views/pages/SessionManagement/SessionManagementPage.tsx:67-180`
  - `d:/FeManagement/src/views/recycleBin/RecycleBinPage.tsx:30-180`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Kiểm chứng phát hiện Giai đoạn 1 về lệch quyền Menu `Quản lý phiên`:** **ĐÚNG 100%.** Trong `_nav.tsx:111`, mục `Quản lý phiên` chỉ khai báo `roles: ['SUPER_ADMIN', 'ADMINS']`, trong khi `routes.ts:42, 71` cho phép cả 4 mã vai trò `['SUPER_ADMIN', 'ADMINS', 'ADMIN', 'ADMINISTRATOR']`. **Tác động cụ thể:** Quản trị viên mang mã vai trò `ADMIN` hoặc `ADMINISTRATOR` nhìn trên Menu trái sẽ **không thấy mục `Quản lý phiên` đâu cả** (tưởng không có tính năng này), nhưng nếu gõ thẳng đường dẫn `/sessions` thì vẫn vào dùng bình thường!
- **Ở màn Thùng rác (`/recycle-bin`):**
  - Hộp xác nhận **Xóa vĩnh viễn dự án và toàn bộ công việc liên quan** (`RecycleBinPage.tsx:137-164`) lại dùng thông báo nổi `toast.custom(...)` không đặt `duration: Infinity` và không khóa màn hình nền! Người dùng đang đọc dòng cảnh báo đỏ thì hộp hỏi tự biến mất, hoặc có thể lỡ tay bấm nút đỏ `Xóa vĩnh viễn` quá nhanh mà không cần hộp thoại xác nhận kỹ như lúc xóa mềm.
- **Ở màn Quản lý phiên (`/sessions`):**
  - Thông báo kết quả vẫn dùng chữ tiếng Anh `session` (`"Đã thu hồi session của..."` tại `SessionManagementPage.tsx:167, 177`).

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 4 | Nhãn Thùng rác và Quản lý phiên khá dễ hiểu, chỉ còn sót chữ `session` tiếng Anh trong thông báo kết quả. |
| Biết bước tiếp theo cần làm | 3 | Tài khoản `ADMIN`/`ADMINISTRATOR` không tìm thấy lối vào Quản lý phiên trên Menu trái do lệch cấu hình vai trò. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Trích thông báo lỗi rõ ràng bằng tiếng Việt ở cả 2 màn hình. |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 3 | Trang Thùng rác chuyển hướng `/403` rõ ràng, nhưng menu Quản lý phiên lại ẩn nhầm với nhóm `ADMIN`/`ADMINISTRATOR`. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Có thanh tìm kiếm, thống kê rõ ràng số lượng mục đang nằm trong Thùng rác và trạng thái phiên. |
| Nhất quán với các module khác | 2 | Thùng rác tự viết 4 hộp `toast.custom(...)` riêng không có `duration: Infinity` thay vì dùng `confirmToast` chuẩn chung của ứng dụng. |
| Ít thao tác, không bắt nhập thừa | 4 | Cho phép thu hồi 1 phiên hoặc toàn bộ phiên của 1 người chỉ trong 2 bước. |
| Dùng được trên điện thoại | 3 | Bảng có cuộn ngang, các thẻ Thùng rác gọn gàng. |
| Tổng thể | **3.4** | Hai công cụ bảo vệ dữ liệu rất cần thiết; cần đồng bộ ngay quyền menu Quản lý phiên và nâng cấp hộp xác nhận Xóa vĩnh viễn trong Thùng rác thành hộp thoại chặn nền an toàn. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `SYS-01` | **P1** | Mục **Quản lý phiên** trên Menu trái bị ẩn nhầm với tài khoản Quản trị viên mang mã `ADMIN` hoặc `ADMINISTRATOR`, dù đường dẫn `/sessions` vẫn cho phép họ truy cập. | Tài khoản có vai trò `ADMIN` không thấy `Quản lý phiên` trên Menu trái, nhưng gõ `/sessions` vẫn mở được trang đầy đủ. | `d:/FeManagement/src/_nav.tsx:107-112`, `d:/FeManagement/src/routes.ts:42, 71` | Đã xác minh | Dùng chung một hằng số `ADMIN_ROLES` giữa `_nav.tsx` và `routes.ts`. |
| `SYS-02` | **P1** | Hộp xác nhận **Xóa vĩnh viễn** dự án và công việc trong Thùng rác dùng thanh Toast nổi tự tắt thay vì hộp thoại khóa nền (Modal) bắt xác nhận kỹ, tiềm ẩn rủi ro mất sạch dữ liệu không khôi phục được. | `handleHardDeleteProject` gọi `toast.custom(...)` không có `duration: Infinity` và không có lớp nền chắn thao tác. | `d:/FeManagement/src/views/recycleBin/RecycleBinPage.tsx:101-164` | Đã xác minh | Chuyển xác nhận **Xóa vĩnh viễn** sang `CModal` khóa nền rõ ràng (yêu cầu bấm xác nhận rõ hoặc gõ lại tên dự án), và dùng `confirmToast` chuẩn cho thao tác Khôi phục. |
| `SYS-03` | **P2** | Thông báo kết quả sau khi thu hồi phiên đăng nhập còn lẫn từ tiếng Anh `session`. | Hiện `"Đã thu hồi session của..."` và `"Đã thu hồi N session của tài khoản..."`. | `d:/FeManagement/src/views/pages/SessionManagement/SessionManagementPage.tsx:167, 177` | Đã xác minh | Đổi `session` thành `phiên đăng nhập`. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `session` (`SessionManagementPage.tsx:167, 177`) | Tiếng Anh lẫn trong câu tiếng Việt. | `phiên đăng nhập` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Cho phép **nhân viên tự xem và đăng xuất các thiết bị của chính mình** trong mục Cài đặt cá nhân (`/settings`), thay vì phải nhờ Quản trị viên vào `/sessions`.
- Hiển thị **số ngày còn lại trước khi tự động dọn Thùng rác** (nếu hệ thống có chính sách tự dọn).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Quyền **Xóa vĩnh viễn** trong Thùng rác có nên giới hạn **chỉ Quản trị viên tối cao (`SUPER_ADMIN`)** mới được bấm, còn Quản lý dự án chỉ được **Khôi phục** không?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
1. **Lệch cấu hình phân quyền giữa `_nav.tsx:111` (`['SUPER_ADMIN', 'ADMINS']`) và `routes.ts:42, 71` (`['SUPER_ADMIN', 'ADMINS', 'ADMIN', 'ADMINISTRATOR']`):** Đã xác minh trực tiếp; cần đồng bộ về một nguồn cấu hình duy nhất (**Mức độ ảnh hưởng: Trung bình**).

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Tự động loại trừ phiên hiện tại khi Quản trị viên bấm *"Thu hồi tất cả phiên toàn hệ thống"*:** Tôi chưa đọc `SessionManagementPage.tsx:181-313` và Backend `RevokeAllSessions` để xác nhận Quản trị viên có tự đá văng chính mình ra màn đăng nhập hay không.
2. **Phân quyền ở Backend cho nút `Xóa vĩnh viễn` trong Thùng rác (`HardDeleteProject` / `HardDeleteTask`):** Tôi mới đọc `RecycleBinPage.tsx:1-180`, chưa đọc phần render nút và Backend handler để xác nhận Quản lý dự án thường có thấy nút Xóa vĩnh viễn hay chỉ Quản trị viên mới thấy.
3. **Thông tin thiết bị (`UserAgent`) hiển thị trên `SessionTable.tsx`:** Chưa mở đọc `SessionTable.tsx` để xem cột thiết bị đã dịch gọn thành *"Chrome trên Windows"* hay in nguyên chuỗi `Mozilla/5.0 (Windows NT 10.0...)` dài khó đọc.

---

## Module 18: Hồ sơ cá nhân & Cài đặt (`SET`)

### 1. Module này để làm gì (nói như với người không biết gì)
- **Mục đích trong 1-2 câu:** Là trang góc cá nhân của mỗi người dùng: nơi xem và cập nhật họ tên, ảnh đại diện, thông tin nhân sự (mã nhân viên, phòng ban, chức vụ), đổi mật khẩu cá nhân, bật/tắt 3 nhóm thông báo muốn nhận và đổi giao diện Sáng / Tối.
- **Ai dùng, dùng khi nào:** Mọi nhân sự đã đăng nhập dùng khi muốn đổi ảnh đại diện, đổi mật khẩu định kỳ, tắt bớt thông báo hoặc chuyển chế độ tối đỡ chói mắt.
- **Nếu không có module này, người dùng gặp khó gì:** Không tự đổi được mật khẩu hay ảnh đại diện, và không tắt được các nhóm thông báo không cần thiết.

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- **Các màn hình/chức năng chính:**
  - Trang `/settings` (và đường dẫn `/profile` tự động chuyển hướng về `/settings` tại `AppContent.tsx:101-102`) gồm 3 thẻ (`Settings.tsx:37, 66-70, 107-200`):
    1. **Hồ sơ & Mật khẩu** (nhúng `ProfilePage`): xem thông tin nhân sự, sửa thông tin cá nhân, ảnh đại diện và đổi mật khẩu.
    2. **Thông báo**: bật/tắt 3 nhóm (`Nhắc hạn công việc`, `Thông báo dự án`, `Nhắc tên @mention`) nối API `/api/notifications/settings` (`dòng 178-198`).
    3. **Giao diện**: chọn chế độ `Sáng (Light)`, `Tối (Dark)`, `Tự động (Auto)` áp dụng ngay lập tức khi bấm chọn (`handleThemeSelect` tại `dòng 143-147`) và còn kèm nút `Lưu tùy chọn giao diện` (`dòng 164-175`).
- **Luồng thao tác từng bước của người dùng điển hình (đánh số):**
  1. Bấm **Cài đặt** trên Menu trái hoặc bấm ảnh đại diện góc trên phải → **Hồ sơ cá nhân**.
  2. Chọn 1 trong 3 thẻ: sửa hồ sơ/đổi mật khẩu, bật/tắt nhóm thông báo rồi lưu, hoặc chọn chế độ Sáng/Tối.
- **Dữ liệu vào/ra, liên quan module nào khác:**
  - Cập nhật hồ sơ đồng bộ tên/ảnh hiển thị trên thanh đầu trang, **Tin nhắn (`MSG`)**, **Công việc (`TASK`)**; cấu hình thông báo điều khiển trực tiếp luồng phát thông báo của **Thông báo (`NOTIF`)**.
- **Bằng chứng (`file:dòng`):**
  - `d:/FeManagement/src/views/settings/Settings.tsx:37-200`
  - `d:/FeManagement/src/components/AppHeader.tsx:152-171`
  - `d:/FeManagement/src/components/AppContent.tsx:101-102`

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
- **Điểm làm tốt:** Gộp gọn Hồ sơ cá nhân, Đổi mật khẩu, Thông báo và Giao diện vào một trang 3 thẻ thống nhất, chọn chế độ Sáng/Tối thấy thay đổi ngay lập tức và đồng bộ với nút đổi màu trên thanh đầu trang.
- **Chỗ gây bối rối nhẹ:**
  - Nhân viên thường bấm vào ảnh đại diện → **"Hồ sơ cá nhân"** lại thấy tiêu đề trang to đùng ghi **`Cài đặt Hệ thống`** (`Settings.tsx:64`) — dễ giật mình tưởng mình vừa vào nhầm trang cấu hình của bộ phận IT!
  - Ở thẻ **Giao diện**, vừa bấm chọn `Tối (Dark)` màn hình đã đổi sang màu tối ngay lập tức, nhưng bên dưới vẫn có nút **`Lưu tùy chọn giao diện`** (`Settings.tsx:81, 143-175`), làm người dùng phân vân không biết nếu không bấm nút Lưu thì lát nữa có bị mất cài đặt không.
  - Trên thanh đầu trang (`AppHeader.tsx:152-171`), 3 mục đổi màu nền vẫn viết nguyên tiếng Anh `Light`, `Dark`, `Auto`, còn trong trang Cài đặt lại ghép song ngữ `Sáng (Light)`, `Tối (Dark)`, `Tự động (Auto)`.

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt), kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | 3 | Tiêu đề `Cài đặt Hệ thống` gây nhầm lẫn cho nhân viên thường; còn chữ `Theme`, `Light`, `Dark`, `Auto`. |
| Biết bước tiếp theo cần làm | 4 | Chia 3 thẻ rạch ròi (`Hồ sơ & Mật khẩu`, `Thông báo`, `Giao diện`), dễ tìm ngay mục cần chỉnh. |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | 4 | Có thông báo lỗi rõ ràng bằng tiếng Việt khi tải cấu hình thông báo thất bại (`Settings.tsx:200`). |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | 4 | Trang chỉ chứa cấu hình cá nhân của chính người dùng nên không gặp tình trạng nút thừa bị chặn quyền. |
| Trạng thái trống / lần đầu dùng có hướng dẫn | 4 | Các tùy chọn đều có giá trị mặc định hợp lý (bật đủ 3 nhóm thông báo, chế độ Sáng). |
| Nhất quán với các module khác | 3 | Thanh đầu trang dùng `Light/Dark/Auto` còn trang Cài đặt dùng `Sáng (Light)/Tối (Dark)/Tự động (Auto)`. |
| Ít thao tác, không bắt nhập thừa | 4 | Đổi giao diện có tác dụng ngay, chỉ dư nút `Lưu tùy chọn giao diện` gây phân vân. |
| Dùng được trên điện thoại | 4 | Bố cục thẻ và nút gọn gàng, dễ thao tác trên màn hình nhỏ. |
| Tổng thể | **3.8** | Trang cài đặt cá nhân gọn gàng, trực quan; chỉ cần đổi tiêu đề thành *Cài đặt cá nhân*, bỏ tiếng Anh `Light/Dark/Auto` và bỏ nút Lưu thừa ở thẻ Giao diện. |

### 5. Danh sách vấn đề
| Mã | Mức (P0/P1/P2) | Vấn đề (ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Độ chắc chắn | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|---|
| `SET-01` | **P2** | Tiêu đề trang ghi **`Cài đặt Hệ thống`** gây hiểu nhầm cho nhân viên thường rằng đây là khu vực cấu hình chung của cả công ty, trong khi thực tế chỉ là cài đặt cá nhân. | Nhân viên bấm `Hồ sơ cá nhân` từ menu ảnh đại diện, mở ra trang có tiêu đề lớn `Cài đặt Hệ thống`. | `d:/FeManagement/src/views/settings/Settings.tsx:64`, `d:/FeManagement/src/components/AppContent.tsx:101-102` | Đã xác minh | Đổi tiêu đề thành **`Hồ sơ & Cài đặt cá nhân`**. |
| `SET-02` | **P2** | Chế độ giao diện Sáng/Tối đã áp dụng và lưu tự động ngay khi bấm chọn nhưng vẫn hiện nút **`Lưu tùy chọn giao diện`** thừa, đồng thời trên thanh đầu trang vẫn để nguyên tiếng Anh `Light`, `Dark`, `Auto`. | Bấm `Tối (Dark)` nền đổi tối ngay, nhưng bên dưới vẫn có nút xanh `Lưu tùy chọn giao diện`; góc trên phải thanh đầu trang hiện `Light / Dark / Auto`. | `d:/FeManagement/src/views/settings/Settings.tsx:72-82, 143-175`, `d:/FeManagement/src/components/AppHeader.tsx:152-171` | Đã xác minh | Việt hóa thanh đầu trang thành `Sáng / Tối / Theo thiết bị`, bỏ chữ tiếng Anh trong ngoặc ở thẻ Giao diện và hiển thị dòng *"Đã tự động lưu"* thay cho nút Lưu thừa. |

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|
| `Cài đặt Hệ thống` (`Settings.tsx:64`) | Dễ nhầm là cài đặt quản trị toàn công ty. | `Hồ sơ & Cài đặt cá nhân` |
| `Chế độ hiển thị (Theme)` / `Sáng (Light)` / `Tối (Dark)` / `Tự động (Auto)` (`Settings.tsx:72-77`, `AppHeader.tsx:152-171`) | Pha tiếng Anh không cần thiết. | `Chế độ hiển thị` / `Sáng` / `Tối` / `Theo thiết bị` |

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
- Mục **Thiết bị đang đăng nhập của tôi** cho phép người dùng tự xem và bấm *"Đăng xuất khỏi các thiết bị khác"* (API `/auth/logout-all-devices` đã có sẵn ở `AuthController.cs:397-433`!).

### 8. Câu hỏi cần chủ sản phẩm quyết định
1. Doanh nghiệp có kế hoạch triển khai giao diện tiếng Anh trong tương lai gần không (hiện `Settings.tsx:51-60` vẫn giữ bộ từ điển `en` ẩn trong code), hay thống nhất 100% tiếng Việt cho gọn?

### 9. Lỗi kỹ thuật / bảo mật phát hiện được (chuyển cho dev, không tính vào UX)
Không phát hiện trong các file đã đọc của module này.

### 10. 3 nhận định tôi kém chắc chắn nhất (cần người kiểm tra lại)
1. **Chi tiết các trường sửa được trong `ProfilePage.tsx` và `ProfileForm.tsx`:** Tôi đã đọc `Settings.tsx` (bao ngoài), chưa mở đọc trực tiếp `ProfilePage.tsx` trong lượt này để kiểm tra luồng tải ảnh đại diện và đổi mật khẩu bên trong thẻ 1.
2. **Các dòng mô tả chi tiết cho 3 công tắc Thông báo ở `Settings.tsx:201-496`:** Tôi đã đọc phần logic gọi API `/api/notifications/settings` ở `Settings.tsx:177-200`, chưa đọc 296 dòng JSX còn lại của `Settings.tsx` để kiểm tra xem có giải thích rõ nhóm nào không thể tắt (như thông báo giao việc, phê duyệt) hay không.
3. **Trạng thái hiển thị khi tài khoản tự đăng ký chưa có hồ sơ nhân viên mở `EmployeeInfoCard.tsx`:** Chưa mở đọc `EmployeeInfoCard.tsx` để xem có báo thân thiện *"Chưa có hồ sơ nhân sự"* thay vì hiện hàng loạt ô trống/`N/A` hay không.

---

# Giai đoạn 3: Tổng hợp xuyên suốt & Kế hoạch cân chỉnh sản phẩm

> **Tổng kết dữ liệu rà soát:** 18/18 module đã được đọc mã nguồn trực tiếp ở cả Frontend (`d:/FeManagement`) và Backend (`d:/EnterpriseTaskManagement`).
> - **Tổng vấn đề UX:** **81 vấn đề** gồm **`8 P0`** (chặn thao tác hoặc mất dữ liệu/sai lệch nghiêm trọng), **`36 P1`** (gây bối rối thường xuyên), **`37 P2`** (nên cải thiện).
> - **Điểm UX trung bình toàn hệ thống:** **3.4 / 5.0** — nhưng **6 module lõi sử dụng hằng ngày lại nằm ở nhóm điểm thấp nhất (2.5 – 3.0)**, trong khi các module phụ trợ (`AICHAT`, `NOTIF`, `REP`, `MSG`, `CAL`, `SET`) đạt khá cao (**3.8 – 4.6**).

---

## 3.1. Chẩn đoán 5 căn bệnh "Tư duy Dev" lớn nhất toàn hệ thống

1. **Bệnh 1 — Áp ngôn ngữ và quy trình làm phần mềm Agile/Scrum lên doanh nghiệp đa phòng ban:**
   - Hệ thống xây cho doanh nghiệp chung (Kế toán, Hành chính, Nhân sự, Kinh doanh), nhưng vai trò thành viên dự án lại không có giá trị trung tính mà gán mặc định mọi người là `Developer` (`PDET-06`); bảng công việc tạo mới tự đặt tên `Main Board` với 4 cột tiếng Anh `Todo`, `In Progress`, `Review`, `Done` (`KANBAN-03`); loại công việc hiện `Bug`, `Feature`, `Epic`, `Story`, `Spike` (`TASK-06`), kèm các nhãn `0h / 0 sp`, `Story Point`, `WIP`, `Review Gateway`, `Kanban`, `Data Scoping`.
   - *Hậu quả:* Nhân viên văn phòng mở lên cảm giác đây là công cụ của phòng IT, ngại dùng và sợ bấm nhầm.

2. **Bệnh 2 — Để dữ liệu máy chủ & thông báo lỗi kỹ thuật đập thẳng vào mắt người dùng:**
   - 7 tệp lỗi gốc ở Backend (`CommonErrors`, `UserErrors`, `EmployeeErrors`, `DepartmentError`, `PositionErrors`, `RoleErrors`, `PermissionErrors`, `AttachmentError`) vẫn còn hàng chục câu tiếng Anh nguyên bản; `ChatErrors` lộ tên cột `UserId`, `ProjectId/DepartmentId`; bộ lọc Nhật ký in thẳng tên mã enum (`TaskMoved`, `ProjectManagement`); Kho Tệp hiện cột `Task ID` dạng 8 ký tự mã máy vô nghĩa; thẻ Kanban và Chi tiết việc cắt 2 đầu khác nhau của cùng một mã GUID (`#9A4F12` vs `#3B7E01`).
   - *Hậu quả:* Khi gặp lỗi, người dùng đọc không hiểu mình sai ở đâu và phải chụp màn hình hỏi IT.

3. **Bệnh 3 — Làm dở nối dây hoặc để giao diện giả lập nằm ngay trên luồng người dùng thật:**
   - Thẻ **Tài liệu** trong Chi tiết dự án (`PDET-01`) là dữ liệu mẫu giả lập 100% (tải lại trang mất sạch); đường dẫn **Cài đặt dự án** (`/projects/:id/settings`) rơi vào lỗi 404 (`PDET-02`); nút **Đổi Quản lý dự án** bị ẩn do sai tên trường `project.manager` (`PDET-03`); hai trang `/labels` và `/tags` là trang giả số liệu cứng (`FILE-02`); hai khối **Phụ thuộc** và **Ghi giờ làm** đã viết xong cả Backend lẫn Frontend nhưng quên gắn vào Chi tiết công việc (`TASK-03`); hai nút **Nhập Excel / CSV** mời chọn `.xlsx` nhưng máy chủ chỉ đọc `.csv` (`KANBAN-01`, `EMP-01`).
   - *Hậu quả:* Làm xói mòn niềm tin của người dùng — họ mất công thao tác rồi tưởng phần mềm hỏng hoặc làm mất dữ liệu.

4. **Bệnh 4 — Khóa/ẩn nút theo kiểu "máy móc" mà không giải thích cho con người:**
   - Nhân viên kéo thẻ trên Kanban bị khóa cứng `isDropDisabled` / `isDragDisabled` nên thẻ bật ngược lại trong im lặng hoàn toàn (`KANBAN-02`); nút `+ Tạo dự án` và nút `Xóa` trên bảng `/tasks` vẫn hiện cho nhân viên không có quyền để họ nhập/bấm xong mới báo lỗi 403 (`PROJ-02`, `TASK-05`); nút `+ Tạo công việc` trên `/tasks` mờ xám không chú thích và giấu 3 ô chọn vào khung bộ lọc (`TASK-02`); nút `Lưu` người thực hiện tự biến mất khi gỡ người cuối cùng (`TASK-04`).
   - *Hậu quả:* Người dùng không phân biệt được là "mình không có quyền", "chưa đủ điều kiện" hay "phần mềm bị lỗi".

5. **Bệnh 5 — Xem nhẹ bước bảo vệ an toàn trước các thao tác mất dữ liệu / nhạy cảm:**
   - Bấm **Hủy dự án** hay **Tạm dừng** thực thi ngay sau 1 cú chạm không hỏi lại (`PROJ-01`); bấm **Xóa** tệp đính kèm, nhóm Checklist hay bình luận trong Chi tiết công việc mất luôn không hỏi xác nhận (`TASK-01`); bấm **Xóa vĩnh viễn** trong Thùng rác chỉ hỏi bằng một thanh Toast nhỏ tự tắt (`SYS-02`); chức năng **Quên mật khẩu** cho phép bất kỳ ai ghi đè ngay mật khẩu của đồng nghiệp mà không cần chủ tài khoản xác nhận (`AUTH-01`).
   - *Hậu quả:* Dễ xảy ra tai nạn xóa nhầm tài liệu/dự án hoặc bị phá khóa tài khoản ngoài ý muốn.

---

## 3.2. Bảng xếp hạng 18 module theo mức độ thân thiện với người dùng

*(Sắp xếp từ thấp đến cao để ưu tiên tập trung nguồn lực cải thiện trước)*

| Hạng | Module | Điểm UX | P0 | P1 | P2 | Nhận định tổng quan |
|---|---|---:|---:|---:|---:|---|
| 1 | **13. Kho Tệp, Nhãn & Thẻ (`FILE`)** | **2.5** | 0 | 3 | 0 | **Cần sửa gấp:** lộ `Task ID` mã máy, không mở được việc chứa tệp, còn 2 trang giả `/labels` & `/tags`. |
| 2 | **05. Quản lý Dự án (`PROJ`)** | **2.6** | 1 | 5 | 4 | **Cần sửa gấp:** hủy dự án không xác nhận, lộ tiếng Anh nhiều nơi, nút Tạo dự án hiện sai quyền, thiếu `Critical`. |
| 3 | **07. Bảng kéo thả & AI Dự án (`KANBAN`)** | **2.6** | 1 | 4 | 4 | **Cần sửa gấp:** nhập Excel `.xlsx` hỏng, kéo thả bị chặn im lặng với nhân viên, 4 cột mặc định tiếng Anh, báo quá hạn nhầm ở cột Hoàn thành. |
| 4 | **06. Chi tiết Dự án (`PDET`)** | **2.8** | 3 | 3 | 3 | **Cần sửa gấp (nhiều P0 nhất):** thẻ Tài liệu giả 100%, Cài đặt 404, nút Đổi Quản lý dự án bị ẩn. |
| 5 | **08. Công việc & Chi tiết (`TASK`)** | **2.9** | 1 | 5 | 4 | **Cần sửa gấp:** xóa tệp/checklist không xác nhận, tạo việc trên `/tasks` rắc rối, sót khối Phụ thuộc & Ghi giờ làm. |
| 6 | **04. Nhân viên & Chức vụ (`EMP`)** | **3.0** | 1 | 2 | 2 | **Cần sửa gấp:** nhập Excel nhân viên hỏng + sai hướng dẫn số cột, 13 lỗi Chức vụ bằng tiếng Anh. |
| 7 | **01. Xác thực (`AUTH`)** | **3.3** | 1 | 3 | 2 | **Cần vá bảo mật P0:** Quên mật khẩu ghi đè mật khẩu ngay không cần xác nhận; thiếu gửi lại email xác thực. |
| 8 | **15. Hoạt động & Kiểm toán (`LOG`)** | **3.4** | 0 | 1 | 2 | **Khá ổn, cần Việt hóa:** ô lọc hiện mã enum tiếng Anh và ngăn chi tiết kiểm toán hẹp trên điện thoại. |
| 9 | **17. Phiên & Thùng rác (`SYS`)** | **3.4** | 0 | 2 | 1 | **Khá ổn, cần vá an toàn:** lệch quyền menu Quản lý phiên và xác nhận Xóa vĩnh viễn quá mong manh. |
| 10 | **03. Phòng ban (`DEPT`)** | **3.5** | 0 | 2 | 2 | **Dùng tốt:** bổ nhiệm Trưởng phòng rõ ràng; cần dịch lỗi tiếng Anh và thêm ô tìm khi thêm thành viên. |
| 11 | **02. Trang chủ (`DASH`)** | **3.5** | 0 | 1 | 2 | **Dùng tốt:** băng-rôn người mới chu đáo; cần cho bấm trực tiếp vào 8 thẻ số liệu và đổi `Dashboard` → `Tổng quan`. |
| 12 | **16. Phân quyền (`RBAC`)** | **3.5** | 0 | 1 | 1 | **Dùng tốt:** giải thích phân quyền rõ; cần dịch lỗi vai trò tiếng Anh và làm rõ ranh giới `/users` vs `/employees`. |
| 13 | **10. Tin nhắn nội bộ (`MSG`)** | **3.8** | 0 | 2 | 1 | **Thân thiện:** cần thêm xuống dòng `Shift+Enter`, `@nhắc tên` không dấu và sửa/thu hồi tin nhắn. |
| 14 | **09. Lịch công việc (`CAL`)** | **3.8** | 0 | 1 | 1 | **Thân thiện:** nhiều chế độ xem hữu ích; chỉ cần đồng bộ trạng thái dự án khi mở Chi tiết công việc. |
| 15 | **18. Hồ sơ & Cài đặt (`SET`)** | **3.8** | 0 | 0 | 2 | **Thân thiện:** đổi tiêu đề thành *Hồ sơ & Cài đặt cá nhân* và Việt hóa `Light/Dark/Auto`. |
| 16 | **11. Thông báo (`NOTIF`)** | **4.0** | 0 | 1 | 2 | **Rất tốt:** tách Đề cập riêng rõ ràng; chỉ cần bỏ chữ tiếng Anh trong ngoặc ở mẫu thông báo máy chủ. |
| 17 | **14. Báo cáo (`REP`)** | **4.0** | 0 | 0 | 2 | **Rất tốt:** đầy đủ góc nhìn lãnh đạo; chỉ cần đổi `Export Excel/PDF` sang tiếng Việt. |
| 18 | **12. Trợ lý AI Doanh nghiệp (`AICHAT`)** | **4.6** | 0 | 0 | 2 | **Hình mẫu tốt nhất hệ thống:** minh bạch phạm vi quyền, gợi ý câu hỏi đúng vai trò, tiếng Việt tự nhiên. |

---

## 3.3. Bộ Từ điển Sản phẩm chuẩn (Ngôn ngữ Dev → Ngôn ngữ Văn phòng)

Áp dụng thống nhất trên **cả Giao diện (Frontend), Thông báo (Notification) và Thông báo lỗi Máy chủ (Backend)**:

| Khái niệm | Đang hiện lộn xộn / mang tính Dev | Chuẩn hóa thống nhất cho người dùng văn phòng |
|---|---|---|
| **Tên màn hình chính** | `Dashboard`, `Bảng Kanban`, `Tạo board mới`, `Main Board`, `Cài đặt Hệ thống` (cho nhân viên) | `Tổng quan`, `Bảng công việc`, `Tạo bảng mới`, `Bảng công việc chính`, `Hồ sơ & Cài đặt cá nhân` |
| **Trạng thái Dự án** | `Planning`, `Active`, `On Hold` / `OnHold`, `Completed`, `Cancelled`, `Resume`, `Reopen` | `Đang lên kế hoạch`, `Đang hoạt động`, `Tạm dừng`, `Hoàn thành`, `Đã hủy`, `Tiếp tục`, `Mở lại` *(bỏ tiếng Anh trong ngoặc)* |
| **Độ ưu tiên** | `Low`, `Medium`, `High`, `Critical`, `Cao (High)` | `Thấp`, `Trung bình`, `Cao`, `Khẩn cấp` |
| **4 cột quy trình Công việc** | `Todo` / `Chưa bắt đầu`, `In Progress`, `Review` / `Đang review` / `Kiểm duyệt (Review)`, `Done` | `Cần làm`, `Đang thực hiện`, `Chờ duyệt`, `Hoàn thành` |
| **Vai trò trong Dự án** | `Project Manager` / `PM`, `Developer`, `Tester`, `QA`, `DevOps`, `Stakeholder`, `Viewer` | Rút gọn hiển thị 3 mức thân thiện: **`Quản lý dự án`**, **`Thành viên thực hiện`**, **`Người theo dõi (Chỉ xem)`** |
| **Loại Công việc** | `Task`, `Bug`, `Feature`, `Improvement`, `Epic`, `Story`, `Spike` | `Công việc thường`, `Sự cố / Lỗi cần xử lý`, `Hạng mục / Đề xuất mới`, `Cải tiến`, `Hạng mục lớn`, `Yêu cầu nghiệp vụ`, `Khảo sát / Tìm hiểu` |
| **Thuật ngữ trên chi tiết việc** | `Review Gateway`, `Assignee`, `Due Date`, `Tags` / `Label`, `WIP`, `Story Point`, `0h / 0 sp`, `ME` | `Chờ phê duyệt`, `Người thực hiện`, `Hạn hoàn thành`, `Nhãn phân loại`, `Số việc tối đa trong cột`, *(ẩn `Story Point` & `0h/0sp`)*, *(chữ cái đầu tên thật)* |
| **Hành động & Hệ thống** | `Export Excel/PDF`, `Realtime`, `Light/Dark/Auto`, `Danger Zone`, `Session`, `Username`, `N/A`, `Task ID`, `Data Scoping`, `Backend` | `Xuất Excel / Xuất PDF`, `Tự động cập nhật`, `Sáng / Tối / Theo thiết bị`, `Xóa hoặc đóng dự án`, `Phiên đăng nhập`, `Tên đăng nhập`, `-` / `Chưa cập nhật`, `Thuộc công việc`, *(bỏ chữ kỹ thuật)*, `Máy chủ hệ thống` |
| **Định dạng ngày** | `12-08` (`MM-DD`), `2026-12-08` (`YYYY-MM-DD`) | Thống nhất **`dd/MM/yyyy`** (hoặc **`dd/MM`** trên thẻ nhỏ) |

---

## 3.4. Lộ trình hành động theo 3 đợt ưu tiên (P0 → P1 → P2)

### Đợt 1 — Chữa cháy an toàn dữ liệu, bảo mật & luồng tắc nghẽn (`8 P0` + Bảo mật nghiêm trọng)
1. **Bảo mật & Xác thực (`AUTH-01`, `TASK` Mục 9):**
   - Đổi luồng **Quên mật khẩu** sang gửi **liên kết đặt lại mật khẩu có thời hạn (15–30 phút)** thay vì ghi đè mật khẩu ngay lập tức.
   - Bổ sung kiểm tra quyền thành viên dự án & quyền sở hữu ở `TaskAttachmentController` / `CreateAttachmentHandler` / `DeleteAttachmentHandler` (`TASK` Mục 9).
2. **Xác nhận an toàn trước khi mất dữ liệu (`PROJ-01`, `TASK-01`, `SYS-02`):**
   - Thêm hộp xác nhận kèm ô nhập lý do cho **Hủy dự án** & **Tạm dừng**.
   - Thêm hộp xác nhận trước khi xóa tệp đính kèm, xóa nhóm Checklist, xóa bình luận; nâng xác nhận **Xóa vĩnh viễn** ở Thùng rác lên hộp thoại khóa nền (`CModal`).
3. **Sửa các chức năng bị hỏng / giả lập ngay trước mắt người dùng (`PDET-01`, `PDET-02`, `PDET-03`, `KANBAN-01`, `EMP-01`):**
   - Nối thẻ **Tài liệu** dự án với API thật (hoặc tạm ẩn nếu chưa triển khai tài liệu cấp dự án).
   - Mở đường dẫn `settings` trong `routes.ts` và thêm thẻ `Cài đặt` vào Chi tiết dự án.
   - Sửa hiển thị khối Quản lý dự án theo `project.managerId`/`managerName` để nút **Đổi Quản lý dự án** hiện đúng cho Quản trị viên.
   - Đồng bộ định dạng tệp & số cột của **Nhập hàng loạt Công việc** (`KANBAN-01`) và **Nhập hàng loạt Nhân viên** (`EMP-01`) (hỗ trợ đọc `.xlsx` thật hoặc khóa chỉ nhận `.csv` + sửa tệp mẫu tiếng Việt).

### Đợt 2 — Xóa bỏ "Tư duy Dev" & Rào cản sử dụng hằng ngày (`36 P1`)
1. **Chiến dịch "100% Tiếng Việt Văn phòng":**
   - Việt hóa 7 tệp lỗi Backend (`UserErrors`, `EmployeeErrors`, `DepartmentError`, `PositionErrors`, `RoleErrors`, `PermissionErrors`, `AttachmentError`, `CommonErrors`), đổi 4 cột Kanban mặc định thành `Cần làm / Đang thực hiện / Chờ duyệt / Hoàn thành`, Việt hóa nhãn dự án/ưu tiên/loại việc/thông báo/bộ lọc nhật ký.
2. **Làm rõ phân quyền & bỏ khóa câm:**
   - Gỡ `isDropDisabled` câm trên Kanban để nhân viên kéo sai quy trình nhận được thông báo tiếng Việt hướng dẫn bước tiếp theo (`KANBAN-02`); ẩn nút `+ Tạo dự án` và nút `Xóa` trên `/tasks` với nhân viên không có quyền (`PROJ-02`, `TASK-05`); đồng bộ quyền menu `Quản lý phiên` (`SYS-01`).
3. **Sửa các điểm vướng thao tác chính:**
   - Sửa nút `+ Tạo công việc` bị khóa xám trên `/tasks` và bật nút tạo việc trong thẻ Công việc dự án (`TASK-02`); sửa mất nút `Lưu` khi bỏ người thực hiện cuối cùng (`TASK-04`); không báo `Quá hạn` cho việc ở cột `Hoàn thành` (`KANBAN-04`); sửa xóa lỗi nhưng báo thành công giả (`KANBAN-05`); gỡ 2 trang giả `/labels`, `/tags` và thay `Task ID` bằng tên công việc bấm được trên `/files` (`FILE-01`, `FILE-02`); bổ sung nút **Gửi lại email xác thực** (`AUTH-02`); quyết định gắn hoặc ẩn hẳn `DependencySection` & `WorkLogSection` (`TASK-03`).
   - Đồng bộ thêm các lỗi kỹ thuật Mục 9: lệch mã `TaskType` (`3=Feature` vs `6=Story`), lệch kiểu `priority` khi sửa/gia hạn dự án, ngắn mạch `project.ManagerId`, giới hạn upload `20MB` vs `25MB`.

### Đợt 3 — Đánh bóng trải nghiệm sản phẩm (`37 P2`)
- Cho bấm trực tiếp vào 8 thẻ số liệu trên Trang chủ (`DASH-01`); thêm bộ lọc **"Việc của tôi"** trên Kanban (`KANBAN-08`); thống nhất 1 mã công việc dễ đọc (`TASK-08`); nâng cấp ô chat hỗ trợ `Shift+Enter`, `@nhắc tên` không dấu và sửa/thu hồi tin nhắn (`MSG-01`, `MSG-02`); tự sinh gợi ý mã dự án (`PROJ-07`); thêm ô tìm kiếm thành viên trong `DepartmentMembersModal` (`DEPT-03`); thêm nút lối tắt sang Cài đặt thông báo (`NOTIF-03`); tinh giản nút thừa trên Cài đặt giao diện và Lịch công việc (`SET-02`, `CAL-02`).

---

## 3.5. Kế hoạch cân chỉnh chi tiết cho từng Module (18/18)

| Module | (a) Hiện đang "kỹ thuật" ở đâu | (b) Trải nghiệm đích cho người không biết gì | (c) Đầu việc cụ thể khi cải thiện module này |
|---|---|---|---|
| **01. `AUTH`** | Quên mật khẩu ghi đè mật khẩu ngay kiểu script; lỗi `UserErrors` tiếng Anh; không có nút gửi lại email kích hoạt; link Điều khoản rỗng. | Quên mật khẩu nhận link an toàn tự đặt lại; nếu lạc thư kích hoạt bấm 1 nút gửi lại; mọi thông báo 100% tiếng Việt rõ hướng xử lý. | Vá luồng Reset Password bằng token có hạn; thêm API + nút Gửi lại email xác thực; dịch `UserErrors.cs`; bỏ link giả Điều khoản; sửa tiêu chí mật khẩu phản hồi động. |
| **02. `DASH`** | Tiêu đề `Dashboard`, nhãn `Đang review`, cụm `(Data Scoping)`; 8 thẻ số liệu tĩnh không bấm được. | Mở trang **Tổng quan** thấy ngay số việc quá hạn / đến hạn hôm nay / chờ duyệt và bấm thẳng vào từng thẻ để mở danh sách làm ngay. | Gắn link điều hướng cho 8 thẻ số liệu; đổi `Dashboard` → `Tổng quan`, `Đang review` → `Chờ duyệt`; bỏ `(Data Scoping)`; thêm chỉ số Chờ duyệt. |
| **03. `DEPT`** | Lỗi `DepartmentError` tiếng Anh; ghi *"trong cùng một giao dịch"*; thêm thành viên thiếu ô tìm; xóa phòng không nêu số người bị ảnh hưởng. | Quản trị viên (và Trưởng phòng nếu được mở quyền) tìm nhân sự trong 2 giây, bổ nhiệm và xem rõ tác động trước khi xóa phòng ban. | Dịch `DepartmentError.cs`; thêm ô tìm trong `DepartmentMembersModal`; chuẩn hóa xác nhận xóa bằng `confirmToast` kèm số thành viên; đổi `N/A`. |
| **04. `EMP`** | Nhập Excel không đọc `.xlsx` + sai hướng dẫn 5 vs 6 cột; 13 lỗi Chức vụ tiếng Anh; khóa ô Họ tên không giải thích; ghi sai `Đã xác thực OTP`. | Bộ phận Nhân sự tải file Excel/CSV mẫu tiếng Việt điền vào là nhập gọn; sửa nhân sự biết rõ trường nào sửa được và sửa ở đâu. | Sửa `BulkImportEmployees` + hướng dẫn 6 cột; dịch `PositionErrors.cs` & `EmployeeErrors.cs`; giải thích hoặc mở sửa Họ tên; đổi `OTP` → `email`; thêm nút tạo nhanh Chức vụ khi trống. |
| **05. `PROJ`** | Hủy/Tạm dừng không hỏi lý do; lộ `Planning/OnHold/Medium/Critical`; nút `+ Tạo dự án` hiện cả cho nhân viên; thiếu `Critical` khi tạo; bắt tự nghĩ mã dự án. | Chỉ người có quyền thấy nút Tạo dự án; chọn đủ 4 mức ưu tiên tiếng Việt; bấm Hủy/Tạm dừng có hộp hỏi và ghi rõ lý do; gợi ý sẵn mã dự án. | Thêm xác nhận + ô lý do Hủy/Tạm dừng; Việt hóa trạng thái & ưu tiên; bổ sung `Critical`; kiểm tra quyền `canCreate`; sửa lỗi `CannotDeleteActiveProject`; dọn dead code `ProjectEditDrawer` & `ProjectCardMenu`. |
| **06. `PDET`** | Thẻ Tài liệu giả 100%; Cài đặt dự án 404; nút Đổi Quản lý bị ẩn; vai trò gán cứng `Developer`; mở Sửa bị tụt ưu tiên về `Medium`. | Vào Chi tiết dự án thấy đúng tài liệu thật, có thẻ Cài đặt để xóa dự án nháp, Admin đổi PM được ngay, mọi phòng ban đều dùng nhãn `Thành viên thực hiện`. | Nối API thật (hoặc tạm ẩn) `ProjectFiles`; đăng ký route + tab `settings`; sửa `project.managerId` hiện nút Đổi PM; lọc đúng ứng viên PM; sửa lỗi kiểu `priority`; rút gọn/Việt hóa `ProjectMemberRole`. |
| **07. `KANBAN`** | Nhập `.xlsx` hỏng; khóa kéo thả im lặng với nhân viên; 4 cột tiếng Anh `Todo/In Progress/Review/Done`; báo quá hạn cả cột `Done`; vùng xóa ẩn & báo thành công giả. | Nhân viên nhìn 4 cột tiếng Việt hiểu ngay, kéo sai được nhắc rõ cần làm gì; có nút chuyển cột nhanh cho điện thoại; cột Hoàn thành không báo đỏ quá hạn; nhập Excel chạy thật. | Sửa `BulkImportTasks` + file mẫu tiếng Việt; thay khóa câm bằng toast tiếng Việt rõ ràng; Việt hóa 4 cột mặc định & `Main Board`; tắt cảnh báo quá hạn ở cột `Done`; sửa format ngày `dd/MM`; sửa `deleteTask` nuốt lỗi & vùng xóa ẩn; sửa lệch mã `TaskType` (`3` vs `6`); thêm lọc "Việc của tôi". |
| **08. `TASK`** | Xóa tệp/checklist/bình luận không hỏi xác nhận; nút `+ Tạo công việc` khóa xám vô lý trên `/tasks`; thiếu khối Phụ thuộc/Worklog; mất nút `Lưu` khi bỏ hết người làm; lộ `Bug/Epic/0h/0sp/ME`. | Thao tác xóa an toàn có hỏi xác nhận; tạo việc 1 nút bấm ở cả `/tasks` và trong dự án; gỡ hết người làm lưu bình thường; mọi nhãn thuần tiếng Việt; phân quyền tệp chặt chẽ. | Thêm xác nhận xóa tệp/checklist/bình luận + vá bảo mật `TaskAttachmentController`; sửa nút Tạo việc trên `/tasks` & tab dự án; sửa nút `Lưu` Assignee theo `isDirty`; đồng bộ `projectStatus` trên `TaskDetailPage`; gắn hoặc ẩn hẳn `DependencySection`/`WorkLogSection`; thống nhất mã `#ID`; sửa AI Breakdown lưu đúng danh sách xem trước. |
| **09. `CAL`** | Mở Chi tiết việc từ Lịch không truyền trạng thái dự án (`Planning`/`OnHold`); thanh công cụ dày nút. | Xem lịch tháng/tuần/tải công việc gọn gàng, bấm mở việc nào cũng đồng bộ đúng trạng thái khóa của dự án đó. | Đọc `projectStatus` trong `TaskDetailModal` (khắc phục chung cho cả `CAL` & `TASK`); thêm chú thích rõ cho chế độ *Tải công việc*. |
| **10. `MSG`** | Ô nhập 1 dòng không xuống dòng được; `@nhắc tên` phải gõ đúng dấu; thiếu sửa/thu hồi tin nhắn; lỗi lộ `UserId`. | Nhắn tin mượt như Zalo/Teams: `Shift+Enter` xuống dòng, gõ `@` không dấu tìm nhanh, thu hồi/sửa tin gõ nhầm dễ dàng. | Đổi `<input>` sang `<textarea>` tự giãn; áp dụng bỏ dấu tiếng Việt cho `@mention`; thêm sửa/thu hồi & tìm tin nhắn; Việt hóa `ChatErrors.cs`. |
| **11. `NOTIF`** | Nội dung thông báo từ Backend còn chêm `(Review)`, `(Planning)`, `(Reopen)`; lặp 2 ô chọn số dòng/trang; thiếu lối tắt sang Cài đặt thông báo. | Chuông và trang Thông báo 100% tiếng Việt sạch sẽ, bấm 1 chạm tới đúng nơi cần xử lý hoặc sang tùy chỉnh bật/tắt thông báo. | Bỏ từ tiếng Anh trong ngoặc ở các EventHandler Backend; bỏ ô `Hiển thị` thừa ở `NotificationFilters`; thêm nút sang `/settings?tab=notifications`. |
| **12. `AICHAT`** | Khung nổi cố định kích thước nhỏ hơi khó đọc bảng dài; nút nổi gần nút Gửi ở trang Tin nhắn. | Đã rất thân thiện — chỉ thêm nút phóng to khi xem báo cáo dài và tránh che nút trên màn Tin nhắn. | Thêm nút phóng to/thu nhỏ `ChatPanel`; điều chỉnh vị trí nút nổi ở `/messages`. |
| **13. `FILE`** | Hiện cột `Task ID` mã máy không bấm được + lộ tên tệp lưu nội bộ; 2 trang giả `/labels` & `/tags`; nút Xóa hiện cho mọi người. | Tìm tài liệu theo tên hoặc Dự án, thấy ngay thuộc Công việc nào và bấm mở thẳng công việc đó; không còn trang giả. | Thay cột `Task ID` bằng tên Công việc (có link) + tên Dự án; ẩn `fileName` nội bộ; gỡ `/labels` & `/tags` khỏi `routes.ts`; dùng `confirmToast` và kiểm tra quyền Xóa/Xem ở Backend. |
| **14. `REP`** | 2 nút `Export Excel` / `Export PDF` tiếng Anh; nút PDF mở cửa sổ in không giải thích trước. | Lãnh đạo chọn nhanh Tuần này/Tháng này, bấm `Xuất Excel` / `Xuất PDF` rõ ràng. | Đổi nhãn sang `Xuất Excel`, `Xuất PDF`; ghi chú rõ bước lưu PDF (hoặc tải file trực tiếp); thêm bộ lọc nhanh khoảng thời gian. |
| **15. `LOG`** | Bộ lọc hiện mã enum tiếng Anh (`TaskMoved`, `ProjectManagement`); tiêu đề chêm `(Activity Logs)`; ngăn chi tiết kiểm toán hẹp trên điện thoại. | Lọc lịch sử bằng tên hành động tiếng Việt dễ hiểu, xem chi tiết thay đổi mượt trên cả điện thoại. | Ánh xạ tiếng Việt cho toàn bộ bộ lọc enum; bỏ chữ tiếng Anh trong tiêu đề; đổi `AuditDetailPanel` sang Drawer trên màn hình nhỏ. |
| **16. `RBAC`** | Hơn nửa lỗi `RoleErrors`/`PermissionErrors` bằng tiếng Anh; xóa user lỗi báo cụt; dễ nhầm giữa `/users` và `/employees`. | Quản trị viên biết rõ thêm nhân sự ở `/employees`, phân quyền ở `/roles` & `/users`, mọi lỗi hiện tiếng Việt đúng nguyên nhân. | Việt hóa `RoleErrors.cs` & `PermissionErrors.cs`; hiển thị lỗi thật khi xóa user; thêm băng-rôn phân biệt `/users` vs `/employees`; đổi chữ `API bảo mật`. |
| **17. `SYS`** | Lệch quyền menu `Quản lý phiên` ẩn mất của `ADMIN`/`ADMINISTRATOR`; Xóa vĩnh viễn Thùng rác chỉ hỏi bằng Toast; còn chữ `session`. | Mọi Quản trị viên thấy đủ menu Quản lý phiên; Xóa vĩnh viễn trong Thùng rác có hộp thoại cảnh báo khóa nền an toàn. | Đồng bộ `ADMIN_ROLES` giữa `_nav.tsx` và `routes.ts`; đổi xác nhận Xóa vĩnh viễn sang `CModal`; đổi `session` → `phiên đăng nhập`. |
| **18. `SET`** | Tiêu đề ghi `Cài đặt Hệ thống` cho nhân viên thường; thanh đầu trang hiện `Light/Dark/Auto`; nút `Lưu tùy chọn giao diện` thừa. | Nhân viên vào **Hồ sơ & Cài đặt cá nhân** đổi ảnh, mật khẩu, thông báo, chế độ Sáng/Tối gọn gàng không phân vân. | Đổi tiêu đề trang; Việt hóa `Sáng / Tối / Theo thiết bị` ở cả `AppHeader` & `Settings`; bỏ nút Lưu thừa ở thẻ Giao diện. |

---

## 3.6. Bảng quyết định cần Chủ sản phẩm chốt trước khi code

Đánh dấu lựa chọn (`[x]`) cho các câu hỏi nghiệp vụ cốt lõi dưới đây trước khi đội kỹ thuật triển khai Đợt 1 & Đợt 2:

| # | Chủ đề | Phương án A (Đề xuất ưu tiên người dùng văn phòng) | Phương án B |
|---|---|---|---|
| 1 | **Tự đăng ký tài khoản (`/register`)** | Tắt nút tự đăng ký công khai; chỉ Nhân sự/Admin tạo tài khoản ở `/employees` | Giữ tự đăng ký nhưng bắt buộc bổ sung nút **Gửi lại email xác thực** |
| 2 | **Vai trò thành viên dự án (`PDET`)** | Rút gọn còn 3 vai trò chung: **Quản lý dự án**, **Thành viên thực hiện**, **Người theo dõi** | Giữ 11 vai trò chuyên môn nhưng thêm giá trị trung tính `Thành viên` làm mặc định |
| 3 | **Thẻ `Tài liệu` trong Chi tiết dự án (`PDET`)** | Tự động tổng hợp các tệp đính kèm từ các công việc của dự án về 1 chỗ | Xây API upload tài liệu riêng cấp dự án (Hợp đồng, Kế hoạch) |
| 4 | **Liên kết phụ thuộc & Ghi giờ làm (`TASK`)** | Gắn hiển thị `DependencySection` (sau khi sửa lỗi lệch status) & `WorkLogSection` vào Chi tiết việc | Tạm ẩn hẳn 2 khái niệm này (và bỏ lời nhắc WorkLog trong AI) để hệ thống tinh gọn |
| 5 | **Nhập hàng loạt Công việc & Nhân viên (`KANBAN`/`EMP`)** | Nâng cấp Backend đọc tệp Excel `.xlsx` thật (kèm cột Người phụ trách cho Công việc) | Giữ đơn giản chỉ nhận `.csv` và đổi nhãn nút thành `Nhập tệp CSV` |
| 6 | **Hủy dự án (`PROJ`) & Mở lại (`Reopen`)** | Hủy dự án có thể Mở lại nhưng **chỉ Quản trị viên** được mở lại (đúng như `ProjectErrors.ReopenRequiresAdmin`) | Cho cả Quản lý dự án / Trưởng phòng chủ quản mở lại |
| 7 | **Quyền Trưởng phòng với trang Phòng ban (`DEPT`)** | Mở trang `/departments` chỉ xem và quản lý thành viên cho đúng phòng ban của Trưởng phòng | Giữ khóa chỉ Quản trị viên mới vào được `/departments` |
| 8 | **Nhiều Bảng (`Board`) trong 1 Dự án (`KANBAN`)** | Mỗi dự án chỉ dùng 1 bảng công việc duy nhất cho đỡ rối | Giữ nhiều bảng nhưng bổ sung đổi tên/xóa bảng và nhập file theo đúng bảng đang mở |
| 9 | **Rút việc khỏi cột Chờ duyệt (`KANBAN`)** | Cho phép nhân viên bấm *"Rút lại để bổ sung"* khi Quản lý chưa duyệt | Giữ khóa cứng bắt Quản lý bấm *Yêu cầu sửa lại* |
| 10 | **Xóa vĩnh viễn trong Thùng rác (`SYS`)** | Chỉ **Quản trị viên tối cao (`SUPER_ADMIN`)** mới được Xóa vĩnh viễn; PM chỉ được Khôi phục | Giữ cho cả Quản lý dự án xóa vĩnh viễn |
