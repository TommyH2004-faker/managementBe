# AUTH_AUDIT.md — Hiện trạng Hệ thống Xác thực (Authentication & Security Audit)

Tài liệu ghi nhận và kiểm chứng thực tế mã nguồn Backend (`d:\EnterpriseTaskManagement`, 920 file `.cs` ngoài `bin`/`obj`/`Migrations`) và Frontend (`d:\FeManagement`, 358 file code trong `src/`, tổng 392 file ngoài `node_modules`/`dist`/`.git`). Tuyệt đối không chứa giá trị bí mật.

---

## A. Backend: Login / Refresh / Logout

### A1. Danh sách endpoint trong AuthController và SessionManagementController
- **Tìm thấy:**
  - `EnterpriseTaskManagement.API/Controllers/Authentication/AuthController.cs:22-315` — class attributes `[Route("auth")]`, `[Authorize]`:
    1. `POST /auth/login` (`:78-80`) — `[AllowAnonymous]`, `[EnableRateLimiting("auth-strict")]`
    2. `POST /auth/refresh` (`:123-125`) — `[AllowAnonymous]`, `[EnableRateLimiting("auth-strict")]`
    3. `POST /auth/logout` (`:181-182`) — `[Authorize]`
    4. `POST /auth/logout-all-devices` (`:234-235`) — `[Authorize]`
    5. `POST /auth/register` (`:272-274`) — `[AllowAnonymous]`, `[EnableRateLimiting("auth-email")]` (mâu thuẫn với `[AuthorizePermission(PermissionConstants.User.Create)]` trên `CreateUserCommand.cs:8`)
    6. `GET /auth/verify-email` (`:283-285`) — `[AllowAnonymous]`, `[EnableRateLimiting("auth-strict")]`
    7. `POST /auth/forgot-password` (`:296-298`) — `[AllowAnonymous]`, `[EnableRateLimiting("auth-email")]`
    8. `POST /auth/change-password` (`:307`) — kế thừa `[Authorize]` của controller, không gắn `[EnableRateLimiting]`
  - `EnterpriseTaskManagement.API/Controllers/Authentication/SessionManagementController.cs:12-71` — class attributes `[Route("api/v1/auth/sessions")]`, `[ApiController]`, `[Authorize]`:
    1. `GET /api/v1/auth/sessions` (`:24-26`) — `[Authorize(Roles = "SUPER_ADMIN,ADMINS,ADMIN,ADMINISTRATOR")]`, `[Authorize(Policy = PermissionConstants.Auth.ViewActiveSession)]`
    2. `POST /api/v1/auth/sessions/{sessionId:guid}/revoke` (`:35`) — kế thừa `[Authorize]`
    3. `POST /api/v1/auth/sessions/{userId:guid}/revoke-all` (`:47`) — kế thừa `[Authorize]`
    4. `POST /api/v1/auth/sessions/revoke-all` (`:59-60`) — `[Authorize(Roles = "SUPER_ADMIN,ADMINS,ADMIN,ADMINISTRATOR")]`
- **Cách kiểm chứng:** Mở và đọc toàn bộ `AuthController.cs` (dòng 1-315), `SessionManagementController.cs` (dòng 1-71), `CreateUserCommand.cs` (dòng 1-15).
- **Nhận xét:** CẦN SỬA

### A2. Handler Login `[ĐÃ SỬA]`
- **Tìm thấy:**
  - `EnterpriseTaskManagement.Application/Features/Auth/Login/LoginCommandHandler.cs:55-260`:
    1. Tìm user bằng `_userRepository.GetByUsernameWithRolesAndPermissionsAsync` (`:63-81`), không có thì ghi audit `LOGIN_FAILED_NOT_FOUND`.
    2. Kiểm tra `user.CanLogin()` (`:84-99`, `User.cs:332-353`: không `IsDeleted`, không `IsLockedOut()`, `Status == Active`).
    3. Xác thực mật khẩu bằng `_passwordHasher.Verify` (`:102-121`); sai thì `user.RecordFailedLogin()` (khóa 1 phút nếu `FailedLoginCount >= 5` theo `User.cs:296-307`), ghi `LoginHistory`.
    4. Ghi nhận `user.RecordSuccessfulLogin()`, auto-rehash nếu cần (`:124-136`).
    5. Trích xuất `roles`, `permissions` (`:139-158`).
    6. Tạo `UserSession` (`UserId`, `SessionToken = Guid.NewGuid()`, `UserAgent`, `IpAddress`, `ExpiredAt = UtcNow + RefreshTokenExpirationInDays`), gọi `user.AddSession(session, maxSessionsPerUser)` (`:160-180`). **Lỗi phát hiện khi kiểm chứng sâu:** `UserRepository.GetByUsernameWithRolesAndPermissionsAsync` (`UserRepository.cs:70-85`) chỉ `.Include` `EmployeeProfile` và `UserRoles`, **KHÔNG `.Include(u => u.UserSessions)`**. Do đó `user.UserSessions` trong bộ nhớ luôn rỗng (`Count == 0`), điều kiện `if (UserSessions.Count >= maxSessionsPerUser)` tại `User.cs:432` không bao giờ thỏa mãn -> giới hạn 5 session đồng thời không có tác dụng (hơn nữa `UserSessions.Remove(oldestSession)` ở `User.cs:440` cũng không lọc active session và không gọi `Revoke`).
    7. Sinh JWT Access Token (`:183-188`), sinh Refresh Token qua `_tokenFactory.GenerateRefreshToken`, tạo `RefreshToken` (`UserId`, `UserSessionId`, `TokenHash`, `ExpiresAt`, `CreatedByIp`) thêm vào `session.RefreshTokens` (`:191-217`).
    8. Ghi `LoginHistory` best-effort (`:232-235`), tạo `antiCsrf` 16 byte ngẫu nhiên Base64 (`:238-239`), ghi audit `LOGIN_SUCCESS`.
  - Body trả về tại `AuthController.cs:103-120`: `data` gồm `AccessToken`, `AccessTokenExpiresAt`, `AntiCsrfToken`, `Roles`, `Permissions`, `MustChangePassword`; cookie set `refresh_token` và `XSRF-TOKEN`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `LoginCommandHandler.cs` (1-308), `AuthController.cs` (78-121), `User.cs` (275-445), `UserRepository.cs` (70-85).
- **Nhận xét:** `[ĐÃ SỬA]` CẦN SỬA *(đổi từ OK sang CẦN SỬA vì `GetByUsernameWithRolesAndPermissionsAsync` không load `UserSessions` nên giới hạn `maxSessionsPerUser` trong `AddSession` không bao giờ chạy)*.

### A3. Handler Refresh (RefreshTokenCommand / RefreshCommandHandler)
- **Tìm thấy:**
  - `AuthController.cs:123-179` & `RefreshTokenRequest.cs:1-3`: nhận `refresh_token` từ `Request.Cookies["refresh_token"]` và bắt buộc `AccessToken` trong JSON body (`if (request is null || string.IsNullOrWhiteSpace(request.AccessToken)) return BadRequest(...)`). Không đọc header.
  - `RefreshCommandHandler.cs:71-73` & `JwtProvider.cs:82-129`: có giải mã access token cũ qua `GetPrincipalFromExpiredToken(request.AccessToken)` với `ValidateLifetime = false`, vẫn kiểm tra issuer, audience, signing key và thuật toán `HmacSha256`.
  - Tìm Session (`RefreshCommandHandler.cs:98-183`): lấy `session_id` từ claim của access token cũ, băm refresh token bằng `_tokenFactory.Hash` để tìm `RefreshToken` trong DB (`GetByTokenHashAsync`), đối chiếu cả `currentRefreshToken.UserId != userId` và `currentRefreshToken.UserSessionId != sessionId`, rồi load `UserSession` theo `sessionId` và kiểm tra `session.IsActive`.
  - Rotation (`RefreshCommandHandler.cs:218-270`): CÓ rotation — tạo `RefreshToken` mới, gọi `currentRefreshToken.Revoke(ipAddress, "Refresh token rotated", newRefreshTokenEntity.TokenHash)` (`RefreshToken.cs:95-117`: đặt `IsRevoked = true`, `RevokedAt`, `RevokedByIp`, `ReasonRevoked`, `ReplacedByTokenHash`), gọi `session.UpdateActivity()`. Chưa có phát hiện reuse token đã revoke để khóa toàn bộ session.
  - Response (`AuthController.cs:169-178`, `RefreshTokenResponse.cs:1-5`): ghi đè cookie `refresh_token`, trả JSON `{ accessToken, accessTokenExpiresAt }` (không bọc `ApiResponse`, không có `roles`, `permissions`, `antiCsrfToken`).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `AuthController.cs` (123-179), `RefreshTokenRequest.cs` (1-3), `RefreshCommand.cs` (1-9), `RefreshCommandHandler.cs` (1-299), `RefreshTokenResponse.cs` (1-5), `JwtProvider.cs` (82-130), `RefreshToken.cs` (95-117).
- **Nhận xét:** CẦN SỬA

### A4. Entity và cấu hình EF của UserSession và RefreshToken
- **Tìm thấy:**
  - Cột kế thừa từ `BaseEntity` (`BaseEntity.cs:7-12`: `Id`) và `AuditableEntity` (`AuditableEntity.cs:5-23`: `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`, `DeletedAt`, `DeletedBy`).
  - `UserSession` (`UserSession.cs:7-63`, `UserSessionConfiguration.cs:7-91`, bảng `"UserSessions"`): các cột DB gồm các cột `AuditableEntity` + `UserId`, `SessionToken` (`uuid`, unique index), `IpAddress` (`maxLength: 45`), `UserAgent` (`maxLength: 1000`), `LastActivityAt`, `ExpiredAt`, `IsRevoked`, `RevokedAt`, `RevokedReason` (`maxLength: 500`). Ignore: `IsActive`, `IsExpired`. Quan hệ: `HasMany(x => x.RefreshTokens).WithOne(x => x.UserSession).HasForeignKey(x => x.UserSessionId).OnDelete(DeleteBehavior.Cascade)`.
  - `RefreshToken` (`RefreshToken.cs:11-62`, `RefreshTokenConfiguration.cs:7-124`, bảng `"RefreshTokens"`): các cột DB gồm các cột `AuditableEntity` + `UserId`, `UserSessionId`, `TokenHash` (`varchar(512)`, unique index), `ExpiresAt`, `IsRevoked`, `RevokedAt`, `RevokedByIp` (`varchar(45)`), `ReplacedByTokenHash` (`varchar(512)`), `CreatedByIp` (`varchar(45)`), `ReasonRevoked` (`maxLength: 500`). Ignore: `IsExpired`, `IsActive`.
  - Cột liên kết session trong `RefreshToken`: **CÓ** (`UserSessionId`, kiểu `Guid`, tại `RefreshToken.cs:59`).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `BaseEntity.cs` (1-30), `AuditableEntity.cs` (1-63), `UserSession.cs` (1-150), `UserSessionConfiguration.cs` (1-91), `RefreshToken.cs` (1-131), `RefreshTokenConfiguration.cs` (1-124).
- **Nhận xét:** OK

### A5. Handler Logout và LogoutAll
- **Tìm thấy:**
  - `AuthController.cs:181-229` (`POST /auth/logout`) và `:234-270` (`POST /auth/logout-all-devices`): cả hai đều gắn `[Authorize]`.
  - Lấy định danh từ JWT qua `_currentUserService.UserId` và `_currentUserService.SessionToken` (`AuthController.cs:187-205, 240-248`), KHÔNG lấy từ cookie `refresh_token`.
  - `LogoutSingleDeviceCommandHandler.cs:25-107`: tìm `UserSession` theo `SessionToken`, kiểm tra `session.UserId == request.UserId`, gọi `session.Revoke(reason)`.
  - `LogoutAllDeviceHandler.cs:30-90`: lấy mọi active session của `request.UserId`, gọi `session.Revoke(reason)`, ghi audit trail.
  - Khi access token hết hạn: do `[Authorize]` + `ValidateLifetime = true` + `ClockSkew = TimeSpan.Zero` (`Program.cs:190-194`), request bị chặn với `401 Unauthorized` trước khi vào controller -> **Logout và LogoutAll KHÔNG chạy được** khi access token hết hạn, cookie không được server xóa và session không được revoke.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `AuthController.cs` (181-270), `LogoutSingleDeviceCommandHandler.cs` (1-108), `LogoutAllDeviceHandler.cs` (1-91), `Program.cs` (143-205).
