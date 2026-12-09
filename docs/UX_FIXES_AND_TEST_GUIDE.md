# Báo Cáo Hoàn Thành Sửa Lỗi UX/Bảo Mật (Đợt 1 & Đợt 2) & Hướng Dẫn Kiểm Thử Trên Hệ Thống

> **Tài liệu đối chiếu trực tiếp với:** `docs/UX_AUDIT.md`  
> **Trạng thái thực hiện:** Đã hoàn thành **100% Đợt 1** (`8 P0` + Bảo mật/Mất dữ liệu) và **100% Đợt 2** (`36 P1` + Việt hóa lỗi máy chủ + Đồng bộ kỹ thuật Mục 9)  
> **Kết quả xác minh tự động sau lần sửa cuối:**
> - **Backend (.NET 10):** `dotnet test EnterpriseTaskManagement.Tests/EnterpriseTaskManagement.Tests.csproj` → **162 Passed, 0 Failed, 7 Skipped** (7 test skip là test hạ tầng WebPush/PostgreSQL có sẵn).
> - **Frontend (React + TypeScript + Vite):** `npx tsc --noEmit` & `npm run build` → **Exit code 0** (0 lỗi TypeScript, đóng gói production thành công).

---

## 0. Chuẩn bị trước khi kiểm thử trên giao diện

1. **Khởi chạy hệ thống:**
   - **Backend:** tại `d:\EnterpriseTaskManagement`, chạy `dotnet run --project EnterpriseTaskManagement.API`
   - **Frontend:** tại `d:\FeManagement`, chạy `npm run dev`
2. **Chuẩn bị 3 tài khoản theo vai trò để kiểm chứng phân quyền:**
   - **Tài khoản 1 — Quản trị viên (`ADMIN` / `SUPER_ADMIN`):** kiểm tra tạo phòng ban, chức vụ, tạo dự án, đổi Quản lý dự án, Quản lý phiên, Thùng rác, Nhật ký kiểm toán.
   - **Tài khoản 2 — Trưởng phòng / Quản lý dự án (`PM`):** kiểm tra kích hoạt dự án, duyệt công việc ở cột `Chờ duyệt`, tạo/nhập công việc hàng loạt.
   - **Tài khoản 3 — Nhân viên (`EMPLOYEE`):** kiểm tra ẩn nút không có quyền, thông báo hướng dẫn khi kéo thẻ Kanban, khóa chỉ đọc dự án và giới hạn xóa tệp.

---

## PHẦN I — ĐỢT 1: BẢO MẬT, AN TOÀN DỮ LIỆU & CHỨC NĂNG BỊ HỎNG (`8 P0` + Mục 9 nghiêm trọng)

### 1. Xác thực & Bảo mật tài khoản (`AUTH-01`, `AUTH-06`)
- **Trước khi sửa:** Nhập email bất kỳ vào màn *Quên mật khẩu* là hệ thống đổi thẳng mật khẩu thật của người đó thành mật khẩu tạm (ai biết email người khác cũng khóa được tài khoản của họ).
- **Đã sửa những gì:**
  - Chuyển sang luồng **Token đặt lại mật khẩu có thời hạn (15–30 phút)**: gửi liên kết `/reset-password?token=...` qua email; mật khẩu cũ **giữ nguyên** cho tới khi chủ tài khoản bấm link và đặt mật khẩu mới.
  - Không tiết lộ email có tồn tại trong hệ thống hay không trên thông báo trả về.
  - *File chính:* `PasswordResetTokenRepository.cs`, `ForgotPasswordCommandHandler.cs`, `ResetPasswordCommandHandler.cs`, `AuthController.cs`, `ForgotPassword.tsx`, `ResetPassword.tsx`, `App.tsx`.
- **Cách test trên hệ thống:**
  1. Ở màn `/login`, bấm **Quên mật khẩu?** (`/forgot-password`), nhập email của một tài khoản đang dùng rồi bấm gửi.
  2. **Kiểm tra ngay:** Quay lại `/login`, đăng nhập bằng **mật khẩu cũ** → **Vẫn đăng nhập được bình thường** (chứng minh không bị người lạ phá mật khẩu).
  3. Mở email (hoặc log SMTP trên máy chủ dev) lấy đường dẫn `/reset-password?token=...`, mở trên trình duyệt, nhập mật khẩu mới và xác nhận.
  4. Đăng nhập lại bằng mật khẩu mới → Thành công; bấm lại link token cũ lần 2 → Hệ thống từ chối vì token đã sử dụng.

---

