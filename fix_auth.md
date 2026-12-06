# NHIỆM VỤ
Hãy ĐỌC code của dự án này và ghi lại hiện trạng hệ thống xác thực (authentication) vào một file Markdown tên `AUTH_AUDIT.md` ở thư mục gốc dự án.

# QUY TẮC (RẤT QUAN TRỌNG)
1. TUYỆT ĐỐI KHÔNG sửa, thêm, xóa bất kỳ file code nào. Chỉ được tạo duy nhất file `AUTH_AUDIT.md`.
2. Chỉ ghi những gì THẤY THẬT trong code. Không đoán. Chỗ nào không tìm thấy thì ghi rõ "KHÔNG TÌM THẤY".
3. Với mỗi mục, ghi rõ đường dẫn file và số dòng (hoặc tên hàm/class).
4. Khi cần trích code, chỉ trích đoạn ngắn liên quan (tối đa 15 dòng). KHÔNG chép giá trị bí mật (JWT key, connection string, mật khẩu, API key); nếu thấy thì chỉ ghi "có để lộ secret tại <file>" mà không chép giá trị.
5. Không cần đánh giá dài dòng. Chỉ ghi sự thật + một dòng nhận xét "OK / CẦN SỬA / KHÔNG RÕ".

# CÁC MỤC CẦN KIỂM TRA

## A. Backend: Login / Refresh / Logout
A1. Liệt kê toàn bộ endpoint trong AuthController và SessionManagementController: route, HTTP method, attribute ([Authorize], [AllowAnonymous], [EnableRateLimiting], policy/role).
A2. Handler Login: các bước xử lý, ghi những gì vào UserSession và RefreshTokens, dữ liệu trả về trong body (có accessToken, roles, permissions, mustChangePassword không).
A3. Handler Refresh (RefreshTokenCommand/RefreshCommandHandler):
   - Nó nhận gì từ request (cookie, body, header)?
   - Có giải mã access token cũ không? Có dùng `ValidateLifetime = false` không?
   - Làm sao nó tìm ra Session từ refresh token (qua access token cũ hay qua cột SessionId trong bảng RefreshTokens)?
   - Có rotation không? Token cũ bị đánh dấu thế nào?
   - Response trả về những gì (có roles/permissions không)?
A4. Entity và cấu hình EF của UserSession và RefreshToken: liệt kê toàn bộ cột. Có cột SessionId trong RefreshToken chưa?
A5. Handler Logout và LogoutAll: lấy thông tin từ đâu (JWT hay cookie), endpoint có [Authorize] không, access token hết hạn thì logout có chạy được không.
A6. Cookie: mọi chỗ gọi Response.Cookies.Append/Delete: tên cookie, HttpOnly, Secure, SameSite, Path, Expires. Cookie XSRF-TOKEN có chỗ nào đọc/kiểm tra giá trị của nó không? (tìm toàn bộ solution, header "X-XSRF-TOKEN", "X-CSRF", IAntiforgery, AutoValidateAntiforgeryToken).
A7. Program.cs / cấu hình JWT: thời hạn access token, validate issuer/audience/chữ ký/lifetime, ClockSkew, nội dung sự kiện OnTokenValidated (kiểm tra session thế nào), các claim đưa vào JWT.
A8. CORS: policy hiện tại (origin nào, AllowCredentials, header, method). Có `AllowAnyOrigin` hoặc `SetIsOriginAllowed(_ => true)` không?
A9. Rate limiting: liệt kê các policy (tên, giới hạn) và endpoint nào đang dùng.
A10. Security headers / middleware: có CSP, X-Content-Type-Options, X-Frame-Options, HSTS, UseHttpsRedirection không? Có bật Swagger ở production không? Có trả stack trace chi tiết ở production không?

## B. Backend: phân quyền cơ bản (chỉ soát nhanh)
B1. RevokeSessionCommandHandler và RevokeAllUserSessionsCommandHandler: có kiểm tra "session/user đó thuộc về người đang gọi, hoặc người gọi là admin" không? Trích đoạn kiểm tra (nếu có).
B2. RevokeAllSessionsCommandHandler (revoke toàn hệ thống): có kiểm tra quyền nào ngoài role trên controller không?
B3. ChangePasswordCommand: UserId lấy từ body hay từ ICurrentUser? Có yêu cầu mật khẩu hiện tại không? Endpoint có rate limit không? Sau khi đổi có revoke các session khác không?
B4. Register: CreateUserCommand có những trường nào (đặc biệt Role, IsActive, EmailConfirmed, MustChangePassword, Permissions...)? Request ẩn danh có gửi các trường đó được không?
B5. `mustChangePassword`: backend có chặn các endpoint khác khi cờ này bật không, hay chỉ frontend chuyển hướng?

