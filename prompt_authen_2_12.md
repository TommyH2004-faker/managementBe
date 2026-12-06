# PROMPT TRIỂN KHAI PHASE 1 – FIX AUTHENTICATION, REFRESH TOKEN VÀ USER SESSION CHO EPM

Bạn là Senior .NET Backend Engineer và Security Engineer, có kinh nghiệm với .NET 8, ASP.NET Core Web API, Clean Architecture, CQRS/MediatR, EF Core, PostgreSQL, JWT và React.

Tôi đang phát triển hệ thống EnterpriseTaskManagement (EPM).

Công nghệ:
- Backend: .NET 8, Clean Architecture, CQRS/MediatR, EF Core, PostgreSQL.
- Frontend: React, Vite, TypeScript, CoreUI.
- Authentication: JWT Access Token + Refresh Token lưu trong HttpOnly Cookie.
- Frontend sử dụng Axios với `withCredentials` và cơ chế refresh queue.
- Backend có UserSession để quản lý các phiên đăng nhập.
- Không lưu Refresh Token trong localStorage.

Tôi đã có báo cáo Audit Authentication & Browser Storage. Hãy đọc báo cáo và đối chiếu với source code thực tế trước khi triển khai.

Đây là nhiệm vụ IMPLEMENT CODE thực tế cho PHASE 1, không chỉ phân tích hoặc đề xuất.

---

# I. NGHIỆP VỤ CỐT LÕI – PHẢI HIỂU ĐÚNG TRƯỚC KHI SỬA CODE

## 1. Quy trình tạo nhân viên và tài khoản đăng nhập

EPM có hai bảng quan trọng:

### Bảng EmployeeProfiles

Đây là bảng lưu hồ sơ nhân viên, chứa các thông tin nghiệp vụ của nhân viên.

Khi Admin/Manager tạo một nhân viên, hệ thống thực hiện nghiệp vụ tạo hồ sơ nhân viên.

### Bảng Users

Đây là bảng lưu tài khoản đăng nhập và thông tin xác thực của người dùng.

Khi tạo nhân viên, hệ thống đồng thời tạo một tài khoản `Users` tương ứng. Thông tin tài khoản được khởi tạo dựa trên thông tin nhân viên theo quy tắc nghiệp vụ hiện có.

Nhân viên sử dụng tài khoản này để đăng nhập hệ thống.

### Quan hệ giữa hai bảng

`EmployeeProfiles.UserId = Users.Id`

Trong đó:

- `Users.Id`: ID của tài khoản đăng nhập.
- `EmployeeProfiles.Id`: ID riêng của hồ sơ nhân viên.
- `EmployeeProfiles.UserId`: Khóa ngoại trỏ đến `Users.Id`.

Không được nhầm lẫn ba giá trị này.

### Luồng nghiệp vụ

```text
Admin / Manager tạo nhân viên
            |
            v
Tạo EmployeeProfile
            |
            v
Tạo tài khoản Users tương ứng
            |
            v
Gắn EmployeeProfiles.UserId = Users.Id
            |
            v
Nhân viên sử dụng tài khoản Users để đăng nhập
            |
            v
Backend xác thực tài khoản từ Users
            |
            v
Từ Users.Id truy xuất EmployeeProfiles.UserId
            |
            v
Lấy được EmployeeProfiles.Id và thông tin nhân viên
```

Lưu ý: Đây là mô tả nghiệp vụ cần được đối chiếu với code hiện tại. Không tự ý đảo thứ tự tạo bản ghi hoặc thay đổi quy trình tạo nhân viên đang hoạt động.

## 2. Nguyên tắc Authentication

Khi đăng nhập:

1. Tìm tài khoản trong `Users`.
2. Xác minh mật khẩu dựa trên PasswordHash của `Users`.
3. Kiểm tra trạng thái tài khoản trong `Users`.
4. Lấy `Users.Id` làm UserId.
5. Truy xuất hồ sơ nhân viên tương ứng bằng:

   `EmployeeProfiles.UserId == Users.Id`

