# TASK: AUDIT & REDESIGN SYSTEM ROLES AND PERMISSIONS – USER-CENTERED UX

## 1. BỐI CẢNH VÀ MỤC TIÊU

Dự án EnterpriseTaskManagement (EPM) hiện có hệ thống phân quyền người dùng với:
- Roles (Vai trò hệ thống).
- Permissions (Quyền truy cập).
- Quan hệ Role – Permission.
- Cơ chế Authorization kiểm soát truy cập Backend.

Frontend hiện đang hiển thị nhiều thuật ngữ kỹ thuật như:
- `project.create`
- `EMPLOYEE.CREATE`
- `Module`
- `Action`
- `Permission Code`
- `Create Employee`
- `View Audit Logs`

Các thuật ngữ này phù hợp với Developer nhưng không phù hợp với người quản trị nghiệp vụ.

Người sử dụng hệ thống không cần biết Permission được cấu tạo từ Module và Action như thế nào. Họ chỉ cần hiểu:
- Vai trò này có thể làm gì?
- Người giữ vai trò này được phép sử dụng những chức năng nào?
- Quyền này cho phép thực hiện hành động gì?
- Sự khác nhau giữa các vai trò là gì?

**Mục tiêu: Chuyển toàn bộ trải nghiệm quản lý Roles & Permissions từ tư duy kỹ thuật sang tư duy người sử dụng thực tế.**

Đây là công việc cải thiện UX/UI và cách tổ chức thông tin, không phải xây dựng lại hệ thống Authorization.

---

# PHASE 1: AUDIT TOÀN BỘ FRONTEND SOURCE CODE

BẮT BUỘC thực hiện audit trước khi sửa giao diện.

Không được chỉ mở một trang rồi sửa trực tiếp.

## 1.1. Tìm toàn bộ file liên quan đến Roles & Permissions

Kiểm tra toàn bộ Frontend Repository.

Tìm kiếm:
- Trang danh sách Roles.
- Trang tạo Role.
- Trang sửa Role.
- Modal tạo Role.
- Modal sửa Role.
- Trang danh sách Permissions.
- Modal tạo Permission.
- Modal sửa Permission.
- Các component hiển thị Permission.
- Các component lựa chọn Permission khi tạo/sửa Role.
- Các component hiển thị thông tin Role trong quản lý người dùng.
- Các component hiển thị tên Role trong các bảng, bộ lọc và chi tiết người dùng.

Không giới hạn tìm kiếm theo tên file.

Tìm kiếm theo:
- Route.
- Component.
- API Service.
- Hook.
- Permission Code.
- Các từ khóa kỹ thuật xuất hiện trong giao diện.

## 1.2. Tìm tất cả nơi render thuật ngữ kỹ thuật

Tìm các trường hợp hiển thị trực tiếp:
- Code.
- Module.
- Action.
- Permission Code.
- Permission Name bằng tiếng Anh.
- Permission Description bằng tiếng Anh.
- Tên quyền dạng `MODULE.ACTION`.
- Tên Role bằng mã kỹ thuật.
- Các thông tin nội bộ không có ý nghĩa với người sử dụng.

Đặc biệt kiểm tra cả:
- Table.
- Modal.
- Form.
- Dropdown.
- Select.
- Checkbox.
- Tooltip.
- Breadcrumb.
- Search.
- Filter.
- Toast.
- Validation Message.
- Confirmation Dialog.
- Detail View.

## 1.3. Audit Backend và Database

Kiểm tra:
- Permission Entity.
- Role Entity.
- RolePermission.
- API DTO.
- Permission Seed.
- Role Seed.
- Authorization Policies.
- Các API CRUD Role.
- Các API CRUD Permission.
- Các API lấy danh sách Permission.
- Các API gán quyền cho Role.

Xác định:
1. Các Role nào được hệ thống tạo sẵn?
2. Các Role nào là Role do người quản trị tạo?
3. Role nào đang có người dùng sử dụng?
4. Các Permission Code thực tế đang tồn tại?
5. Các Permission đang được sử dụng bởi Authorization?
6. Có sự khác nhau giữa System Role và Project Role hay không?

