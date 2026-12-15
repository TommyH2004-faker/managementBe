# Tài liệu nghiệp vụ và chức năng

> Tài liệu được đối chiếu với mã nguồn backend và frontend tại thời điểm ghi nhận. Chỉ mô tả hành vi có bằng chứng trong code; nội dung chưa đủ căn cứ được đánh dấu **Chưa xác minh**. Tài liệu không thay thế phân quyền thực thi ở API.

## Tổng quan

Hệ thống cung cấp các chức năng quản lý tổ chức, nhân viên, dự án và công việc; theo dõi tiến độ qua Kanban, Dashboard, lịch và báo cáo; đồng thời hỗ trợ trao đổi, thông báo và trợ lý AI. Danh sách module dưới đây được lập từ controller backend, route/menu frontend và worker được đăng ký trong ứng dụng.

- **Backend:** ASP.NET Core Web API trên .NET 10; dùng MediatR cho luồng lệnh/truy vấn, Entity Framework Core và PostgreSQL cho dữ liệu. Có JWT, quản lý phiên đăng nhập và SignalR Hub.
- **Frontend:** React và TypeScript; các màn hình được khai báo trong `src/routes.ts`, điều hướng hiển thị qua `src/_nav.tsx`.
- **Dữ liệu ban đầu:** `FreshDatabaseSeeder` bảo đảm danh mục permission, các vai trò hệ thống và một số chức vụ; chỉ tạo tài khoản SUPER_ADMIN ban đầu nếu chưa có User. Tài liệu không chép thông tin đăng nhập mặc định.
- **Ranh giới bảo vệ:** Frontend ẩn menu/chặn route theo role hoặc permission để hỗ trợ trải nghiệm; API có `[Authorize]`, policy hoặc kiểm tra quyền trong application pipeline. Không coi việc ẩn menu là ranh giới bảo mật.

## Mục lục