- **Nhận xét:** CẦN SỬA

### A6. Cookie và kiểm tra XSRF-TOKEN
- **Tìm thấy:**
  - Quét toàn bộ solution BE chỉ có 5 lệnh `Response.Cookies.Append`/`Delete`, tất cả nằm trong `AuthController.cs`:
    - `refresh_token` (`RefreshCookieOptions`, `:52-59`): `HttpOnly = true`, `Secure = true`, `SameSite = SameSiteMode.Strict`, `Path = "/"`, `Expires = UtcNow + RefreshTokenExpirationInDays (mặc định 7 ngày)` khi Append (`:93-96`, `:169-172`), `Expires = null` khi Delete (`:72`).
    - `XSRF-TOKEN` (`XsrfCookieOptions`, `:61-68`): `HttpOnly = false`, `Secure = true`, `SameSite = SameSiteMode.Strict`, `Path = "/"`, `Expires = UtcNow + 7 ngày` khi Append (`:98-101`), `Expires = null` khi Delete (`:73`).
  - Kiểm tra giá trị `XSRF-TOKEN`: **KHÔNG TÌM THẤY** (regex `(X-XSRF-TOKEN|X-CSRF|IAntiforgery|AddAntiforgery|AutoValidateAntiforgeryToken|ValidateAntiForgeryToken)` trên 920 file `.cs` của `d:\EnterpriseTaskManagement` -> `0` kết quả; regex `(X-XSRF-TOKEN|X-CSRF)` trên 358 file code trong `d:\FeManagement\src` -> `0` kết quả).
- **Cách kiểm chứng:** Mở đọc `AuthController.cs` (48-102, 169-173); quét regex `Response\.Cookies\.(Append|Delete)` trên 920 file `.cs` BE (5 kết quả); quét regex CSRF/Antiforgery trên 920 file `.cs` BE (0 kết quả) và 358 file `src/` FE (0 kết quả).
- **Nhận xét:** CẦN SỬA

### A7. Program.cs / cấu hình JWT `[ĐÃ SỬA]`
- **Tìm thấy:**
  - Thời hạn access token: `JwtOptions:ExpirationInMinutes = 60` (`appsettings.json:45`), đọc tại `JwtProvider.cs:65-68` và `LoginCommandHandler.cs:249`.
  - `AddJwtBearer` (`Program.cs:143-205`): `ValidateIssuer = true`, `ValidateAudience = true`, `ValidateLifetime = true`, `ValidateIssuerSigningKey = true`, `ClockSkew = TimeSpan.Zero`. `OnMessageReceived` (`:147-154`) đọc `context.Request.Query["access_token"]` khi `path.StartsWithSegments("/hubs")`.
  - `OnTokenValidated` (`Program.cs:159-182`):
    ```csharp
    OnTokenValidated = async context =>
    {
        var sessionIdValue = context.Principal?.FindFirst("session_id")?.Value;
        if (!Guid.TryParse(sessionIdValue, out var sessionId)) { context.Fail("Missing session."); return; }
        var sessionRepository = context.HttpContext.RequestServices.GetRequiredService<IUserSessionRepository>();
        var session = await sessionRepository.GetByIdAsync(sessionId, context.HttpContext.RequestAborted);
        if (session is null || !session.IsActive) { context.Fail("Session is no longer valid."); }
    }
    ```
  - Claims đưa vào JWT (`JwtProvider.cs:27-55`): `sub` (`user.Id`), `unique_name`, `email`, `jti`, `session_id`, `session_token`, `ClaimTypes.Role` cho từng role (không nhúng permissions). **Lỗi phát hiện ở dòng `:39`:** khi `user.EmployeeProfile is not null`, code ghi `claims.Add(new Claim("employee_id", user.Id.ToString()))` (gán nhầm `user.Id` thay vì `user.EmployeeProfile.Id`), khiến `CurrentUser.EmployeeId` (`CurrentUser.cs:37`) trả về `UserId` thay vì `EmployeeProfile.Id`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `Program.cs` (130-205), `JwtProvider.cs` (1-130), `CurrentUser.cs` (1-111), `appsettings.json` (41-47).
- **Nhận xét:** `[ĐÃ SỬA]` CẦN SỬA *(đổi từ OK sang CẦN SỬA vì claim `employee_id` tại `JwtProvider.cs:39` đang gán nhầm `user.Id` thay vì `user.EmployeeProfile.Id`)*.

### A8. CORS
- **Tìm thấy:**
  - `Program.cs:341-366` & `:483`: policy `"Frontend"`, gộp origins từ `Cors:AllowedOrigins` (`appsettings.json:53-56`: `https://yourdomain.com`, `https://www.yourdomain.com`) + `AppUrls:FrontendBaseUrl` + (chỉ khi `IsDevelopment()`: `http://localhost:5173`, `http://localhost:3000`).
  - Dùng `.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()`.
  - `AllowAnyOrigin` hoặc `SetIsOriginAllowed`: **KHÔNG TÌM THẤY** (regex `\b(AllowAnyOrigin|SetIsOriginAllowed)\b` trên 920 file `.cs` của `d:\EnterpriseTaskManagement` -> `0` kết quả).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `Program.cs` (341-366, 483), `appsettings.json` (48-57); quét regex `\b(AllowAnyOrigin|SetIsOriginAllowed)\b` trên 920 file `.cs` BE (0 kết quả).
- **Nhận xét:** OK

### A9. Rate limiting
- **Tìm thấy:**
  - `Program.cs:369-447`:
    1. `"auth-strict"` (`:393-405`): FixedWindow theo `auth:{ip}`, `PermitLimit = 10`, `Window = 60s`, `QueueLimit = 0`. Đang gắn trên 3 endpoint: `Login`, `RefreshToken`, `VerifyEmail` (`AuthController.cs:80, 125, 285`).
    2. `"auth-email"` (`:407-419`): FixedWindow theo `email:{ip}`, `PermitLimit = 3`, `Window = 300s`, `QueueLimit = 0`. Đang gắn trên 2 endpoint: `Register`, `ForgotPassword` (`AuthController.cs:274, 298`).
    3. `GlobalLimiter` (`:420-445`): bỏ qua `/hubs` và môi trường `IsDevelopment()`. Ở Production dùng TokenBucket theo `user:{userId}` hoặc `ip:{ip}` (`TokenLimit = 100`, `TokensPerPeriod = 5` / `1s`, `QueueLimit = 20`). Hai biến cấu hình `globalPermitLimit` và `globalWindowSeconds` đọc tại `:373-374` bị bỏ không dùng.
  - `ChangePassword`, `Logout`, `LogoutAllDevices` và toàn bộ `SessionManagementController` không gắn `[EnableRateLimiting]`.
- **Cách kiểm chứng:** Mở đọc `Program.cs` (369-447, 544), `AuthController.cs` (1-315); quét regex `\bEnableRateLimiting\b` trên 920 file `.cs` BE (5 kết quả, đều trong `AuthController.cs`).
- **Nhận xét:** CẦN SỬA

### A10. Security headers / middleware / Swagger / Stack trace
- **Tìm thấy:**
  - `app.UseHttpsRedirection()` có tại `Program.cs:481`; `app.UseForwardedHeaders()` có tại `Program.cs:473` (lưu ý `:64-65` gọi `KnownNetworks.Clear(); KnownProxies.Clear();` chấp nhận header `X-Forwarded-For` từ mọi nguồn nếu backend không chặn cổng trực tiếp).
  - `X-Content-Type-Options: nosniff` chỉ đặt cục bộ tại 1 chỗ duy nhất là `TaskAttachmentController.cs:75`.
  - CSP (`Content-Security-Policy`), `X-Frame-Options`, HSTS (`UseHsts`): **KHÔNG TÌM THẤY** (regex `(UseHsts|X-Frame-Options|Content-Security-Policy)` trên 920 file `.cs` của `d:\EnterpriseTaskManagement` -> `0` kết quả; riêng `X-Content-Type-Options` -> `1` kết quả tại `TaskAttachmentController.cs:75`).
  - Swagger (`Program.cs:475-479`): chỉ bật khi `app.Environment.IsDevelopment()` -> KHÔNG bật ở Production.
  - Stack trace (`GlobalExceptionFilter.cs:99-115`): chỉ trả `detail` và `stackTrace` khi `_env.IsDevelopment()`, ở Production trả `null` và thông báo chung.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `Program.cs` (60-66, 473-549), `GlobalExceptionFilter.cs` (1-119), `TaskAttachmentController.cs` (55-80); quét regex `(UseHsts|X-Frame-Options|X-Content-Type-Options|Content-Security-Policy)` trên 920 file `.cs` BE (1 kết quả).
- **Nhận xét:** CẦN SỬA

---

## B. Backend: Phân quyền cơ bản

### B1. RevokeSessionCommandHandler và RevokeAllUserSessionsCommandHandler
- **Tìm thấy:**
  - `RevokeSessionCommandHandler.cs:43-47`:
    ```csharp
    // Kiểm tra quyền: Người dùng thông thường chỉ có thể thu hồi session của chính mình
    if (!_currentUser.IsAdmin && session.UserId != _currentUser.UserId)
    {
        return Result.Failure(CommonErrors.Forbidden);
    }
    ```
  - `RevokeAllUserSessionsCommandHandler.cs:35-39`:
    ```csharp
    // Kiểm tra quyền: Người dùng chỉ được thu hồi các session của chính mình, Admin có thể thu hồi của bất kỳ user nào
    if (!_currentUser.IsAdmin && request.UserId != _currentUser.UserId)
    {
        return Result.Failure<int>(CommonErrors.Forbidden);
    }
    ```
- **Cách kiểm chứng:** Mở và đọc toàn bộ `RevokeSessionCommandHandler.cs` (1-74) và `RevokeAllUserSessionsCommandHandler.cs` (1-70).
- **Nhận xét:** OK

### B2. RevokeAllSessionsCommandHandler
- **Tìm thấy:**
  - Ngoài `[Authorize(Roles = "SUPER_ADMIN,ADMINS,ADMIN,ADMINISTRATOR")]` trên `SessionManagementController.cs:60`, handler `RevokeAllSessionsCommandHandler.cs:37-40` kiểm tra thêm:
    ```csharp
    if (!_currentUser.IsAdmin)
    {
        return Result.Failure<int>(CommonErrors.Forbidden);
    }
    ```
- **Cách kiểm chứng:** Mở và đọc toàn bộ `SessionManagementController.cs` (59-70) và `RevokeAllSessionsCommandHandler.cs` (1-66).
- **Nhận xét:** OK

### B3. ChangePasswordCommand
- **Tìm thấy:**
  - `ChangePasswordCommand.cs:6-9`: chỉ gồm `CurrentPassword` và `NewPassword`; `UserId` lấy từ `_currentUser.UserId` (`ChangePasswordCommandHandler.cs:63`).
  - Có bắt buộc và kiểm tra mật khẩu hiện tại qua `_passwordHasher.Verify` (`ChangePasswordCommandHandler.cs:39-44, 83-92`) và chặn trùng mật khẩu cũ (`:55-60`).
  - Endpoint `POST /auth/change-password` (`AuthController.cs:307-314`): KHÔNG có `[EnableRateLimiting]`.
  - Sau khi đổi mật khẩu (`ChangePasswordCommandHandler.cs:102-130`): chỉ cập nhật `PasswordHash` (`MustChangePassword = false`), ghi audit và lưu DB — **KHÔNG thu hồi các `UserSession` khác** đang hoạt động.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `ChangePasswordCommand.cs` (1-9), `ChangePasswordCommandHandler.cs` (1-131), `AuthController.cs` (307-314).
- **Nhận xét:** CẦN SỬA

### B4. Register (CreateUserCommand)
- **Tìm thấy:**
  - `CreateUserCommand.cs:8-15`: chỉ nhận `Username`, `Email`, `Password`, `FirstName`, `LastName`, `Gender`. KHÔNG có trường `Role`, `IsActive`, `EmailConfirmed`, `MustChangePassword`, `Permissions`. Role mặc định gán cứng `"EMPLOYEE"` tại `CreateUserCommandHandler.cs:178`.
  - Request ẩn danh gửi lên `POST /auth/register` (`[AllowAnonymous]` tại `AuthController.cs:273`) bị `AuthorizationBehavior.cs:38-53` chặn trả lỗi `Auth.Unauthorized` vì `CreateUserCommand.cs:8` gắn `[AuthorizePermission(PermissionConstants.User.Create)]`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `CreateUserCommand.cs` (1-15), `CreateUserCommandHandler.cs` (1-253), `AuthorizationBehavior.cs` (1-102), `AuthController.cs` (272-281).