### 2. Bảo mật & Phân quyền Tệp đính kèm + Giới hạn 25 MB (`TASK` Mục 9, `FILE-03`)
- **Trước khi sửa:** Người không thuộc dự án vẫn gọi API tải/xem/xóa tệp đính kèm nếu biết ID; giới hạn dung lượng giữa Frontend và Backend lệch nhau.
- **Đã sửa những gì:**
  - Kiểm tra bắt buộc người dùng phải có quyền truy cập dự án chứa công việc mới được xem/tải/tải lên tệp (`CreateAttachmentHandler.cs`, `GetTaskAttachmentsHandler.cs`, `GetAttachmentContentHandler.cs`).
  - Chỉ **người tải tệp lên**, **Quản lý dự án**, hoặc **Quản trị viên** mới được xóa tệp (`DeleteAttachmentHandler.cs`).
  - Đồng bộ giới hạn tải tệp **25 MB** ở `TaskAttachmentController.cs` và hỗ trợ lọc `ProjectId` ở `GetAllAttachMentHandler.cs`.
- **Cách test trên hệ thống:**
  1. Đăng nhập tài khoản **PM** (hoặc Nhân viên A), mở một công việc và tải lên 1 tệp PDF/ảnh (< 25 MB) → Thành công. Thử chọn tệp > 25 MB → Hệ thống báo lỗi dung lượng tiếng Việt rõ ràng.
  2. Đăng nhập tài khoản **Nhân viên B** (cùng dự án nhưng **không phải** người tải tệp lên): mở công việc đó hoặc vào menu **Tệp** (`/files`) → Xem/tải xuống được tệp, nhưng **không thấy nút Xóa** của tệp do người khác tải lên.
  3. Đăng nhập tài khoản **Nhân viên C** (không tham gia dự án): vào `/files` → Không nhìn thấy tệp của dự án đó.

---

### 3. Hộp xác nhận & Lý do khi Tạm dừng / Hủy dự án (`PROJ-01`)
- **Trước khi sửa:** Bấm *Tạm dừng* hoặc *Hủy dự án* trong hộp đổi trạng thái là thực thi ngay sau 1 cú chạm, không hỏi xác nhận và tự gán cứng lý do giả.
- **Đã sửa những gì:**
  - Bổ sung bước xác nhận rõ hậu quả kèm **ô nhập lý do thực tế** trước khi chuyển dự án sang `Tạm dừng` hoặc `Đã hủy`.
  - *File chính:* `ProjectStatusModal.tsx`, `Projects.tsx`, `ProjectDetail.tsx`.
- **Cách test trên hệ thống:**
  1. Mở `/projects` hoặc trang chi tiết một dự án đang hoạt động bằng tài khoản **Admin / PM**.
  2. Bấm nút đổi trạng thái dự án → Chọn **Tạm dừng** hoặc **Hủy dự án**.
  3. **Kết quả kỳ vọng:** Hệ thống không đổi trạng thái ngay mà hiển thị khung yêu cầu nhập **Lý do tạm dừng / hủy** và nút xác nhận rõ ràng. Bấm *Hủy bỏ* thì dự án giữ nguyên; nhập lý do và xác nhận thì trạng thái mới được cập nhật kèm thông báo toast.

---

### 4. Hộp xác nhận an toàn khi Xóa tệp, Checklist, Bình luận & Xóa vĩnh viễn Thùng rác (`TASK-01`, `SYS-02`, `KANBAN-05`)
- **Trước khi sửa:** Xóa tệp đính kèm, xóa nhóm checklist, xóa bình luận mất ngay không hỏi; Xóa vĩnh viễn trong Thùng rác chỉ hiện toast nhỏ tự tắt; kéo thẻ vào vùng xóa trên Kanban khi lỗi vẫn báo xóa thành công giả.
- **Đã sửa những gì:**
  - Bổ sung hộp xác nhận `confirmToast` cho xóa tệp đính kèm, xóa nhóm/mục checklist và xóa bình luận (`AttachmentSection.tsx`, `ChecklistSection.tsx`, `CommentSection.tsx`).
  - Nâng xác nhận **Xóa vĩnh viễn** ở `/recycle-bin` lên hộp thoại khóa nền `CModal` cảnh báo mất dữ liệu không thể khôi phục (`RecycleBinPage.tsx`).
  - Sửa vùng thả xóa trên Kanban: khóa vùng thả khi ẩn (`isDropDisabled={!visible}`) và ném lại lỗi để thẻ quay về cột cũ nếu Backend từ chối xóa (`useKanban.ts`, `Taskdeletezone.tsx`, `KanbanBoard.tsx`).
- **Cách test trên hệ thống:**
  1. Mở chi tiết một công việc → Bấm biểu tượng xóa ở **Tệp đính kèm**, **Checklist**, hoặc **Bình luận** → Đều xuất hiện hộp hỏi xác nhận trước khi xóa.
  2. Vào menu **Thùng rác** (`/recycle-bin`), bấm **Xóa vĩnh viễn** ở một mục → Xuất hiện hộp thoại **Modal khóa nền** chính giữa màn hình cảnh báo rõ hậu quả.
  3. Vào bảng việc dự án, thử kéo một thẻ ở cột **Hoàn thành** xuống vùng xóa (hoặc dùng tài khoản không có quyền xóa) → Hệ thống báo lỗi tiếng Việt và thẻ tự trả về vị trí cũ, không biến mất giả.

---