**Không nhầm System Role với vai trò thành viên trong dự án.**

System Role là vai trò phân quyền cấp hệ thống, áp dụng cho tài khoản người dùng trong EPM.

Project Role hoặc vai trò thành viên dự án là nghiệp vụ khác, không thuộc phạm vi thay đổi của task này.

## 1.4. Lập báo cáo Audit

Trước khi triển khai, tạo bảng:

| File | Chức năng | Vấn đề hiện tại | Hướng xử lý |
|---|---|---|---|
| RolesPage | Danh sách Role | Hiển thị thuật ngữ kỹ thuật | Chuyển sang ngôn ngữ nghiệp vụ |
| PermissionPage | Danh sách Permission | Hiển thị Permission Code | Ẩn mã kỹ thuật |
| RoleModal | Tạo/Sửa Role | Chọn quyền khó hiểu | Nhóm quyền theo module |
| PermissionModal | Tạo Permission | Yêu cầu nhập Module/Action | Đánh giá và loại bỏ khỏi UX nghiệp vụ |

Tên file trên chỉ là ví dụ. Phải sử dụng đúng tên file tìm thấy trong Repository.

Sau khi audit, tiếp tục triển khai, không dừng lại ở báo cáo.

---

# PHASE 2: CHUẨN HÓA NGÔN NGỮ HIỂN THỊ

## 2.1. Nguyên tắc

Người dùng phải đọc hiểu được chức năng mà không cần biết lập trình.

Không sử dụng:
- Permission Code làm tên hiển thị chính.
- Module và Action như những thuật ngữ bắt buộc người dùng phải nhập.
- Các tên tiếng Anh kỹ thuật chưa được giải thích.
- Những mô tả chung chung không phản ánh đúng hành vi.

Thay bằng:
- Tên chức năng tiếng Việt.
- Mô tả nghiệp vụ ngắn gọn.
- Nhóm chức năng rõ ràng.
- Cách diễn đạt nhất quán trên toàn bộ giao diện.

Ví dụ:

| Kỹ thuật hiện tại | Hiển thị mới |
|---|---|
| project.create | Tạo dự án mới |
| project.update | Chỉnh sửa thông tin dự án |
| project.delete | Xóa dự án |
| task.assign | Giao công việc cho thành viên |
| task.move | Di chuyển công việc giữa các cột |
| employee.create | Thêm nhân viên mới |
| employee.update | Chỉnh sửa thông tin nhân viên |
| audit_log.view | Xem nhật ký hoạt động |
| auth.unlock | Mở khóa tài khoản |

Đây là ví dụ. Phải đối chiếu Permission thực tế để tạo bảng ánh xạ đầy đủ.

## 2.2. Chuẩn hóa mô tả

Mỗi Permission cần có:
- Tên hiển thị: ngắn gọn, dễ hiểu.
- Mô tả: giải thích chính xác chức năng được cấp.
- Nhóm chức năng: module nghiệp vụ tương ứng.

Ví dụ:

Tên: Giao công việc cho thành viên.

Mô tả: Cho phép chỉ định thành viên chịu trách nhiệm thực hiện công việc.

Không dịch máy móc từng từ từ Permission Code.

## 2.3. Quản lý metadata

Tạo một nơi quản lý thống nhất metadata của Permission.

Có thể sử dụng cấu hình Frontend nếu Backend hiện tại chưa cung cấp dữ liệu mô tả phù hợp.

Metadata phải ánh xạ theo Permission Code thực tế.

Không hardcode tên quyền rải rác trong từng component.

Không tạo Permission Code mới chỉ để phục vụ việc hiển thị.

Permission Code phải được giữ nguyên.

---

# PHASE 3: REDESIGN TRANG QUẢN LÝ PERMISSIONS

Route hiện tại: `/permissions`.

## 3.1. Mục tiêu

Đây là danh mục các quyền mà hệ thống cung cấp.

Người quản trị cần hiểu các quyền có sẵn, không cần biết cách xây dựng Permission từ Module và Action.

## 3.2. Danh sách Permission

Thiết kế lại bảng theo hướng:

| STT | Nhóm chức năng | Tên quyền | Mô tả |
|---|---|---|---|
| 1 | Quản lý nhân viên | Xem danh sách nhân viên | Cho phép xem danh sách nhân viên |
| 2 | Quản lý nhân viên | Thêm nhân viên mới | Cho phép tạo nhân viên |
| 3 | Quản lý dự án | Tạo dự án mới | Cho phép tạo dự án |
| 4 | Quản lý công việc | Giao công việc | Cho phép giao công việc cho thành viên |

Dữ liệu trên chỉ minh họa cách trình bày.

Yêu cầu:
- Không hiển thị Code như cột chính.
- Không bắt người dùng hiểu Module và Action.
- Tên quyền phải bằng tiếng Việt.
- Mô tả phải dễ hiểu.
- Có tìm kiếm theo tên quyền, nhóm chức năng.
- Có bộ lọc theo module.
- Giao diện phân trang rõ ràng.
- Responsive trên Desktop, Laptop, Tablet và Mobile.

## 3.3. Xử lý chức năng tạo Permission

Đánh giá chức năng Thêm Permission hiện tại.

Với Permission được sử dụng để bảo vệ các API và Authorization Policy, không nên để người dùng nghiệp vụ tự tạo Permission tùy ý.

Đề xuất:
- Permission được định nghĩa và quản lý bởi Developer thông qua cơ chế Seed hoặc cấu hình hệ thống.
- Người quản trị thông thường chỉ xem danh mục quyền.
- Không cho phép sửa/xóa Permission đang được hệ thống sử dụng thông qua giao diện nghiệp vụ.
- Không tự ý xóa API hoặc chức năng tạo Permission nếu còn phụ thuộc kỹ thuật. Phải audit và đánh giá ảnh hưởng trước.
- Nếu cần duy trì công cụ quản trị kỹ thuật, phải tách biệt với trải nghiệm quản trị nghiệp vụ.

Không làm hỏng dữ liệu Permission hiện có.

---

# PHASE 4: REDESIGN TRANG QUẢN LÝ SYSTEM ROLES

Đây là phần quan trọng nhất.

## 4.1. Xác định đúng bản chất Role

Role trong task này là System Role.

Không phải:
- Phòng ban.
- Chức danh nhân sự.
- Vai trò thành viên dự án.
- Nhóm công việc.

Không được tự thêm khái niệm Trưởng phòng, Kế toán, Trưởng nhóm vào danh mục System Role nếu nghiệp vụ hiện tại không có.

Giữ nguyên các Role và nghiệp vụ thực tế đang tồn tại.

## 4.2. Phân biệt System Role và Custom Role

Audit dữ liệu hiện tại để xác định Role nào được hệ thống tạo sẵn và Role nào được người quản trị tạo.

Đề xuất quy tắc:

### System Role

Đặc điểm:
- Được hệ thống tạo sẵn.
- Là thành phần cốt lõi trong phân quyền.
- Không được sửa tên.
- Không được sửa mã.
- Không được thay đổi Permission.
- Không được xóa.
- Vẫn được phép sử dụng để gán cho người dùng theo nghiệp vụ hiện tại.

### Custom Role

Đặc điểm:
- Do người quản trị tạo thêm.
- Có thể đặt tên và mô tả.
- Có thể gán các Permission được hệ thống cung cấp.
- Có thể sửa tên, mô tả và Permission.
- Có thể xóa khi đảm bảo không gây ảnh hưởng đến người dùng đang sử dụng.

Quan trọng:
- Chỉ khóa cấu hình System Role.
- Không khóa chức năng quản lý tài khoản hoặc gán vai trò hợp lệ.
- Không được tự suy diễn Role nào là System Role chỉ dựa trên tên.
- Phải sử dụng đúng dữ liệu và cơ chế nhận diện hiện tại, ví dụ IsSystem hoặc trường tương đương.
- Nếu Backend chưa có cơ chế phân biệt System Role và Custom Role, phải báo cáo và đề xuất phương án tương thích trước khi sửa Database.

## 4.3. Danh sách Role