- **Nhận xét:** CẦN SỬA

### B5. Cờ `mustChangePassword`
- **Tìm thấy:**
  - Quét `MustChangePassword` trên toàn bộ 920 file `.cs` BE cho 10 kết quả (chỉ đọc/ghi cờ trong `PasswordCredential.cs`, `User.cs`, `UserConfiguration.cs`, `LoginResponse.cs`, `LoginCommandHandler.cs:259`, `AuthController.cs:110`, `ChangePasswordCommandHandler.cs:101`; ngoài ra qua grep không phân biệt hoa thường còn 3 chỗ truyền tham số `mustChangePassword: true` khi tạo/reset mật khẩu).
  - Middleware / Filter / PipelineBehavior chặn các API khác khi `MustChangePassword == true`: **KHÔNG TÌM THẤY** (quét `\bMustChangePassword\b` trên 920 file `.cs` của `d:\EnterpriseTaskManagement` -> `0` kết quả trong `Filters/`, `Authorization/`, `Behaviors/`, `Program.cs`). Hiện chỉ có Frontend (`ProtectedRoute.tsx:30-32`) chuyển hướng giao diện.
- **Cách kiểm chứng:** Quét regex `\bMustChangePassword\b` trên 920 file `.cs` BE (10 kết quả); mở đọc `Program.cs` (1-777), `AuthorizationBehavior.cs` (1-102), `ProtectedRoute.tsx` (1-41).
- **Nhận xét:** CẦN SỬA

---

## C. Backend: SQL Injection

### C1. Tìm toàn solution các chỗ dùng SQL thô / ADO.NET / nối chuỗi SQL
- **Tìm thấy:**
  - Các từ khóa **KHÔNG TÌM THẤY** trên toàn bộ 920 file `.cs` của `d:\EnterpriseTaskManagement` (bỏ qua `bin`, `obj`, `Migrations`):
    - `\bFromSqlRaw\b`: `0` kết quả
    - `\bFromSql\b`: `0` kết quả
    - `\bExecuteSqlInterpolated\b`: `0` kết quả
    - `\bSqlQueryRaw\b`: `0` kết quả
    - `\bSqlCommand\b`: `0` kết quả
    - `\bSqlConnection\b`: `0` kết quả
    - `\bDapper\b`: `0` kết quả
    - `\.QueryAsync\b`: `0` kết quả
    - `string\.Format\s*\([^)]*\b(SELECT|INSERT|UPDATE|DELETE)\b`: `0` kết quả
  - Toàn bộ các kết quả CÓ tìm thấy (đã mở đọc đầy đủ từng file):
    1. `EnterpriseTaskManagement.API/Program.cs:564` (`ExecuteSqlRaw`: 1 kết quả):
       ```csharp
       db.Database.ExecuteSqlRaw("CREATE EXTENSION IF NOT EXISTS vector;");
       ```
    2. `EnterpriseTaskManagement.Infrastructure/Repositories/OutboxRepository.cs:55-75` (`FromSqlInterpolated`: 1 kết quả):
       ```csharp
       .FromSqlInterpolated($@"SELECT * FROM ""OutboxMessages"" ... LIMIT {batchSize} FOR UPDATE SKIP LOCKED")
       ```
    3. `EnterpriseTaskManagement.Infrastructure/AI/Vector/VectorSearchRepository.cs:49-79, 116-164, 177-193` (`NpgsqlConnection` / `CreateCommand`: 6 kết quả; `CommandText`: 3 kết quả): truy vấn bảng `"AIKnowledgeChunks"` với `NpgsqlParameter`.
    4. `EnterpriseTaskManagement.Infrastructure/AI/DataQuery/AIDynamicSqlExecutor.cs:50-65` (`CreateCommand`: 1 kết quả; `CommandText`: 1 kết quả) kết hợp `AIDynamicSqlGenerator.cs:53-599`: thực thi `command.CommandText = query.Sql` sinh bằng `StringBuilder`.
- **Cách kiểm chứng:** Quét 14 regex SQL trên toàn bộ 920 file `.cs` của `d:\EnterpriseTaskManagement` (bỏ qua `bin`, `obj`, `Migrations`); mở và đọc toàn bộ `Program.cs` (553-575), `OutboxRepository.cs` (1-135), `VectorSearchRepository.cs` (1-220), `AIDynamicSqlExecutor.cs` (1-118), `AIDynamicSqlGenerator.cs` (1-607).
- **Nhận xét:** OK

### C2. Đánh giá từng chỗ ở C1
- **Tìm thấy:**
  1. `Program.cs:564`: câu lệnh DDL hằng số tĩnh, không chứa dữ liệu người dùng -> **AN TOÀN**.
  2. `OutboxRepository.cs:55-75`: `FromSqlInterpolated` tự động biên dịch `{batchSize}` thành `DbParameter` (và `batchSize` lấy từ config background worker, không từ người dùng) -> **AN TOÀN**.
  3. `VectorSearchRepository.cs:57-77, 123-163, 184-192`: `projectFilterSql` và `sourceFilterSql` chỉ nhận chuỗi hằng từ toán tử điều kiện tĩnh; toàn bộ dữ liệu (`allowedProjectIds`, `sourceType`, `chunk.*`, `embedding`) đều gắn qua `NpgsqlParameter` -> **AN TOÀN**.
  4. `AIDynamicSqlExecutor.cs:50-65` + `AIDynamicSqlGenerator.cs:53-599` + `AIQueryPlanValidator.cs:31-292` + `AIDynamicQueryService.cs:62-93`: tên bảng/cột lấy từ allow-list `IAISchemaProvider` và bọc qua `QuoteIdentifier` (regex `^[A-Za-z_][A-Za-z0-9_]*$`); hàm tổng hợp được kiểm tra bởi `ValidMetricFunctions` (`count`, `sum`, `avg`, `min`, `max`) trong `AIQueryPlanValidator` trước khi gọi `Generate`; toàn bộ giá trị filter dùng `@filter_i` parameter -> **AN TOÀN** *(lưu ý defense-in-depth: `AIDynamicSqlGenerator.BuildSelectParts:148,168` nên tự kiểm tra lại `ValidMetricFunctions` phòng trường hợp class này được gọi trực tiếp không qua `AIDynamicQueryService`)*.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `OutboxRepository.cs` (1-135), `VectorSearchRepository.cs` (1-220), `AIDynamicSqlExecutor.cs` (1-118), `AIDynamicSqlGenerator.cs` (1-607), `AIDynamicQueryService.cs` (1-107), `AIQueryPlanValidator.cs` (1-535).
- **Nhận xét:** OK

### C3. Sắp xếp / lọc động theo tên cột client gửi
- **Tìm thấy:**
  - `System.Linq.Dynamic` và `OrderBy(string)`: **KHÔNG TÌM THẤY** (regex `System\.Linq\.Dynamic` -> `0` kết quả; regex `\.OrderBy(Descending)?\s*\(\s*["\']` -> `0` kết quả trên 920 file `.cs` của `d:\EnterpriseTaskManagement`).
  - Quét `\b(SortBy|sortBy|BuildOrderBy)\b` trên 920 file `.cs` cho 52 kết quả thuộc 37 file (controllers, query records, interfaces, handlers, repositories). Đã mở đọc trực tiếp TẤT CẢ 10 file thực thi sắp xếp + `AIDynamicSqlGenerator.cs`, xác nhận 100% đều dùng allow-list `switch` tĩnh có nhánh mặc định `_ =>`:
    1. `GetAllDepartmentQueriesHandler.cs:172-183` (`"name"`, `"code"`, `"createdat"`, `"updatedat"`, `"status"`, `_ => d.Name`)
    2. `GetRolesQueryHandler.cs:42-55` (`"code"`, `"description"`, `_ => DisplayName`)
    3. `GetAllAttachMentHandler.cs:23-28` & `TaskAttachmentRepository.cs:122-130` (ánh xạ sang enum `AttachmentSortBy`)
    4. `ActivityLogRepository.cs:169-192` (`"title"`, `"activitytype"`, `"employeename"`, `_ => CreatedAt`)
    5. `AuditLogRepository.cs:310-335` (`"module"`, `"action"`, `"entitytype"`, `"description"`, `"userid"`, `_ => CreatedAt`)
    6. `PermissionRepository.cs:63-84` (`"code"`, `"module"`, `"action"`, `"displayname"`, `_ => Module, Action`)
    7. `ProjectRepository.cs:706-722` (`"name"`, `"code"`, `"startdate"`, `"status"`, `_ => CreatedAt`)
    8. `TaskItemRepository.cs:358-391` (`"title"`, `"priority"`, `"status"`, `"position"`, `"progress"`, `"duedate"`, `"startdate"`, `_ => CreatedAt`)
    9. `UserRepository.cs:183-202` (`"username"`, `"email"`, `"fullname"`, `"status"`, `_ => Username`)
    10. `AIDynamicSqlGenerator.cs:453-501` (kiểm tra field thuộc schema allow-list `IsSortable` tại `AIQueryPlanValidator.cs:205-222` + `QuoteIdentifier`, direction chỉ nhận `"DESC"` hoặc `"ASC"`).
- **Cách kiểm chứng:** Quét regex trên 920 file `.cs` BE; mở và đọc trực tiếp tất cả 11 file xử lý sắp xếp nêu trên + 3 handler `GetPagedEmployeesQueryHandler.cs`, `GetPagedPositionsQueryHandler.cs`, `GetPagedRecycleBinQueryHandler.cs`.
- **Nhận xét:** OK

### C4. Tài khoản DB trong Connection String `[ĐÃ SỬA]`
- **Tìm thấy:**
  - `EnterpriseTaskManagement.API/appsettings.json:3`: `DefaultConnection` để rỗng `""`.
  - `EnterpriseTaskManagement.API/appsettings.Development.json:3` (untracked): dùng `Username=postgres` (superuser mặc định của PostgreSQL).
  - `docker-compose.yml:13` và `:36` (cùng `.env:15`): dùng `${POSTGRES_USER:-etm_admin}` (giá trị trong `.env` là `etm_admin` — trùng với tài khoản quản trị khởi tạo container Postgres). Ngoài ra `docker-compose.yml:36` bật `Include Error Detail=true` trên môi trường `ASPNETCORE_ENVIRONMENT=Production`.
- **Cách kiểm chứng:** Mở đọc `appsettings.json` (1-5), `docker-compose.yml` (1-77); kiểm tra khóa `DefaultConnection` trong `appsettings.Development.json` và `POSTGRES_USER` trong `.env` bằng script ẩn mật khẩu.
- **Nhận xét:** `[ĐÃ SỬA]` CẦN SỬA *(giữ kết luận CẦN SỬA; sửa số dòng `docker-compose.yml` từ `:35` thành `:36` và bổ sung phát hiện `Include Error Detail=true` ở Production cùng cấu hình `.env:15`)*.

---

## D. Frontend: Lưu trữ token và XSS

### D1. File `authStorage.ts`
- **Tìm thấy:**
  - File `d:\FeManagement\src\services\authStorage.ts:1-367` gồm 21 hàm: `saveAuth` (`:46`), `updateAccessToken` (`:115`), `getAccessToken` (`:136`), `getAccessTokenExpiresAt` (`:142`), `getAntiCsrfToken` (`:148`), `getRoles` (`:154`), `getPermissions` (`:174`), `mustChangePassword` (`:195`), `completePasswordChange` (`:199`), `clearAuth` (`:204`), `isAuthenticated` (`:217`), `isSuperAdmin` (`:221`), `isAdmin` (`:225`), `getCurrentUserId` (`:240`), `hasRole` (`:258`), `hasAnyRole` (`:265`), `isHigherRole` (`:269`), `hasPermission` (`:284`), `hasAnyPermission` (`:291`), `refreshAccessToken` (`:299`), `logout` (`:351`).
  - Các key lưu trong `localStorage` (`remember = true`) hoặc `sessionStorage` (`remember = false`): `accessToken`, `accessTokenExpiresAt`, `antiCsrfToken`, `roles`, `permissions`, `mustChangePassword`; riêng `storageType` luôn lưu ở `localStorage` (`:69-72`).
  - Lỗi logic trong file: `refreshAccessToken` (`:303-310`) gửi body `{}` tới `/auth/refresh` (thiếu `accessToken` mà BE bắt buộc); `logout` (`:353-360`) gọi `axios.post` trực tiếp không có header `Authorization: Bearer`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `d:\FeManagement\src\services\authStorage.ts` (dòng 1-367).
