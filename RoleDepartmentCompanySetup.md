# Kết quả chuẩn hóa role, phòng ban và nhân sự demo

Ngày: 2026-12-16  
Database: PostgreSQL local `beepm`  
Phạm vi: tạo role vận hành, gán quyền, tạo tài khoản/hồ sơ demo cho 25 chức vụ và gán membership phòng ban.

> Đây là dữ liệu kiểm thử local. File này không chứa password, password hash hay dữ liệu đăng nhập nhạy cảm.

## Mô hình quyền

```mermaid
flowchart TD
    U[User account] -->|global baseline| E[EMPLOYEE]
    U -->|department membership| M[Member / DeputyHead / Head]
    M -->|scoped to department| D[Department data]
    M -->|scoped by department/project access checks| P[Project data]
    A[Organization administrator] -->|global organization access| OA[ORG_ADMIN]
    S[Break-glass administrator] -->|system and permission administration| SA[SUPER_ADMIN]
    E -->|project-specific membership required| P
```

### Global roles đang hoạt động

| Role | User được gán | Permission sau seeder | Phạm vi |
|---|---:|---:|---|
| `SUPER_ADMIN` | 1 | 85 | Toàn hệ thống, gồm quản lý role/permission; chỉ dùng cho quản trị khẩn cấp. |
| `ORG_ADMIN` | 1 | 72 | Quản trị doanh nghiệp trên toàn tổ chức; không có `ROLE.*`, `PERMISSION.*` hoặc `USER.IMPERSONATE`. |
| `EMPLOYEE` | 37 | 22 | Quyền nhân viên cơ bản; thao tác task/project vẫn phải qua kiểm tra quyền truy cập theo resource. |

Tài khoản đang mang `ADMINS` được chuyển sang `ORG_ADMIN`; role `ADMINS` cũ được soft-delete. Role test rỗng `CUSTOM_CHUYEN_VIEN_KIEM_TRA` cũng được soft-delete. Không còn các role này trong danh sách active.

Backend chỉ nhận diện role admin tường minh `SUPER_ADMIN` và `ORG_ADMIN`; các mã chung `ADMIN`, `ADMINISTRATOR`, `SYSTEM` không còn tự động được xem là admin. `ORG_ADMIN` là quản trị toàn tổ chức, không phải role dành cho trưởng phòng.

### Permission nền của `EMPLOYEE`

```text
AUTH.CHANGE_PASSWORD
AUTH.REVOKE_SESSION
AUTH.VIEW_ACTIVE_SESSION
CHAT.CREATE_GROUP
CHAT.VIEW
DEPARTMENT.VIEW
DEPARTMENT.VIEW_DETAIL
DEPARTMENT_MEMBER.VIEW
EMPLOYEE.VIEW
EMPLOYEE.VIEW_DETAIL
PROJECT.VIEW
PROJECT.VIEW_DETAIL
PROJECT.VIEW_STATISTIC
PROJECT_MEMBER.VIEW
TASK.ASSIGN
TASK.COMMENT
TASK.CREATE
TASK.MOVE
TASK.UPDATE
TASK.VIEW
USER.CHANGE_AVATAR
USER.VIEW_DETAIL
```

### Role trong phòng ban

Các giá trị lưu trong `DepartmentMembers.Role`: `1=Head`, `2=DeputyHead`, `3=Member`. Đây là quyền theo membership phòng ban, không phải global role.

- `Head`/`DeputyHead` nhận contextual permissions cho quản lý nhân sự và membership phòng ban; quyền truy cập dữ liệu vẫn được kiểm tra theo department.
- `Member` nhận quyền nền `EMPLOYEE`; project access phụ thuộc project membership/manager.
- Không gán project role vì chưa tạo dự án.

## Phòng ban, chức vụ và tài khoản demo

Toàn bộ tài khoản bên dưới được gán global role `EMPLOYEE`. Username là định danh đăng nhập; email dùng domain `example.invalid` để không trùng/nhận nhầm email của người thật.