Thiết kế lại theo hướng người dùng nghiệp vụ.

Các cột đề xuất:

| Vai trò | Mô tả | Loại vai trò | Số quyền | Số người dùng | Thao tác |
|---|---|---|---|---|---|

Yêu cầu:
- Tên Role dễ hiểu.
- Mô tả bằng tiếng Việt.
- Phân biệt rõ Vai trò hệ thống và Vai trò tùy chỉnh.
- Có trạng thái hiển thị.
- Không đưa các mã nội bộ ra giao diện chính.
- Role hệ thống không hiển thị nút sửa/xóa/gán quyền nếu các thao tác đó không được phép.
- Role tùy chỉnh có các thao tác hợp lệ.

## 4.4. Tạo Custom Role

Thiết kế form đơn giản:

Thông tin vai trò:
- Tên vai trò.
- Mô tả.

Thiết lập quyền:
- Các module được chia nhóm rõ ràng.
- Tên module bằng tiếng Việt.
- Tên quyền bằng tiếng Việt.
- Mô tả quyền dễ hiểu.
- Checkbox chọn từng quyền.
- Checkbox chọn toàn bộ quyền của một module.
- Hiển thị số quyền đã chọn / tổng số quyền.

Không hiển thị Module Code và Action Code dưới dạng trường nhập liệu.

Không bắt người dùng phải tự nhập Permission Code.

Không tự động cấp tất cả quyền khi tạo Role.

## 4.5. Chỉnh sửa Custom Role

Cho phép:
- Sửa tên.
- Sửa mô tả.
- Thêm Permission.
- Bỏ Permission.

Có xác nhận trước khi lưu nếu thay đổi quyền có ảnh hưởng lớn.

Không làm thay đổi các Role khác.

Không cho phép chỉnh sửa System Role.

## 4.6. Chi tiết Role

Khi xem chi tiết một Role, hiển thị:

- Tên vai trò.
- Mô tả.
- Loại vai trò.
- Tổng số quyền.
- Các module đang được cấp quyền.
- Danh sách chức năng được phép thực hiện.

Người dùng có thể đọc và hiểu phạm vi quyền mà không cần xem Permission Code.

---

# PHASE 5: ĐỒNG BỘ CÁC TRANG LIÊN QUAN

Không chỉ sửa hai trang `/roles` và `/permissions`.

Kiểm tra tất cả nơi hiển thị System Role hoặc Permission trong toàn bộ Frontend.

Đặc biệt:
- Quản lý người dùng.
- Form tạo tài khoản.
- Form chỉnh sửa tài khoản.
- Chi tiết người dùng.
- Bộ lọc Role.
- Dropdown chọn Role.
- Thông tin tài khoản đăng nhập.
- Các trang quản trị liên quan.

Ví dụ:
Nếu API trả về Role Code `EMPLOYEE`, người dùng nên nhìn thấy tên vai trò tương ứng bằng tiếng Việt, không phải mã kỹ thuật.

Nếu một Permission được hiển thị ở bất kỳ trang nào, phải sử dụng cùng một quy tắc ánh xạ metadata.

Không thay đổi Project Role hoặc các quyền thành viên dự án nếu chúng không thuộc System Role.

---

# PHASE 6: BACKEND, DATABASE VÀ BẢO MẬT

Đây là task cải thiện UX, không được phá vỡ cơ chế Authorization.

Bắt buộc:

1. Giữ nguyên Permission Code.
2. Giữ nguyên Permission ID.
3. Giữ nguyên Role ID.
4. Giữ nguyên quan hệ Role – Permission.
5. Giữ nguyên Authorization Policy.
6. Giữ nguyên các API nghiệp vụ đang hoạt động.
7. Không làm mất dữ liệu phân quyền hiện có.
8. Không làm thay đổi quyền mặc định của các tài khoản.
9. Không để Custom Role vượt quá quyền mà người tạo được phép cấp.
10. Backend phải thực thi việc bảo vệ System Role, không chỉ ẩn nút trên Frontend.

Nếu cần thay đổi Database:
- Phải có migration.
- Phải tương thích dữ liệu cũ.
- Phải có phương án rollback.
- Phải kiểm thử trên dữ liệu hiện tại.