- **Nhận xét:** CẦN SỬA

### D2. Toàn bộ chỗ dùng `localStorage`, `sessionStorage`, `indexedDB`, `document.cookie`
- **Tìm thấy:**
  - `indexedDB` và `document.cookie`: **KHÔNG TÌM THẤY** (quét regex `\bindexedDB\b` -> `0` kết quả; regex `document\.cookie` -> `0` kết quả trên toàn bộ 358 file code trong `d:\FeManagement\src`).
  - `localStorage` (27 kết quả, gồm 2 dòng comment) và `sessionStorage` (11 kết quả) trên 358 file `src/`:
    1. `src\services\authStorage.ts` (`localStorage`: `:15, 18, 26, 62, 65, 69, 200, 205, 208`; `sessionStorage`: `:19, 27, 63, 66, 201, 206, 212`; qua biến `storage`: `:74-102, 121-129, 137-196, 329-340`) — keys: `storageType`, `accessToken`, `accessTokenExpiresAt`, `antiCsrfToken`, `roles`, `permissions`, `mustChangePassword` (**CÓ dữ liệu nhạy cảm**).
    2. `src\api\Aichat.config.ts:26-29, 90` & `src\views\pages\AIChat\hooks\Usepersistentstate.ts:7, 16` — `localStorage` keys: `aiChat:open`, `aiChat:activeConversationId` (không nhạy cảm).
    3. `src\services\activityLogQueryService.ts:31, 49` — `localStorage` key: `etm_activity_last_seen:<userId>` (timestamp ISO, tên key có `userId`).
    4. `src\views\calendar\hooks\useCalendarController.ts:68, 78` — `localStorage` key: `etm_calendar_prefs_<userId>` (`viewMode`, `scopeMode`, tên key có `userId`).
    5. `src\utils\errorContext.ts:276, 290, 294, 308` — `sessionStorage` key: `etm_last_error_context` (ngữ cảnh lỗi HTTP gần nhất).
    6. `src\utils\notificationSound.ts:86, 97` (cùng 2 dòng comment `:9, 17`) — `localStorage` key: `notification:sound`.
    7. `src\views\settings\Settings.tsx:54, 152, 168` (`app_language`) và `useColorModes('coreui-free-react-admin-template-theme')` tại `src\App.tsx:67-69`, `Settings.tsx:49, 120`.
- **Cách kiểm chứng:** Quét regex `\blocalStorage\b` (27 kết quả), `\bsessionStorage\b` (11 kết quả), `\bindexedDB\b` (0 kết quả), `document\.cookie` (0 kết quả) trên toàn bộ 358 file trong `d:\FeManagement\src`; mở đọc `authStorage.ts` và `App.tsx`.
- **Nhận xét:** CẦN SỬA

### D3. `Login.tsx`
- **Tìm thấy:**
  - `d:\FeManagement\src\views\pages\login\Login.tsx:31-148`:
    - Validate `username`/`password`, gọi `authApi.login({ username: username.trim(), password })` (`POST /auth/login` qua `axiosClient`).
    - Checkbox `remember` (`:44, 479-488`) quyết định lưu vào `localStorage` hay `sessionStorage` khi gọi `authStorage.saveAuth(..., remember)` (`:123-131`).
    - Điều hướng (`:133-135`): `navigate(result.data.mustChangePassword ? '/change-password' : '/dashboard', { replace: true })`.
    - Query string chỉ đọc `searchParams.get('activated')` (`:34`) để hiển thị banner kích hoạt (`:314-322`).
    - `returnUrl` / redirect động từ query string: **KHÔNG TÌM THẤY** (quét regex `\breturnUrl\b` không phân biệt hoa thường trên 358 file `d:\FeManagement\src` -> `0` kết quả; `Login.tsx` cũng không đọc `location.state.from` do `ProtectedRoute.tsx:23-25` truyền sang).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `Login.tsx` (1-539) và `ProtectedRoute.tsx` (1-41); quét regex `\breturnUrl\b` trên 358 file `src/` FE (0 kết quả).
- **Nhận xét:** OK

### D4. `axiosClient.ts`
- **Tìm thấy:**
  - `d:\FeManagement\src\api\axiosClient.ts:14-203`:
    - Có `withCredentials: true` (`:16`).
    - Request interceptor (`:59-77`): đọc `authStorage.getAccessToken()` và gắn header `Authorization: Bearer ${accessToken}`.
    - Response interceptor (`:82-201`): khi gặp `401` (`:158`), bỏ qua `/auth/login` và `/auth/refresh` (`:28-31, 162-165`, riêng `/auth/refresh` bị 401 thì gọi `forceLogout()`), chống lặp vô hạn bằng `originalRequest._retry` (`:168-173`), xếp hàng các request đồng thời trong cùng tab bằng `isRefreshing` + `failedQueue` (`:42-54, 176-199`).
    - Gọi `authStorage.refreshAccessToken()` (`:188`), hàm này (`authStorage.ts:303-310`) gửi `axios.post('${API_BASE_URL}/auth/refresh', {}, { withCredentials: true })` với body rỗng `{}` -> bị Backend (`AuthController.cs:141-148`) từ chối `400 BadRequest` do thiếu `accessToken`.
    - Đồng bộ khi 2 tab refresh cùng lúc: **KHÔNG TÌM THẤY** (quét regex `(BroadcastChannel|addEventListener\s*\(\s*["\']storage["\']|navigator\.locks)` trên 358 file `d:\FeManagement\src` -> `0` kết quả).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `axiosClient.ts` (1-203) và `authStorage.ts` (299-349); quét regex đồng bộ đa tab trên 358 file `src/` FE (0 kết quả).
- **Nhận xét:** CẦN SỬA

### D5. Phân quyền UI & giải mã JWT ở Frontend
- **Tìm thấy:**
  - Chia UI dựa trên `roles` và `permissions` đọc từ `localStorage`/`sessionStorage` qua `authStorage` (`hasRole`, `hasAnyRole`, `hasPermission`, `hasAnyPermission`, `isAdmin`, `isSuperAdmin`, `isHigherRole`), kết hợp `project.allowedActions` từ API response qua `src\views\projects\hooks\useProjectPermissions.ts:28-40`.
  - Các guard chính: `ProtectedRoute.tsx:10-39` (chặn chưa đăng nhập và ép `/change-password`), `RouteAccessGuard` trong `AppContent.tsx:16-50` (kiểm tra `roles`/`permission`/`permissions`, chuyển `/403`), `AppSidebar.tsx:49-61` (ẩn menu không đủ quyền).
  - Thư viện `jwt-decode`: **KHÔNG TÌM THẤY** (quét `jwt-decode` trên 358 file `src/` + `package.json` -> `0` kết quả).
  - Có dùng `atob(...)` giải mã JWT tại 4 nơi: `authStorage.ts:245`, `useNotificationConnection.ts:137`, `views\messages\utils\utils.ts:17`, `views\TaskDetail\components\CommentSection.tsx:31` (và 1 chỗ `window.atob` giải mã VAPID public key tại `webPushService.ts:31`).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `authStorage.ts`, `ProtectedRoute.tsx`, `AppContent.tsx`, `AppSidebar.tsx`, `useProjectPermissions.ts`, `useNotificationConnection.ts`, `CommentSection.tsx` (1-55), `messages/utils/utils.ts` (1-40), `webPushService.ts` (1-55), `package.json`; quét regex `(\batob\s*\(|jwt-decode)` trên 358 file `src/` FE (5 kết quả `atob`, 0 `jwt-decode`).
- **Nhận xét:** OK

### D6. Khôi phục trạng thái đăng nhập khi khởi động / F5
- **Tìm thấy:**
  - Luồng khởi động `src\index.tsx:9-13` -> `src\App.tsx:137-217` -> `src\routes\ProtectedRoute.tsx:15-28`: chỉ kiểm tra đồng bộ `authStorage.isAuthenticated()` (`!!authStorage.getAccessToken()` từ `localStorage`/`sessionStorage`).
  - Không gọi `/auth/me` hay `/auth/refresh` khi khởi động để xác nhận phiên còn hiệu lực hoặc làm mới `roles`/`permissions`. Phiên hết hạn/bị thu hồi chỉ được phát hiện khi các trang con gọi API (ví dụ `AppHeaderDropdown.tsx:46-47` gọi `profileService.getMyProfile()`) nhận về `401`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `index.tsx` (1-13), `App.tsx` (1-224), `ProtectedRoute.tsx` (1-41), `AppHeaderDropdown.tsx` (43-59).
- **Nhận xét:** CẦN SỬA

### D7. Logout ở Frontend
- **Tìm thấy:**
  - `src\components\header\AppHeaderDropdown.tsx:100-107` gọi `headerService.logout()` (`src\services\headerService.ts:64-66`) -> gọi `authStorage.logout()` (`src\services\authStorage.ts:351-366`):
    ```ts
    logout: async (reason?: string): Promise<void> => {
      try {
        await axios.post(`${API_BASE_URL}/auth/logout`, { reason }, { withCredentials: true, timeout: 10000 })
      } catch (error) {
        console.error('Logout failed:', error)
      } finally {
        authStorage.clearAuth()
      }
    }
    ```
  - Vì gọi bằng `axios.post` trực tiếp thay vì `axiosClient.post`, request **thiếu header `Authorization: Bearer <token>`**, bị `AuthController.Logout` (`[Authorize]`) trả về `401 Unauthorized` -> `UserSession` trên DB không được revoke và cookie `refresh_token`/`XSRF-TOKEN` không được xóa bởi nhánh thành công. Ở client, `finally` vẫn gọi `authStorage.clearAuth()` xóa 7 key khỏi `localStorage`/`sessionStorage` rồi `navigate('/login')`, nhưng không đóng kết nối SignalR đang mở và không xóa `aiChat:*`.
- **Cách kiểm chứng:** Mở và đọc toàn bộ `AppHeaderDropdown.tsx` (1-180), `headerService.ts` (1-67), `authStorage.ts` (204-215, 351-366), `authApi.ts` (163-165).
- **Nhận xét:** CẦN SỬA

### D8. XSS ở Frontend `[ĐÃ SỬA]`
- **Tìm thấy:**
  - Các API nguy hiểm **KHÔNG TÌM THẤY** trên toàn bộ 358 file code trong `d:\FeManagement\src`:
    - `dangerouslySetInnerHTML`: `0` kết quả
    - `\b(innerHTML|outerHTML|insertAdjacentHTML)\b`: `0` kết quả
    - `(\beval\s*\(|new\s+Function\s*\()`: `0` kết quả
  - Rich text editor & Sanitizer **KHÔNG TÌM THẤY**:
    - `\b(quill|tinymce|ckeditor|draft-js|tiptap|prosemirror)\b` trong `d:\FeManagement\package.json`: `0` kết quả (chỉ có `react-markdown` `^10.1.0` + `remark-gfm` tại `Chatmessageitem.tsx:4-5, 37-55` render nội dung AI mà không bật `rehype-raw`).
    - `\b(dompurify|sanitize-html)\b` trong `package.json` + 358 file `src/`: `0` kết quả.
  - `document.write` (1 kết quả): `src\services\reportService.ts:747-749` gọi `win.document.write(html)` trong cửa sổ `window.open('', '_blank', ...)`. Chuỗi `html` (`:620-745`) escape các trường chuỗi từ API qua `escapeXml()` (`:30-36`, thay `& < > "`, chưa thay `'`), nội suy trực tiếp các trường số và nhúng thẻ `<script>` inline tự gọi `window.print()`.
  - Gán `href` / `src` trên 358 file `src/`:
    - `href={...}` (2 kết quả): `DocsExample.tsx:22` (`https://coreui.io/react/docs/${href}`), `Settings.tsx:250` (`#settings-${item.key}`).
    - `.href =` (8 kết quả): `axiosClient.ts:135` (`'/403'`), và 7 chỗ gán `blob:` URL tạo từ dữ liệu tải về để download (`reportService.ts:482, 601`, `ImportEmployeeModal.tsx:46`, `Files.tsx:108`, `ImportTaskModal.tsx:49`, `AttachmentView.tsx:78`, `AttachmentSection.tsx:224`).
    - `src={...}` (13 kết quả): avatar/ảnh từ API hoặc `blob:` preview tại `AppHeaderDropdown.tsx:117`, `ActorCell.tsx:15`, `CalendarWorkloadView.tsx:101`, `TaskPeekModal.tsx:163`, `DepartmentMembersModal.tsx:311`, `AttachmentView.tsx:114, 144`, `ConversationAvatar.tsx:33`, `MessageComposer.tsx:260`, `ProfileHeader.tsx:46`, `TaskWatcherSection.tsx:86`, và `AttachmentSection.tsx:415` (`<iframe src={preview.viewerUrl}>`), `:429` (`<img src={preview.viewerUrl}>` — chỉ mở blob cho đuôi `.pdf` và ảnh raster `:54-58`).
    - **Điểm cần lưu ý mới bổ sung:** tại `src\views\files\Files.tsx:94-95`, hàm `openFile` tạo `new Blob([data], { type: file.contentType })` rồi `window.open(blobUrl, '_blank')` dựa theo `file.contentType` trong metadata trả về (dù ở BE `TaskAttachmentController.cs:60-78` chỉ trả inline cho PDF/ảnh raster, FE vẫn không nên tin `file.contentType` khi tạo `blob:` cùng origin).