| Phòng ban | Chức vụ | Username | Email demo | Department role |
|---|---|---|---|---|
| EXEC | CEO | `demo_ceo` | `demo.ceo@example.invalid` | Head |
| EXEC | COO | `demo_coo` | `demo.coo@example.invalid` | DeputyHead |
| HR | DEPARTMENT_MANAGER | `demo_department_manager` | `demo.department.manager@example.invalid` | Head |
| HR | DEPUTY_MANAGER | `demo_deputy_manager` | `demo.deputy.manager@example.invalid` | DeputyHead |
| HR | HR_SPECIALIST | `demo_hr_specialist` | `demo.hr.specialist@example.invalid` | Member |
| FINANCE | CFO | `demo_cfo` | `demo.cfo@example.invalid` | Head |
| FINANCE | ACCOUNTANT | `demo_accountant` | `demo.accountant@example.invalid` | Member |
| SALES | SALES_EXECUTIVE | `demo_sales_executive` | `demo.sales.executive@example.invalid` | Head |
| MARKETING | MARKETING_SPECIALIST | `demo_marketing_specialist` | `demo.marketing.specialist@example.invalid` | Head |
| BA | BUSINESS_ANALYST | `demo_business_analyst` | `demo.business.analyst@example.invalid` | Head |
| PMO | PMO_MANAGER | `demo_pmo_manager` | `demo.pmo.manager@example.invalid` | Head |
| PMO | PROJECT_MANAGER | `demo_project_manager` | `demo.project.manager@example.invalid` | Member |
| PMO | SCRUM_MASTER | `demo_scrum_master` | `demo.scrum.master@example.invalid` | Member |
| ENGINEERING | CTO | `demo_cto` | `demo.cto@example.invalid` | Head |
| ENGINEERING | ENGINEERING_MANAGER | `demo_engineering_manager` | `demo.engineering.manager@example.invalid` | DeputyHead |
| ENGINEERING | TECH_LEAD | `demo_tech_lead` | `demo.tech.lead@example.invalid` | Member |
| ENGINEERING | SENIOR_DEVELOPER | `demo_senior_developer` | `demo.senior.developer@example.invalid` | Member |
| ENGINEERING | MIDDLE_DEVELOPER | `demo_middle_developer` | `demo.middle.developer@example.invalid` | Member |
| ENGINEERING | JUNIOR_DEVELOPER | `demo_junior_developer` | `demo.junior.developer@example.invalid` | Member |
| ENGINEERING | INTERN | `demo_intern` | `demo.intern@example.invalid` | Member |
| QA | QA_MANAGER | `demo_qa_manager` | `demo.qa.manager@example.invalid` | Head |
| QA | QA_ENGINEER | `demo_qa_engineer` | `demo.qa.engineer@example.invalid` | Member |
| DEVOPS | DEVOPS_ENGINEER | `demo_devops_engineer` | `demo.devops.engineer@example.invalid` | Head |
| CUSTOMER_SUCCESS | CUSTOMER_SUCCESS_SPECIALIST | `demo_customer_success` | `demo.customer.success@example.invalid` | Head |
| CUSTOMER_SUCCESS | CUSTOMER_SUPPORT | `demo_customer_support` | `demo.customer.support@example.invalid` | Member |

Mỗi tài khoản demo có trạng thái `Active`, đã đánh dấu email verified cục bộ, có `PasswordMustChange=true` và một PBKDF2-SHA256 hash riêng với salt riêng. Password khởi tạo là giá trị tạm do người vận hành cung cấp; không lặp lại trong file này. Đăng nhập bằng username; sau đăng nhập cần đổi password.

`example.invalid` không nhận email nên không dùng được cho xác minh/reset password qua email. Không tạo địa chỉ Gmail giả vì có thể trùng hộp thư thật.

## Kết quả DB

| Phòng ban | Hồ sơ active | Head | Chức vụ đã có nhân viên |
|---|---:|---:|---:|
| EXEC | 2 | 1 | 2 |
| HR | 3 | 1 | 3 |
| FINANCE | 2 | 1 | 2 |
| SALES | 1 | 1 | 1 |
| MARKETING | 1 | 1 | 1 |
| BA | 1 | 1 | 1 |
| PMO | 3 | 1 | 3 |
| ENGINEERING | 7 | 1 | 7 |
| QA | 2 | 1 | 2 |
| DEVOPS | 1 | 1 | 1 |
| CUSTOMER_SUCCESS | 2 | 1 | 2 |
| **Tổng** | **25** | **11** | **25/25** |

- 11/11 phòng chuẩn có Head trong `DepartmentMembers` và `Departments.ManagerUserId`.
- 25/25 chức vụ chuẩn có ít nhất một hồ sơ nhân viên.
- 25/25 tài khoản demo active, verified cục bộ, có role nền `EMPLOYEE`; 25 password hash đã được kiểm tra và đều khác nhau do salt riêng.
- Role active hiện còn: `SUPER_ADMIN`, `ORG_ADMIN`, `EMPLOYEE`.
- Có 85 permission active; `SSS.SSS` đã soft-delete. Bổ sung `AUTH.REVOKE_ALL_SESSIONS` cho thao tác thu hồi phiên toàn hệ thống; quyền này thuộc `ORG_ADMIN`/`SUPER_ADMIN`, không thuộc baseline `EMPLOYEE`. Metadata của `AUTH.CHANGE_PASSWORD`, `AUTH.RESET_PASSWORD`, `AUTH.REVOKE_SESSION`, `AUTH.SET_INITIAL_PASSWORD`, `TASK.CREATE` đã được chuẩn hóa; không còn trùng cặp Module/Action.
- Các số permission ở trên là cấu hình sau khi seeder chạy; lượt cập nhật code này không kết nối hoặc ghi vào PostgreSQL.
- 5 phòng ban legacy/test và các tài khoản cũ chưa được chuyển/xóa; giữ nguyên để tránh làm mất tham chiếu.

## Code và kiểm thử

- Cập nhật system role registry, seeder, `CurrentUser.IsAdmin`, `TaskAssignmentGuard` và lọc tài khoản quản trị để hỗ trợ `ORG_ADMIN`.
- Thêm test cho admin role codes; 10 test liên quan role/phòng ban pass.
- Full suite: 207 passed, 7 skipped, 5 PostgreSQL integration tests không chạy được do thiếu `ETM_TEST_POSTGRES_CONNECTION_STRING`; không cấu hình biến này trỏ vào DB nghiệp vụ.
- Ghi DB bằng transaction PostgreSQL trực tiếp theo yêu cầu; không gọi API. Các bản ghi có `CreatedBy` là `SUPER_ADMIN`, nhưng thao tác SQL trực tiếp không sinh application audit events.