### 5. Khôi phục 3 tính năng hỏng ở Chi tiết Dự án: Thẻ Tài liệu thật, Thẻ Cài đặt & Đổi Quản lý dự án (`PDET-01`, `PDET-02`, `PDET-03`, `PDET-04`, `PDET-05`)
- **Trước khi sửa:** Thẻ *Tài liệu* dự án hiển thị 100% dữ liệu giả cứng; bấm *Cài đặt dự án* ra lỗi `404`; khung *Quản lý dự án* và nút *Đổi Quản lý dự án* bị ẩn; mở *Chỉnh sửa dự án* bị nhảy độ ưu tiên về `Medium`.
- **Đã sửa những gì:**
  - Nối thẻ **Tài liệu** (`ProjectFiles.tsx`) với API tệp đính kèm thật lọc theo `projectId`, hỗ trợ xem trước/tải xuống/xóa thật.
  - Đăng ký route `/projects/:id/settings` trong `routes.ts` và mở tab **Cài đặt** trên `ProjectDetailTabs.tsx` (chứa khu vực đóng/xóa dự án an toàn `ProjectDangerZone.tsx`).
  - Hiển thị thẻ **Quản lý dự án** từ `project.managerId` / `managerName`, bật nút **Đổi Quản lý dự án** cho Admin và chỉ lọc danh sách ứng viên hợp lệ thuộc phòng ban chủ quản (`ProjectMembersTableSection.tsx`, `ProjectMembers.tsx`, `ProjectMemberActionModals.tsx`).
  - Chuẩn hóa mã `ProjectPriority` `1..4` để mở form Sửa dự án luôn giữ đúng độ ưu tiên hiện tại (`projectPriority.ts`, `ProjectDetailHeader.tsx`).
- **Cách test trên hệ thống:**
  1. Mở một dự án bất kỳ (`/projects/:id`) → Chuyển sang tab **Tài liệu**: danh sách hiển thị đúng các tệp thật đã đính kèm trong các công việc của dự án đó (dự án mới chưa có tệp sẽ hiện trạng thái trống thật, không còn 2 file mẫu giả).
  2. Chuyển sang tab **Cài đặt** (hoặc bấm *Cài đặt* từ menu thẻ dự án ở `/projects`) → Mở đúng trang cài đặt dự án, không còn lỗi `404`.
  3. Chuyển sang tab **Thành viên** bằng tài khoản **Admin**: thấy rõ khung **Quản lý dự án** ở đầu trang và nút **Đổi Quản lý dự án**; bấm vào chỉ liệt kê nhân sự thuộc phòng ban của dự án.
  4. Đặt độ ưu tiên dự án là **Khẩn cấp** hoặc **Cao**, lưu lại rồi mở lại ngăn **Chỉnh sửa dự án** → Ô độ ưu tiên giữ nguyên đúng mức đã lưu, không bị nhảy về *Trung bình*.

---

### 6. Nhập hàng loạt Công việc & Nhân viên bằng Excel `.xlsx` / `.csv` thật (`KANBAN-01`, `EMP-01`)
- **Trước khi sửa:** Giao diện cho chọn `.xlsx` nhưng Backend dùng `StreamReader.ReadLineAsync` chỉ đọc được text CSV (chọn `.xlsx` hỏng 100%); file mẫu công việc dùng ngày cứng năm 2025 (luôn bị chặn lỗi ngày quá khứ); hướng dẫn nhân viên ghi sai 5 cột thay vì 6 cột; API mở `[AllowAnonymous]`.
- **Đã sửa những gì:**
  - Xây dựng bộ đọc bảng thật `TabularImportReader.cs` đọc trực tiếp cả **`.xlsx`** và **`.csv`** (từ chối rõ `.xls` cũ kèm hướng dẫn lưu sang `.xlsx`).
  - Sinh ngày động theo thời gian hiện tại/dự án trong file mẫu nhập công việc (`taskService.ts`, `ImportTaskModal.tsx`).
  - Cập nhật đúng hướng dẫn 6 cột ở `ImportEmployeeModal.tsx` và gỡ `[AllowAnonymous]` trên controller (`TaskController.cs`, `EmployeeController.cs`).
- **Cách test trên hệ thống:**
  1. Mở bảng việc của một dự án → Bấm **Nhập từ file** → Tải file mẫu về, mở bằng Microsoft Excel, thêm 2 dòng công việc, lưu dạng **`.xlsx`** rồi tải lên → Nhập thành công các công việc mới lên bảng.
  2. Vào trang **Nhân viên** (`/employees`) bằng tài khoản **Admin** → Bấm **Nhập danh sách** → Xem hướng dẫn đủ 6 cột, tải file `.xlsx` hoặc `.csv` hợp lệ lên → Nhập thành công và báo số dòng đạt/lỗi chi tiết.

---

## PHẦN II — ĐỢT 2: XÓA BỎ "TƯ DUY DEV", 100% TIẾNG VIỆT VĂN PHÒNG & GỠ VƯỚNG THAO TÁC (`36 P1`)