6. Lấy `EmployeeProfiles.Id` làm EmployeeId.
7. Phát hành JWT và tạo UserSession theo đúng định danh.

Không được xác thực mật khẩu bằng EmployeeProfiles.

Không được lấy EmployeeProfiles.Id để truy vấn tài khoản Users.

Không được coi Users.Id và EmployeeProfiles.Id là cùng một giá trị.

## 3. Nguyên tắc JWT Claims

Trước khi sửa `JwtProvider.cs`, phải tìm toàn bộ nơi đang sử dụng JWT Claims.

Quy tắc định danh:

| Claim/Thông tin | Giá trị |
|---|---|
| JWT sub | Users.Id |
| user_id | Users.Id nếu hệ thống đang sử dụng |
| employee_id | EmployeeProfiles.Id |
| UserSession.UserId | Users.Id |
| EmployeeProfiles.UserId | Users.Id |

Nếu hệ thống đang sử dụng tên claim khác thì giữ nguyên contract hiện tại và chỉ sửa giá trị sai.

Khi phát hành JWT cho nhân viên:

- Lấy UserId từ Users.Id.
- Truy xuất EmployeeProfile bằng EmployeeProfiles.UserId = UserId.
- Nếu có EmployeeProfile, claim employee_id phải là EmployeeProfiles.Id.
- Không gán employee_id = Users.Id.
- Không tự tạo EmployeeId giả.

Với tài khoản đặc biệt hoặc tài khoản không có EmployeeProfile, phải kiểm tra nghiệp vụ thực tế và xử lý rõ ràng. Không được tự ý cho rằng mọi tài khoản đều bắt buộc có EmployeeProfile nếu code hiện tại hỗ trợ tài khoản khác.

## 4. Nguyên tắc UserSession

UserSession đại diện cho phiên đăng nhập của một tài khoản.

Vì vậy:

`UserSession.UserId = Users.Id`

Không sử dụng EmployeeProfiles.Id để tạo hoặc truy vấn UserSession.

Việc truy xuất EmployeeProfile là một bước riêng, phục vụ nghiệp vụ nhân viên.

---

# II. PHẠM VI TRIỂN KHAI PHASE 1

Chỉ triển khai bốn nhóm vấn đề sau:

1. Fix Refresh Token Flow.
2. Fix Logout và UserSession Revocation.
3. Fix HTTP Status Code và Authentication Error Handling.
4. Fix Temporary Login Lockout.

Đồng thời kiểm tra và sửa lỗi định danh UserId/EmployeeId trong Authentication Claims nếu có sai sót đã được xác minh.

Không triển khai Phase 2 và Phase 3.

---

# III. TASK 1 – FIX REFRESH TOKEN FLOW

## Vấn đề cần kiểm tra

Theo báo cáo Audit:

- Frontend `authStorage.refreshAccessToken()` có thể đang gửi `{}`.
- Backend `AuthController.RefreshToken` có thể yêu cầu `request.AccessToken`.
- Contract giữa hai phía không thống nhất.
- Khi Access Token hết hạn, người dùng có thể bị đăng xuất dù Refresh Token Cookie còn hợp lệ.

## Yêu cầu triển khai

1. Đọc toàn bộ luồng Login, Refresh Token, Token Rotation, UserSession và Logout.

2. Xác minh Refresh Token đang được lưu trữ và kiểm tra như thế nào.

3. Nếu hệ thống đang sử dụng Cookie-based Refresh Token:
   - Frontend không cần gửi Access Token trong body để refresh.
   - Backend đọc Refresh Token từ HttpOnly Cookie.
   - Không yêu cầu JavaScript đọc HttpOnly Cookie.
   - Không trả Refresh Token về response body.
   - Không lưu Refresh Token trong localStorage/sessionStorage.

4. Backend phải kiểm tra:
   - Refresh Token hợp lệ.
   - Refresh Token chưa hết hạn.
   - Refresh Token chưa bị thu hồi.
   - UserSession hợp lệ.
   - User tương ứng tồn tại.
   - User vẫn được phép đăng nhập.

