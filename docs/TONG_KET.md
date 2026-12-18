# Tổng kết kiểm tra phân quyền (Giai đoạn 1–3)

> **Phạm vi kiểm tra:** Kiểm tra tĩnh trên `git log` / `git diff` (Backend commit `0ae3704` + working tree; Frontend commit `62f04b79` + working tree) và kết quả chạy `dotnet build`, `dotnet test`, `npx tsc --noEmit`, `npm run build`. Không sửa code, không truy vấn/ghi database.

## 1. Kết quả build & test

| Thành phần | Lệnh | Kết quả | Ghi chú |
|---|---|---|---|
| Backend Build | `dotnet build EnterpriseTaskManagement.sln -c Release --no-restore` | **PASS** (0 Error, 12 Warning) | Sẵn sàng biên dịch |
| Backend Unit/InMemory Tests | `dotnet test ... --filter "FullyQualifiedName!~LivePostgres&FullyQualifiedName!~PostgreSql"` | **210 Pass / 0 Fail / 6 Skip** (Tổng 216) | 6 test WebPush (`NotificationsAndWebPushTests`) đang `[Fact(Skip=...)]` |
| Backend LivePostgres Tests | `--list-tests` (`LivePostgres` / `PostgreSql`) | **16 test chưa chạy** | Không chạy theo quy tắc không ghi DB (`ActivityLogScopingAndBadgeTests`, `LiveChecklistAndGroupCVerificationTests`, `PostgreSqlConcurrencyAndSecurityTests`, `PostgreSqlUniqueConstraintTests`, `NotificationAuditRemediationTests`) |
| Frontend Build | `npx tsc --noEmit; npm run build` (`d:\FeManagement`) | **PASS** (exit code 0) | Vite build thành công, không có test runner E2E FE |

## 2. Bảng kiểm tra 8 mục