### 7. Việt hóa toàn bộ thông báo lỗi Máy chủ, Thông báo tự động & Quy tắc R5 Quản lý dự án (`AUTH-04`, `DEPT-01`, `EMP-02`, `PROJ-06`, `NOTIF-01`, `RBAC-01`, R5)
- **Đã sửa những gì:**
  - Dịch 100% thông báo lỗi nghiệp vụ từ tiếng Anh sang tiếng Việt tự nhiên trong: `CommonErrors.cs`, `UserErrors.cs`, `EmployeeErrors.cs`, `DepartmentError.cs`, `PositionErrors.cs`, `RoleErrors.cs`, `PermissionErrors.cs`, `ProjectErrors.cs`, `AttachmentError.cs`, `ChatErrors.cs`.
  - Sửa câu lỗi xóa dự án `CannotDeleteActiveProject` nói đúng bản chất trạng thái được phép xóa (`Đang lên kế hoạch` hoặc `Đã hủy`).
  - Gỡ bỏ các từ tiếng Anh chêm trong ngoặc `(Planning)`, `(Review)`, `(Reopen)`, `(In Progress)` ở thông báo hệ thống (`ProjectNotificationEventHandler.cs`, `TaskAssignmentNotificationHandler.cs`, `MoveTaskCommandHandler.cs`) và thay chữ `"dịch vụ Backend"` trong `errorContext.ts` thành `"hệ thống"`.
  - Bỏ kiểm tra tắt `project.ManagerId == currentUserId` ở 7 CommandHandler dự án/công việc, bắt buộc đi qua `_projectAccessService.IsProjectManagerAsync` để thu hồi quyền ngay khi người đó không còn giữ vai trò Quản lý hợp lệ.
- **Cách test trên hệ thống:**
  1. Thử tạo trùng mã phòng ban, trùng tên vai trò, trùng mã chức vụ, hoặc thử xóa dự án đang `Hoàn thành` → Mọi thông báo lỗi hiện 100% tiếng Việt dễ hiểu, chỉ rõ cách khắc phục.
  2. Giao việc mới hoặc gửi duyệt công việc rồi bấm biểu tượng **Chuông thông báo** (`/notifications`) → Nội dung thông báo hoàn toàn bằng tiếng Việt, không còn chữ `(Planning)`, `(Review)`, `(Reopen)`.

---

### 8. Gửi lại Email xác thực, Điều khoản đăng ký & Giao diện Nhân sự / Phòng ban (`AUTH-02`, `AUTH-03`, `EMP-02`, `EMP-03`, `DEPT-02`)
- **Đã sửa những gì:**
  - Thêm endpoint `POST /api/auth/resend-verification` (`ResendVerificationCommandHandler.cs`, `AuthController.cs`) và nút **Gửi lại email xác thực** (có đếm ngược 60 giây chống spam) ở cả 3 nơi: bước hoàn tất **Đăng ký** (`Register.tsx`), màn **Xác thực email lỗi/hết hạn** (`VerifyEmail.tsx`), và màn **Đăng nhập** khi tài khoản chưa kích hoạt email (`Login.tsx`).
  - Thay link `#` rỗng của **Điều khoản dịch vụ & Chính sách bảo mật** trên `Register.tsx` bằng hộp thoại nội dung đầy đủ và danh sách kiểm tra độ mạnh mật khẩu phản hồi trực tiếp khi gõ.
  - Mở lại mục **Chức vụ phòng ban** (`/positionuser`) trên menu trái cho Admin (`_nav.tsx`) và hiển thị nguyên nhân lỗi thật từ máy chủ khi không xóa được chức vụ (`PositonRoleUser.tsx`).
  - Ở form sửa nhân viên (`EmployeeModal.tsx`): đổi nhãn sai `Đã xác thực OTP` → `Đã xác thực email` và thêm chú thích giải thích vì sao ô *Họ và tên* đồng bộ theo hồ sơ tài khoản.
  - Khi xóa phòng ban (`useDepartments.ts`): dùng `confirmToast` hiển thị rõ **tên phòng ban** và **số lượng thành viên** hiện có.
- **Cách test trên hệ thống:**
  1. Mở `/register`: bấm vào **Điều khoản dịch vụ** và **Chính sách bảo mật** → Mở hộp thoại đọc được nội dung thật; gõ thử mật khẩu để thấy các tiêu chí đổi sang dấu tích xanh theo thời gian thực.
  2. Đăng nhập bằng một tài khoản chưa xác thực email ở `/login` → Xuất hiện thông báo tiếng Việt kèm nút **Gửi lại email xác thực** ngay bên dưới.
  3. Đăng nhập **Admin**: nhìn menu trái thấy mục **Chức vụ phòng ban**; vào **Phòng ban** (`/departments`) bấm xóa một phòng ban → Hộp xác nhận nêu rõ tên phòng và số nhân sự trong phòng; vào **Nhân viên** (`/employees`) bấm sửa 1 nhân viên → Thấy chú thích rõ dưới ô *Họ và tên* và huy hiệu *Đã xác thực email*.

---

