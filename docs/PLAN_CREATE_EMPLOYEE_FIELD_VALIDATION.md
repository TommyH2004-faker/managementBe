# Kế hoạch: Hiển thị lỗi tạo nhân viên theo từng trường trước khi nhấn nút Tạo

## Mục tiêu
Khi tạo nhân viên (`POST /api/v1/employees`), từng trường trên form (Mã nhân viên, Họ và tên, Email, Phòng ban, Chức vụ…) phải:
1. Báo lỗi **ngay khi nhập/sửa/xoá ô** (blur hoặc input), không cần đợi nút Tạo — ví dụ email `abc@gmail.con` phải đỏ với thông báo gợi ý `@gmail.com` ngay khi rời ô.
2. Khi nhấn Tạo, lỗi từ server (400/409) phải được **ánh xạ về đúng trường** và tô đ red dưới ô đó, kèm thông báo cụ thể; không chỉ hiện một toast/thông báo chung.

---

## 1. Nghiên cứu mã hiện tại (đã xác nhận)

| Thành phần | Đường dẫn | Trạng thái |
|---|---|---|
| Command (input) | `EnterpriseTaskManagement.Application/Handle/Employee/Command/CreateEmployee/CreateEmployeeCommand.cs` | Có `EmployeeCode`, `FullName`, `Email`, `DepartmentId`, `PositionId`, `JoinedDate`, `PendingUserId` |
| Validator | `…/CreateEmployee/CreateEmployeeCommandValidator.cs` | Có FluentValidation; đã bổ sung rule Email strict regex + gợi ý gmail (xem phần đã triển khai) |
| Handler | `…/CreateEmployee/CreateEmployeeCommandHandler.cs` | Gọi `Email.Create` strict + gợi ý gmail; kiểm tra trùng mã/email, phòng/chức vụ, quyền… trả `EmployeeErrors.*` |
| Response | `…/CreateEmployee/CreateEmployeeResponse.cs` | `EmployeeId`, `UserId`, `EmployeeCode`, `Username`, `LinkedExistingAccount` |
| Validation pipeline | `EnterpriseTaskManagement.Application/Behaviors/ValidationBehavior.cs` | Đã đăng ký trong `Program.cs:106-107`, ném `ValidationException` nếu invalid |
| Global exception filter | `EnterpriseTaskManagement.API/Filters/GlobalExceptionFilter.cs:25-50` | Bắt `ValidationException` → HTTP 400, body `errors: { tênTrường: [thông báo] }` |
| HandleFailure (domain error từ handler) | `EnterpriseTaskManagement.API/Controllers/ApiController.cs:54-93` | **Đã bổ sung** trường `field` (tên trường form) vào phản hồi lỗi, ánh xạ theo `error.Code` |

**Kho này không chứa frontend** (chỉ load-tests k6 ngoài ra). Frontend chạy riêng (CORS trong `Program.cs:364-377` cho phép `localhost:5173` và `localhost:3000`). Do đó phần UI trong plan này là **kế hoạch triển khai ở repo frontend**, không thể commit code UI vào kho này ngay bây giờ.

---

## 2. Đã triển khai (kho này — backend)

### B2.1. Validator email chuyên sâu (`CreateEmployeeCommandValidator.cs`)
- Thêm rule `Matches` với regex strict giống `Email.Create` (`^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9-]+(\.[a-zA-Z0-9-]+)*\.[a-zA-Z]{2,}$`), chỉ áp dụng khi email không rỗng, với message: `"Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com)."`
- Thêm rule `Must` kiểm tên miền Gmail sai (`gmai.com`, `gmial.com`, `gamil.com`, `gnail.com`, `gmail.con`, `gmail.co`, `gmail.cm`, `gmail.vn`) — message: `"Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com)."`.
- Cải thiện message cho các trường bắt buộc: FullName (`"Vui lòng nhập họ và tên nhân viên."`), DepartmentId (`"Vui lòng chọn phòng ban."`), PositionId (`"Vui lòng chọn chức vụ."`).

### B2.2. Response lỗi domain có trường `field`
`EnterpriseTaskManagement.API/Controllers/ApiController.cs` — hàm `GetFieldForError(Error)` ánh xạ code lỗi sang tên trường form:
- `Employee.Code.Required`, `Employee.Code.AlreadyExists` → `EmployeeCode`
- `Email.Empty`, `Email.Invalid`, `Email.InvalidGmail`, `Employee.Email.AlreadyExists`, `Employee.Account.Locked` → `Email`
- `Employee.Department.NotFound`, `Employee.Department.Inactive`, `Employee.Department.Required` → `DepartmentId`
- `Employee.Position.NotFound`, `Employee.Position.Inactive`, `Employee.Position.Required` → `PositionId`
- `Employee.FullName.Required` → `FullName`
- Response JSON giờ có thêm trường `field` (và trong mảng `errors[]`).

### B2.4. Unit test (`EnterpriseTaskManagement.Tests/CreateEmployeeCommandValidatorTests.cs`)
6 test: happy path, email sai format, email gmail typo, email thiếu, thiếu mã nhân viên, thiếu phòng ban — **đã pass** (6/6).

---

## 3. Còn triển khai — Frontend (repo riêng, plan-only tại đây)

### B3.1. Trạng thái form và lỗi theo từng trường
- State lỗi: `{ employeeCode?: string[], fullName?: string[], email?: string[], departmentId?: string[], positionId?: string[], __server?: string }`.
- Mỗi ô input có: giá trị, `isTouched`, `errorMessages[]`, hiển thị chữ đỏ dưới ô khi có lỗi + viền ô đỏ.

