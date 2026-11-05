Quy tắc chung (gửi kèm mọi giai đoạn)
Bạn là Senior .NET Engineer. Đang cải thiện module "Projects" của hệ thống EPM.
Công nghệ: C# / ASP.NET Core, Clean Architecture (Domain, Application, Infrastructure, API),
CQRS + MediatR, FluentValidation, EF Core, Result pattern (Result, Result<T>, HandleResult trong ApiController).
Không dùng AutoMapper.

QUY TẮC
- Chỉ làm đúng giai đoạn tôi giao. Xong thì báo cáo rồi DỪNG, chờ tôi đồng ý.
- Sửa tối thiểu, giữ phong cách và cách đặt tên hiện có. Ưu tiên TÁI SỬ DỤNG thứ đã có:
  PermissionConstants, PermissionChecker, AuthorizePermission attribute, AuthorizationBehavior,
  Result pattern, ValidationBehavior. Không tạo cơ chế song song.
- Chiều phụ thuộc: Domain không phụ thuộc gì; Application chỉ dùng interface;
  Infrastructure cài đặt; Controller chỉ gọi MediatR, không chứa nghiệp vụ.
- Mọi kiểm tra quyền và trạng thái ở BACKEND (Application/Domain).
- Migration: chỉ TẠO file, KHÔNG chạy update-database; cho tôi xem nội dung trước.
- Không xóa dữ liệu. Có nhiều cách hoặc chưa rõ thì hỏi tôi.
- Cuối giai đoạn chạy dotnet build và dotnet test, dán output thật.
Giai đoạn 0: Bắt buộc xác thực (làm và deploy trước)
GIAI ĐOẠN 0: BẮT BUỘC ĐĂNG NHẬP

Hiện controller không có [Authorize] và AddAuthorization() không có fallback policy,
nên có thể gọi API khi chưa đăng nhập.

1. Cấu hình FallbackPolicy yêu cầu user đã xác thực cho toàn bộ API trong Program.cs.
2. Chỉ [AllowAnonymous] cho các endpoint thật sự công khai (login, refresh token, health check...).
   Liệt kê cho tôi danh sách endpoint được AllowAnonymous và lý do trước khi sửa.
3. Rà soát toàn bộ Controller (không chỉ Project) xem có endpoint nào bị lộ tương tự.
4. Đảm bảo middleware thứ tự đúng: UseAuthentication trước UseAuthorization.
5. Thay Console.WriteLine trong AuthorizationBehavior bằng ILogger.
6. Test: gọi endpoint khi không có token -> 401.

Báo cáo theo mẫu bên dưới.
Giai đoạn 1: Phân quyền theo phạm vi dữ liệu
GIAI ĐOẠN 1: PHÂN QUYỀN THEO PHẠM VI DỮ LIỆU

Phạm vi nhìn thấy dự án:
- Admin: tất cả. Trưởng phòng: dự án thuộc phòng ban của mình.
- Quản lý dự án (ManagerId): dự án mình quản lý. Thành viên: dự án mình thuộc.

1. Mở rộng ICurrentUser (hiện chỉ có UserId, SessionId, SessionToken): thêm Roles, DepartmentId,
   EmployeeId, IsAdmin. Lấy từ claims hoặc từ DB qua PermissionChecker. Hỏi tôi nếu claims chưa có
   DepartmentId/EmployeeId (lưu ý ProjectMembers dùng EmployeeId, không phải UserId).
2. Application: tạo IProjectAccessService:
   - IQueryable<Project> ApplyScope(IQueryable<Project> query)   // cho danh sách
   - Task<bool> CanAccessAsync(Guid projectId, ProjectAction action, CancellationToken ct)
   Infrastructure cài đặt bằng EF Core.
3. Áp dụng cho MỌI handler liên quan project, theo bảng báo cáo: danh sách, chi tiết, progress,
   statistics, boards, board detail, members (get/add/remove), count, tasks, board tasks,
   task CRUD/move/assign, labels, comments, attachments, dashboard.
   Cách làm để không sót: tạo interface marker IProjectScopedRequest { Guid ProjectId } và một
   MediatR ProjectAccessBehavior kiểm tra tự động; với request theo TaskId/CommentId thì
   resolve ra ProjectId rồi kiểm tra.
4. Ngoài phạm vi: trả NotFound (404) qua Result pattern, KHÔNG trả 403, để không lộ dự án tồn tại.
5. Gắn [AuthorizePermission] (dùng PROJECT.VIEW, PROJECT.CREATE, PROJECT.UPDATE, PROJECT.CLOSE, v.v.
   đã có) cho mọi Project Command/Query. Nếu thiếu permission nào (vd manage-members, change-status)
   thì thêm vào PermissionConstants và liệt kê để tôi seed vào DB.