### 9. Danh sách Dự án & Vai trò Thành viên thân thiện cho mọi phòng ban (`PROJ-02`, `PROJ-03`, `PROJ-04`, `PROJ-05`, `PDET-06`)
- **Đã sửa những gì:**
  - Ẩn nút **+ Tạo dự án** (trên thanh đầu trang và trong màn hình trống) đối với nhân viên không có quyền `PROJECT.CREATE` (`Projects.tsx`, `ProjectEmptyState.tsx`).
  - Việt hóa đồng bộ 100% trạng thái dự án (`Đang lên kế hoạch`, `Đang hoạt động`, `Tạm dừng`, `Hoàn thành`, `Đã hủy`), độ ưu tiên (`Thấp`, `Trung bình`, `Cao`, `Khẩn cấp`) và đổi nút `Kanban` → `Bảng việc` (`projectPriority.ts`, `ProjectCard.tsx`, `ProjectList.tsx`, `ProjectFilters.tsx`, `ProjectStatusMenu.tsx`).
  - Bổ sung mức **Khẩn cấp** vào form Tạo dự án; khi chọn phòng ban chưa có Trưởng phòng, hiển thị nút dẫn thẳng sang `/departments` cho Admin để bổ nhiệm (`ProjectCreateDrawer.tsx`, `ProjectEditDrawer.tsx`).
  - Việt hóa nhãn vai trò thành viên và trạng thái công việc khi bàn giao thành viên dự án, không còn lộ `Developer` hay mã số trạng thái (`ProjectMembersTableSection.tsx`, `ProjectMemberActionModals.tsx`).
- **Cách test trên hệ thống:**
  1. Đăng nhập tài khoản **Nhân viên thường**, vào `/projects` → **Không còn thấy nút `+ Tạo dự án`** gây hiểu lầm; các thẻ dự án hiển thị hoàn toàn tiếng Việt (`Đang hoạt động`, `Cao`, nút `Bảng việc`).
  2. Đăng nhập **Admin**, mở `/projects` → Bấm **+ Tạo dự án**: kiểm tra ô *Độ ưu tiên* có đủ 4 mức (`Thấp`, `Trung bình`, `Cao`, `Khẩn cấp`); chọn thử một phòng ban mới chưa có Trưởng phòng → Thấy hướng dẫn kèm lối tắt sang trang **Phòng ban**.
  3. Vào tab **Thành viên** của dự án → Cột vai trò hiển thị tiếng Việt thân thiện, không còn chữ `Developer` cho nhân viên văn phòng.

---

### 10. Bảng công việc kéo-thả (Kanban) & Biểu mẫu tạo việc (`KANBAN-02`, `KANBAN-03`, `KANBAN-04`, `TASK-06`)
- **Đã sửa những gì:**
  - Dự án tạo mới hoặc tạo bảng mới mặc định sinh tên **`Bảng công việc chính`** và 4 cột tiếng Việt: **`Cần làm`**, **`Đang thực hiện`**, **`Chờ duyệt`**, **`Hoàn thành`** (`KanbanBoard.cs`, `CreateProjectCommandHandler.cs`).
  - Gỡ khóa câm `isDropDisabled` khi dự án đang hoạt động/lên kế hoạch để khi nhân viên kéo thẻ sai bước (ví dụ kéo lúc dự án còn *Đang lên kế hoạch*, hoặc kéo thẳng từ *Đang thực hiện* sang *Hoàn thành* bỏ qua *Chờ duyệt*), hệ thống bật **thông báo tiếng Việt chỉ rõ bước cần làm tiếp theo**, đồng thời hiện biểu tượng ổ khóa trên thẻ bị khóa kéo (`KanbanColumnView.tsx`, `KanbanTaskCard.tsx`, `useKanban.ts`).
  - Công việc đã nằm ở cột **Hoàn thành** không còn bị bôi đỏ báo **`Quá hạn`**; ngày hạn trên thẻ hiển thị theo định dạng Việt Nam `dd/MM` (`KanbanTaskCard.tsx`).
  - Đồng bộ mã `TaskType` (`1 = Công việc thường`, `2 = Vấn đề / Lỗi cần xử lý`, `3 = Đề xuất / Hạng mục mới`) giữa giao diện tạo việc và AI tạo việc nhanh (`CreateTaskMetaFields.tsx`, `DraftProjectTaskCommandHandler.cs`), đổi `Label` → `Nhãn phân loại`, `Tạo board mới` → `Tạo bảng mới` (`CreateTaskLabelsField.tsx`, `KanbanHeader.tsx`).