- **Cách kiểm chứng:** Quét 9 regex XSS/`href`/`src`/thư viện trên 358 file `src/` + `package.json`; mở đọc đầy đủ `reportService.ts` (1-751), `AttachmentSection.tsx` (1-471), `Chatmessageitem.tsx` (1-94), `DocsExample.tsx` (1-43), `Files.tsx` (91-118), `package.json` (1-71).
- **Nhận xét:** `[ĐÃ SỬA]` CẦN SỬA *(giữ kết luận CẦN SỬA; bổ sung đủ 13 kết quả `src={`, 8 kết quả `.href =` và rủi ro `new Blob(..., { type: file.contentType })` tại `Files.tsx:94-95`)*.

### D9. `index.html`, cấu hình serve frontend, CSP, domain/origin, proxy
- **Tìm thấy:**
  - `d:\FeManagement\index.html:1-29` và `d:\FeManagement\vercel.json:1-9`: **KHÔNG TÌM THẤY** cấu hình CSP (quét `Content-Security-Policy` trên `index.html` và `vercel.json` -> `0` kết quả; `vercel.json` chỉ có rewrite SPA `/(.*) -> /index.html`).
  - File cấu hình web server khác (`nginx.conf`, `web.config`, `netlify.toml`, `Dockerfile`) trong `d:\FeManagement`: **KHÔNG TÌM THẤY** (quét toàn bộ 392 file trong `d:\FeManagement` -> `0` kết quả).
  - `d:\FeManagement\vite.config.ts:1-13`: chỉ có `plugins: [react()]` và alias `src`, **KHÔNG dùng proxy** (`server.proxy` không cấu hình).
  - Origin chạy FE và API:
    - Dev: FE `http://localhost:5173`, API `http://localhost:5000` (`src\config\env.ts:8`, `appsettings.Development.json`) — khác port.
    - Production: theo `appsettings.json:49-56`, `docker-compose.yml:42-43` và `.env:39-49`: FE `https://yourdomain.com` (hoặc `https://your-project.vercel.app`), API `https://api.yourdomain.com` (nếu FE chạy trên `*.vercel.app` còn API trên domain khác thì cookie `SameSite=Strict` sẽ bị trình duyệt chặn hoàn toàn vì cross-site!).
- **Cách kiểm chứng:** Mở và đọc toàn bộ `index.html` (1-29), `vercel.json` (1-9), `vite.config.ts` (1-13), `src\config\env.ts` (1-25), `appsettings.json` (48-57), `docker-compose.yml` (42-47); quét tên file cấu hình trên 392 file `d:\FeManagement` (0 kết quả).
- **Nhận xét:** CẦN SỬA

---

## E. Bí mật và cấu hình

### E1. Vị trí lưu bí mật (JWT key, connection string, SMTP password...) `[ĐÃ SỬA]`
- **Tìm thấy:**
  - `EnterpriseTaskManagement.API/appsettings.json` (được commit trên git): toàn bộ khóa bí mật (`ConnectionStrings:DefaultConnection`, `JwtOptions:SecretKey`, `WebPush:PrivateKey`, `Cloudinary:ApiKey`, `Cloudinary:ApiSecret`, `EmailSettings:Password`, `AI:Gemini:ApiKey`) đều để rỗng `""`.
  - **Có để lộ secret tại `EnterpriseTaskManagement.API/appsettings.Development.json`**: chứa giá trị thật tại các khóa `ConnectionStrings:DefaultConnection` (`:3`), `JwtOptions:SecretKey` (`:12`), `Cloudinary:ApiKey`, `Cloudinary:ApiSecret`, `EmailSettings:Password` (`:31`), `AI:Gemini:ApiKey`. Dù hiện đã nằm trong `.gitignore:20` và được untrack từ commit `13e6e2a`, file này **đã từng được commit vào lịch sử git** (commits `6116b8a`, `98624ad`).
  - File `d:\EnterpriseTaskManagement\.env` (nằm trong `.gitignore:23`, chưa từng commit lên git — `0` commit): chứa bộ biến môi trường mẫu cho Docker Compose (`POSTGRES_PASSWORD`, `JWT_SECRET_KEY`, `GEMINI_API_KEY`, `CLOUDINARY_API_KEY`, `CLOUDINARY_API_SECRET`, `EMAIL_PASSWORD`), hiện đều đang mang giá trị hướng dẫn placeholder (`THAY_...`), không phải secret thật. Ở `d:\FeManagement`: **KHÔNG TÌM THẤY** file `.env*` (`0` kết quả trên 392 file).
  - User-secrets: **KHÔNG TÌM THẤY** (quét `UserSecretsId` trên toàn bộ các file `.csproj` trong `d:\EnterpriseTaskManagement` -> `0` kết quả).
  - Biến môi trường: CÓ dùng trong `docker-compose.yml:12-65` và kiểm tra bắt buộc khi khởi động tại `Program.cs:46-58`.
- **Cách kiểm chứng:** Mở đọc `appsettings.json` (1-104), `.gitignore` (1-36), `EnterpriseTaskManagement.API.csproj` (1-26), `docker-compose.yml` (1-77), `Program.cs` (45-58); kiểm tra tên khóa (ẩn giá trị) trong `appsettings.Development.json` và `.env` + `git log --oneline`.
- **Nhận xét:** `[ĐÃ SỬA]` CẦN SỬA *(giữ kết luận CẦN SỬA; bổ sung ghi nhận file `d:\EnterpriseTaskManagement\.env` có tồn tại với giá trị placeholder thay vì ghi không tìm thấy ở bản cũ)*.

### E2. Độ dài / độ mạnh JWT key
- **Tìm thấy:**
  - `Program.cs:53-58` ép điều kiện lúc startup: `string.IsNullOrWhiteSpace(jwtSecretKey) || jwtSecretKey.Length < 32` thì ném `InvalidOperationException` (đảm bảo tối thiểu 256-bit cho HMAC-SHA256).
  - `EnterpriseTaskManagement.API/appsettings.json:44`: để rỗng `""`.
  - `EnterpriseTaskManagement.API/appsettings.Development.json:12`: độ dài **59 ký tự** (~472 bit) -> **đủ dài**. (Trong `.env:28` đang là chuỗi placeholder mẫu dài 52 ký tự, comment hướng dẫn đặt tối thiểu 64 ký tự).
- **Cách kiểm chứng:** Mở đọc `Program.cs` (53-58), `appsettings.json` (41-47); đo độ dài chuỗi `JwtOptions:SecretKey` trong `appsettings.Development.json` bằng script không in giá trị.
- **Nhận xét:** OK

---

## F. Bổ sung (Phục vụ bước thiết kế & sửa lỗi)

### F1. FE: Mọi nơi tham chiếu `saveAuth`, `getAntiCsrfToken`, `antiCsrfToken`, `remember`, `storageType`
- **Tìm thấy:**
  - `saveAuth` (2 kết quả):
    - Định nghĩa: `src\services\authStorage.ts:46`
    - Gọi duy nhất tại: `src\views\pages\login\Login.tsx:123`
  - `getAntiCsrfToken` / `antiCsrfToken` / `ANTI_CSRF_TOKEN_KEY` (14 kết quả):
    - Khai báo kiểu: `src\api\authApi.ts:20` (`LoginResponse`), `src\api\authApi.ts:34` (`RefreshTokenResponse`), `src\types\auth.ts:9`
    - Trong `src\services\authStorage.ts`: `:6` (`ANTI_CSRF_TOKEN_KEY`), `:33` (`removeItem`), `:49` (tham số `saveAuth`), `:85-86` (`setItem`), `:148-150` (định nghĩa `getAntiCsrfToken` — **0 nơi gọi** hàm này trong toàn dự án), `:315, 327, 329` (đọc từ refresh response và `setItem`)
    - Truyền khi login: `src\views\pages\login\Login.tsx:126`
  - `remember` / `storageType` / `STORAGE_TYPE_KEY` (18 kết quả):
    - Trong `src\services\authStorage.ts`: `:10` (`STORAGE_TYPE_KEY = 'storageType'`), `:15, 17` (`getStorage`), `:23, 25` (`getStorageByType`), `:53, 55, 59, 65, 66, 70, 71` (`saveAuth`), `:209, 213` (`clearAuth`)
    - Trong `src\views\pages\login\Login.tsx`: `:44` (`useState(false)`), `:130` (truyền vào `saveAuth`), `:479, 481` (`<CFormCheck id="remember" checked={remember} ... />`).
- **Cách kiểm chứng:** Quét 3 regex `\bsaveAuth\b` (2 kết quả), `\b(getAntiCsrfToken|antiCsrfToken|ANTI_CSRF_TOKEN_KEY)\b` (14 kết quả), `\b(remember|storageType|STORAGE_TYPE_KEY)\b` (18 kết quả) trên 358 file `d:\FeManagement\src`; mở đọc `authStorage.ts`, `authApi.ts`, `Login.tsx`.
- **Nhận xét:** CẦN SỬA

### F2. FE: Mọi nơi gọi `/auth/*` và mọi nơi dùng `axios.` trực tiếp / `axios.create` / `fetch(`
- **Tìm thấy:**
  - Tham chiếu tới các endpoint `/auth/*`:
    - `/auth/refresh`:
      1. `src\api\authApi.ts:152-161` (`authApi.refresh` dùng `axiosClient.post('/auth/refresh')` không truyền body — **0 nơi gọi** `authApi.refresh`)
      2. `src\services\authStorage.ts:303-310` (`authStorage.refreshAccessToken` dùng **`axios.post` trực tiếp** tới `${API_BASE_URL}/auth/refresh` với body `{}` — được gọi từ `axiosClient.ts:188` và `useNotificationConnection.ts:127, 141`)
      3. `src\api\axiosClient.ts:28, 163` (danh sách `AUTH_ENDPOINTS` để tránh retry vòng lặp)
    - `/auth/logout`:
      1. `src\api\authApi.ts:163-165` (`authApi.logout` dùng `axiosClient.post('/auth/logout')` — **0 nơi gọi** `authApi.logout`)
      2. `src\services\authStorage.ts:353-360` (`authStorage.logout` dùng **`axios.post` trực tiếp** tới `${API_BASE_URL}/auth/logout`, thiếu Bearer token — được gọi qua `headerService.ts:65` -> `AppHeaderDropdown.tsx:102`)
    - `/auth/register`: `src\api\authApi.ts:76-85` (`axiosClient.post('/auth/register', request)`), gọi từ `src\views\pages\register\Register.tsx:97`.
    - `/auth/logout-all-devices` và `/auth/me`: **KHÔNG TÌM THẤY** (quét regex `/auth/(logout-all-devices|me)\b` trên 358 file `d:\FeManagement\src` -> `0` kết quả; riêng lấy thông tin cá nhân hiện dùng `GET api/v1/my-profile` tại `src\services\profileService.ts:12, 123` qua `axiosClient`).
  - Mọi nơi dùng `axios.` trực tiếp, `axios.create`, hoặc `fetch(` trên toàn bộ 358 file `src/` (tổng **3 kết quả**, `fetch(` = `0` kết quả):
    1. `src\api\axiosClient.ts:14` — `const axiosClient = axios.create(...)` (instance chuẩn duy nhất).
    2. `src\services\authStorage.ts:303` — `axios.post('${API_BASE_URL}/auth/refresh', {}, { withCredentials: true, timeout: 10000 })`.
    3. `src\services\authStorage.ts:353` — `axios.post('${API_BASE_URL}/auth/logout', { reason }, { withCredentials: true, timeout: 10000 })`.
    *(Các file khác có `import ... from 'axios'` như `Aichatapi.ts:2`, `AttachmentSection.tsx:15, 199` chỉ gọi `isAxiosError`; `chatService.ts:3` và `roleService.ts:1` là import thừa không dùng).*