5. Sau khi xác thực Refresh Token:
   - Lấy UserId từ UserSession/Refresh Token theo thiết kế hiện tại.
   - UserId phải là Users.Id.
   - Nếu cần EmployeeId, truy xuất EmployeeProfiles bằng UserId.
   - Không sử dụng EmployeeProfiles.Id làm UserId.
   - Phát hành Access Token mới với claims đúng.
   - Thực hiện Rotation theo thiết kế an toàn hiện tại.

6. Xử lý Refresh Token reuse/replay:
   - Không chấp nhận token cũ vô thời hạn.
   - Có cơ chế phát hiện việc sử dụng lại token đã rotate.
   - Xử lý refresh đồng thời từ nhiều tab hoặc nhiều request.
   - Không tự ý thêm grace window 5–10 giây nếu chưa có thiết kế và kiểm thử chứng minh an toàn.

7. Kiểm tra cấu hình Cookie:
   - HttpOnly.
   - Secure theo môi trường.
   - SameSite phù hợp với kiến trúc frontend/backend thực tế.
   - Path khớp endpoint.
   - Domain phù hợp.
   - Expiration khớp với Refresh Token.

Không tự ý thay đổi SameSite, Domain hoặc Path khi chưa kiểm tra cấu hình triển khai.

## Tiêu chí nghiệm thu

- Access Token hết hạn, Refresh Token còn hạn: refresh thành công.
- Refresh Token hết hạn: refresh thất bại.
- Refresh Token đã revoke: refresh thất bại.
- User bị Locked/Inactive/Deleted: refresh thất bại.
- UserSession không hợp lệ: refresh thất bại.
- Refresh thành công phải phát hành Access Token mới.
- Claims mới vẫn phải đúng UserId và EmployeeId.
- Không phát sinh lỗi nhầm định danh.
- Không lưu Refresh Token vào Browser Storage.

---

# IV. TASK 2 – FIX LOGOUT VÀ USERSESSION REVOCATION

## Vấn đề cần kiểm tra

Theo Audit:

- Frontend logout có thể không gửi Bearer Access Token.
- Backend Logout có thể đang yêu cầu `[Authorize]`.
- Logout có thể trả 401 khi Access Token hết hạn.
- UserSession có thể không được revoke.
- Cookie có thể không được xóa đúng.

## Yêu cầu Backend

Thiết kế Logout phù hợp với Refresh Token Cookie.

Mục tiêu: người dùng vẫn có thể logout khi Access Token đã hết hạn nhưng Refresh Token Cookie vẫn tồn tại.

Kiểm tra và triển khai phù hợp với kiến trúc hiện tại:

1. Xác định session hiện tại bằng Refresh Token Cookie.
2. Xác định UserSession tương ứng.
3. UserSession.UserId phải là Users.Id.
4. Thu hồi đúng session hiện tại.
5. Không cho phép Refresh Token của session đã logout tiếp tục sử dụng.
6. Xóa HttpOnly Cookie.
7. Có cơ chế chống CSRF/kiểm tra Origin phù hợp.
8. Logout phải idempotent.
9. Xóa cookie bằng cấu hình tương thích với cookie đã tạo.

Không chỉ xóa cookie ở trình duyệt mà bỏ qua việc revoke UserSession.

Không tự ý bỏ `[Authorize]` mà không thiết kế cơ chế bảo vệ endpoint.

## Yêu cầu Frontend

Sau khi logout:

- Xóa Access Token khỏi nơi lưu trữ hiện tại.
- Xóa thông tin user hiện tại.
- Xóa Role/Permission cache liên quan đến user.
- Reset trạng thái authentication.
- Đóng kết nối SignalR.
- Reset dữ liệu AI Chat theo tài khoản.
- Xóa `etm_last_error_context` nếu chứa thông tin liên quan đến phiên đăng nhập.
- Xử lý `aiChat:activeConversationId` để tránh lẫn conversation giữa các tài khoản.
- Chuyển về Login.

Không xóa theme, ngôn ngữ hoặc các cấu hình giao diện dùng chung.

## Tiêu chí nghiệm thu