## C. Backend: SQL Injection
C1. Tìm toàn solution các từ khóa và liệt kê MỌI chỗ tìm thấy (file, dòng, đoạn code ngắn): `FromSqlRaw`, `ExecuteSqlRaw`, `SqlQueryRaw`, `SqlCommand`, `SqlConnection`, `Dapper`, `QueryAsync`, `string.Format` hoặc nối chuỗi/interpolation `$"..."` dùng để tạo câu SQL.
C2. Với mỗi chỗ ở C1: câu SQL có chứa dữ liệu từ người dùng (query string, body, route) không? Có tham số hóa không? Ghi nhận xét: AN TOÀN / CÓ NGUY CƠ.
C3. Tìm các chỗ sắp xếp/lọc động theo tên cột do client gửi (ví dụ sortBy, orderBy, filter, `OrderBy(string)`, `System.Linq.Dynamic`): có danh sách cho phép (allow-list) không?
C4. Connection string đang dùng tài khoản DB nào (chỉ ghi tên user, ví dụ `sa`/`root`/user riêng; KHÔNG ghi mật khẩu).

## D. Frontend: lưu trữ token và XSS
D1. File authStorage.ts: toàn bộ hàm, và nó lưu cái gì vào localStorage/sessionStorage (key nào, giá trị gì).
D2. Tìm toàn bộ frontend mọi chỗ dùng `localStorage`, `sessionStorage`, `indexedDB`, `document.cookie`: liệt kê file, dòng, key, và dữ liệu nhạy cảm có nằm trong đó không (token, roles, permissions, thông tin user).
D3. Login.tsx: luồng đăng nhập, checkbox "remember" ảnh hưởng gì, gọi API nào, lưu gì ở đâu, điều hướng thế nào (kể cả mustChangePassword). Có dùng `returnUrl`/redirect từ query string không, và có kiểm tra URL đó không?
D4. axiosClient.ts: request interceptor (đọc token từ đâu), response interceptor (xử lý 401, failedQueue, retry), có `withCredentials` không, có cờ chống retry vô hạn không, có gọi `/auth/refresh` thế nào (gửi body gì). Có xử lý khi 2 tab refresh cùng lúc không?
D5. Cách frontend dùng roles/permissions để chia UI: đọc từ đâu (storage, giải mã JWT, hay từ response), qua component/hook/guard nào (ví dụ ProtectedRoute, usePermission). Có giải mã JWT bằng `jwt-decode` hay `atob` không?
D6. Khi ứng dụng khởi động hoặc người dùng F5, frontend khôi phục trạng thái đăng nhập bằng cách nào?
D7. Logout ở frontend (AppHeaderDropdown.tsx, headerService, authStorage.logout/clearAuth): gọi API gì, dọn những gì.
D8. XSS: tìm toàn bộ frontend và liệt kê mọi chỗ dùng `dangerouslySetInnerHTML`, `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `eval(`, `new Function(`; mọi chỗ gán dữ liệu người dùng vào `href`/`src`; thư viện rich text editor (Quill, TinyMCE, CKEditor, Draft...) nếu có; thư viện DOMPurify/sanitize-html có không. Với mỗi chỗ ghi rõ dữ liệu hiển thị lấy từ đâu (người dùng nhập hay hằng số).
D9. File index.html và cấu hình serve frontend (nginx.conf, vite.config, web.config, hosting...): có thẻ meta/header CSP không? Frontend và API chạy ở domain/origin nào (dev và production nếu thấy được)? Có dùng proxy không?

## E. Bí mật và cấu hình
E1. JWT key, connection string, SMTP password có nằm trong appsettings*.json hoặc file được commit không? (CHỈ ghi tên file + tên khóa, KHÔNG chép giá trị). Có dùng user-secrets/biến môi trường không?
E2. Độ dài/độ mạnh của JWT key (chỉ ghi "đủ dài/ngắn", không chép giá trị).

# ĐỊNH DẠNG FILE `AUTH_AUDIT.md`
Cấu trúc đúng theo các mục A1..E2 ở trên (mỗi mục một tiêu đề nhỏ), mỗi mục gồm:
- **Tìm thấy:** (file:dòng + mô tả ngắn / đoạn code ngắn)
- **Nhận xét:** OK / CẦN SỬA / KHÔNG RÕ / KHÔNG TÌM THẤY

Cuối file thêm 2 phần:
1. **Danh sách file đã đọc** (đường dẫn).
2. **Những điều bạn không chắc hoặc không tìm thấy** (để tôi bổ sung).

Hoàn thành thì chỉ trả lời: "Đã ghi xong AUTH_AUDIT.md" kèm số mục "CẦN SỬA" và "KHÔNG TÌM THẤY". Không sửa code.