- **Cách kiểm chứng:** Quét regex `/?auth/(refresh|logout|logout-all-devices|register|me|change-password|login|forgot-password|verify-email)\b` (13 kết quả), `(\baxios\.(get|post|put|patch|delete|request|create)\b|\bfetch\s*\()` (3 kết quả), `from\s+["\']axios["\']` (8 kết quả) trên 358 file `d:\FeManagement\src`; mở đọc tất cả các file liên quan.
- **Nhận xét:** CẦN SỬA

### F3. SignalR / WebSocket / EventSource ở FE và cấu hình Hub ở BE
- **Tìm thấy:**
  - Quét `\b(HubConnectionBuilder|WebSocket|EventSource)\b` trên 358 file `d:\FeManagement\src` chỉ có **2 nơi tạo kết nối SignalR** (không có `WebSocket` hay `EventSource` thuần):
    1. `src\hooks\useNotificationConnection.ts:179-189`: nối tới `CHAT_HUB_URL` (`${API_ORIGIN}/hubs/chat`) với `{ accessTokenFactory: () => resolveFreshAccessToken(), withCredentials: true }`. Hàm `resolveFreshAccessToken()` (`:118-149`) đọc `authStorage.getAccessToken()`, kiểm tra hạn qua `getAccessTokenExpiresAt()` và `atob` (`decoded.exp`), nếu còn `<= 20s` thì gọi `authStorage.refreshAccessToken()` (hiện đang lỗi body `{}`). SignalR client tự động đính token từ `accessTokenFactory` vào query `?access_token=...` khi dùng WebSockets/SSE (hoặc header `Authorization` khi negotiate HTTP).
    2. `src\services\chatService.ts:437-441` được gọi tại `src\views\messages\hooks\useChat.ts:702-705`:
       ```ts
       createConnection(accessToken: string) {
         return new HubConnectionBuilder()
           .withUrl(`${this.apiBaseUrl}/hubs/chat`, { accessTokenFactory: () => accessToken, withCredentials: true })
           .withAutomaticReconnect().build()
       }
       ```
       **Vấn đề:** truyền chuỗi `accessToken` tĩnh lúc mount vào closure `() => accessToken`, nên khi kết nối tự reconnect sau lúc token hết hạn sẽ gửi lại token cũ đã chết; đồng thời mở thêm kết nối SignalR thứ 2 trùng tới cùng `/hubs/chat`.
  - Backend:
    - `Program.cs:147-154`: `JwtBearerEvents.OnMessageReceived` đọc `context.Request.Query["access_token"]` khi `path.StartsWithSegments("/hubs")` và gán vào `context.Token` (sau đó vẫn chạy `OnTokenValidated` kiểm tra `UserSession` còn active trong DB).
    - `Program.cs:548`: `app.MapHub<ChatHub>("/hubs/chat");`.
    - `EnterpriseTaskManagement.API/Hubs/ChatHub.cs:12-13`: class `ChatHub` **CÓ gắn `[Authorize]`**.
- **Cách kiểm chứng:** Quét regex `\b(HubConnectionBuilder|WebSocket|EventSource)\b` trên 358 file `src/` FE (4 dòng trong 2 file); mở đọc `useNotificationConnection.ts` (1-345), `chatService.ts` (420-443), `useChat.ts` (698-715), `Program.cs` (147-183, 548), `ChatHub.cs` (1-100).
- **Nhận xét:** CẦN SỬA

### F4. FE: Chi tiết các chỗ dùng `atob`
- **Tìm thấy:**
  - Quét `\batob\s*\(` trên 358 file `src/` có tổng cộng **5 kết quả** (4 chỗ giải mã JWT + 1 chỗ giải mã VAPID key):
    1. `src\services\authStorage.ts:245` (`getCurrentUserId`): lấy `token` từ `authStorage.getAccessToken()`, giải mã phần payload để đọc **userId** (`payload.sub || payload.nameid || payload['.../nameidentifier']`).
    2. `src\hooks\useNotificationConnection.ts:137` (`resolveFreshAccessToken`): lấy `token` từ `authStorage.getAccessToken()`, giải mã payload để đọc **`decoded.exp`** (kiểm tra còn `<= 20_000ms` thì refresh trước khi mở/reconnect SignalR).
    3. `src\views\messages\utils\utils.ts:17` (`getCurrentUserId`): lấy `token` từ `authStorage.getAccessToken()`, lặp lại y hệt logic đọc **userId** (`sub` / `nameid` / `nameidentifier`) cho module tin nhắn.
    4. `src\views\TaskDetail\components\CommentSection.tsx:31` (`getCurrentUserIds`): lấy `token` từ `authStorage.getAccessToken()`, giải mã payload để gom tập **ID định danh người dùng hiện tại** (`sub`, `nameid`, `userId`, `user_id`, `employeeId`, `employee_id`, `nameidentifier`).
    5. *(Không phải JWT)* `src\services\webPushService.ts:31` (`urlB64ToUint8Array`): dùng `window.atob(base64)` chuyển VAPID public key Base64URL sang `Uint8Array` cho Web Push API.
- **Cách kiểm chứng:** Quét regex `\batob\s*\(` trên 358 file `src/` FE (5 kết quả); mở và đọc cả 5 file tương ứng.
- **Nhận xét:** CẦN SỬA

### F5. FE: Route / màn hình `/register` có được sử dụng không?
- **Tìm thấy:**
  - **FE CÓ sử dụng `/register`** (5 tham chiếu):
    1. `src\App.tsx:28-29, 157-160`: khai báo lazy component `Register` và đăng ký `<Route path="/register" element={<Register />} />`.
    2. `src\views\pages\login\Login.tsx:525-530`: trang Đăng nhập có link công khai `<Link to="/register">Đăng ký ngay</Link>`.
    3. `src\views\pages\register\Register.tsx:97-104`: form đăng ký 3 bước gọi `authApi.register(...)` -> `POST /auth/register` (`src\api\authApi.ts:76-85`).
  - Như nêu ở A1 & B4, khi người dùng bấm đăng ký trên UI này, Backend hiện từ chối với lỗi `401 Auth.Unauthorized` do `CreateUserCommand` gắn nhầm `[AuthorizePermission(PermissionConstants.User.Create)]`.
- **Cách kiểm chứng:** Quét regex `(/register\b|authApi\.register)` trên 358 file `src/` FE (5 kết quả); mở và đọc đầy đủ `App.tsx`, `Login.tsx`, `Register.tsx`, `authApi.ts`.
- **Nhận xét:** CẦN SỬA

### F6. BE: Chi tiết `TokenFactory`, Repositories, `ICurrentUser` và chữ ký DTO/Command
- **Tìm thấy:**
  - **Hàm băm & tạo Refresh Token** (`EnterpriseTaskManagement.Infrastructure/Authentication/TokenFactory.cs:9-59`, implement `ITokenFactory.cs:6-27`):
    - `TokenFactory.GenerateRefreshToken(Guid userId, Guid sessionId, string ipAddress)`: sinh 64 byte ngẫu nhiên bằng `RandomNumberGenerator.GetBytes(64)`, mã hóa `Convert.ToBase64String(bytes)`, băm bằng `Hash(token)`, hạn `UtcNow.AddDays(int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"]!))` *(lưu ý: không có fallback `?? "7"` nên thiếu key sẽ ném `ArgumentNullException`)*.
    - `TokenFactory.Hash(string token)` (`:44-51`): thuật toán **SHA-256** (`SHA256.HashData(Encoding.UTF8.GetBytes(token))`), trả chuỗi hex in hoa 64 ký tự qua `Convert.ToHexString(bytes)`.
    - `TokenFactory.Verify(string token, string tokenHash)` (`:53-58`): so sánh chuỗi `Hash(token) == tokenHash` (chưa dùng `CryptographicOperations.FixedTimeEquals`, hiện chưa có nơi gọi `Verify`).
  - **Repositories liên quan:**
    - `IRefreshTokenRepository` (`IRefreshTokenRepository.cs:6-17`) & `RefreshTokenRepository` (`RefreshTokenRepository.cs:8-48`): có `AddAsync`, `Update`, và `GetByTokenHashAsync(string tokenHash, CancellationToken)` — query `_context.RefreshTokens.Include(rt => rt.User).Include(rt => rt.UserSession).FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash)` (EF tracking bật mặc định, có global filter `!x.IsDeleted`).
    - `IUserSessionRepository` (`IUserSessionRepository.cs:6-56`) & `UserSessionRepository` (`UserSessionRepository.cs:9-226`): có `GetByIdAsync`, `GetBySessionTokenAsync`, `GetActiveBySessionTokenAsync`, `GetAllActiveSessionsByUserIdAsync`, `GetAllActiveSessionsAsync`, `GetOldestActiveSessionByUserIdAsync`, `CountActiveSessionsByUserIdAsync`, `AddAsync`, `Update`, `Delete`, `GetPagedForManagementAsync`, `GetStatusCountsForManagementAsync`.
  - **`ICurrentUser` & `CurrentUser`** (`ICurrentUser.cs:3-13`, `CurrentUser.cs:8-111`): lấy `ClaimsPrincipal` từ `_httpContextAccessor.HttpContext?.User` (khi `IsAuthenticated == true`):
    - `UserId`: đọc claim `sub` (`JwtRegisteredClaimNames.Sub`) hoặc `ClaimTypes.NameIdentifier`.
    - `SessionId`: đọc claim `"session_id"`.
    - `SessionToken`: đọc claim `"session_token"`.
    - `EmployeeId`: đọc claim `"employee_id"` fallback `?? UserId` *(đang bị dính lỗi claim `"employee_id"` chứa `user.Id` từ `JwtProvider.cs:39`)*.
    - `DepartmentId`: đọc claim `"department_id"`.
    - `Roles`: `FindAll(ClaimTypes.Role)`.
    - `IsAdmin`: `true` nếu có bất kỳ role nào (sau khi bỏ `_`, `-`) khớp `ADMIN`, `ADMINS`, `SUPERADMIN`, `ADMINISTRATOR`, `SYSTEM` (không phân biệt hoa thường).
  - **Chữ ký đầy đủ:**
    ```csharp
    // LoginResponse.cs:3-10
    public record LoginResponse(
        string AccessToken, DateTime AccessTokenExpiresAt, string AntiCsrfToken,
        string[] Roles, string[] Permissions, string? RawRefreshToken, bool MustChangePassword);

    // RefreshCommand.cs:6-9
    public sealed record RefreshTokenCommand(string AccessToken, string RefreshToken)
        : IRequest<Result<RefreshTokenResponse>>;

    // RefreshTokenResponse.cs:2-5
    public sealed record RefreshTokenResponse(
        string AccessToken, DateTime AccessTokenExpiresAt, string RawRefreshToken);
    ```
- **Cách kiểm chứng:** Mở và đọc toàn bộ `ITokenFactory.cs` (1-27), `TokenFactory.cs` (1-59), `IRefreshTokenRepository.cs` (1-17), `RefreshTokenRepository.cs` (1-48), `IUserSessionRepository.cs` (1-56), `UserSessionRepository.cs` (1-226), `ICurrentUser.cs` (1-13), `CurrentUser.cs` (1-111), `LoginResponse.cs` (1-10), `RefreshCommand.cs` (1-9), `RefreshTokenResponse.cs` (1-5).
- **Nhận xét:** CẦN SỬA

