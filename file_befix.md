Các file đã sửa (kho này — backend)
File	Đã thay đổi gì
EnterpriseTaskManagement.API/Controllers/ApiController.cs	HandleFailure giờ trả thêm trường field (tên trường form) trong response JSON và trong mảng errors[], ánh xạ theo error.Code — ví dụ Email.InvalidGmail → "field": "Email", Employee.Code.AlreadyExists → "field": "EmployeeCode"
EnterpriseTaskManagement.Application\Handle\Employee\Command\CreateEmployee\CreateEmployeeCommandValidator.cs	Bổ sung rule Email: regex strict (tương tự Email.Create) + gợi ý sửa tên miền Gmail sai (gmail.con, gmial.com, …), gắn vào trường Email khi FluentValidation ném lỗi
EnterpriseTaskManagement.Tests/CreateEmployeeCommandValidatorTests.cs	Mới: 6 unit test (happy path, email sai format, email gmail typo, email thiếu, thiếu mã nhân viên, thiếu phòng ban) — pass 6/6
docs/PLAN_CREATE_EMPLOYEE_FIELD_VALIDATION.md	Cập nhật ghi chép phần backend đã triển khai
Cách frontend sẽ biết lỗi ở đâu
Khi FE submit POST /api/v1/employees:

Lỗi FluentValidation (dữ liệu struct sai): GlobalExceptionFilter trả HTTP 400 kèm errors: { "Email": ["..."], "EmployeeCode": [...] } — key chính là tên trường form (PascalCase).
Lỗi domain từ handler (email sai định dạng, trùng mã/email, phòng/chức vụ…): response giờ có thêm field: "Email" / field: "EmployeeCode" / field: "DepartmentId" / field: "PositionId" / field: "FullName", kèm code và message tiếng Việt.
Ví dụ FE nhập abc@gmail.con rồi nhấn Tạo:

Validator client-side (nếu FE viết theo plan) đã đỏ ngay ô Email.
Nếu vẫn submit được, server trả Email.InvalidGmail → field: "Email" → FE tô đỏ đúng ô Email với message "Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com)." — không chỉ hiện thông báo chung nữa.
Còn thiếu (phần frontend)
Kho này không có source frontend (chỉ backend .NET, CORS trỏ localhost:5173 / :3000). Tôi chưa thể implement UI vào đây. Nếu bạn có repo frontend chứa trang /employees (hoặc /emplyeees), hãy cho biết đường dẫn hoặc đưa vào workspace — tôi sẽ tiếp triển plan mục 3 (validation real-time theo từng ô + ánh xạ field từ server vào form).

Muốn tôi commit các thay đổi backend này vào nhánh main (hoặc tạo nhánh mới) không?