| # | Nội dung kiểm tra | Kết luận | Bằng chứng (`file:dòng`) & Tên test |
|---|---|---|---|
| 1 | Chỉ `SUPER_ADMIN` đụng được `SUPER_ADMIN`; không khóa/gỡ người cuối cùng; đổi role/status/email thu hồi phiên; email mới đổi qua xác minh | **ĐẠT** *(unit test)* | `UpdateUserAccessCommandHandler.cs`, `DeleteEmployeeCommandHandler.cs:78-92`, `UpdateEmployeeHandle.cs:80-83,147-158`. Tests: `CriticalAuthorizationRegressionTests` (`UpdateUserAccess_RejectsRoleEscalationWithoutRoleAssignmentAuthority`, `UpdateUserAccess_BlocksNonSuperAdminFromModifyingSuperAdmin_AndProtectsLastSuperAdmin`, `UpdateUserAccess_RevokesAllActiveSessions_WhenStatusOrRoleOrVerifiedEmailChanges`, `UpdateUserAccess_RejectsUnverifiedReplacementEmail`, `EmployeeDeleteAndUpdate_ProtectSuperAdminAccountFromNonSuperAdmin`). *(Chưa có test HTTP E2E với DB thật cho luồng xác minh email mới.)* |
| 2 | `Head`, `Deputy`, `Member` đúng bảng `prompt_phong_ban.md`; thao tác sang phòng khác bị từ chối | **CHƯA XÁC MINH** *(bảng)* / **ĐẠT** *(chặn chéo phòng)* | `docs/prompt_phong_ban.md:1-17` hiện chỉ có 17 dòng hướng dẫn sửa 4 lỗi nghiêm trọng, **không có bảng Head/Deputy/Member** để đối chiếu từng ô. Việc chặn chéo phòng có bằng chứng: `DepartmentAccessService.cs:23-85`; tests: `DepartmentAndProjectManagerFlowTests`, `AuthSelfRegistrationTests.PendingAccounts_ScopedToRequestedDepartmentHead_AndBlocksOtherDepartmentHead`, `CriticalAuthorizationRegressionTests.GetAllEmployees_RejectsRequestedDepartmentOutsideCallerScope`. |
| 3 | `DeputyHead` không xóa/lưu trữ dự án, không đổi vai trò thành viên | **ĐẠT** | `IDepartmentAccessService.cs:24-28`, `DepartmentAccessService.cs:56-86`, `UpdateDepartmentMemberRoleCommandHandler.cs:45-47`, `IProjectAccessService.cs:61-65`, `ProjectAccessService.cs:543-570`, `DeleteProjectCommandHandler.cs:59-69`, `ChangeProjectStatusCommandHandler.cs:70-80`, `PermissionChecker.cs:98-188,257-357`. Tests: `Phase1AuthorizationRemediationTests.DeputyHead_CannotChangeDepartmentMemberRole`, `DeputyHead_CannotDeleteOrArchiveProject_EvenIfAssignedAsProjectManager`. |
| 4 | Gán `Head` không tự đổi `Position`; không còn suy quyền từ `Position` | **CHƯA ĐẠT** | Source vẫn còn suy quyền và đồng bộ từ `Position`: `PermissionChecker.cs:164-179,268-312`, `ProjectAccessService.cs:432-441`, `UpdateDepartmentMemberRoleCommandHandler.cs:43-142`, `DepartmentManagerSyncHelper.cs:282-338` (được ghi nhận tại `docs/AUDIT_PHAN_QUYEN.md:121,124`). Không có test chứng minh đã bỏ. |
| 5 | Tìm người chat toàn công ty & chỉ trả `UserId`, `FullName`, `AvatarUrl`; danh sách hồ sơ nhân viên lọc theo phạm vi | **ĐẠT** | `SearchEmployeesQueryHandler.cs:36-49`, `ChatRepository.cs:413-447`, `EmployeeSearchItem.cs:3`, `GetAllEmployeesQueryHandler.cs`. Tests: `CriticalAuthorizationRegressionTests.EmployeeSearch_AllowsCompanyWideChatDirectorySearch_AndReturnsMinimalFields`, `EmployeeSearchResult_ContainsOnlyChatDirectoryFields`, `GetAllEmployees_RejectsRequestedDepartmentOutsideCallerScope`. |
| 6 | `activity-logs` (`stats`, `filters`, `unread-count`) không lộ dự án ngoài quyền | **ĐẠT** *(InMemory)* | `ActivityLogsController.cs:15`, `ActivityLogRepository.cs:291-427`. Test pass: `Phase1AuthorizationRemediationTests.ActivityLog_GetPaged_Stats_Filters_AndUnreadCount_DoNotLeakExternalProjects`. *(Test Postgres thật `ActivityLogScopingAndBadgeTests.ActivityLog_LivePostgres_OnlyAdminSeesAll_NonAdminSeesOwnScope_AndUnreadCountExcludesSelf` chưa chạy).* |
| 7 | Frontend: `ADMIN_ROLES` gồm `SUPER_ADMIN`, `ORG_ADMIN`; bỏ tên role cũ | **ĐẠT** *(static + build)* | `routes.ts:40`, `_nav.tsx:68,111`, `taskAssigneePermissions.ts:3`, `authStorage.ts:287-343`, `rbacMetadata.ts:25-45`, `projectPriority.ts:112-115`, `UserTableHeader.tsx:29`. Build `tsc` & `vite build` pass. *(Chưa chạy E2E UI).* |
| 8 | Giai đoạn 2 (script dọn dữ liệu) & Giai đoạn 3 (duyệt đăng ký) | **CHƯA ĐẠT** *(GĐ2)* / **ĐẠT** *(GĐ3)* | **GĐ2:** Chưa có script dọn dữ liệu mới (chỉ có migration cũ `20261108135059_CleanupSystemRolesAndPermissions`). **GĐ3:** Duyệt đăng ký theo phòng ban đã có trong `AuthSelfRegistrationTests.DepartmentHead_CanOnboardPendingAccountIntoOwnDepartment_AndDuplicateSubmitReturnsConflict` & `PendingAccounts_ScopedToRequestedDepartmentHead_AndBlocksOtherDepartmentHead`. |

## 3. File đã sửa trong đợt làm việc hiện tại (chưa commit)
- **Backend (`d:\EnterpriseTaskManagement`):**
  - `EnterpriseTaskManagement.API/Controllers/ActivityLogsController.cs`
  - `EnterpriseTaskManagement.Application/Abstractions/Authorization/IDepartmentAccessService.cs`
  - `EnterpriseTaskManagement.Application/Abstractions/Authorization/IProjectAccessService.cs`
  - `EnterpriseTaskManagement.Application/Features/Chat/Queries/SearchEmployees/SearchEmployeesQueryHandler.cs`
  - `EnterpriseTaskManagement.Application/Handle/Department/command/UpdateMemberRole/UpdateDepartmentMemberRoleCommandHandler.cs`
  - `EnterpriseTaskManagement.Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs`
  - `EnterpriseTaskManagement.Application/Handle/Project/Command/DeleteProject/DeleteProjectCommandHandler.cs`
  - `EnterpriseTaskManagement.Infrastructure/Security/DepartmentAccessService.cs`
  - `EnterpriseTaskManagement.Infrastructure/Security/PermissionChecker.cs`
  - `EnterpriseTaskManagement.Infrastructure/Security/ProjectAccessService.cs`
  - `EnterpriseTaskManagement.Tests/CriticalAuthorizationRegressionTests.cs`
  - `EnterpriseTaskManagement.Tests/Phase1AuthorizationRemediationTests.cs` *(mới)*
  - `docs/TONG_KET_PHAN_QUYEN_HE_THONG.md` *(mới)*, `docs/TONG_KET.md` *(mới)*