- Logout khi Access Token còn hạn.
- Logout khi Access Token hết hạn.
- Logout khi không còn Access Token.
- Session hiện tại bị revoke.
- Refresh Token cũ không thể sử dụng.
- Cookie được xóa đúng.
- Frontend không còn thông tin user cũ.
- SignalR được đóng đúng.
- Đổi tài khoản không bị lẫn dữ liệu AI Chat.

---

# V. TASK 3 – FIX HTTP STATUS CODE VÀ LOGIN ERROR HANDLING

## Vấn đề cần kiểm tra

Theo Audit:

- Đăng nhập sai Username/Password có thể trả HTTP 500.
- Sai mật khẩu hiện tại khi đổi mật khẩu có thể trả HTTP 500.
- Frontend có thể xử lý sai các lỗi xác thực.

## Yêu cầu

Kiểm tra:

- AuthController.
- Login Command/Handler.
- Authentication Service.
- Password Hash Verification.
- Result/Error Model.
- Exception Middleware.
- Frontend Login Service.
- Axios Response Interceptor.
- UI hiển thị lỗi.

Định hướng xử lý:

| Trường hợp | HTTP Status |
|---|---:|
| Username/Password không hợp lệ | 401 |
| Access Token không hợp lệ/hết hạn | 401 |
| Không đủ quyền | 403 |
| Request không hợp lệ | 400 |
| Tài khoản bị khóa | Theo contract lỗi hiện tại, không trả 500 |
| Lỗi hệ thống thực sự | 500 |

Yêu cầu:

- Không blanket-map tất cả lỗi thành 401.
- Không biến lỗi database thành lỗi đăng nhập sai.
- Không để lỗi nghiệp vụ thông thường thành HTTP 500.
- Không tiết lộ Username có tồn tại hay không.
- Frontend hiển thị thông báo phù hợp.
- Không làm hỏng Axios Refresh Queue.

Đặc biệt, phải bảo đảm quá trình đăng nhập vẫn sử dụng Users làm nguồn xác thực và truy xuất EmployeeProfile qua UserId đúng cách.

---

# VI. TASK 4 – FIX TEMPORARY LOGIN LOCKOUT

## Vấn đề cần kiểm tra

Theo Audit:

- `User.RecordFailedLogin`.
- `User.IsLockedOut`.
- Cơ chế khóa sau nhiều lần đăng nhập sai.

Có nguy cơ khóa tạm thời bị trộn với trạng thái tài khoản do Admin quản lý.

## Nguyên tắc

Temporary Login Lockout và Administrative Account Status là hai khái niệm riêng.

Administrative Account Status có thể gồm:

- PendingActivation.
- Active.
- Inactive.
- Locked.
- Deleted.

Temporary Lockout:
- Khóa đăng nhập trong một khoảng thời gian.
- Có thời điểm hết hạn.
- Khi hết hạn có thể cho phép đăng nhập lại nếu trạng thái tài khoản vẫn Active.

Không được tự động đổi tài khoản Locked/Inactive/Deleted thành Active.

## Yêu cầu

- Đọc toàn bộ logic FailedLoginAttempts, LockoutEnd, IsLockedOut, RecordFailedLogin và ResetFailedLogin.
- Tận dụng thuộc tính hiện có nếu đã có.
- Chỉ thêm thuộc tính hoặc migration nếu thực sự cần.
- Không ghi đè trạng thái tài khoản do Admin quản lý.
- Reset số lần đăng nhập sai theo đúng nghiệp vụ khi đăng nhập thành công.
- UserSession hiện có không được tự động phục hồi nếu tài khoản đã bị vô hiệu hóa.

## Tiêu chí nghiệm thu

- Nhập sai đủ số lần: khóa tạm.
- Trong thời gian khóa: không đăng nhập được.
- Hết khóa tạm: được đăng nhập nếu User vẫn Active.
- Admin khóa User: vẫn không đăng nhập được.
- Inactive/Deleted: vẫn không đăng nhập được.
- Không tự động kích hoạt lại tài khoản.

---

# VII. KIỂM TRA USERID – EMPLOYEEID – JWT CLAIMS