### F7. Test project và công cụ build ở BE & FE
- **Tìm thấy:**
  - **Backend:** CÓ project `EnterpriseTaskManagement.Tests/EnterpriseTaskManagement.Tests.csproj` (`.NET 8`, framework **xUnit `2.5.3`**, `Moq 4.20.72`, `Microsoft.EntityFrameworkCore.InMemory 9.0.0`). Có 18 file `.cs` chứa tổng cộng **104** `[Fact]`/`[Theory]` (133 test cases thực thi). Tuy nhiên quét các từ khóa `(Login|Logout|RefreshToken|RevokeSession|ChangePassword|AuthController|JwtProvider|TokenFactory)` trên 18 file test chỉ có 4 kết quả về vòng đời WebPush khi `Logout` trong `NotificationsAndWebPushTests.cs` (`AuthorizationAndMemberTests.cs` chỉ test phân quyền Project/RBAC) -> **chưa có unit/integration test cho Login, Refresh, Logout, Session Revocation, ChangePassword**.
  - **Frontend (`d:\FeManagement\package.json:15-70`):**
    - Package manager: **npm** (có file `package-lock.json`, không có `yarn.lock` hay `pnpm-lock.yaml`).
    - Scripts hiện có: `"build": "vite build"`, `"lint": "eslint"`, `"serve": "vite preview"`, `"start": "vite"`. **KHÔNG có script `"test"`**.
    - Test framework / test files: **KHÔNG TÌM THẤY** (quét `\b(vitest|jest)\b` trong `package.json` -> `0` kết quả; quét file `*.test.*` / `*.spec.*` trên toàn bộ 392 file `d:\FeManagement` -> `0` kết quả).
- **Cách kiểm chứng:** Mở đọc `EnterpriseTaskManagement.Tests.csproj` (1-32), `AuthorizationAndMemberTests.cs` (1-80), `d:\FeManagement\package.json` (1-71); quét toàn bộ 18 file trong `EnterpriseTaskManagement.Tests` và 392 file trong `d:\FeManagement`.
- **Nhận xét:** CẦN SỬA

### F8. BE: Cách đăng ký Rate Limiter & thứ tự Middleware Pipeline thực tế
- **Tìm thấy:**
  - **Cách đăng ký Rate Limiter (`Program.cs:369-447`):** dùng `builder.Services.AddRateLimiter(options => { ... })` với `RejectionStatusCode = 429` và `OnRejected` trả JSON chuẩn (`{ status, errorCode: "TOO_MANY_REQUESTS", message, traceId }`):
    - Policy `"auth-strict"`: đọc `RateLimiting:AuthPermitLimit` (default `10`) & `RateLimiting:AuthWindowSeconds` (default `60`), dùng `RateLimitPartition.GetFixedWindowLimiter(partitionKey: $"auth:{ip}", ...)` với `ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"`.
    - Policy `"auth-email"`: đọc `RateLimiting:EmailPermitLimit` (default `3`) & `RateLimiting:EmailWindowSeconds` (default `300`), dùng `RateLimitPartition.GetFixedWindowLimiter(partitionKey: $"email:{ip}", ...)`.
    - `GlobalLimiter`: bỏ qua `/hubs` và môi trường `IsDevelopment()`, phân vùng theo `user:{userId}` (đọc claim `NameIdentifier` / `sub`) hoặc `ip:{RemoteIpAddress}`, dùng `GetTokenBucketLimiter` cứng (`TokenLimit = 100`, `TokensPerPeriod = 5` / `1s`, `QueueLimit = 20`); 2 biến `globalPermitLimit` và `globalWindowSeconds` đọc tại `:373-374` bị bỏ quên. *(Ngoài ra `builder.Services.AddControllers` đang bị gọi lặp 2 lần tại `:335` và `:449`).*
  - **Thứ tự Middleware Pipeline thực tế từ trên xuống (`Program.cs:473-548`):**
    1. `app.UseForwardedHeaders();` (`:473`)
    2. `if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }` (`:475-479`)
    3. `app.UseHttpsRedirection();` (`:481`)
    4. `app.UseCors("Frontend");` (`:483`)
    5. `app.UseStatusCodePages(...)` (`:486-541`)
    6. `app.UseAuthentication();` (`:543`)
    7. `app.UseRateLimiter();` (`:544` — đặt sau `UseAuthentication` nên policy mới có thể phân vùng theo `userId` hoặc `ip`)
    8. `app.UseAuthorization();` (`:545`)
    9. `app.MapControllers();` (`:547`)
    10. `app.MapHub<ChatHub>("/hubs/chat");` (`:548`)
- **Cách kiểm chứng:** Mở và đọc toàn bộ `Program.cs` (dòng 1-777).
- **Nhận xét:** CẦN SỬA

### F9. FE: Các nguồn tài nguyên phục vụ viết Content-Security-Policy (CSP)
- **Tìm thấy:**
  - **CDN font / CSS / script bên ngoài:** **KHÔNG TÌM THẤY** trong `index.html:1-29` và toàn bộ 9 file `.scss`/`.css` (quét `(@import\s+url|https?://)` trên 9 file style -> `0` kết quả; quét `(cloudinary|googleapis|gstatic|jsdelivr|unpkg|cdnjs)` trên `src/` -> `0` kết quả). `index.html` chỉ có `<link rel="manifest" href="/manifest.json">`, `<link rel="shortcut icon" href="/favicon.ico">`, `<script type="module" src="/src/index.tsx"></script>`, không có inline `<script>` hay inline `<style>`.
  - **Inline style / script trong code:** React và `@coreui/react` dùng rất nhiều thuộc tính `style={{ ... }}` inline -> `style-src` cần `'self' 'unsafe-inline'`. `index.html` không có inline script, riêng cửa sổ in `about:blank` mở bởi `reportService.ts:741-743` có nhúng `<script>window.onload = ... window.print() ...</script>`.
  - **Nguồn ảnh (`img-src`):** `'self'`, `data:`, `blob:` (ảnh preview đính kèm `AttachmentSection.tsx:192, 429`, `MessageComposer.tsx:260`), origin của Backend API (`http://localhost:5000` ở dev / `https://api.yourdomain.com` ở prod từ `profileService.resolveFileUrl` `:162-169`), và **`https://res.cloudinary.com`** (vì Backend lưu avatar/file qua `CloudinaryFileStorageService` đăng ký tại `Program.cs:297-298` và trả URL về cho `<CAvatar>` / `<img>`).
  - **Kết nối API & SignalR (`connect-src`):** biến `VITE_API_BASE_URL` trong `src\config\env.ts:8` mặc định dev là `http://localhost:5000` (SignalR dùng `ws://localhost:5000`), comment cấu hình prod là `https://api.yourdomain.com` (SignalR dùng `wss://api.yourdomain.com`). Không có file `.env*` nào trong `d:\FeManagement`.
  - **Iframe / Worker / Manifest:**
    - `frame-src`: `blob:` (do `AttachmentSection.tsx:414-420` hiển thị PDF bằng `<iframe src={preview.viewerUrl}>` với `blob:` URL).
    - `worker-src`: `'self'` (do Service Worker `/sw.js` tại `public\sw.js`).
    - `manifest-src`: `'self'` (`/manifest.json`).
- **Cách kiểm chứng:** Mở đọc `index.html` (1-29), `src\config\env.ts` (1-25), `profileService.ts` (162-169), `AttachmentSection.tsx` (175-200, 413-439), `reportService.ts` (612-750), `public\sw.js` (1-69), `Program.cs` (294-298); quét toàn bộ 392 file trong `d:\FeManagement` tìm URL ngoài, `.env*` và `@import` trong CSS/SCSS.
- **Nhận xét:** OK

### F10. FE: Mọi nơi dùng `window.open`, `target="_blank"`, `window.location` / `location.href`
- **Tìm thấy:**
  - `window.open` (3 nơi gọi thực tế trên 358 file `src/`):
    1. `src\services\reportService.ts:613`: `window.open('', '_blank', 'width=1100,height=850')` (mở trang trống để `document.write` bản in báo cáo).
    2. `src\views\files\Files.tsx:95`: `window.open(blobUrl, '_blank')` (mở `blob:` URL tạo từ nội dung tệp tải về).
    3. `src\views\TaskDetail\components\AttachmentSection.tsx:264`: `window.open(preview.viewerUrl, '_blank')` (mở `blob:` URL của PDF/ảnh đã kiểm tra đuôi file).
  - `target="_blank"` (2 kết quả trên 358 file `src/`):
    1. `src\components\DocsExample.tsx:22`: `<CNavLink href={_href} target="_blank">` (`_href = https://coreui.io/react/docs/${href}`, thiếu `rel="noopener noreferrer"`).
    2. `src\views\pages\AIChat\components\Chatmessageitem.tsx:41-45`: `<a {...props} target="_blank" rel="noreferrer noopener" />` (render từ `ReactMarkdown`, mặc định `react-markdown` v10 đã chặn `javascript:` URL).
  - `window.location` / `location.href` / `location.replace` (15 kết quả trên 358 file `src/`):
    - Gán điều hướng chỉ dùng chuỗi hằng tĩnh: `axiosClient.ts:38` (`window.location.replace('/login')`) và `axiosClient.ts:135` (`window.location.href = '/403'`).
    - Gọi `window.location.reload()` tại 3 nơi: `AppErrorBoundary.tsx:28`, `ErrorStatusPage.tsx:151`, `KanbanBoard.tsx:164`.
    - Các chỗ còn lại (`App.tsx:77`, `AppErrorBoundary.tsx:49`, `env.ts:17`, `useActivityUnreadCount.ts:45, 56, 88`, `errorContext.ts:145`, `useNotifications.ts:194`) chỉ **đọc** `window.location.pathname` / `origin` / `href`.
  - **Nguy cơ Open Redirect ngoài `src/` phát hiện tại `public\sw.js:41-65` (Service Worker):**
    ```js
    const rawUrl = event.notification.data?.url || '/notifications'
    const targetUrl = new URL(rawUrl, self.location.origin).href
    ```
    Sau đó gọi `client.navigate(targetUrl)` hoặc `self.clients.openWindow(targetUrl)` mà **không kiểm tra `new URL(targetUrl).origin === self.location.origin`** (nếu payload push chứa URL tuyệt đối ngoài domain sẽ điều hướng sang trang ngoài).
- **Cách kiểm chứng:** Quét regex `window\.open\b` (4 dòng / 3 lệnh gọi), `target\s*=\s*["\']_blank["\']` (2 kết quả), `(window\.location|location\.(href|assign|replace))` (15 kết quả) trên 358 file `src/`; mở đọc `reportService.ts`, `Files.tsx`, `AttachmentSection.tsx`, `DocsExample.tsx`, `Chatmessageitem.tsx`, `axiosClient.ts`, `useNotifications.ts`, `public\sw.js`.
- **Nhận xét:** CẦN SỬA

---

## 1. Danh sách file đã đọc

### 1.1. File đã mở và đọc trực tiếp trong lượt kiểm chứng này
**Backend (`d:\EnterpriseTaskManagement`):**
- `d:\EnterpriseTaskManagement\.gitignore`
- `d:\EnterpriseTaskManagement\docker-compose.yml`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\EnterpriseTaskManagement.API.csproj`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Program.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\appsettings.json`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Common\Authorization\AuthorizationBehavior.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Controllers\Authentication\AuthController.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Controllers\Authentication\SessionManagementController.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Controllers\Authentication\Request\RefreshTokenRequest.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Controllers\TaskController\TaskAttachmentController.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Filters\GlobalExceptionFilter.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\Hubs\ChatHub.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Abstractions\Authentication\ICurrentUser.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Abstractions\Authentication\ITokenFactory.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\AIChat\Services\AIQueryPlanValidator.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\ChangePassword\ChangePasswordCommand.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\ChangePassword\ChangePasswordCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Login\LoginCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Login\LoginResponse.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Logout\LogoutSingleDeviceCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\LogoutAll\LogoutAllDeviceHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Refresh\RefreshCommand.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Refresh\RefreshCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Refresh\RefreshTokenResponse.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Sessions\command\RevokeAllSessions\RevokeAllSessionsCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Sessions\command\RevokeAllUserSessions\RevokeAllUserSessionsCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Auth\Sessions\command\RevokeSession\RevokeSessionCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Features\Roles\Queries\GetRoles\GetRolesQueryHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Department\Queries\GetAllDepartment\GetAllDepartmentQueriesHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Employee\Queries\GetPagedEmployees\GetPagedEmployeesQueryHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Position\Queries\GetPagedPositions\GetPagedPositionsQueryHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\RecycleBin\Queries\GetPagedRecycleBin\GetPagedRecycleBinQueryHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Tasks\AttachmentTask\Queries\GetAllAttachments\GetAllAttachMentHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Users\Command\CreateUser\CreateUserCommand.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Handle\Users\Command\CreateUser\CreateUserCommandHandler.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Repositories\IRefreshTokenRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Application\Repositories\IUserSessionRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Domain\Common\AuditableEntity.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Domain\Common\BaseEntity.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Domain\Entities\Identity\RefreshToken.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Domain\Entities\Identity\User.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Domain\Entities\Identity\UserSession.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\AI\DataQuery\AIDynamicQueryService.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\AI\DataQuery\AIDynamicSqlExecutor.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\AI\DataQuery\AIDynamicSqlGenerator.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\AI\Vector\VectorSearchRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Authentication\CurrentUser.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Authentication\JwtProvider.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Authentication\TokenFactory.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Configuration\RefreshTokenConfiguration.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Configuration\UserSessionConfiguration.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\ActivityLogRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\AuditLogRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\OutboxRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\PermissionRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\ProjectRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\RefreshTokenRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\TaskAttachmentRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\TaskItemRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\UserRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Infrastructure\Repositories\UserSessionRepository.cs`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Tests\EnterpriseTaskManagement.Tests.csproj`
- `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.Tests\AuthorizationAndMemberTests.cs`
- *(Kiểm tra tên khóa & độ dài bằng script ẩn giá trị bí mật, không in nội dung secret)*: `d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\appsettings.Development.json`, `d:\EnterpriseTaskManagement\.env`