### B3.2. Validation phía client (trước khi submit)
| Trường | Quy tắc client | Thông báo gợi ý |
|---|---|---|
| Mã nhân viên | Bắt buộc (trừ luồng duyệtPendingUser); 4–50 ký tự | `"Vui lòng nhập mã nhân viên."` / `"Mã nhân viên từ 4 đến 50 ký tự."` |
| Họ và tên | Bắt buộc, ≤ 200 ký tự | `"Vui lòng nhập họ và tên nhân viên."` |
| Email | Bắt buộc; định dạng email (regex tương như validator mới); gợi ý gmail | `"Vui lòng nhập email."` / `"Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com)."` / `"Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com)."` |
| Phòng ban | Bắt buộc | `"Vui lòng chọn phòng ban."` |
| Chức vụ | Bắt buộc | `"Vui lòng chọn chức vụ."` |

- Nút **Tạo** bị `disabled` khi form chưa hợp lệ (hoặc cho phép submit nhưng vẫn đánh dấu lỗi theo trường — tuỳ UX).
- Khi người dùng nhập lại vào ô đang lỗi → xóa lỗi client của ô đó ngay.

### B3.3. Xử lý lỗi từ server sau submit
Gọi `POST /api/v1/employees`; khi phản hồi:
- **400 `VALIDATION_ERROR`** (từ `GlobalExceptionFilter`): đọc `errors` dict (`{ Email: [...], EmployeeCode: [...] }`), gán từng mảng vào state lỗi tương ứng, tô đ red các ô, focus ô lỗi đầu tiên, cuộn form vào ô đó.
- **400/409 domain từ handler** (có thêm trường `field`): đọc `field` (ví dụ `"Email"`), gán lỗi vào ô đó.
- **409 Conflict** (trùng mã/email): `field` = `EmployeeCode` hoặc `Email`.
- **403 Forbidden** (phòng ban/quyền): thông báo chung (toast/banner trên form), không tô đ ô cụ thể.

### B3.4. Chuẩn hóa tên trường giữa backend và frontend
Backend dùng tên trường PascalCase trong response lỗi validator (`Email`, `EmployeeCode`, `FullName`, `DepartmentId`, `PositionId`). Frontend nên dùng bản ánh xạ cố định thay vì dựa vào message text, tránh lỗi khi message đổi.

---

## 4. Bảng ánh xạ lỗi đề xuất (dành cho FE implement)

| Mã lỗi server | Trường form | Thông báo hiển thị (gợi ý) |
|---|---|---|
| `Email.Invalid` | Email | `"Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com)."` |
| `Email.InvalidGmail` | Email | `"Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com)."` |
| `Email.Empty` | Email | `"Vui lòng nhập email."` |
| `Employee.Code.Required` | Mã nhân viên | `"Vui lòng nhập mã nhân viên."` |
| `Employee.Code.AlreadyExists` | Mã nhân viên | `"Mã nhân viên này đã tồn tại trong hệ thống."` |
| `Employee.FullName.Required` | Họ và tên | `"Vui lòng nhập họ và tên nhân viên."` |
| `Employee.Department.Required` / `DepartmentNotFound` / `DepartmentInactive` | Phòng ban | `"Vui lòng chọn phòng ban."` / `"Không tìm thấy phòng ban đã chọn."` / `"Phòng ban đã ngừng hoạt động."` |
| `Employee.Position.Required` / `PositionNotFound` / `PositionInactive` | Chức vụ | `"Vui lòng chọn chức vụ."` / `"Không tìm thấy chức vụ đã chọn."` / `"Chức vụ đã ngừng hoạt động."` |
| `Employee.Email.AlreadyExists` | Email | `"Email nhân viên này đã tồn tại trong hệ thống."` |
| `Employee.Account.Locked` | Email | `"Tài khoản gắn với email này đang bị khóa…"` |

---

## 5. Kiểm thử & Definition of Done

### Backend (đã xong)
- [x] Validator từ chối email sai định dạng + gợi ý gmail, gắn đúng trường `Email`.
- [x] Unit test validator cover các trường hợp trên (6/6 pass).
- [x] `POST /api/v1/employees` với body invalid → 400 kèm `errors` theo từng trường (qua `GlobalExceptionFilter`).
- [x] Lỗi domain từ handler (Email.Create, trùng mã/email…) trả kèm `field` trong response (`ApiController.HandleFailure`).

### Frontend (repo riêng)
- [ ] Nhập email `abc@gmail.con`, rời ô → ô Email đỏ ngay, không cần nhấn Tạo.
- [ ] Nhập lại email hợp lệ → lỗi Email biến mất ngay.
- [ ] Bỏ trống các trường bắt buộc, rời ô → từng ô đỏ với thông báo tương ứng.
- [ ] Nhấn Tạo với dữ liệu lỗi → submit bị chặn (hoặc lỗi server trả về) → các ô lỗi đỏ đúng field.
- [ ] Nhận 409 trùng mã/email → ô Mã nhân viên / Email đỏ.
- [ ] Nhận 403 quyền phòng ban → thông báo chung, không tô đ ô sai.

---

## 6. Đề xuất thứ tự triển khai
1. Backend (kho này) — đã xong (xem mục 2).
2. Frontend (repo riêng) — cần repo frontend; hãy cho tôi biết đường dẫn nếu muốn tôi tiếp tục ở đó.