Đây là phần bắt buộc.

Hãy truy vết toàn bộ:

- `JwtProvider.cs`.
- CurrentUser.
- ICurrentUserService.
- UserContext.
- PermissionChecker.
- Auth Claims.
- UserSession.
- SignalR Hub.
- Các Application Handler sử dụng UserId.
- Các Application Handler sử dụng EmployeeId.
- Các API nghiệp vụ nhân viên.

Lập bảng:

| Thành phần | Giá trị đúng |
|---|---|
| Users.Id | UserId |
| EmployeeProfiles.Id | EmployeeId |
| EmployeeProfiles.UserId | UserId |
| JWT sub | UserId |
| JWT user_id | UserId nếu có |
| JWT employee_id | EmployeeId nếu có |
| UserSession.UserId | UserId |

Phải kiểm tra tình huống thực tế:

1. Admin tạo nhân viên.
2. Hệ thống tạo EmployeeProfile.
3. Hệ thống tạo Users tương ứng.
4. EmployeeProfiles.UserId được gắn với Users.Id.
5. Nhân viên đăng nhập bằng tài khoản Users.
6. Backend xác thực User.
7. Backend truy xuất EmployeeProfile tương ứng.
8. JWT có định danh chính xác.
9. UserSession được tạo bằng Users.Id.
10. API nghiệp vụ nhân viên lấy đúng EmployeeId.

Không được tự ý thay đổi quy trình tạo nhân viên đang hoạt động.

Không được gộp hai bảng.

Không được đổi khóa chính.

Không được gán EmployeeId = UserId.

Nếu phát hiện lỗi định danh trong các nghiệp vụ khác ngoài Authentication, hãy báo cáo riêng, không sửa lan rộng trong Phase 1.

---

# VIII. TEST CASE BẮT BUỘC

## Authentication

- Login đúng Username/Password.
- Login sai Username.
- Login sai Password.
- Login User Locked.
- Login User Inactive.
- Login User Deleted.

## Employee Account Relationship

- Tạo nhân viên thành công.
- Tài khoản Users tương ứng được tạo.
- EmployeeProfiles.UserId trỏ đúng Users.Id.
- Nhân viên đăng nhập bằng tài khoản Users.
- JWT sub đúng Users.Id.
- JWT employee_id đúng EmployeeProfiles.Id.
- UserSession.UserId đúng Users.Id.
- API cần EmployeeId lấy đúng EmployeeProfiles.Id.

## Refresh Token

- Refresh Token hợp lệ.
- Refresh Token hết hạn.
- Refresh Token đã revoke.
- UserSession không tồn tại.
- User bị khóa sau khi login.
- Refresh đồng thời nhiều request.
- Refresh Token reuse/replay.

## Logout

- Logout khi Access Token hợp lệ.
- Logout khi Access Token hết hạn.
- Logout không có Access Token.
- Logout có Refresh Cookie hợp lệ.
- Logout với Refresh Cookie không hợp lệ.
- Logout nhiều lần.
- Sau logout, Refresh Token cũ không thể sử dụng.

## Lockout

- Sai mật khẩu đủ số lần.
- Đăng nhập trong thời gian lockout.
- Đăng nhập sau khi lockout hết hạn.
- Admin khóa tài khoản.
- Hết temporary lockout nhưng tài khoản vẫn Locked.
- Tài khoản Inactive/Deleted.

---

# IX. QUY TRÌNH THỰC HIỆN

## Bước 1 – Audit lại source code

Đọc báo cáo Audit và source code thực tế.

Không tin tuyệt đối mọi kết luận trong Audit. Phải xác minh từng lỗi.

Đặc biệt, phải kiểm tra chính xác quy trình tạo EmployeeProfile và Users trước khi sửa Authentication.

## Bước 2 – Lập danh sách thay đổi

Trình bày:

- Lỗi đã xác minh.
- Nguyên nhân.
- Giải pháp.
- File dự kiến thay đổi.
- Ảnh hưởng đến database.
- Rủi ro tương thích.

## Bước 3 – Triển khai

Triển khai lần lượt:

1. Refresh Token.
2. Logout/UserSession.
3. HTTP Status Code/Error Handling.
4. Temporary Lockout.
5. Kiểm tra JWT Claims và UserId/EmployeeId.

## Bước 4 – Kiểm thử

- Backend Build.
- Unit Test.
- Integration Test.
- Frontend Build.
- Login.
- Refresh.
- Logout.
- Employee Account Relationship.
- UserId/EmployeeId Claims.
- Không có lỗi hồi quy.

Không báo PASS nếu chưa thực sự chạy test.

## Bước 5 – Báo cáo nghiệm thu

---

# X. CÁC ĐIỀU CẤM

- Không viết lại toàn bộ Authentication.
- Không thay đổi Clean Architecture.
- Không chuyển sang Identity Framework nếu dự án không sử dụng.
- Không gộp Users và EmployeeProfiles.
- Không thay đổi quy trình tạo nhân viên nếu không có lỗi được chứng minh.
- Không nhầm Users.Id với EmployeeProfiles.Id.
- Không xác thực mật khẩu bằng EmployeeProfiles.
- Không sử dụng EmployeeProfiles.Id làm UserId.
- Không sử dụng Users.Id làm EmployeeId.
- Không thay đổi UserSession.UserId sang EmployeeId.
- Không lưu Refresh Token vào localStorage.
- Không trả Refresh Token vào response body.
- Không tự ý thêm grace window.
- Không xóa UserSession để né lỗi.
- Không tự động chuyển tài khoản Locked thành Active.
- Không sửa các module ngoài phạm vi Phase 1.
- Không ghi token/secret thật vào log hoặc báo cáo.
- Không tạo migration nếu chưa chứng minh cần thiết.

---

# XI. BÁO CÁO SAU TRIỂN KHAI

Trả kết quả theo cấu trúc:

## 1. Tổng quan
Những vấn đề đã sửa và trạng thái Phase 1.

## 2. Bảng lỗi

| STT | Lỗi | Nguyên nhân | Giải pháp | Kết quả |
|---|---|---|---|---|

## 3. Danh sách file thay đổi

| File | Nội dung thay đổi | Lý do |
|---|---|---|

## 4. Xác nhận quy trình tạo nhân viên và đăng nhập

Mô tả rõ:

- Tạo EmployeeProfile như thế nào.
- Tạo Users như thế nào.
- EmployeeProfiles.UserId liên kết Users.Id ra sao.
- Login truy vấn bảng nào.
- JWT sử dụng UserId/EmployeeId như thế nào.
- UserSession lưu định danh nào.

## 5. Kết quả kiểm thử

| Test Case | Kết quả | Bằng chứng |
|---|---|---|
| Login đúng | PASS/FAIL | |
| Login sai | PASS/FAIL | |
| Employee Account Relationship | PASS/FAIL | |
| JWT Claims | PASS/FAIL | |
| Refresh Token | PASS/FAIL | |
| Logout | PASS/FAIL | |
| Session Revocation | PASS/FAIL | |
| Temporary Lockout | PASS/FAIL | |
| Backend Build | PASS/FAIL | |
| Frontend Build | PASS/FAIL | |

## 6. Database/Migration

- Có thay đổi database không?
- Có migration không?
- Có ảnh hưởng dữ liệu cũ không?

## 7. Vấn đề còn tồn tại

Các vấn đề chưa xử lý và các mục chuyển sang Phase 2/3.

## 8. Kết luận

Chỉ kết luận PASS khi đã có bằng chứng kiểm thử thực tế. Những mục chưa xác minh phải ghi NOT VERIFIED.

**Mục tiêu cuối cùng:** Authentication phải xác thực tài khoản từ Users; tài khoản Users được tạo đồng bộ với hồ sơ nhân viên EmployeeProfiles theo nghiệp vụ hiện tại; EmployeeProfiles.UserId liên kết với Users.Id; JWT và UserSession sử dụng đúng định danh; Refresh Token và Logout hoạt động ổn định; không làm hỏng quy trình tạo nhân viên và các chức năng hiện có của EPM.