- **Cách test trên hệ thống:**
  1. Tạo một dự án mới → Mở **Bảng việc**: tên bảng là **Bảng công việc chính**, 4 cột lần lượt là **Cần làm**, **Đang thực hiện**, **Chờ duyệt**, **Hoàn thành**.
  2. Khi dự án còn ở trạng thái **Đang lên kế hoạch**, thử nắm kéo 1 thẻ từ *Cần làm* sang *Đang thực hiện* → Xuất hiện thông báo giải thích cần chờ Quản lý dự án kích hoạt dự án.
  3. Kích hoạt dự án sang **Đang hoạt động**, đăng nhập **Nhân viên**, thử kéo thẻ từ *Đang thực hiện* nhảy thẳng sang *Hoàn thành* → Xuất hiện thông báo hướng dẫn kéo vào cột **Chờ duyệt** để Quản lý nghiệm thu trước.
  4. Xem một thẻ đã ở cột **Hoàn thành** có hạn chót trước ngày hôm nay → Không còn huy hiệu đỏ *Quá hạn*.

---

### 11. Trang Danh sách Công việc, Chi tiết Công việc, Trợ lý AI & Lịch công việc (`TASK-02`, `TASK-03`, `TASK-04`, `TASK-05`, `TASK-06`, `TASK-08`, `CAL-01`)
- **Đã sửa những gì:**
  - **Trang `/tasks` & tab Công việc dự án (`TaskListPage.tsx`, `CreateTaskModal.tsx`):**
    - Bỏ 3 ô chọn *Dự án / Bảng Kanban / Cột* bị lặp rối mắt trên thẻ bộ lọc của `/tasks`.
    - Nút **`+ Tạo công việc`** bấm mở ngay ở cả `/tasks` và trong tab *Công việc* của từng dự án; khi mở từ `/tasks`, người dùng chọn Dự án và Bảng ngay bên trong hộp thoại và danh sách *Người thực hiện* tự nạp **đúng thành viên của dự án đó**.
    - Ẩn nút `Xóa` đối với nhân viên không có quyền `TASK.DELETE` hoặc công việc đã hoàn thành; khi xóa hiện `confirmToast` ghi rõ chuyển vào **Thùng rác**.
  - **Chi tiết công việc (`TaskDetailModal.tsx` và các thành phần con):**
    - Tự động nhận diện `projectStatus` trả về từ API chi tiết việc: mở công việc từ **Lịch công việc** (`/calendar`) hoặc từ đường dẫn trực tiếp `/tasks/:id` đều tự khóa chỉnh sửa nếu dự án đang `Tạm dừng` / `Hoàn thành` / `Đã hủy` (`CAL-01`).
    - **Loại bỏ hoàn toàn 2 khối `Liên kết công việc phụ thuộc` và `Nhật ký giờ làm việc (Worklog)`** (xóa luôn các component/service Frontend và 2 API controller `TaskDependenciesController`, `WorkLogsController`, đồng thời bỏ lời nhắc WorkLog/phụ thuộc khỏi dự báo rủi ro AI) để giao diện chi tiết công việc tinh gọn, dễ dùng cho doanh nghiệp (`TASK-03`).
    - Giữ nút **`Lưu`** ở mục *Người thực hiện* khi gỡ bỏ người cuối cùng để đưa việc về *"Chưa phân công"* (`TaskAssigneesSection.tsx` — `TASK-04`).
    - Thêm nút **Xóa** (chuyển vào Thùng rác) trên thanh đầu chi tiết công việc cho người có quyền; đồng bộ mã `#XXXXXX` (6 ký tự cuối) khớp với thẻ Kanban; Việt hóa toàn bộ `Loại công việc`, ẩn `0h / 0 sp` khi bằng 0, thay chữ cứng `ME` ở ô bình luận bằng chữ viết tắt tên thật của người đang đăng nhập, cho phép đính kèm thêm `.txt, .csv, .zip, .rar, .7z`.
    - Ở **Trợ lý AI Công việc** (`TaskAIAssistantModal.tsx`): bỏ các chữ `(Breakdown)`, `(Summarizer)`, `Agile`, `(Action Items)`; định dạng đẹp bản tóm tắt không còn lộ ký tự `**` hay `###`; khi bấm **Áp dụng danh sách này vào Checklist** hệ thống lưu **đúng danh sách các bước vừa xem trước** mà không gọi AI sinh lại danh sách khác.
- **Cách test trên hệ thống:**
  1. Vào menu **Công việc** (`/tasks`) → Thanh lọc chỉ còn 4 ô gọn gàng; nút **`+ Tạo công việc`** sáng sẵn → Bấm vào, chọn Dự án bên trong modal, kiểm tra danh sách *Người thực hiện* chỉ hiện đúng thành viên dự án đó.
  2. Mở chi tiết 1 công việc đang có 1 người thực hiện → Bỏ tích người đó để danh sách trống → Nút **`Lưu`** vẫn hiện → Bấm **Lưu** và tải lại, công việc trở về *Chưa phân công*.
  3. Kéo xuống trong cửa sổ Chi tiết công việc → Giao diện chỉ tập trung gọn gàng vào **Mô tả**, **Danh sách kiểm tra (Checklist)**, **Tệp đính kèm**, **Bình luận** và **Lịch sử hoạt động** (đã gỡ bỏ hoàn toàn *Liên kết phụ thuộc* và *Nhật ký giờ làm việc*).
  4. Bấm nút **Trợ lý AI** trong chi tiết việc → Phân tích các bước thực hiện, xem danh sách đề xuất rồi bấm **Áp dụng** → Danh sách kiểm tra bên ngoài nhận đúng y hệt các dòng vừa xem trước; chuyển sang tab **Tóm tắt thảo luận** → Chữ in đậm/đầu dòng sạch đẹp, không còn dấu `**` hay `###`.
  5. Tạm dừng một dự án, sau đó vào menu **Lịch công việc** (`/calendar`), bấm vào một công việc của dự án đang tạm dừng đó → Mọi ô tiêu đề, mô tả, ngày hạn, người thực hiện, checklist, đính kèm đều ở chế độ **chỉ đọc**.