1. [Vai trò và quyền](#vai-trò-và-quyền)
2. [Đăng nhập, tài khoản và phiên](#1-đăng-nhập-tài-khoản-và-phiên)
3. [Người dùng, nhân viên và hồ sơ](#2-người-dùng-nhân-viên-và-hồ-sơ)
4. [Phòng ban và chức vụ](#3-phòng-ban-và-chức-vụ)
5. [Vai trò hệ thống và quyền](#4-vai-trò-hệ-thống-và-quyền)
6. [Dự án và thành viên dự án](#5-dự-án-và-thành-viên-dự-án)
7. [Công việc, Kanban và chi tiết Task](#6-công-việc-kanban-và-chi-tiết-task)
8. [Dashboard](#7-dashboard)
9. [Báo cáo](#8-báo-cáo)
10. [Lịch công việc](#9-lịch-công-việc)
11. [Tin nhắn và hội thoại](#10-tin-nhắn-và-hội-thoại)
12. [Thông báo và Web Push](#11-thông-báo-và-web-push)
13. [Hoạt động và nhật ký kiểm toán](#12-hoạt-động-và-nhật-ký-kiểm-toán)
14. [Tệp và tài liệu dự án](#13-tệp-và-tài-liệu-dự-án)
15. [Thùng rác](#14-thùng-rác)
16. [Trợ lý AI](#15-trợ-lý-ai)
17. [Seed và xử lý nền](#16-seed-và-xử-lý-nền)
17. [Đối chiếu controller, route và phần chưa xác minh](#17-đối-chiếu-controller-route-và-phần-chưa-xác-minh)
18. [Thuật ngữ và vấn đề phát hiện](#18-thuật-ngữ-và-vấn-đề-phát-hiện)

## Vai trò và quyền

Quyền nghiệp vụ được biểu diễn bằng mã như `TASK.VIEW` và `PROJECT.UPDATE`. API dùng authorization policies và các lệnh/truy vấn có thể kiểm tra thêm phạm vi dự án/phòng ban. Các vai trò trong bảng là vai trò hệ thống được seed hoặc nhóm vai trò được khai báo ở route; vai trò quản lý dự án/phòng ban có thể là quyền/phạm vi riêng, không mặc định là một role toàn cục.

| Nhóm chức năng | SUPER_ADMIN | ADMINS | EMPLOYEE | Quản lý dự án/phòng ban hoặc role tùy chỉnh |
|---|---|---|---|---|
| Đăng nhập và chức năng tài khoản công khai | Có thể đăng nhập như tài khoản khác; đăng ký phụ thuộc cấu hình | Tương tự | Tương tự | Tương tự |
| Tác vụ quản trị doanh nghiệp (nhân viên, phòng ban, dự án, task, báo cáo, audit...) | Seeder gán toàn bộ permission có trong danh mục | Seeder gán permission, ngoại trừ mã bắt đầu `ROLE.` và `PERMISSION.` | Chỉ có tập permission giới hạn được seed; xem ghi chú bên dưới | Theo permission và phạm vi dữ liệu thực tế |
| Quản lý role và permission hệ thống | Có permission theo seed | Không được seed các permission có tiền tố `ROLE.`/`PERMISSION.` | Không được seed các permission này | Theo permission được gán |
| Tác vụ thường dùng | Theo permission | Theo permission | Seed gồm xem project/task, tạo/sửa/di chuyển/gán task, bình luận, xem phòng ban/nhân viên và một số quyền chat | Theo quyền được gán; phạm vi project/department cần kiểm tra ở module tương ứng |
| Quản lý phiên toàn hệ thống | Có route/API quản trị | Có route/API quản trị | Không có route quản trị trong menu | Chưa xác minh nếu được cấp quyền khác |

**Căn cứ và giới hạn:** tập permission được seed nằm trong `EnterpriseTaskManagement.Infrastructure/Persistence/FreshDatabaseSeeder.cs`; danh mục mã quyền nằm trong `EnterpriseTaskManagement.Application/Common/PermissionConstants.cs`. Frontend kiểm tra role/permission để lọc menu và bảo vệ một số route, còn API có thể áp dụng quy tắc khác. Không suy ra rằng mọi database hiện có đã được seed giống hệt: seeder chỉ gán tập mặc định khi role chưa có permission.

## 1. Đăng nhập, tài khoản và phiên

### Mục đích

Cho phép đăng nhập, duy trì/thu hồi phiên trên thiết bị, đăng xuất, xác thực email và xử lý mật khẩu. Tự đăng ký công khai bị kiểm soát bởi `Security:AllowSelfRegistration`.

### Ai dùng được

- Đăng nhập, đăng ký, xác thực email, gửi lại email xác thực, quên/đặt lại mật khẩu: endpoint được đánh dấu `[AllowAnonymous]`.
- Đổi mật khẩu và đăng xuất khỏi mọi thiết bị: yêu cầu xác thực.
- Xem danh sách phiên và thu hồi mọi phiên: route quản trị yêu cầu các role `SUPER_ADMIN`, `ADMINS`, `ADMIN` hoặc `ADMINISTRATOR`; xem/thu hồi một phiên hoặc thu hồi phiên của một user yêu cầu đăng nhập, quyền chi tiết trong handler/pipeline **Chưa xác minh**.
- Đăng ký: API trả `403` với mã `Auth.SelfRegistrationDisabled` khi cấu hình tắt.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Đăng nhập | Khách chưa đăng nhập | Kiểm tra tài khoản/mật khẩu, tạo phiên, trả access token, role và permission | `/login` | `POST /auth/login` | `AuthController.cs`, `LoginCommandHandler.cs`, `src/api/authApi.ts` |
| Tự đăng ký | Khách; phụ thuộc cấu hình | Gửi thông tin đăng ký; khi tắt trả lỗi rõ ràng để liên hệ quản trị viên | `/register` | `POST /auth/register`, `GET /auth/public-config` | `AuthController.cs`, `src/api/authApi.ts`, màn hình Login/Register |
| Xác thực email | Khách có liên kết/mã xác thực | Xác minh email; có thể yêu cầu gửi lại email | Màn hình xác thực/đăng ký | `GET /auth/verify-email`, `POST /auth/resend-verification` | `AuthController.cs`, các handler `VerifyEmail`/`ResendVerification` |
| Quên/đặt lại mật khẩu | Khách | Yêu cầu quy trình khôi phục bằng email và đặt mật khẩu mới | Chưa xác minh route UI chính xác | `POST /auth/forgot-password`, `POST /auth/reset-password` | `AuthController.cs`, các handler tương ứng |
| Đổi mật khẩu | Tài khoản đăng nhập | Đổi mật khẩu hiện tại; cũng là luồng xử lý khi tài khoản phải đổi mật khẩu | `/change-password` hoặc cài đặt tài khoản | `POST /auth/change-password` | `AuthController.cs`, `profileService.ts` |
| Làm mới access token | Phiên có refresh cookie hợp lệ | Đổi refresh token lấy access token mới | Tự động, không có màn hình riêng | `POST /auth/refresh` | `AuthController.cs`, `authStorage.ts`, `axiosClient.ts` |
| Đăng xuất | Tài khoản/thiết bị hiện tại | Thu hồi phiên hiện tại và xóa cookie xác thực | Menu tài khoản | `POST /auth/logout` | `AuthController.cs`, `authStorage.ts` |
| Quản lý phiên | Nhóm role quản trị theo route | Tra cứu phiên, thu hồi phiên đơn lẻ/theo user/toàn hệ thống | `/sessions` | `GET /api/v1/auth/sessions`, `POST .../{sessionId}/revoke`, `POST .../{userId}/revoke-all`, `POST .../revoke-all` | `SessionManagementController.cs`, `sessionManagementService.ts` |

### Quy tắc nghiệp vụ và luồng

1. Frontend gửi thông tin đăng nhập; backend tra user, kiểm tra trạng thái/khả năng đăng nhập và mật khẩu. Nếu thông tin sai hoặc không tìm thấy user, handler trả lỗi xác thực chung; lần đăng nhập sai được ghi nhận và có thể áp dụng khóa tạm theo cấu hình.
2. Khi thành công, backend tạo `UserSession`, refresh token được lưu theo dạng hash trong domain, và trả access token cùng role/permission. Refresh token thô được gửi qua cookie HttpOnly; không nằm trong response body.
3. Khi gọi API, frontend gắn access token. Nếu nhận `401`, interceptor thử refresh một lần rồi gửi lại request; refresh thất bại sẽ xóa thông tin đăng nhập và chuyển về `/login`.
4. Refresh/logout kiểm tra Origin đáng tin cậy; refresh cookie có thuộc tính bảo vệ theo cấu hình môi trường. Backend kiểm tra session còn hoạt động khi xác thực JWT.
5. Đăng ký tự phục vụ bị chặn ở backend nếu cờ cấu hình false; frontend đọc public config để ẩn/hiện liên kết. Nếu tải cấu hình thất bại, frontend mặc định ẩn đăng ký.
6. Endpoint login/refresh/email áp dụng rate limit theo policy; ngưỡng cụ thể lấy từ cấu hình.

Sơ đồ đăng nhập:

```mermaid
flowchart TD
    A[Nhập tài khoản và mật khẩu] --> B[POST /auth/login]
    B -->|Thất bại| C[Hiển thị lỗi / ghi nhận đăng nhập thất bại]
    B -->|Thành công| D[Backend tạo UserSession và token]
    D --> E[Frontend lưu access token trong bộ nhớ]
    E --> F{Có yêu cầu đổi mật khẩu?}
    F -->|Có| G[Đi tới đổi mật khẩu]
    F -->|Không| H[Vào Dashboard]
    E --> I[API trả 401 sau này]
    I --> J[Refresh bằng cookie]
    J -->|Thành công| E
    J -->|Thất bại| K[Xóa phiên phía trình duyệt và về Login]
```

### Dữ liệu, liên kết và kiểm thử

- Dữ liệu chính: `User`, `PasswordCredential`, `UserSession`, `RefreshToken`, `LoginHistory`; vai trò/quyền của user được trả về khi đăng nhập.
- Liên kết: thư gửi email xác thực/khôi phục mật khẩu do handler/service email thực hiện; chi tiết nhà cung cấp và mẫu thư **Chưa xác minh** trong phần này.
- Test hiện có: `AuthPhase1LifecycleTests.cs`, `AuthSelfRegistrationTests.cs`.
- Điểm cần lưu ý: route frontend `/sessions` có guard role. API gắn kiểm tra role cho danh sách và thu hồi tất cả phiên; quy tắc trong handler đối với thu hồi phiên đơn lẻ và thu hồi mọi phiên của một user cần đối chiếu thêm, nên chưa kết luận vai trò chính xác cho các thao tác đó.

## 2. Người dùng, nhân viên và hồ sơ

### Mục đích và phạm vi

Module quản lý tài khoản đăng nhập, thông tin nhân sự và hồ sơ cá nhân. `UserPermissionsController` quản lý user và quyền/role của user; `EmployeeController` quản lý hồ sơ nhân viên, tạo mới và nhập hàng loạt. Hai khái niệm được dùng qua các API riêng; quan hệ chi tiết giữa một `User` và một `Employee` **Chưa xác minh** ở tài liệu này.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Danh sách/chi tiết nhân viên | Có `EMPLOYEE.VIEW`/`EMPLOYEE.VIEW_DETAIL` theo endpoint; phạm vi bản ghi tùy query/handler | Tìm, lọc, phân trang nhân viên | `/employees` | `GET /api/v1/employees`, `GET /api/v1/employees/paged` | `EmployeeController.cs`, `employeeService.ts` |
| Tạo và nhập nhân viên | Có `EMPLOYEE.CREATE` | Tạo nhân viên hoặc nhập tệp CSV/Excel; tải template CSV | `/employees` | `POST /api/v1/employees`, `POST /api/v1/employees/import`, `GET /api/v1/employees/import/template` | `EmployeeController.cs`, `employeeService.ts`, các command Create/BulkImport |
| Sửa/xóa nhân viên | Có `EMPLOYEE.UPDATE` / `EMPLOYEE.DELETE` | Cập nhật hoặc xóa nhân viên theo ID | `/employees` | `PUT/DELETE /api/v1/employees/{employeeId}` | `EmployeeController.cs`, `employeeService.ts` |
| Danh sách tài khoản chờ xử lý | Có `EMPLOYEE.CREATE` | Lấy danh sách pending accounts | `/employees` | `GET /api/v1/employees/pending-accounts` | `EmployeeController.cs`, `employeeService.ts` |
| Danh sách user và cập nhật quyền truy cập | Cần `USER.VIEW`/`USER.UPDATE` | Xem user, quyền/role; cập nhật trạng thái, role và permission theo payload | `/users` | `GET /users`, `GET /api/users/{userId}/permissions`, `GET /api/users/roles`, `PUT /api/users/{userId}/access` | `UserPermissionsController.cs`, `userService.ts` |
| Hồ sơ của tôi | Tài khoản đăng nhập | Xem/cập nhật profile, tải ảnh đại diện (giới hạn request 6 MiB) | `/settings` | `GET/PUT /api/v1/my-profile`, `POST /api/v1/my-profile/avatar` | `ProfileController.cs`, `profileService.ts` |

### Quy tắc và luồng

- Tất cả endpoint nhân viên yêu cầu đăng nhập; mỗi thao tác CRUD/import có policy riêng. Tệp import rỗng bị trả lỗi `File.Empty` với thông báo yêu cầu chọn CSV hoặc `.xlsx`.
- Tạo nhân viên và import là API riêng với đăng ký công khai; việc tự đăng ký bị khóa không làm thay đổi các endpoint nhân viên quản trị. Hệ thống có endpoint danh sách tài khoản pending, nhưng tiêu chí đưa tài khoản vào danh sách và bước kích hoạt được quyết định trong handler; **Chưa xác minh** tại đây.
- Tạo nhân viên đơn lẻ có thể tạo User mới với mật khẩu tạm, phát `EmployeeCreatedDomainEvent`, ghi integration event vào Outbox và gửi email qua `EmployeeCreatedIntegrationEventHandler`. Nếu email trùng với User chưa có hồ sơ nhân viên, lệnh có thể liên kết tài khoản đó; nhánh này không phát email tạo tài khoản.
- Luồng import tạo User/mật khẩu tạm và hồ sơ nhân viên theo từng dòng. Trong handler hiện tại không thấy phát `EmployeeCreatedDomainEvent`; cách gửi thông tin đăng nhập cho người được import **không được xác nhận trong luồng này**. Xem vấn đề ưu tiên cao ở cuối tài liệu.
- Hồ sơ cá nhân lấy user hiện tại qua application layer; frontend gửi avatar dạng multipart với tên trường `file`.
- Danh sách user có query phân trang, tìm kiếm, sort; cập nhật access nhận `Status`, `RoleIds` và `RolePermissions`.

### Dữ liệu, liên kết và kiểm thử

- `EmployeeProfile` lưu `UserId`, `DepartmentId`, `PositionId`; `DepartmentMember` cũng lưu `UserId`. Nhân viên và tài khoản đăng nhập là các đối tượng riêng có liên kết bằng `UserId`.
- Test liên quan: `AuthPhase1LifecycleTests.cs`, `AuthorizationAndMemberTests.cs`, `DepartmentManagerAndProfileSyncTests.cs`.
- `userService.ts` còn khai báo `GET api/v1/users` và `/api/v1/users/{id}/roles`, khác với các route ở `UserPermissionsController`; tìm kiếm frontend không thấy callsite dùng service này. Màn hình `/users` dùng hook riêng, được ghi nhận tại mục 17.

## 3. Phòng ban và chức vụ

### Mục đích

Quản lý danh mục phòng ban, thành viên phòng ban, vai trò thành viên và chức vụ. Nhân viên và position được dùng làm dữ liệu lọc/cập nhật trong màn hình nhân sự.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Xem danh sách/chi tiết phòng ban | `DEPARTMENT.VIEW` / `DEPARTMENT.VIEW_DETAIL` | Tìm, phân trang và xem thông tin phòng ban | `/departments` | `GET /department/get-all`, `GET /department/get_by_id/{departmentId}`; controller cũng có prefix `/api/v1/departments` | `DepartmentController.cs`, `departmentService.ts` |
| Tạo/sửa/xóa phòng ban | `DEPARTMENT.CREATE/UPDATE/DELETE` | Quản lý dữ liệu phòng ban | `/departments` | `POST /department/create`, `PUT /department/update/{departmentId}`, `DELETE /department/delete/{departmentId}` | `DepartmentController.cs`, `departmentService.ts` |
| Thành viên phòng ban | Các quyền `DEPARTMENT_MEMBER.*` | Xem, thêm, đổi vai trò hoặc xóa thành viên | `/departments` | `GET/POST /department/{departmentId}/members`, `PUT .../{userId}/role`, `DELETE .../{userId}` | `DepartmentController.cs`, `departmentService.ts` |
| Xem/quản lý chức vụ | `POSITION.VIEW/CREATE/UPDATE/DELETE` | Danh sách, tìm theo ID/code, kiểm tra code, tạo/sửa/xóa, kích hoạt/vô hiệu hóa position | `/positionuser` | `GET/POST /api/v1/positions`, `GET .../paged`, `GET .../{id}`, `GET .../by-code/{code}`, `GET .../code-exists`, `PUT/DELETE .../{id}`, `PATCH .../{id}/activate|deactivate` | `PositionController.cs`, `positionService.ts` |

### Ai dùng được và quy tắc

- Route `/departments` ở frontend chỉ cho nhóm role quản trị; API vẫn yêu cầu permission cụ thể, không dựa vào menu.
- Route `/positionuser` yêu cầu role quản trị và `POSITION.VIEW`; API dùng các permission `POSITION.*`.
- API có các quyền riêng `DEPARTMENT_MEMBER.*` cho thao tác thành viên. Các điều kiện dữ liệu cụ thể, giới hạn theo trưởng phòng và quy tắc xóa phòng ban **Chưa xác minh** ở handler.
- Seeder bảo đảm có position mã `MANAGER` và `STAFF` khi thiếu; tên hiển thị và mục đích được định nghĩa trong seeder.

### Dữ liệu, liên kết và kiểm thử

- Dữ liệu chính: `Department`, thành viên phòng ban, `Position`, `Employee` và `User`.
- Liên kết: Department/Position là bộ lọc và dữ liệu được gửi trong luồng nhân viên. Vai trò thành viên phòng ban độc lập với role hệ thống theo các endpoint và permission có tên riêng.
- Test liên quan: `DepartmentAndProjectManagerFlowTests.cs`, `DepartmentManagerAndProfileSyncTests.cs`, `AuthorizationAndMemberTests.cs`.
- `departmentService.ts` còn khai báo `assignManager`, `activateDepartment`, `deactivateDepartment`, nhưng tìm kiếm callsite không thấy UI gọi các hàm này; các route tương ứng cũng không có trong `DepartmentController`. Xem đây là service code chưa được nối vào UI, không kết luận có màn hình đang lỗi.

## 4. Vai trò hệ thống và quyền

### Mục đích và người dùng

Cho phép quản lý danh mục role/permission, gán permission cho role, và quản lý role/permission gắn với user. API yêu cầu đăng nhập và policy cho từng hành động; frontend chỉ hiển thị route nếu permission tương ứng tồn tại.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Quản lý role | `ROLE.VIEW/CREATE/UPDATE/DELETE` | Liệt kê, tạo, sửa, xóa role; xem/gán permissions | `/roles` | `GET/POST /api/v1/roles`, `PUT/DELETE /api/v1/roles/{id}`, `GET/PUT /api/v1/roles/{id}/permissions` | `RoleController.cs`, `roleService.ts` |
| Quản lý danh mục permission | `PERMISSION.VIEW/CREATE/UPDATE/DELETE` | Liệt kê, tạo, sửa, xóa permission | `/permissions` | `GET/POST /api/v1/permissions`, `PUT/DELETE /api/v1/permissions/{id}` | `PermissionController.cs`, `permissionService.ts` |
| Xem/cập nhật quyền user | `USER.VIEW` / `USER.UPDATE` | Xem permissions/roles và cập nhật role/access của user | `/users` | Các route `api/users` trong `UserPermissionsController.cs` | `UserPermissionsController.cs`, `userService.ts` |

### Quy tắc và trạng thái

- Seeder bảo đảm tồn tại các role hệ thống `SUPER_ADMIN`, `ADMINS`, `EMPLOYEE`.
- Seeder cấp toàn bộ permission đã có cho `SUPER_ADMIN`; cấp cho `ADMINS` mọi permission trừ những mã bắt đầu `ROLE.` và `PERMISSION.`; gán cho `EMPLOYEE` một danh sách giới hạn được khai báo rõ trong source.
- Khi role đã có permission, seeder không thay thế tập quyền của role đó bằng tập mặc định.
- Tạo/sửa/xóa role và permission đi qua API riêng, yêu cầu policy tương ứng; các quy tắc bảo vệ role hệ thống và kiểm tra ràng buộc xóa **Chưa xác minh** ở module này.

### Dữ liệu, liên kết và kiểm thử

- Dữ liệu chính: `Role`, `Permission`, liên kết role-permission, liên kết user-role.
- Liên kết: quyền trả về khi login được dùng để lọc menu và route ở frontend; API có permission policy tương ứng.
- Test liên quan: `AuthorizationAndMemberTests.cs`, `WorkflowPhase1PermissionTests.cs`.
- Trang `/permissions` hiện hiển thị danh mục ở chế độ tra cứu; không tìm thấy callsite UI dùng `permissionService.update()` hoặc hook form sửa permission. Hàm service update gửi body rỗng nhưng không thấy được nối vào màn hình hiện tại.

## 5. Dự án và thành viên dự án

### Mục đích và người dùng

Quản lý vòng đời dự án, người quản lý dự án, thành viên, bảng Kanban và các chỉ số tiến độ. Các API đọc yêu cầu đăng nhập; tạo/sửa/xóa/đổi trạng thái và quản lý thành viên có policy permission riêng. Application layer còn kiểm tra người thao tác có phải quản trị viên, quản lý dự án hoặc thành viên hợp lệ hay không.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Danh sách, chi tiết, tạo và sửa dự án | Xem: tài khoản đăng nhập, phạm vi do query/access service quyết định; tạo/sửa: `PROJECT.CREATE/UPDATE` và kiểm tra scope | Tạo dự án, tìm/lọc, cập nhật thông tin và xem chi tiết | `/projects`, `/projects/:projectId` | `GET/POST /api/v1/projects`, `GET/PUT /api/v1/projects/{projectId}` | `ProjectController.cs`, `projectService.ts`, `CreateProjectCommandHandler.cs` |
| Vòng đời dự án | `PROJECT.CLOSE` hoặc `PROJECT.UPDATE` theo action; handler yêu cầu Admin hoặc người quản lý hợp lệ | Start, hold, resume, return planning, complete, cancel, reopen/deactivate | Chi tiết dự án/cài đặt dự án | `PUT .../{id}/status`, `POST .../{id}/start|hold|resume|planning|complete|cancel`, `PUT/PATCH .../{id}/activate|deactivate` | `ProjectController.cs`, `ChangeProjectStatusCommandHandler.cs`, `Project.cs` |
| Tiến độ, thống kê, bảng Kanban | Tài khoản đăng nhập; phạm vi kiểm tra qua pipeline/query | Xem progress/statistics, boards, board và tasks | Tổng quan, Kanban, Công việc trong dự án | `GET .../{id}/progress|statistics|boards`, `GET .../{id}/boards/{boardId}`, `GET /api/v1/boards/{projectId}/{boardId}/tasks` | `ProjectController.cs`, `BoardController.cs`, `projectService.ts` |
| Thành viên và quản lý dự án | Xem thành viên cần đăng nhập; thêm/xóa dùng `PROJECT_MEMBER.ADD/REMOVE`; đổi PM được handler kiểm tra | Thêm/xóa thành viên, kiểm tra trước khi rời thành viên, chuyển task khi xóa thành viên, đổi PM | Tab Thành viên/Cài đặt | `GET/POST .../{id}/members`, `GET .../{id}/members/{userId}/removal-check`, `DELETE .../{id}/members/{userId}`, `POST .../{id}/change-manager` | `ProjectController.cs`, `projectService.ts` |
| Xóa/khôi phục dự án | Xóa: `PROJECT.DELETE`; khôi phục từ Thùng rác | Xóa mềm dự án trong điều kiện trạng thái; API khôi phục nằm trong recycle bin | `/projects`, `/recycle-bin` | `DELETE /api/v1/projects/{id}`, `POST /api/v1/recycle-bin/projects/{id}/restore` | `ProjectController.cs`, `DeleteProjectCommandHandler.cs`, `RecycleBinController.cs` |
| Đếm project | Đăng nhập | Lấy số lượng theo query | Có thể dùng trên màn hình tổng quan | `GET /api/v1/projects/count` | `ProjectController.cs`, `projectService.ts` |

### Quy tắc và vòng đời

- Dự án mới được tạo ở `Planning`. Dữ liệu bắt buộc gồm mã/tên, phòng ban và quản lý; ngày kết thúc không được trước ngày bắt đầu. Phòng ban phải tồn tại, chưa xóa và đang hoạt động.
- Người tạo không phải Admin bị giới hạn tạo dự án trong phòng ban mình đủ điều kiện quản lý. Người được chọn làm Project Manager phải đang hoạt động và đủ điều kiện trong đúng phòng ban theo `ProjectAccessService`.
- Khi tạo, hệ thống bảo đảm quản lý dự án là thành viên vai trò `ProjectManager`, bổ sung một số quản lý phòng ban bắt buộc nếu tìm thấy, tạo board mặc định cùng cột mặc định và gửi sự kiện thành viên.
- Trạng thái trong domain: `Planning`, `Active`, `OnHold`, `Completed`, `Cancelled`.
- Các chuyển trạng thái được domain cho phép:

```mermaid
stateDiagram-v2
    [*] --> Planning
    Planning --> Active: Start
    Active --> OnHold: Hold
    OnHold --> Active: Resume
    Active --> Planning: ReturnToPlanning
    OnHold --> Planning: ReturnToPlanning
    Active --> Completed: Complete
    Planning --> Cancelled: Cancel
    Active --> Cancelled: Cancel
    OnHold --> Cancelled: Cancel
    Completed --> Active: Reopen
    Cancelled --> Active: Reopen
```

- Chỉ `Active` mới chuyển sang `Completed`. Khi hoàn tất, handler đếm task chưa hoàn thành; nếu còn task thì từ chối, trừ khi request có `force=true`. Người gửi phải có permission `PROJECT.CLOSE` và application layer chấp nhận là Admin hoặc quản lý dự án hợp lệ. Phạm vi chính xác của “quản lý hợp lệ” được quyết định bởi `ProjectAccessService`.
- `Completed` và `Cancelled` bị `ProjectGuard` chặn tạo/sửa/di chuyển task, quản lý thành viên và sửa project kể cả với Admin cho tới khi Reopen.
- Xóa dự án là xóa mềm; handler chỉ cho phép khi đang `Planning` hoặc `Cancelled`, đồng thời kiểm tra người thao tác là Admin/manager.
- Không có dấu hiệu project tự hoàn tất khi các task Done; việc chuyển trạng thái là action riêng.

### Dữ liệu, liên kết và kiểm thử

- Dữ liệu chính: `Project` gắn `DepartmentId`, `ManagerId`, lịch, priority, status, members, status history và Kanban boards.
- Liên kết: dự án gắn với nhân viên/user, Task, Kanban, dashboard/báo cáo, thông báo, activity/audit và trợ lý AI.
- Test hiện có: `ProjectGovernanceAndPlanningTests.cs`, `ProjectGuardAndLifecycleTests.cs`, `DepartmentAndProjectManagerFlowTests.cs`, `ProjectMemberRemovalStandardizationTests.cs`.
- Điểm chưa hoàn chỉnh/chưa xác minh: query list/count/detail xác định phạm vi dữ liệu thông qua query và `ProjectAccessService`; cần đọc riêng từng query để mô tả chính xác dữ liệu mỗi vai trò nhìn thấy.

## 6. Công việc, Kanban và chi tiết Task

### Mục đích và người dùng

Quản lý công việc trong dự án qua board/cột Kanban, có người thực hiện, ngày, độ ưu tiên, Story Point/Estimate, task cha-con, checklist, bình luận, nhãn, tệp và theo dõi. API cơ bản yêu cầu đăng nhập; thao tác tạo/sửa/di chuyển/xóa/gán task dùng permission riêng, còn application layer kiểm tra thành viên/scope project.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Danh sách Task, task project và chi tiết | Tài khoản đăng nhập; query kiểm tra project access | Tìm/lọc task, xem board/project/task | `/tasks`, `/tasks/:taskId`, tab Task/Board dự án | `GET /api/v1/getalltasks`, `GET /api/v1/projects/{id}/tasks`, `GET /api/v1/projects/{id}/boards/{boardId}/tasks`, `GET /api/v1/tasks/{id}` | `TaskController.cs`, `KanbanController.cs`, `BoardController.cs`, `taskService.ts` |
| Tạo và sửa Task | Tạo `TASK.CREATE`; sửa `TASK.UPDATE`, thêm kiểm tra Project/member/field authorization | Tạo task trong project/board/cột; sửa tiêu đề, mô tả, priority, lịch | Form tạo/sửa task | `POST /api/v1/projects/{projectId}/tasks`, `PUT /api/v1/tasks/{taskId}` | `TaskController.cs`, `CreateTaskCommandHandler.cs`, `UpdateTaskCommandHandle.cs` |
| Di chuyển Task / đổi trạng thái | `TASK.MOVE`, thành viên/manager/admin theo handler | Kéo thả giữa các cột; cập nhật trạng thái và vị trí | Kanban board | `PUT /api/v1/tasks/{taskId}/move` | `TaskController.cs`, `MoveTaskCommandHandler.cs`, `TaskItemRepository.cs` |
| Phê duyệt/từ chối Review | Chỉ Admin hoặc quản lý dự án hợp lệ theo application handler | Approve từ Review sang Done; Reject trả về InProgress kèm lý do | Task detail/Kanban | `POST /api/v1/tasks/{id}/review/approve`, `POST /api/v1/tasks/{id}/review/reject` | `TaskController.cs`, `ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs` |
| Gán người thực hiện/xóa Task | `TASK.ASSIGN` / `TASK.DELETE` | Gán danh sách employee; xóa Task | Task form/chi tiết | `PUT /api/v1/tasks/{id}/assignees`, `DELETE /api/v1/tasks/{id}` | `TaskController.cs`, các command Assign/Delete |
| Nhập Task | `TASK.CREATE`, thành viên dự án | Import CSV/Excel; dùng board được chọn hoặc board đầu tiên; Task mới nhập vào Todo | Màn hình Task/Project | `POST /api/v1/projects/{id}/tasks/import?boardId=...`, `GET .../tasks/import/template` | `TaskController.cs`, `BulkImportTasksCommandHandler.cs`, `taskService.ts` |
| Checklist và checklist item | Tài khoản đăng nhập; phạm vi kiểm tra theo handler/pipeline | Tạo/sửa/xóa checklist và item; đánh dấu hoàn thành/mở lại, sắp xếp | Chi tiết Task | `/api/v1/tasks/{taskId}/checklists`, `/api/v1/checklists/{id}/items`, `/api/v1/checklist-items/{id}/complete|reopen|order` | `CheckListController.cs`, `CheckListItemController.cs`, `checklistService.ts` |
| Bình luận, nhãn, watchers, tệp và hoạt động Task | Yêu cầu đăng nhập; quyền/scope tùy endpoint | Thảo luận, gắn nhãn, theo dõi Task, tải/xem/xóa tệp, xem lịch sử hoạt động | Chi tiết Task | `.../tasks/{id}/comments`, `.../projects/{id}/labels`, `.../tasks/{id}/labels`, `.../tasks/{id}/watchers`, `.../tasks/{id}/attachments`, `.../tasks/{id}/activities` | Các controller trong `Controllers/TaskController`, service tương ứng |

### Trạng thái và quy tắc nghiệp vụ

Trạng thái Task trong domain là `Todo`, `InProgress`, `Review`, `Done`, được ánh xạ từ loại cột Kanban tương ứng.

```mermaid
stateDiagram-v2
    [*] --> Todo: Tạo mới / Import
    [*] --> InProgress: Tạo mới nếu dự án không ở Planning
    Todo --> InProgress
    InProgress --> Review
    Review --> Done: Admin hoặc PM duyệt
    Review --> InProgress: Admin hoặc PM Reject, kèm lý do
    Done --> InProgress: Admin hoặc PM mở lại
```

- Task mới không thể được tạo thẳng ở `Review` hoặc `Done`; chỉ `Todo`/`InProgress` được chấp nhận. Với project `Planning`, chỉ được tạo ở `Todo`.
- Handler tạo task xác thực project/board/cột, membership, người xem-only, lịch, task cha, WIP limit, Story Point và Estimate; task tạo trực tiếp ở `InProgress` không đi qua `MoveTaskCommandHandler` và không gọi kiểm tra trạng thái các task tiền nhiệm tại chính handler tạo.
- Khi di chuyển sang `Done`, phải đi từ `Review`; cổng áp dụng cả Admin. Người duyệt phải là Admin hoặc PM theo project access. Còn task con chưa Done hoặc task tiền nhiệm chưa Done thì bị chặn. Checklist chưa hoàn tất được ghi nhận nhưng không chặn Done.
- Di chuyển vào `InProgress`/`Review` cũng kiểm tra tiền nhiệm theo cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished` (mặc định true trong handler). WIP limit được kiểm tra khi đổi cột.
- Task đang ở `Review` không được nhân viên tự rút khỏi Review; thao tác Reject yêu cầu lý do tối thiểu 5 ký tự và đưa về `InProgress`.
- Mở lại task `Done` chỉ dành cho Admin/PM và chỉ chuyển về `InProgress`.
- Trong Planning, chỉ cho phép sắp xếp trong cột Todo; project OnHold/Completed/Cancelled có thể bị `ProjectGuard` chặn thao tác.
- Ngày bắt đầu không sau ngày hạn; ngày quá khứ bị từ chối khi tạo/import. Ngày Task phải phù hợp khoảng ngày dự án, trừ một số trường hợp dự án Active đã quá hạn thì có thể trả cảnh báo. Quan hệ task cha phải cùng project và không tạo vòng lặp.
- Import cần có board hợp lệ và cột `Todo`; nếu không có Todo API trả `BulkImport.TodoColumnRequired`, không tự chọn cột khác. Import đọc tối đa 7 trường mẫu, tạo task chưa gán người; có lỗi theo từng dòng cho tiêu đề trống/trùng và dữ liệu ngày.
- Khi tính tiến độ Task, Task `Done` được giữ ở 100%. Task cha có Task con đang hoạt động lấy tiến độ từ con: trung bình có trọng số theo `StoryPoint` dương nếu có, nếu không thì trung bình số học; checklist riêng của Task cha không được tính trong trường hợp này. Task lá lấy tỷ lệ checklist item hoàn tất; nếu không có item thì tiến độ được tính lại về 0. Khi đổi trạng thái/hoàn thành checklist, repository tính lại Task và các cấp cha.
- Tiến độ Project lấy các Task lá chưa archive/chưa xóa mềm. Nếu có Task lá có `StoryPoint > 0`, Project dùng trung bình có trọng số theo StoryPoint dương; nếu không thì dùng trung bình số học. Không có Task lá thì tiến độ là 0. Đây là API progress riêng, không đồng nghĩa project tự chuyển trạng thái.

### Dữ liệu, liên kết, thông báo và test

- `TaskItem` liên kết với `ProjectId`, `BoardId`, `ColumnId`, `ParentTaskId`, `ReporterId`; có `Assignees`, `TaskLabels`, checklist, `Progress`, `StoryPoint`, `EstimateHour`, `StartDate`, `DueDate`, `CompletedDate`.
- Board/cột xác định vị trí và trạng thái; task có thể là cha của task khác. Task phụ thuộc và checklist ảnh hưởng điều kiện/tiến độ theo các handler tương ứng.
- Di chuyển vào Review, phê duyệt Done, mở lại và cập nhật task có thể phát activity/audit và sự kiện thông báo. `ProjectRealtimeBroadcastBehavior` được đăng ký trong API pipeline để phát thay đổi project/Kanban/Task sau khi lưu.
- Test hiện có: `TaskCreationStatusTests.cs`, `MoveTaskAndApprovalGateTests.cs`, `ChecklistDoneLockAndReviewDoneTests.cs`, `TaskDependencyDoneSuccessorTests.cs`, `TaskProgressAndDashboardTests.cs`, `ScheduleWipAndBulkImportTests.cs`, `LabelAndAssignmentGovernanceTests.cs`.
- **Chưa xác minh/điểm thiếu UI/API:** Không tìm thấy controller HTTP cho lệnh quản lý dependency (có handler/test về dependency nhưng không thấy route trong danh sách controller). Vì vậy việc thêm dependency từ UI chưa xác minh.
- **Chưa xác minh:** Các thao tác checklist/comment/label/attachment/watcher có project-scope và quyền cụ thể nào cần đọc các handler riêng; bảng trên chỉ khẳng định route và nhóm chức năng.

## 7. Dashboard

### Dashboard

**Mục đích:** Tóm tắt tình hình dự án, nhân sự và công việc; biểu đồ xu hướng theo khoảng thời gian.

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Thẻ tổng quan và phân bố | Tài khoản đăng nhập; project scope được áp dụng qua `IProjectAccessService` | Tổng phòng ban active, nhân viên active, dự án, task, task Done, task Done gần đây, InProgress, quá hạn, đến hạn hôm nay và phân bố theo status/priority | `/dashboard` | `GET /api/v1/dashboard/summary` | `DashboardController.cs`, `DashboardRepository.cs`, `dashboardService.ts` |
| Xu hướng tuần/khoảng ngày | Tài khoản đăng nhập; project scope được áp dụng | Đếm task tạo mới và hoàn thành trong mỗi interval | `/dashboard` | `GET /api/v1/dashboard/weekly-trend` | `DashboardController.cs`, `DashboardRepository.cs`, `dashboardService.ts` |

**Quy tắc đếm được xác nhận trong repository:**

- Không truyền `fromDate`/`toDate`: các thẻ task chính đếm mọi Task chưa xóa/chưa archive thuộc project trong phạm vi; riêng `TasksCompletedLast28Days` tính Done theo `CompletedDate` trong 28 ngày gần nhất.
- Có truyền đủ cặp ngày: các metric dựa trên `tasksQuery` lọc `CreatedAt` trong khoảng ngày; `fromDate` và `toDate` phải cùng có hoặc cùng không, nếu chỉ truyền một ngày thì ném `ArgumentException`. Khoảng ngày kết thúc được tính trọn ngày. Thẻ Done 28 ngày vẫn được tính riêng.
- Weekly trend dùng CreatedAt để đếm tạo mới, CompletedDate để đếm hoàn thành; nếu Task Done thiếu CompletedDate thì code hiện đếm theo CreatedAt của interval. Weekly response hiện có tổng tạo, tổng hoàn thành và danh sách tuần; không có trường `TasksInProgress` hay `CompletionRate`.
- Task query loại Task bị xóa mềm và archived; các project được lấy qua `ApplyScope(_db.Projects)`. Việc loại project xóa mềm dựa trên query filter của entity Project, không có `IgnoreQueryFilters()` trong `DashboardRepository`.
- Khi nhận khoảng ngày cho weekly trend, nếu start lớn hơn end, repository đảo hai mốc; khoảng tối đa 14 ngày được chia từng ngày, dài hơn thì gom thành bucket 7 ngày. Không truyền ngày thì số tuần mặc định 4.

## 8. Báo cáo

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Tổng quan báo cáo | `REPORT.VIEW` | Tổng hợp overview với filter ngày, phòng ban, project, employee | `/reports` | `GET /api/v1/reports/overview` | `ReportsController.cs`, `reportService.ts` |
| Báo cáo project/employee/task/department | `REPORT.VIEW` | Các endpoint riêng cho tiến độ project, hiệu suất employee, task theo thời gian, hiệu suất phòng ban | `/reports` | `GET /projects`, `/employees`, `/tasks-over-time`, `/departments` dưới `/api/v1/reports` | `ReportsController.cs`, `ReportRepository.cs`, `reportService.ts` |
| Báo cáo tùy chỉnh | `REPORT.VIEW` | Tổng hợp theo `groupBy` cùng filter | `/reports` | `GET /api/v1/reports/custom` | `ReportsController.cs`, query `GetCustomReport` |
| Xuất báo cáo | `REPORT.EXPORT` (ngoài `REPORT.VIEW`) | Trả file theo format, mặc định `excel` | `/reports` | `GET /api/v1/reports/export` | `ReportsController.cs`, query `ExportReport` |

Report endpoints nhận `fromDate`, `toDate`, `departmentId`, `projectId`, `employeeId`; phạm vi dữ liệu chịu project access và filter của query/repository. Các công thức KPI/đánh giá chi tiết **Chưa xác minh** trong tài liệu này.

### Dữ liệu, liên kết và test

- Dashboard dựa trên Department, EmployeeProfile, Project và Task; report kết hợp thêm project membership/assignee theo từng truy vấn.
- Test hiện có: `TaskProgressAndDashboardTests.cs` kiểm tra task cũ ngoài khoảng 28 ngày, soft-deleted project và weekly output; `FollowUpDecisionsAndReportTests.cs` kiểm tra scope báo cáo, project Cancelled, task hoàn thành trễ và ToDate.
- Điểm UI cần đối chiếu: tên trường đầy đủ và formatter/biểu đồ frontend phụ thuộc component dashboard; schema backend đã được mô tả ở mức trường chính, chưa liệt kê toàn bộ DTO.

## 9. Lịch công việc

### Mục đích và chức năng

Lịch hiển thị công việc theo khoảng ngày và bộ lọc người/project/trạng thái/priority; có danh sách task chưa xếp lịch, summary, workload, AI summary và gửi nhắc việc.

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Task theo lịch / chưa xếp lịch | Tài khoản đăng nhập; scope/onlyMine theo query và access service | Lọc ngày, project, assignee, status, priority, task của tôi, task tạo bởi tôi hoặc chưa giao | `/calendar` | `GET /api/v1/calendar/tasks`, `GET /api/v1/calendar/unscheduled` | `CalendarController.cs`, `calendarService.ts` |
| Summary và workload | Tài khoản đăng nhập | Đếm task theo scope; thống kê workload theo khoảng ngày | `/calendar` | `GET /api/v1/calendar/summary`, `GET /api/v1/calendar/workload` | `CalendarController.cs`, `calendarService.ts` |
| Tóm tắt lịch bằng AI | Tài khoản đăng nhập | Sinh tóm tắt cho khoảng ngày/scope được chọn | `/calendar` | `GET /api/v1/calendar/ai-summary` | `CalendarController.cs`, query `GetCalendarAiSummary` |
| Nhắc task | Tài khoản đăng nhập; kiểm tra quyền trong command | Gửi nhắc realtime tới phạm vi project hoặc phạm vi được chọn, có thể kèm nội dung tùy chỉnh | `/calendar` | `POST /api/v1/calendar/tasks/{taskId}/remind` | `CalendarController.cs`, command `RemindCalendarTask` |

Các endpoint đều yêu cầu đăng nhập. Metadata như view mặc định, quyền tạo/drag-reschedule/lọc thành viên được trả về bởi query/UI; các giá trị và vai trò cụ thể cần xem query handler, nên **Chưa xác minh** đầy đủ ở đây. Test hiện có: `CalendarRoleAndOverlapTests.cs`.

## 10. Tin nhắn và hội thoại

### Mục đích và người dùng

Trao đổi trực tiếp/nhóm trong hệ thống; nhóm hội thoại có thể gắn project hoặc department. Màn hình `/messages` yêu cầu đăng nhập; backend chỉ cho thành viên active tham gia room realtime và các lệnh nghiệp vụ quyết định quyền quản trị nhóm.

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API / realtime | File chính |
|---|---|---|---|---|---|
| Danh sách và chi tiết hội thoại | Thành viên đã đăng nhập | Tìm, lọc scope active/archived/dissolved, xem thành viên và tin nhắn phân trang | `/messages` | `GET /api/v1/conversations`, `GET .../{id}`, `GET .../{id}/messages` | `ConversationController.cs`, `chatService.ts` |
| Tạo direct/group, quản lý thành viên | Người dùng đăng nhập; command kiểm tra quyền/scope | Tạo hội thoại direct/group, thêm/xóa thành viên, đổi member role, chuyển chủ sở hữu | `/messages` | `POST .../direct`, `POST .../group`, `POST/DELETE .../{id}/members`, `PUT .../members/{userId}/role`, `POST .../transfer-ownership` | `ConversationController.cs`, `chatService.ts` |
| Gửi/quản lý tin nhắn | Thành viên hội thoại theo handler | Gửi, sửa, xóa, reply, mention, đánh dấu đã đọc, reaction | `/messages` | `POST .../{id}/messages`, `PUT/DELETE .../messages/{messageId}`, `POST .../{id}/read`, `/api/v1/messages/{messageId}/reactions` | `ConversationController.cs`, `MessageController.cs`, `chatService.ts` |
| Lưu trữ/ẩn và tùy chỉnh hội thoại | Thành viên/owner theo command | Archive/unarchive group; ẩn/bỏ ẩn khỏi danh sách cá nhân; đặt preference | `/messages` | `POST .../{id}/archive|unarchive|unhide`, `DELETE .../{id}`, `PUT .../{id}/preferences` | `ConversationController.cs`, `chatService.ts` |
| Tệp đính kèm và tải xuống | Thành viên theo command; file upload giới hạn 21 MiB | Upload file vào conversation và tải qua API có xác thực | `/messages` | `POST .../{id}/attachments`, `GET /api/v1/attachments/{id}/download` | `ConversationController.cs`, `chatService.ts` |
| Realtime và presence | Người dùng đã xác thực; membership/access được kiểm tra khi join | Presence, typing, chat message/read, join/leave conversation và project room | `/messages`, Project/Kanban | SignalR `/hubs/chat` | `ChatHub.cs`, `chatService.ts` |

### Quy tắc, dữ liệu và kiểm thử

- Mọi HTTP conversation/message endpoint và `ChatHub` đều yêu cầu xác thực. `JoinConversation` kiểm tra thành viên active; `JoinProject` kiểm tra `ProjectAction.View`.
- Các mã permission chat gồm `CHAT.VIEW`, `CHAT.CREATE_GROUP`, `CHAT.CREATE_DEPARTMENT_GROUP`, `CHAT.ADD_CROSS_DEPARTMENT_MEMBERS`, `CHAT.MANAGE_CONVERSATIONS`. Quyền áp dụng chính xác cho từng command được kiểm tra trong handlers; chưa liệt kê đủ mapping từng action.
- Mô hình dữ liệu chính: `Conversation`, thành viên hội thoại, `Message`, attachment, mention và reaction. Có hỗ trợ Direct, Group, Project, Department; các role member gồm Owner, Administrator, Member.
- Bộ chọn người nhận/tìm nhân viên dùng `GET /api/v1/employees/search` qua `EmployeeSearchController`; không thấy trang nhân viên riêng cho endpoint này.
- Tin nhắn mention có thể phát thông báo `CHAT_MENTIONED`; ChatHub cập nhật presence và gửi realtime.
- Test: `NotificationAuditRemediationTests.cs` kiểm tra gửi chat mention và recipient; chưa tìm thấy test class riêng bao phủ toàn bộ vòng đời hội thoại.
- Điểm chưa xác minh: quy tắc xóa tin nhắn/sửa tin nhắn, quyền owner/admin và chuyển đổi trạng thái hội thoại được giữ trong command handler; chưa tổng hợp hết các điều kiện cụ thể.

## 11. Thông báo và Web Push

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Danh sách/thông báo chưa đọc | Tài khoản hiện tại | Xem phân trang theo kind, đếm chưa đọc, đánh dấu một hoặc tất cả đã đọc | `/notifications`, header | `GET /api/notifications`, `GET .../unread-count`, `POST .../{id}/read`, `POST .../read-all` | `NotificationsController.cs`, `notificationService.ts` |
| Thông báo toàn hệ thống | Admin | Xem danh sách system notification; non-admin nhận 403 | `/notifications` hoặc khu vực Admin | `GET /api/notifications/system` | `NotificationsController.cs`, `notificationService.ts` |
| Cài đặt thông báo | Tài khoản hiện tại | Bật/tắt nhắc task, thông báo project, mention và tùy chọn push | `/settings` | `GET/PUT /api/notifications/settings` | `NotificationsController.cs`, `webPushService.ts` |
| Web Push | Tài khoản hiện tại; phụ thuộc `WebPush:Enabled` và cấu hình VAPID | Đăng ký/hủy thiết bị, xem trạng thái, gửi push thử nghiệm | `/settings` | `/api/push/{public-key,status,subscribe,unsubscribe}` và `/api/notifications/push/{public-key,subscribe,test}` | `PushController.cs`, `NotificationsController.cs`, `webPushService.ts` |

### Quy tắc, dữ liệu và job liên quan

- Khi Web Push bị tắt, các API push trả `404` với mã `WebPush.Disabled`; cài đặt nhắc task/project/mention vẫn có thể được đọc/cập nhật.
- Push chỉ được bật hiệu lực khi tài khoản có active subscription; frontend cần quyền Notification của trình duyệt và service worker `sw.js`.
- Notification policy tôn trọng cài đặt cho một số nhóm, nhưng một số mã quan trọng như task assigned/approved/rejected/imported luôn được giữ in-app theo `NotificationsAndWebPushTests`.
- `DeadlineNotificationService` định kỳ tìm project/task sắp đến hạn và quá hạn, gửi thông báo tới recipients liên quan; loại trừ Task Done/archived/deleted và project Completed/Cancelled theo query.
- Dữ liệu chính: `Notification`, `NotificationSetting`, push subscription; thông báo được phát từ các sự kiện Task/Project/Chat và worker lịch hạn.
- Test: `NotificationsAndWebPushTests.cs`, `NotificationAuditRemediationTests.cs`, `PostgreSqlUniqueConstraintTests.cs`, `WorkflowPhase3NotificationTests.cs`.
- Có hai nhóm route Web Push (`/api/push` và một số route trùng chức năng dưới `/api/notifications/push`). Frontend service hiện dùng `/api/push` cho subscribe/status và `/api/notifications` cho settings/test.

## 12. Hoạt động và nhật ký kiểm toán

### Chức năng

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Hoạt động nghiệp vụ | Tài khoản đăng nhập; kết quả bị giới hạn theo quyền/phạm vi | Tìm/lọc activity, thống kê, bộ lọc, đếm activity mới kể từ `since` | `/activities` | `GET /api/v1/activity-logs`, `/stats`, `/filters`, `/unread-count` | `ActivityLogsController.cs`, `activityLogQueryService.ts` |
| Activity của Task | Tài khoản có quyền xem Task | Xem các thay đổi của một Task | Chi tiết Task | `GET /api/v1/tasks/{taskId}/activities` | `TaskActivityController.cs`, `activityService.ts` |
| Audit log | Có `AUDIT_LOG.VIEW` | Tìm/lọc theo module/action/entity/user/ngày, xem thống kê/filter/detail | `/audit` | `GET /api/v1/audit-logs`, `/stats`, `/filters`, `/{id}` | `AuditLogController.cs`, `auditLogService.ts` |

### Quy tắc, dữ liệu và test

- Activity unread count dùng mốc `since`, thuộc phạm vi người dùng và không tính hoạt động do chính người dùng tạo (được nêu tại controller và kiểm tra trong test).
- Test PostgreSQL `ActivityLogScopingAndBadgeTests.cs` kiểm tra Admin thấy toàn bộ, nhân viên chỉ thấy scope liên quan, PM thấy project mình quản lý, và unread count bỏ activity của chính user.
- Audit log yêu cầu permission riêng ở cấp controller; activity log yêu cầu đăng nhập, phần scope được xử lý trong query/repository.
- Dữ liệu chính: `ActivityLog` và `AuditLog`; thay đổi project/task, thao tác review, import, thành viên và các event liên quan có thể ghi dấu.
- Không có chức năng sửa/xóa log trong các controller hiện được tìm thấy; đây là các API truy vấn.

## 13. Tệp và tài liệu dự án

### Mục đích và chức năng

Màn hình `/files` liệt kê tệp đã tải lên từ Task, hỗ trợ tìm/lọc, phân trang, xem/tải và xóa. Tab Project Files tổng hợp các tệp đính kèm Task thuộc project, tải lên qua `TaskAttachmentController` sau khi chọn Task trong project; không có loại file/project attachment độc lập được xác nhận ở component này.

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Danh sách tệp | Tài khoản đăng nhập; backend query quyết định scope | Lọc keyword/project/task/content type, sort và phân trang | `/files` | `GET /api/v1/attachments` | `TaskAttachmentController.cs`, `attachmentService.ts`, `views/files/Files.tsx` |
| Tải lên/xem nội dung Task attachment | Thành viên/được phép trong project theo handlers | Upload tệp tối đa 25 MiB, lấy metadata hoặc content | Chi tiết Task/Project | `POST/GET /api/v1/tasks/{taskId}/attachments`, `GET .../{attachmentId}/content` | `TaskAttachmentController.cs`, `attachmentService.ts` |
| Xóa tệp | Frontend hiển thị thao tác cho Admin hoặc người tải lên; backend authorization/ownership theo handler | Xóa attachment | `/files`, Task detail | `DELETE /api/v1/attachments/{id}` | `TaskAttachmentController.cs`, `attachmentService.ts` |

Backend chỉ hiển thị nội tuyến PDF và một số định dạng ảnh an toàn; loại khác bị ép tải xuống. Test `UxAuditBatch1FixesTests.cs` kiểm tra membership project và quyền sở hữu khi thao tác attachment.

## 14. Thùng rác

### Mục đích và chức năng

Quản lý các Project/Task đã xóa mềm; hỗ trợ danh sách tổng quan/phân trang, khôi phục và xóa vĩnh viễn.

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| Xem danh sách | Route frontend yêu cầu có ít nhất một trong `PROJECT.RESTORE`, `PROJECT.DELETE`, `TASK.DELETE`; API yêu cầu đăng nhập | Xem tổng hợp hoặc danh sách theo tab/search/page | `/recycle-bin` | `GET /api/v1/recycle-bin`, `GET .../paged` | `RecycleBinController.cs`, `recycleBinService.ts` |
| Khôi phục Project/Task | Kiểm tra admin/manager và điều kiện trong command | Đưa dữ liệu đã xóa mềm trở lại hệ thống | `/recycle-bin` | `POST .../projects/{id}/restore`, `POST .../tasks/{id}/restore` | `RecycleBinController.cs`, restore handlers |
| Xóa vĩnh viễn | Admin theo handler | Xóa vĩnh viễn Project hoặc Task khỏi hệ thống | `/recycle-bin` | `DELETE .../projects/{id}`, `DELETE .../tasks/{id}` | `RecycleBinController.cs`, hard-delete handlers |

### Quy tắc và liên kết

- Không thể khôi phục Task nếu Project cha vẫn nằm trong thùng rác; cần khôi phục Project trước.
- Hard delete Project yêu cầu Admin, tìm đối tượng đã xóa mềm và ghi audit trước khi kết thúc; audit mô tả xóa Project và task liên quan.
- Route guard frontend cho phép vào trang khi có một trong ba permission nêu trên; quyền chi tiết của từng thao tác được kiểm tra ở command handler, không chỉ ở UI.
- Dữ liệu chính là soft-deleted `Project`/`TaskItem`, thời điểm/xóa bởi và audit trail.
- Test: `DepartmentAndProjectManagerFlowTests.cs`, `ProjectMemberRemovalStandardizationTests.cs`, `UxAuditBatch1FixesTests.cs`; chưa tìm thấy test class riêng chỉ dành cho hard delete toàn bộ tình huống.

## 15. Trợ lý AI

### Mục đích, ai dùng và chức năng

Các API AI yêu cầu đăng nhập và được giới hạn request theo policy `ai-user`. `AIChatPage` được nhúng vào `DefaultLayout`, nên chatbot xuất hiện trong layout của ứng dụng đã đăng nhập; ngoài ra có các thao tác AI gắn với Task/Project/Calendar.

| Chức năng | Người được làm | Làm gì | Màn hình | API | File chính |
|---|---|---|---|---|---|
| AI Chat hội thoại | User hiện tại, scope dữ liệu được backend trả qua API | Tạo/xem/xóa hội thoại, gửi câu hỏi, xem câu trả lời và nguồn | AI Chat trong app | `GET /api/v1/ai-chat/scope`, `/conversations`, `GET/POST .../{id}/messages`, `DELETE .../{id}` | `AIChatController.cs`, `api/Aichatapi.ts`, `Aichatpage.tsx` |
| Phân rã Task | User có quyền truy cập Task theo command | Tạo checklist đề xuất; có tùy chọn `AutoApply` | Task detail/modal | `POST /api/v1/ai/tasks/{taskId}/breakdown` | `AIAssistantController.cs`, `aiAssistantService.ts` |
| Tóm tắt Task | User có quyền truy cập Task | Tóm tắt thảo luận/bình luận | Task detail | `POST /api/v1/ai/tasks/{taskId}/summarize` | `AIAssistantController.cs`, `aiAssistantService.ts` |
| Dự báo rủi ro Project | User có quyền truy cập Project | Tạo mức rủi ro, chẩn đoán và khuyến nghị | Project detail | `GET /api/v1/ai/projects/{projectId}/risk-forecast` | `AIAssistantController.cs`, `aiAssistantService.ts` |
| Draft Task / Calendar AI summary | User có quyền theo command/query | Trích xuất thông tin tạo task từ prompt; tổng hợp task trong lịch | Form tạo nhanh, `/calendar` | `POST /api/v1/ai/projects/{id}/draft-task`, `GET /api/v1/calendar/ai-summary` | `AIAssistantController.cs`, `CalendarController.cs`, frontend AI services |

### Quy tắc, dữ liệu và test

- AI Chat có endpoint trả scope hiện tại; tool/service AI có các truy vấn lấy task của user, task quá hạn, task theo trạng thái, tiến độ project, workload, project tasks và tìm kiếm knowledge. Công thức phân quyền theo từng scope **Chưa xác minh** đầy đủ trong tài liệu này.
- Source đăng ký Gemini chat/embedding service, vector repository, AI data scope resolver và knowledge indexer; không ghi giá trị API key.
- `KnowledgeSyncWorker` lập index cho Task chưa xóa/chưa archive và Project chưa có chunk tri thức; chu kỳ và batch được ghi tại mục worker.
- AI Chat frontend xử lý `429` thành thông báo chờ; `axiosClient` cũng hiển thị toast cho 429.
- Test: AI breakdown có trường hợp trong `ChecklistDoneLockAndReviewDoneTests.cs`; Calendar AI summary có test trong `CalendarRoleAndOverlapTests.cs`. Chưa tìm thấy test class riêng bao phủ toàn bộ AI Chat hội thoại.

## 16. Seed và xử lý nền

### Dữ liệu khởi tạo

`FreshDatabaseSeeder`:

1. Tạo các permission còn thiếu dựa trên hằng số trong `PermissionConstants`.
2. Bảo đảm các role hệ thống `SUPER_ADMIN`, `ADMINS`, `EMPLOYEE`.
3. Gán tập quyền mặc định cho role chỉ khi role chưa có permission; cấp MANAGER/STAFF position nếu còn thiếu.
4. Chỉ khi database không có User nào mới tạo tài khoản SUPER_ADMIN bootstrap từ cấu hình seed. Không ghi giá trị mặc định/credential vào tài liệu này.

### Worker đã được đăng ký

| Worker | Vai trò | Chu kỳ/điều kiện | Đăng ký |
|---|---|---|---|
| `OutboxProcessorService` | Claim batch outbox, deserialize integration event, publish qua MediatR; đánh dấu processed/failed, retry và dead-letter theo options | Poll theo `OutboxOptions`; có timeout 30 giây mỗi message | Đăng ký trong `Program.cs` |
| `DeadlineNotificationService` | Tìm Project/Task sắp đến hạn/quá hạn và gửi notification tới recipients | Tắt hoàn toàn nếu `DeadlineNotificationOptions.Enabled` false; poll theo options | Đăng ký trong `Program.cs` |
| `KnowledgeSyncWorker` | Đồng bộ/index vector knowledge cho Task và Project | Chờ 10 giây khi khởi động, sau đó chạy vòng lặp mỗi 30 giây; xử lý tối đa 10 Task pending từ batch 50 và tối đa 5 Project mới mỗi vòng | Đăng ký trong `AIServiceExtensions.AddAIServices()` |

`OutboxWorker` và `OutboxDispatcher` cũng tồn tại trong source nhưng không tìm thấy đăng ký `AddHostedService` cho hai lớp này; luồng được đăng ký trong API là `OutboxProcessorService`. Chưa xác minh các lớp cũ có được gọi bằng cơ chế khác hay không.

### Luồng liên module và test

- Command nghiệp vụ ghi outbox/activity/audit; worker outbox phát integration events; event handlers gửi notification/realtime theo loại sự kiện.
- Deadline worker dùng project/task, user recipients, notification, activity và audit.
- Knowledge worker đọc Project/Task và gọi `IKnowledgeIndexer`; AI chat/assistant dùng kho/vector/query tools.
- Test nền/notification hiện có: `NotificationsAndWebPushTests.cs`, `WorkflowPhase3NotificationTests.cs`, `NotificationAuditRemediationTests.cs`, `PostgreSqlUniqueConstraintTests.cs`; chưa thấy test class riêng cho `KnowledgeSyncWorker`.

## 17. Đối chiếu controller, route và phần chưa xác minh

### Đối chiếu controller backend

Đã rà danh sách file controller, route attribute/action và nhóm chức năng trong các module 1–16. Có **33 controller cụ thể có route/action** được tìm thấy; `ApiController.cs` là lớp cơ sở, không tính là endpoint controller. Không có controller nghiệp vụ nào bị bỏ khỏi tài liệu; các controller được ghép theo nhóm dưới đây:

| Controller | Module đã mô tả |
|---|---|
| `AuthController`, `SessionManagementController` | 1. Đăng nhập, tài khoản và phiên |
| `EmployeeController`, `ProfileController`, `UserPermissionsController` | 2. Người dùng, nhân viên và hồ sơ |
| `DepartmentController`, `PositionController` | 3. Phòng ban và chức vụ |
| `RoleController`, `PermissionController` | 4. Vai trò hệ thống và quyền |
| `ProjectController`, `BoardController`, `KanbanController` | 5. Dự án; 6. Công việc/Kanban |
| `TaskController`, `CheckListController`, `CheckListItemController`, `CommentController`, `LabelController`, `TaskActivityController`, `TaskAttachmentController`, `TaskWatchersController` | 6. Công việc, Kanban và chi tiết Task |
| `DashboardController` | 7. Dashboard |
| `ReportsController` | 8. Báo cáo |
| `CalendarController` | 9. Lịch công việc |
| `ConversationController`, `EmployeeSearchController`, `MessageController` | 10. Tin nhắn và hội thoại |
| `NotificationsController`, `PushController` | 11. Thông báo và Web Push |
| `ActivityLogsController`, `AuditLogController` | 12. Hoạt động và nhật ký kiểm toán |
| `RecycleBinController` | 14. Thùng rác |
| `AIChatController`, `AIAssistantController` | 15. Trợ lý AI |

`ApiController.cs` cung cấp lớp nền/chuẩn hóa response. `ChatHub` là SignalR Hub, không phải MVC controller; endpoint `/hubs/chat` đã nêu ở module chat. Health check được ánh xạ ngoài controller trong `Program.cs`.

### Đối chiếu route frontend

Các route màn hình có nội dung nghiệp vụ đều được ghép với module tương ứng ở trên. Kiểm kê gồm **27 khai báo có thuộc tính `path` trong `src/routes.ts`** (route cấp ứng dụng và các tab/route con của Project), cùng các route công khai/tiện ích:

| Nhóm route | Route đã kiểm tra | Module |
|---|---|---|
| Công khai/tài khoản | `/login`, `/register`, `/forgot-password`, `/reset-password`, `/verify-email`, `/auth/verify-email`, `/change-password` | 1 |
| Trang lỗi/điều hướng | `/`, `/403`, `/404`, `/500`, `/*`; `/profile` và `/setting` chuyển tới `/settings` | Hạ tầng giao diện; `/settings` ở module 2/11 |
| Dashboard và nghiệp vụ | `/dashboard`, `/departments`, `/employees`, `/projects`, `/tasks`, `/tasks/:taskId`, `/calendar`, `/reports` | 2–9 |
| Project detail | `/projects/:projectId` và các tab overview, `kanban`, `tasks`, `members`, `files`, `settings` | 5, 6, 13 |
| Hệ thống/trao đổi | `/files`, `/activities`, `/audit`, `/notifications`, `/messages`, `/settings`, `/recycle-bin`, `/sessions`, `/positionuser`, `/roles`, `/permissions`, `/users` | 1–4, 10–14 |
| Chatbot | AI Chat được nhúng vào `DefaultLayout`, không phải route độc lập | 15 |

`src/_nav.tsx` có mục điều hướng tới các trang chính; route `/register` luôn được khai báo trong React Router nhưng UI đọc public config để ẩn/hiện liên kết, còn backend mới là nơi chặn đăng ký. Không ghi nhận route nghiệp vụ nào trong `routes.ts`/menu mà thiếu module trong tài liệu.

### Mục chưa khớp hoặc chưa thể xác minh

| Mục | Kết quả đối chiếu |
|---|---|
| Quản lý User trên UI | `useUser.ts` gọi `GET /users`, `POST /users`, `DELETE /users/{id}`; không tìm thấy các action tương ứng trong 33 controller. `UserPermissionsController` có `GET /users` dạng absolute route và các endpoint `/api/users/{id}/permissions`, `/api/users/{id}/access`, nhưng không có `POST /users` hoặc `DELETE /users/{id}`. Chưa xác minh có reverse proxy/endpoint ngoài API controller xử lý các đường dẫn thiếu này. |
| `userService.ts` | Có các URL `api/v1/users` và `/api/v1/users/{id}/roles`, khác với các route ở `UserPermissionsController`; không tìm thấy callsite sử dụng service này trong frontend. Không kết luận chúng đang được gọi khi thao tác trang `/users`. |
| Task dependency | Có command handler và test cho dependency nhưng không tìm thấy route/controller HTTP tương ứng; chức năng thêm dependency từ UI chưa xác minh. |
| Department service methods | Có các method `assignManager`/`activate`/`deactivate` nhưng không có action tương ứng trong `DepartmentController`, cũng không thấy callsite UI; coi là code service chưa nối, không tính là route bị thiếu trên màn hình hiện tại. |
| Permission sửa | UI hiển thị ở chế độ tra cứu; service có method update body rỗng nhưng không thấy callsite UI. |
| Frontend tests | Không tìm thấy file `*.test.*`/`*.spec.*` trong lượt rà soát frontend; các test nghiệp vụ được tìm thấy nằm trong `EnterpriseTaskManagement.Tests`. |

### Phạm vi đọc và số lượng

- Tài liệu có **16 module** nghiệp vụ/vận hành (mục 1–16) và **69 dòng chức năng** trong 15 bảng “Chức năng”; số này không tính từng endpoint con, route điều hướng, worker hoặc từng test.
- Đã tìm thấy **26 file test backend** có tên kết thúc bằng `Tests.cs`; không tìm thấy file test frontend `*.test.*`/`*.spec.*` trong lượt rà soát.
- Đã kiểm kê controller, route frontend, menu, các worker được đăng ký, seed và các nguồn chính của từng module. Không thực hiện phân tích từng dòng của mọi component/service hoặc mọi query trong toàn repository; các quy tắc không được đối chiếu trực tiếp được ghi **Chưa xác minh**.
- Cụm **“Chưa xác minh”** xuất hiện 19 lần; một số lần mô tả giới hạn bằng chứng/phạm vi đọc, không đồng nghĩa tất cả là lỗi.

## 18. Thuật ngữ và vấn đề phát hiện

### Thuật ngữ

| Thuật ngữ | Ý nghĩa trong hệ thống |
|---|---|
| `User` | Tài khoản đăng nhập, có trạng thái, thông tin xác thực, session, role và permission. |
| `EmployeeProfile` | Hồ sơ nhân viên gắn với User qua `UserId`, có mã nhân viên, phòng ban và chức vụ. |
| `Project` | Đơn vị quản lý mục tiêu/công việc, có manager, thành viên, trạng thái và board. |
| `Task` / `TaskItem` | Công việc thuộc project và board; có thể có cha/con, người thực hiện, checklist, nhãn và tệp. |
| Kanban Board/Column | Bảng và cột tổ chức Task; các loại cột chuẩn ánh xạ sang `Todo`, `InProgress`, `Review`, `Done`. |
| `Progress` | Phần trăm tiến độ Task/Project được tính từ checklist hoặc Task con/Task lá theo repository; không đồng nhất với status. |
| Soft delete | Đánh dấu bản ghi đã xóa (`IsDeleted`) thay vì xóa vật lý ngay; query filter có thể ẩn bản ghi khỏi truy vấn mặc định. |
| Outbox | Hàng đợi sự kiện tích hợp được lưu để worker xử lý sau khi transaction nghiệp vụ ghi dữ liệu. |
| Permission | Mã quyền chi tiết được API dùng để cho phép/chặn thao tác; khác với role là nhóm quyền. |

### Vấn đề phát hiện, xếp theo mức độ

1. **Cao — Import nhân viên dùng nhầm ID khi tạo thành viên phòng ban.** `BulkImportEmployeesCommandHandler` truyền `employee.Id` vào `DepartmentMember.Create`, trong khi tham số và thuộc tính đích là `UserId`; luồng tạo nhân viên đơn lẻ truyền `user.Id`. Hai entity có ID riêng. Điều này có thể tạo liên kết sai hoặc làm lưu import lỗi nếu database áp dụng khóa ngoại tương ứng. Chưa chạy trên database; không kết luận kết quả runtime.
2. **Cao — Luồng import nhân viên không phát sự kiện cấp tài khoản qua email.** Handler import sinh mật khẩu tạm và lưu hash, nhưng không gọi `RaiseEmployeeCreated`; event handler gửi email chỉ được kích hoạt từ integration event tương ứng. Nhân viên mới qua import vì vậy không có luồng gửi credential được xác nhận trong code đang đọc.
3. **Cao — Một số thao tác trang quản lý User gọi route không thấy ở backend.** Frontend `useUser.ts` gọi `POST /users` và `DELETE /users/{id}`, trong khi controller được tìm thấy không khai báo hai action này. `GET /users` có khai báo absolute route nhưng base URL/path cần xác minh để chắc chắn khớp request. Có khả năng tạo/xóa user trên màn hình không hoạt động nếu không có xử lý ngoài các controller đã rà.
4. **Trung bình — Task dependency chưa thấy API HTTP.** Có handler/test nhưng không có controller action tương ứng; chưa xác minh có giao diện/cơ chế khác gọi handler.
5. **Thấp — Một số service frontend còn phương thức không được nối.** `departmentService` có các route quản lý manager/activation không tồn tại trong `DepartmentController`, và không có callsite UI tìm thấy. `permissionService.update()` gửi body rỗng nhưng trang permission đang ở chế độ tra cứu và không gọi method đó. Đây là các điểm cần dọn/đối chiếu khi phát triển tiếp, chưa khẳng định lỗi chức năng đang dùng.

### Những gì chưa đọc/không xác minh

- Chưa phân tích đầy đủ từng query/handler để lập bản đồ dữ liệu nhìn thấy cho mọi tổ hợp role, permission, project membership và department membership.
- Chưa chạy UI, API hoặc test; tài liệu này chỉ dựa vào source tĩnh. Hành vi phụ thuộc cấu hình triển khai, dữ liệu hiện có, dịch vụ email/AI/Web Push và các lớp ngoài repository **Chưa xác minh**.
- Không truy cập database và không đối chiếu migration/schema đã áp dụng trên môi trường chạy.
- Không kiểm kê đầy đủ từng file React/component hoặc mọi service call; các module/route/controller chính và các điểm nghi vấn nêu trên đã được tìm kiếm đối chiếu.