6. Activity logs và Audit logs: Admin/Auditor xem toàn bộ; người khác chỉ xem log thuộc dự án
   trong phạm vi của họ. Dashboard chỉ tính trên dự án trong phạm vi.
7. Chuẩn hóa lỗi: map Result.Failure NotFound/Forbidden/Conflict/Validation sang ProblemDetails
   trong ApiController (giữ Result pattern, chỉ đổi cách trả response). Hỏi tôi nếu frontend
   đang phụ thuộc format response hiện tại.
8. Viết test (tạo test project nếu chưa có): user ngoài dự án gọi detail/kanban/tasks/members/statistics
   bằng ProjectId lạ -> 404; mỗi vai trò chỉ thấy đúng phạm vi ở danh sách.
Giai đoạn 2: Trạng thái dự án và chặn ghi
GIAI ĐOẠN 2: TRẠNG THÁI DỰ ÁN VÀ CHẶN GHI

1. Domain: sửa các method hiện có trong Project.cs (Start, PutOnHold, Resume, Complete, Cancel)
   thành state machine chặt, chuyển sai ném DomainException (hoặc trả Result.Failure theo
   cách code hiện tại). Luồng hợp lệ:
   Planning -> Active -> Completed; Active <-> OnHold;
   Planning/Active/OnHold -> Cancelled; Completed/Cancelled chỉ Reopen bởi Admin.
   Lỗi hiện có cần sửa: Complete() đang cho hoàn tất cả project đã Cancelled.
   Đảm bảo setter của Status là private; hiện còn chỗ nào set trực tiếp thì liệt kê.
2. Thêm StatusReason, StatusChangedBy, StatusChangedAt vào Project và bảng ProjectStatusHistory
   (FromStatus, ToStatus, Reason, ChangedBy, ChangedAt). Cancel và OnHold bắt buộc có lý do.
   Tạo migration (không chạy).
3. Sửa ChangeProjectStatusCommand: nhận Reason, thêm FluentValidation, kiểm tra permission
   (PROJECT.CLOSE hoặc permission đổi trạng thái), ghi history. UpdateProjectCommand không được
   đổi trạng thái.
4. Tạo guard dùng chung EnsureProjectWritable() (ở Domain hoặc Application). Áp dụng cho:
   Update project, Add/Remove member, Create board, Create/Update/Move/Delete/Assign task,
   labels, comments, attachments. Dự án Completed/Cancelled/OnHold trả Conflict (409)
   kèm thông báo tiếng Việt rõ ràng. Hỏi tôi nếu OnHold nên cho phép thao tác nào.
5. Thêm IsOverdue và OverdueDays vào DTO (EndDate < hôm nay và trạng thái Planning/Active).
   Trả thêm StatusReason, StatusChangedBy, StatusChangedAt trong ProjectDetail.
6. Progress giữ nguyên là giá trị tính động; chỉ thêm test cho tính weighted progress.
7. Bổ sung validator cho ChangeStatus, AddMember, RemoveMember và các task command còn thiếu.
8. Viết unit test: toàn bộ transition hợp lệ và không hợp lệ; mutation sau Completed/Cancelled -> 409.
9. Dự án cũ có dữ liệu "sai" (vd Planning nhưng có tiến độ): chỉ báo cáo số lượng và đề xuất
   cách xử lý, KHÔNG tự sửa dữ liệu.
Giai đoạn 3: Soft delete và audit
GIAI ĐOẠN 3: SOFT DELETE VÀ AUDIT

1. ApplicationDbContext.SaveChangesAsync (hoặc SaveChanges interceptor) tự điền
   CreatedAt/By, UpdatedAt/By, DeletedAt/By theo AuditableEntity, lấy user từ ICurrentUser.
2. Thêm Global Query Filter IsDeleted == false cho Project và các entity con liên quan
   (ProjectMember, ProjectMilestone, Board, Task nếu đã có cờ). Lưu ý các query cần
   IgnoreQueryFilters thì liệt kê cho tôi.
3. Sửa DeleteProjectCommandHandler: gọi soft delete thật (IsDeleted = true, DeletedAt, DeletedBy)
   thay vì Cancel + Deactivate. Chỉ cho xóa khi dự án ở trạng thái Planning hoặc Cancelled
   (hỏi tôi nếu muốn quy tắc khác).
4. Audit: ghi đổi trạng thái, thêm/xóa thành viên, xóa dự án, truy cập bị từ chối,
   với actor, giá trị cũ/mới. Gắn actor và project scope vào AuditTrail để Giai đoạn 1 lọc được.
5. Tạo migration nếu cần (không chạy). Test soft delete không còn xuất hiện ở query mặc định.