- **Frontend (`d:\FeManagement`):**
  - `src/routes.ts`, `src/_nav.tsx`, `src/utils/taskAssigneePermissions.ts`, `src/services/authStorage.ts`, `src/constants/rbacMetadata.ts`, `src/utils/projectPriority.ts`, `src/views/UserDetailPage/components/UserTableHeader.tsx`, `src/services/activityLogQueryService.ts`.

## 4. Việc còn lại (xếp theo mức độ ưu tiên)
1. **[Cao]** Quyết định và xử lý Mục 4: bỏ đồng bộ `Position` khi gán `Head` và bỏ suy quyền project từ `Position` trong `PermissionChecker.cs` / `ProjectAccessService.cs`, kèm unit test xác minh (nếu đúng là yêu cầu bắt buộc trước khi merge).
2. **[Cao]** Tạo script dọn dữ liệu cho Giai đoạn 2 (nếu cần chạy trên DB hiện hữu để xóa role cũ `ADMINS`/`ADMIN`/`ADMINISTRATOR` hoặc chuẩn hóa dữ liệu).
3. **[Trung bình]** Chạy 16 test `LivePostgres`/`PostgreSql` trên PostgreSQL test cục bộ (bao gồm `ActivityLogScopingAndBadgeTests` và `PostgreSqlConcurrencyAndSecurityTests`).
4. **[Trung bình]** Bổ sung bảng phân quyền `Head / Deputy / Member` vào `docs/prompt_phong_ban.md` nếu muốn đối chiếu từng ô ở bước rà soát sau.
5. **[Thấp]** Dọn các file rác untracked ở root repo (`*.csv`, `config_pj.md`, `RoleDepartmentCompanySetup.md`) trước khi commit/merge.

## 5. 5 bước tự thử tay trên giao diện & kết quả đúng
1. **Đăng nhập `EMPLOYEE` vào `/dashboard`:** Trang tải bình thường, không bị redirect sang `/403`; widget hoạt động chỉ hiện log thuộc dự án của mình.
2. **Đăng nhập `ORG_ADMIN` vào Quản lý người dùng -> sửa/khóa/gán quyền tài khoản `SUPER_ADMIN`:** Hệ thống từ chối (`403 Forbidden`); mục phân quyền Role hiển thị tiếng Việt đầy đủ (kể cả `"Đăng xuất tất cả phiên toàn hệ thống"`).
3. **Đăng nhập `DeputyHead` (Phó phòng):** Không đổi được vai trò thành viên phòng ban; trong dự án mình tham gia/quản lý, không xóa hoặc lưu trữ (`Archive`) được dự án.
4. **Mở Tin nhắn -> tìm người để chat (bằng `EMPLOYEE` phòng A):** Tìm thấy đồng nghiệp phòng B, nhưng vào danh sách **Nhân viên** chỉ thấy hồ sơ thuộc phạm vi phòng mình.
5. **Mở `ORG_ADMIN` -> menu Hệ thống -> Quản lý phiên (`/sessions`) và Chức vụ (`/positionuser`):** Truy cập bình thường với role `ORG_ADMIN`; tài khoản `EMPLOYEE` không thấy các menu này và vào trực tiếp URL sẽ bị chặn `/403`.

## 6. Kết luận: Đã đủ để merge vào `main` chưa?
**Chưa nên merge ngay nếu Mục 4 (bỏ suy quyền/đồng bộ `Position`) và Giai đoạn 2 (script dọn dữ liệu) là bắt buộc cho PR này.** Ngoài ra, các thay đổi hiện tại ở Backend và Frontend đang nằm trong working tree chưa commit, và 16 test `LivePostgres`/`PostgreSql` chưa được chạy trên PostgreSQL thật. Nếu tách Mục 4 và Giai đoạn 2 sang nhánh/PR riêng và chỉ cần Giai đoạn 1 + sửa lỗi Deputy/Chat/ActivityLogs/FE `ADMIN_ROLES`, thì sau khi chạy pass `LivePostgres` tests và dọn file untracked là có thể commit và merge.