**Frontend (`d:\FeManagement`):**
- `d:\FeManagement\index.html`
- `d:\FeManagement\package.json`
- `d:\FeManagement\vercel.json`
- `d:\FeManagement\vite.config.ts`
- `d:\FeManagement\public\sw.js`
- `d:\FeManagement\src\App.tsx`
- `d:\FeManagement\src\index.tsx`
- `d:\FeManagement\src\api\authApi.ts`
- `d:\FeManagement\src\api\axiosClient.ts`
- `d:\FeManagement\src\components\AppContent.tsx`
- `d:\FeManagement\src\components\AppSidebar.tsx`
- `d:\FeManagement\src\components\DocsExample.tsx`
- `d:\FeManagement\src\components\header\AppHeaderDropdown.tsx`
- `d:\FeManagement\src\config\env.ts`
- `d:\FeManagement\src\hooks\useNotificationConnection.ts`
- `d:\FeManagement\src\routes\ProtectedRoute.tsx`
- `d:\FeManagement\src\services\authStorage.ts`
- `d:\FeManagement\src\services\chatService.ts`
- `d:\FeManagement\src\services\headerService.ts`
- `d:\FeManagement\src\services\profileService.ts`
- `d:\FeManagement\src\services\reportService.ts`
- `d:\FeManagement\src\services\roleService.ts`
- `d:\FeManagement\src\services\webPushService.ts`
- `d:\FeManagement\src\views\NotificationPage\hooks\useNotifications.ts`
- `d:\FeManagement\src\views\TaskDetail\components\AttachmentSection.tsx`
- `d:\FeManagement\src\views\TaskDetail\components\CommentSection.tsx`
- `d:\FeManagement\src\views\files\Files.tsx`
- `d:\FeManagement\src\views\messages\hooks\useChat.ts`
- `d:\FeManagement\src\views\messages\utils\utils.ts`
- `d:\FeManagement\src\views\pages\AIChat\components\Chatmessageitem.tsx`
- `d:\FeManagement\src\views\pages\login\Login.tsx`
- `d:\FeManagement\src\views\pages\register\Register.tsx`
- `d:\FeManagement\src\views\projects\hooks\useProjectPermissions.ts`

### 1.2. Chỉ thấy qua grep / quét regex trong lượt này (dùng để thống kê số lượng ở B5, D2, D8, F1, F2, F7, F10; không dùng làm căn cứ kết luận `OK`)
- BE: `PasswordCredential.cs`, `UserConfiguration.cs`, `NotificationsAndWebPushTests.cs` (và 16 file test còn lại khi đếm tổng `[Fact]`/`[Theory]`).
- FE: `src\api\Aichat.config.ts`, `src\api\Aichatapi.ts`, `src\views\pages\AIChat\hooks\Usepersistentstate.ts`, `src\services\activityLogQueryService.ts`, `src\views\calendar\hooks\useCalendarController.ts`, `src\utils\errorContext.ts`, `src\utils\notificationSound.ts`, `src\views\settings\Settings.tsx`, `src\types\auth.ts`, `src\components\AppErrorBoundary.tsx`, `src\components\ErrorStatusPage.tsx`, `src\hooks\useActivityUnreadCount.ts`, `src\views\kanban\KanbanBoard.tsx`, `src\views\employees\ImportEmployeeModal.tsx`, `src\views\kanban\components\ImportTaskModal.tsx`, `src\views\activities\common\ActorCell.tsx`, `src\views\calendar\components\CalendarWorkloadView.tsx`, `src\views\calendar\components\TaskPeekModal.tsx`, `src\views\departments\DepartmentMembersModal.tsx`, `src\views\messages\Components\AttachmentView.tsx`, `src\views\messages\Components\ConversationAvatar.tsx`, `src\views\messages\Components\MessageComposer.tsx`, `src\views\pages\ProfilePage\components\ProfileHeader.tsx`, `src\views\TaskDetail\components\TaskWatcherSection.tsx`, `src\views\pages\change-password\ChangePassword.tsx`, `src\views\pages\forgot-password\ForgotPassword.tsx`, `src\views\pages\verify-email\VerifyEmail.tsx`.

---

## 2. Những điều không chắc hoặc không tìm thấy
- **KHÔNG TÌM THẤY** file cấu hình web server / reverse proxy cho Frontend hoặc hạ tầng ngoài (quét tên file `nginx.conf`, `web.config`, `netlify.toml`, `Dockerfile` trên toàn bộ 392 file của `d:\FeManagement` -> `0` kết quả) nên chưa biết môi trường triển khai thực tế bên ngoài có gắn thêm security headers hay không.
- **KHÔNG TÌM THẤY** file `.env*` ở Frontend (quét `^\.env` trên 392 file của `d:\FeManagement` -> `0` kết quả); ở Backend có `d:\EnterpriseTaskManagement\.env` nhưng chỉ chứa giá trị mẫu placeholder nên chưa biết domain và biến môi trường thật trên VPS/Vercel khi vận hành thực tế (đặc biệt nếu FE chạy trên `*.vercel.app` còn API chạy trên domain riêng thì cookie `SameSite=Strict` sẽ không được trình duyệt gửi).
- **KHÔNG TÌM THẤY** trong mã nguồn (kèm phạm vi & số kết quả = `0`):
  - Kiểm tra CSRF/Antiforgery: regex `(X-XSRF-TOKEN|X-CSRF|IAntiforgery|AddAntiforgery|AutoValidateAntiforgeryToken|ValidateAntiForgeryToken)` trên 920 file `.cs` BE (`0` kết quả) và `(X-XSRF-TOKEN|X-CSRF)` trên 358 file `src/` FE (`0` kết quả).
  - Security headers toàn cục ở BE: regex `(UseHsts|X-Frame-Options|Content-Security-Policy)` trên 920 file `.cs` BE (`0` kết quả).
  - CSP ở FE: regex `Content-Security-Policy` trên `d:\FeManagement\index.html` và `vercel.json` (`0` kết quả).
  - Chặn API khi `MustChangePassword == true` ở BE: quét `\bMustChangePassword\b` trong `Filters/`, `Authorization/`, `Behaviors/`, `Program.cs` thuộc 920 file `.cs` BE (`0` kết quả).
  - SQL thô / Dynamic LINQ ở BE: regex `\b(FromSqlRaw|FromSql|ExecuteSqlInterpolated|SqlQueryRaw|SqlCommand|SqlConnection|Dapper)\b|\.QueryAsync\b|System\.Linq\.Dynamic|\.OrderBy(Descending)?\s*\(\s*["\']` trên 920 file `.cs` BE (`0` kết quả).
  - User-secrets ở BE: regex `UserSecretsId` trên toàn bộ file `.csproj` trong `d:\EnterpriseTaskManagement` (`0` kết quả).
  - Đồng bộ refresh đa tab ở FE: regex `(BroadcastChannel|addEventListener\s*\(\s*["\']storage["\']|navigator\.locks)` trên 358 file `src/` FE (`0` kết quả).
  - Gọi `/auth/logout-all-devices`, `/auth/me`, `fetch(` ở FE: quét trên 358 file `src/` FE (`0` kết quả).
  - Lưu trữ `indexedDB`, `document.cookie`, `jwt-decode`, `DOMPurify`, `sanitize-html`, rich text editors (`quill|tinymce|ckeditor|draft-js|tiptap|prosemirror`), `dangerouslySetInnerHTML`, `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `eval(`, `new Function(` và bộ test (`vitest|jest` / `*.test.*` / `*.spec.*`) ở FE (`0` kết quả).

---

## Nhật ký cập nhật

### 1. Các mục `[ĐÃ SỬA]` (5 mục)
1. **A2 (`[ĐÃ SỬA]` — đổi kết luận từ `OK` sang `CẦN SỬA`):** Khi mở đọc `UserRepository.cs:70-85` và `User.cs:427-445` phát hiện `GetByUsernameWithRolesAndPermissionsAsync` không `.Include(u => u.UserSessions)`, làm `user.AddSession(session, maxSessionsPerUser)` luôn thấy danh sách rỗng nên giới hạn 5 phiên đồng thời không bao giờ chạy.
2. **A7 (`[ĐÃ SỬA]` — đổi kết luận từ `OK` sang `CẦN SỬA`):** Kiểm chứng `JwtProvider.cs:39` và `CurrentUser.cs:37` xác nhận claim `"employee_id"` đang bị gán nhầm `user.Id.ToString()` thay vì `user.EmployeeProfile.Id.ToString()`.
3. **C4 (`[ĐÃ SỬA]` — giữ kết luận `CẦN SỬA`, sửa số dòng & bổ sung chi tiết):** Sửa số dòng `docker-compose.yml` từ `:35` thành `:36`, bổ sung phát hiện cờ `Include Error Detail=true` trên connection string Production và thông tin `POSTGRES_USER=etm_admin` trong `.env:15`.
4. **D8 (`[ĐÃ SỬA]` — giữ kết luận `CẦN SỬA`, bổ sung kết quả quét đầy đủ):** Bổ sung `MessageComposer.tsx:260` (đủ 13 kết quả `src={`), liệt kê đủ 8 kết quả `.href =`, và bổ sung điểm lưu ý `new Blob([data], { type: file.contentType })` tại `Files.tsx:94-95`.
5. **E1 (`[ĐÃ SỬA]` — giữ kết luận `CẦN SỬA`, đính chính thông tin `.env`):** Bổ sung ghi nhận file `d:\EnterpriseTaskManagement\.env` có tồn tại trong workspace (nằm trong `.gitignore:23`, 0 commit trên git, chứa các giá trị mẫu placeholder), đính chính câu không tìm thấy `.env` ở BE của bản trước.

### 2. Các mục đổi kết luận từ `OK` sang `CẦN SỬA` / `KHÔNG RÕ`
- Đổi từ `OK` sang `CẦN SỬA` (**2 mục**): **A2**, **A7**.
- Đổi từ `OK` sang `KHÔNG RÕ` (**0 mục**): toàn bộ các mục giữ kết luận `OK` (`A4`, `A8`, `B1`, `B2`, `C1`, `C2`, `C3`, `D3`, `D5`, `E2`, và `F9`) đều đã được mở và đọc trực tiếp đầy đủ từng file trong lượt này.

### 3. Các mục mới thêm ở Phần F (**10 mục**: `F1`..`F10`)
- Thêm mới `F1`, `F2`, `F3`, `F4`, `F5`, `F6`, `F7`, `F8`, `F9`, `F10` (trong đó `F9` là `OK` — tổng hợp nguồn CSP; 9 mục còn lại `F1`..`F8`, `F10` là `CẦN SỬA`).
- Ngoài ra toàn bộ 40 mục (`A1`..`E2` và `F1`..`F10`) đều đã được bổ sung dòng **Cách kiểm chứng** và mọi câu **KHÔNG TÌM THẤY** đều kèm từ khóa/regex, phạm vi quét và số kết quả (`0`).