---

### 12. Trang Tổng quan, Kho Tệp, Nhật ký, Phân quyền & Quản lý phiên (`DASH-01..02`, `FILE-01..03`, `LOG-01`, `RBAC-01`, `SYS-01`)
- **Đã sửa những gì:**
  - **Tổng quan (`DashboardHeader.tsx`, `Dashboard.tsx`, `DashboardStats.tsx`, `DashboardStatCard.tsx`):** Đổi tiêu đề `Dashboard` → **`Tổng quan`** (cả ở tiêu đề trang, menu trái và đường dẫn); bỏ cụm `(Data Scoping)`; gắn điều hướng trực tiếp cho cả **8 thẻ số liệu** (bấm vào *Tổng dự án* sang `/projects`, *Công việc đang thực hiện* sang `/tasks`, *Công việc quá hạn / Đến hạn hôm nay* sang `/calendar`...).
  - **Kho Tệp (`TaskAttachmentRepository.cs`, `FileTable.tsx`, `Files.tsx`, `routes.ts`):**
    - Trả thêm **Tên công việc**, **Tên dự án** và **Tên người tải lên** từ Backend; trên bảng `/files` ẩn mã tệp UUID nội bộ, hiển thị cột **Thuộc công việc** bằng tên công việc bấm vào mở thẳng chi tiết việc đó, kèm cột **Dự án** và **Người tải lên**.
    - Gỡ bỏ 2 đường dẫn trang mẫu giả `/labels` và `/tags` khỏi `routes.ts`.
  - **Nhật ký Hoạt động & Kiểm toán (`logHelpers.ts`, `ActivityLogsPage.tsx`, `AuditLogsPage.tsx`):** Bổ sung từ điển ánh xạ tiếng Việt cho toàn bộ ô lọc và bảng hiển thị (`Tạo công việc`, `Di chuyển công việc`, `Đổi trạng thái`, `Quản lý dự án`, `Bảo mật & Phân quyền`...), bỏ chữ `(Activity Logs)` / `(Audit Logs)`.
  - **Quản lý người dùng & Quản lý phiên (`UserPage.tsx`, `_nav.tsx`):** Hiển thị đúng thông báo lỗi từ API khi xóa tài khoản thất bại; đồng bộ `ADMIN_ROLES` để tài khoản vai trò `ADMIN` và `ADMINISTRATOR` đều thấy mục **Quản lý phiên** trên menu trái.
- **Cách test trên hệ thống:**
  1. Mở trang **Tổng quan** (`/dashboard`) → Tiêu đề hiển thị **Tổng quan**; bấm thử vào thẻ **Tổng dự án**, **Tổng công việc**, **Công việc quá hạn** → Chuyển ngay sang trang tương ứng.
  2. Vào menu **Tệp** (`/files`) → Bảng hiển thị rõ **Tên tệp gốc** (không còn dòng UUID phụ), **Thuộc công việc** (bấm vào mở ngay công việc đó), **Dự án**, **Người tải lên**. Thử gõ `/labels` hoặc `/tags` trên thanh địa chỉ → Không còn trang dữ liệu giả.
  3. Vào **Hoạt động** (`/activities`) và **Nhật ký kiểm toán** (`/audit`) → Mở các ô lọc *Loại hoạt động*, *Module*, *Hành động*, *Đối tượng*: toàn bộ danh sách lựa chọn đều là tiếng Việt rõ nghĩa.
  4. Đăng nhập tài khoản có vai trò `ADMIN` → Nhìn menu trái thấy đầy đủ mục **Quản lý phiên** (`/sessions`).

---