Không thay đổi kiến trúc Clean Architecture hiện có.

---

# PHASE 7: TESTING VÀ NGHIỆM THU

## 7.1. Permission

- Tất cả Permission thực tế đều có tên hiển thị.
- Không có Permission Code bị ánh xạ sai.
- Không hiển thị thuật ngữ kỹ thuật ở giao diện nghiệp vụ.
- Tìm kiếm tiếng Việt hoạt động.
- Lọc module hoạt động.
- Chi tiết Permission hiển thị chính xác.

## 7.2. System Role

- Role hệ thống không thể bị chỉnh sửa.
- Role hệ thống không thể bị xóa.
- Role hệ thống không thể bị thay đổi Permission.
- Role hệ thống vẫn hoạt động bình thường.
- Không ảnh hưởng đến tài khoản đang sử dụng Role hệ thống.

## 7.3. Custom Role

- Tạo Role thành công.
- Chọn Permission chính xác.
- Sửa tên và mô tả thành công.
- Thêm/bỏ Permission thành công.
- Xóa Role có kiểm tra người dùng phụ thuộc.
- Không thể cấp quyền vượt phạm vi cho phép.

## 7.4. Integration

- API hoạt động đúng.
- Authorization không bị ảnh hưởng.
- Tài khoản đăng nhập vẫn nhận đúng Role.
- Các trang quản lý người dùng hiển thị tên Role chính xác.
- Không có lỗi TypeScript.
- Không có lỗi Console.
- Không phát sinh lỗi giao diện.

## 7.5. Responsive

Kiểm tra:
- Desktop.
- Laptop.
- Tablet.
- Mobile.

Không được xuất hiện:
- Bảng tràn màn hình.
- Modal vượt kích thước màn hình.
- Checkbox khó thao tác.
- Tên quyền bị cắt mất nội dung.
- Nút thao tác bị che khuất.

---

# PHASE 8: BÁO CÁO HOÀN THÀNH

Sau khi triển khai, báo cáo:

1. Toàn bộ file đã audit.
2. Toàn bộ file đã chỉnh sửa.
3. Những nơi trước đây hiển thị thuật ngữ kỹ thuật.
4. Bảng ánh xạ Permission Code sang tên tiếng Việt.
5. Danh sách System Role được bảo vệ.
6. Các thay đổi về Custom Role.
7. Những API hoặc Database có thay đổi.
8. Kết quả kiểm thử.
9. Những vấn đề còn tồn tại.

## RÀNG BUỘC QUAN TRỌNG

- Không tự ý viết lại toàn bộ hệ thống Roles & Permissions.
- Không tạo thêm nghiệp vụ không tồn tại.
- Không biến System Role thành vai trò phòng ban.
- Không nhầm System Role với Project Role.
- Không thay đổi Permission Code.
- Không xóa Permission đang được Backend sử dụng.
- Không thay đổi quy tắc phân quyền hiện tại.
- Không thay đổi các module ngoài phạm vi cần thiết.
- Không sử dụng dữ liệu mock thay thế API.
- Không chỉ sửa tên hiển thị ở một trang mà bỏ sót những nơi khác.
- Ưu tiên tái sử dụng CoreUI React 5 và cấu trúc React + Vite + TypeScript hiện có.

**TIÊU CHUẨN NGHIỆM THU CUỐI CÙNG:**

Một người không có kiến thức lập trình khi truy cập trang quản lý vai trò và quyền phải hiểu được:
- Vai trò này là gì?
- Vai trò này có thể làm những gì?
- Quyền này cho phép thực hiện hành động gì?
- Vai trò nào là vai trò hệ thống?
- Vai trò nào do quản trị viên tạo thêm?

Người dùng không cần biết Module, Action, Permission Code hay cấu trúc kỹ thuật phía sau để sử dụng chức năng.

Hãy triển khai theo đúng nguyên tắc: **Hệ thống phục vụ người sử dụng, không bắt người sử dụng phải hiểu cấu trúc kỹ thuật của hệ thống.**