### 13. Tin nhắn nội bộ, Cài đặt cá nhân & Báo cáo (`MSG-01`, `MSG-02`, `SET-01`, `SET-02`, `REP-01`)
- **Đã sửa những gì:**
  - **Tin nhắn nội bộ (`MessageComposer.tsx`, `MessageItem.tsx`, `MessageList.tsx`, `ChatHeader.tsx`, `Messages.tsx`, `useChat.ts`, `chatService.ts`, `chat.scss`):**
    - Nâng cấp ô nhập tin nhắn lên `<textarea>` tự giãn chiều cao: nhấn **`Shift + Enter`** để xuống dòng, nhấn **`Enter`** để gửi.
    - Gõ `@ten` **không dấu** vẫn tìm và gợi ý đúng thành viên có dấu tiếng Việt (ví dụ gõ `@nguyen` khớp `Nguyễn Văn A`).
    - Thêm nút **Chỉnh sửa** (biểu tượng cây bút) và **Thu hồi tin nhắn** (biểu tượng thùng rác có hộp hỏi xác nhận) trên các tin nhắn do mình gửi.
    - Thêm nút **Tìm kiếm** (biểu tượng kính lúp) trên thanh đầu cuộc trò chuyện để lọc/tìm nhanh tin nhắn cũ không phân biệt dấu ngay trong hội thoại.
  - **Cài đặt & Thanh đầu trang (`Settings.tsx`, `AppHeader.tsx`):** Đổi tiêu đề trang thành **`Hồ sơ & Cài đặt cá nhân`**, Việt hóa các chế độ hiển thị thành `Giao diện sáng / Giao diện tối / Theo thiết bị` (trong Cài đặt) và `Sáng / Tối / Tự động` (trên góc phải thanh tiêu đề).
  - **Báo cáo (`ReportsHeader.tsx`):** Đổi 2 nút `Export Excel` / `Export PDF` thành **`Xuất Excel`** và **`Xuất PDF`**.
- **Cách test trên hệ thống:**
  1. Vào menu **Tin nhắn** (`/messages`), mở một nhóm chat:
     - Gõ dòng 1, bấm **`Shift + Enter`** để xuống dòng 2, gõ `@` kèm tên đồng nghiệp **không dấu** → Popup hiện đúng người cần nhắc; bấm **`Enter`** để gửi.
     - Rê chuột vào tin nhắn vừa gửi → Bấm biểu tượng **Cây bút** để sửa nội dung và lưu (tin nhắn hiện chú thích *đã chỉnh sửa*); bấm biểu tượng **Thùng rác** → Xác nhận thu hồi → Tin nhắn chuyển thành *"Tin nhắn đã bị thu hồi"*.
     - Bấm biểu tượng **Kính lúp** ở góc trên bên phải khung chat → Gõ từ khóa không dấu để tìm lại tin nhắn cũ trong cuộc trò chuyện.
  2. Bấm biểu tượng mặt trời/mặt trăng ở góc trên bên phải màn hình và mở menu **Cài đặt** (`/settings`) → Tiêu đề là **Hồ sơ & Cài đặt cá nhân**, mọi chế độ sáng/tối hiển thị 100% tiếng Việt.
  3. Vào menu **Báo cáo** (`/reports`) → Hai nút xuất báo cáo hiển thị **`Xuất Excel`** và **`Xuất PDF`**.

---

## PHẦN III — CHECKLIST NGHIỆM THU NHANH

- [ ] **Auth:** Quên mật khẩu gửi link token (không làm mất mật khẩu cũ trước khi xác nhận); có nút Gửi lại email xác thực; Điều khoản mở được modal.
- [ ] **Tổng quan:** Tiêu đề *Tổng quan*; 8 thẻ số liệu bấm chuyển trang được.
- [ ] **Phòng ban & Nhân sự:** Menu có *Chức vụ phòng ban*; nhập Excel `.xlsx` nhân viên chạy thật; xóa phòng ban báo rõ số người.
- [ ] **Dự án & Chi tiết dự án:** Ẩn nút *+ Tạo dự án* với nhân viên thường; đủ 4 mức ưu tiên tiếng Việt; Tạm dừng/Hủy bắt nhập lý do; tab *Tài liệu* hiện dữ liệu thật; tab *Cài đặt* mở được không còn 404; Admin thấy nút *Đổi Quản lý dự án*.
- [ ] **Bảng việc (Kanban):** Mặc định 4 cột tiếng Việt; nhân viên kéo sai bước có thông báo hướng dẫn; việc ở cột *Hoàn thành* không báo *Quá hạn*; nhập Excel `.xlsx` công việc chạy thật.
- [ ] **Công việc & Lịch:** Tạo việc ngay trên `/tasks` gọn gàng; bỏ người làm cuối cùng vẫn có nút *Lưu*; đã gỡ bỏ sạch *Phụ thuộc* & *Giờ làm*; AI Breakdown áp dụng đúng danh sách đã xem trước; mở việc từ *Lịch* khóa đúng theo trạng thái dự án.
- [ ] **Kho Tệp & Phân quyền tệp:** Hiện tên Công việc (bấm mở được) + Dự án + Người tải lên; người ngoài không xóa/xem lén được tệp; không còn `/labels`, `/tags` giả.
- [ ] **Nhật ký, Phân quyền & Thùng rác:** Bộ lọc Nhật ký 100% tiếng Việt; menu *Quản lý phiên* hiện đủ cho `ADMIN`; Xóa vĩnh viễn ở Thùng rác dùng Modal khóa nền.
- [ ] **Tin nhắn, Cài đặt & Báo cáo:** Chat xuống dòng `Shift+Enter`, `@mention` không dấu, sửa/thu hồi/tìm tin nhắn; *Hồ sơ & Cài đặt cá nhân* và *Xuất Excel / Xuất PDF* 100% tiếng Việt.
