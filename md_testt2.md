# VAI TRÒ
Bạn là kỹ sư backend/frontend senior (.NET 8 Clean Architecture + CQRS/MediatR + PostgreSQL; React + TypeScript). Nhiệm vụ: ĐƠN GIẢN HÓA hệ thống Enterprise Task Management, loại bỏ phần thừa và nới các quy tắc gây vướng, nhưng GIỮ NGUYÊN các quy tắc bảo vệ dữ liệu và trách nhiệm. Không thêm tính năng mới.

# NGUYÊN TẮC BẮT BUỘC
1. **Không thêm tính năng.** Chỉ gỡ, tắt, nới lỏng, đơn giản hóa.
2. **Kiểm chứng trước khi sửa:** với mỗi mục, đọc code thật, ghi `XÁC NHẬN/BÁC BỎ/MỘT PHẦN` kèm file:dòng. Mục không đúng thực tế thì không sửa.
3. **An toàn theo mức rủi ro:** (A) đổi bằng cấu hình, (B) ẩn ở FE / ngừng phát sự kiện, (C) xóa code. Với Web Push và các thông báo phụ chỉ làm mức B ở bước này, KHÔNG xóa bảng DB và KHÔNG xóa migration; ghi vào báo cáo danh sách code/bảng "đã tắt, có thể xóa sau".
4. **Một quy tắc, một nơi:** vẫn dùng chung `ProjectGuard`, `TaskScheduleValidator`, `WipLimitChecker`, `TaskStatusMapper`. Không viết lại logic ở handler.
5. Backend là nguồn chân lý; FE chỉ phản ánh. Không để quy tắc nào chỉ nằm ở FE.
6. Làm theo giai đoạn; hết mỗi giai đoạn: build BE+FE sạch, test xanh, commit riêng (`simplify-N: ...`). Sửa/xóa test không còn đúng, thêm test cho hành vi mới.
7. Mỗi thay đổi hành vi phải cập nhật cả hai file tài liệu cuối cùng.

# PHẦN GIỮ NGUYÊN (KHÔNG ĐƯỢC ĐỘNG VÀO)
- Bắt buộc qua `Review` mới sang `Done` (mọi vai trò kể cả Admin); chống tự duyệt (Employee/Reporter-là-Assignee bị chặn; Admin/PM được nhưng ghi Audit/Activity); Reject cần lý do ≥ 5 ký tự.
- PM luôn là thành viên dự án; không gỡ được PM.
- Trạng thái dự án điều khiển thao tác: `OnHold`/`Completed`/`Cancelled` khóa ghi; chỉ Admin Reopen.
- Người ngoài dự án bị chặn, trả `404 Project.NotFound`.
- WIP Limit; không tạo task thẳng ở cột Done; một bộ validator dùng chung cho Create/Import/Update.
- Gỡ thành viên có cảnh báo và hủy phân công, vẫn bắn `TASK_UNASSIGNED` cho Reporter/PM.
- Toàn bộ siết quyền quản trị (`/users`, `/roles`, `/permissions`, `/audit`, `/sessions`...) và `RouteAccessGuard`.
- Phân quyền sửa task: chỉ Admin/PM/Reporter sửa Title, Description, Priority, StartDate, DueDate; Assignee làm việc qua kéo cột, checklist, worklog, comment, attachment.
- Chặn Dependency vòng lặp/tự phụ thuộc; không cho task cha sang Done khi còn subtask chưa Done; chặn kéo sang Done khi tiền nhiệm chưa Done.
- Thông báo cốt lõi được giữ: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_MENTIONED`, `TASK_COMMENTED`, `TASK_COMMENT_REPLIED`, `TASK_UPDATED`, `TASK_CREATED`, `TASK_DELETED`, `TASK_MOVED`, `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_STATUS_CHANGED`, `PROJECT_UPDATED`, `PROJECT_OVERDUE`, `PROJECT_DUE_SOON`, `TASK_IMPORTED`.

# GIAI ĐOẠN 0: KIỂM CHỨNG (chỉ đọc)
Cho mỗi mục S1–S16 bên dưới: XÁC NHẬN/BÁC BỎ/MỘT PHẦN + file:dòng + tác động (handler, test, FE, tài liệu bị ảnh hưởng). Lập bảng tổng hợp rồi tiếp tục.

# GIAI ĐOẠN 1: CẤU HÌNH VÀ QUY TẮC NGHIỆP VỤ (mức A/C nhỏ)
- S1. Finish-to-Start: đặt `TaskRules:BlockStartWhenPredecessorUnfinished = false` (chỉ chặn khi kéo sang Done). Giữ công tắc cấu hình.
- S2. Ràng buộc ngày Dependency (`Predecessor.DueDate <= Successor.StartDate`): chuyển từ CHẶN sang CẢNH BÁO. Add dependency và sửa ngày vẫn thành công; kết quả trả kèm danh sách cảnh báo (trường `warnings`) để FE hiển thị toast vàng. Bỏ mã lỗi chặn `Dependency.InvalidSchedule` và `Task.DependencyDateConflict` khỏi luồng chặn.
- S3. Subtask: bỏ chặn ngày (hạn con ≤ hạn cha, và rút hạn cha sớm hơn con). Bỏ `Task.SubtaskExceedsParentDueDate`, `Task.ParentDueDateBeforeSubtask`. GIỮ: cùng dự án, chống vòng lặp cha-con (`Task.ParentCycle`/`Task.InvalidParent`), cha không Done khi con chưa Done (`Task.SubtasksIncomplete`).
- S4. Task quá hạn: cho Reporter cũng được gia hạn `DueDate` (cùng Admin/PM). Bỏ `Task.DueDateLocked`; Assignee vẫn bị `Task.FieldUpdateForbidden`.
- S5. Dự án `Active` quá `EndDate`: cho phép tạo/import task, chỉ trả cảnh báo (`warnings`) "dự án đã quá hạn kết thúc". Bỏ `Task.ProjectExpired` khỏi luồng chặn. Task mới vẫn phải thỏa ràng buộc `DueDate <= Project.EndDate` ⇒ nếu cần đặt hạn muộn hơn thì PM gia hạn dự án; ghi rõ hành vi này trong báo cáo.
- S6. Admin khi dự án `Completed`/`Cancelled`: giữ khóa ghi nhưng thông báo lỗi phải hướng dẫn rõ "Admin vui lòng Mở lại dự án". Không đổi logic, chỉ đổi thông điệp.
- S7. `force` khi hoàn thành dự án: giữ tham số ở API nhưng FE đổi thành hộp xác nhận "Còn N việc chưa xong, vẫn hoàn thành?"; xác nhận ⇒ gửi `force=true`. Backend vẫn ghi Audit/Activity số task tồn đọng. Không còn khái niệm "force" lộ ra giao diện.
- S8. Phân quyền theo trường: gom thành 2 nhóm trong code (hằng số/hàm dùng chung): nhóm "Nội dung & lịch" (Admin/PM/Reporter) và nhóm "Làm việc" (mọi thành viên). Không đổi hành vi hiện tại, chỉ gom logic về một nơi.

# GIAI ĐOẠN 2: THÔNG BÁO GỌN
- S9. Ngừng phát và xóa handler/event của: `TASK_LABEL_ADDED/REMOVED`, `TASK_ATTACHMENT_ADDED/DELETED`, `TASK_CHECKLIST_CHANGED`, `TASK_DEPENDENCY_CHANGED`, `TASK_COMPLETED` (nhánh `IsApproved=false`). Hoạt động vẫn ghi Audit/Activity như cũ. Cập nhật `TaskMovedEventHandler` và `TaskAssignmentNotificationHandler` cho khớp.
- S10. Bỏ cơ chế chống trùng bằng hash + cửa sổ 5 giây cho thao tác người dùng (`BuildUserActionKey`). GIỮ `DeduplicationKey` cho job nền nhắc hạn (`TASK:{id}:DUE_SOON/OVERDUE`, `PROJECT:{id}:...`) và unique index. Đảm bảo vẫn không có thông báo trùng do một hành động bắn nhiều event (Move→Done, Reject, Update nhiều trường, Import). Cập nhật test tương ứng.
- S11. `NotificationSettingPolicy` giữ nguyên nhóm luôn gửi in-app (`TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`).

# GIAI ĐOẠN 3: GỠ TÍNH NĂNG NGOÀI YÊU CẦU (mức B, KHÔNG xóa DB)
- S12. Web Push: ngắt khỏi luồng chạy mà không xóa bảng/migration.
  - BE: thêm cấu hình `WebPush:Enabled` (mặc định `false`); khi `false`, `NotificationService` không gọi `IWebPushService`, các endpoint `/api/push/*` trả `404`/không đăng ký route, `GET/PUT /api/notifications/settings` bỏ các trường push.
  - FE: ẩn công tắc "Thông báo đẩy" ở `/settings`; không gọi `resubscribeIfEligible` ở `DefaultLayout`/`Login`; không gọi `unsubscribeOnLogout` ở `authStorage.logout`; không đăng ký service worker.
  - Giữ code và bảng `PushSubscriptions`; liệt kê trong báo cáo mục "Đã tắt, có thể xóa sau" kèm danh sách file.
  - Test Web Push: đánh dấu skip có lý do hoặc chuyển vào nhóm test riêng không chạy mặc định (không xóa).
- S13. Cột CSV thứ 8 `AssigneeEmails` của import: bỏ đọc cột này; import chỉ tạo task chưa giao. File mẫu CSV trên FE trở về 7 cột. `TASK_IMPORTED` chỉ còn gửi 1 thông báo tổng hợp cho PM (nếu người import khác PM); bỏ nhánh gộp theo từng assignee. Vẫn giữ thứ tự validate: tiêu đề → trùng → parse ngày → TaskScheduleValidator → WIP (chỉ cộng dồn dòng hợp lệ).
- S14. Đổi PM trong form sửa dự án (`UpdateProject.ManagerId`): bỏ khỏi API và form FE. Giữ logic "PM luôn là thành viên" ở `CreateProject`. Nếu hiện có migration/logic phụ thuộc thì giữ method domain, chỉ không gọi.
- S15. Lịch công việc (sửa lỗi nhỏ, không thêm tính năng): (a) FE hiển thị task không có cả StartDate và DueDate theo `createdAt` ở ô ngày tương ứng, khớp với điều kiện lọc của backend; (b) `TaskDetailModal` mở từ Lịch phải nạp danh sách cột và thành viên của dự án chứa task thay vì truyền mảng rỗng.
- S16. Rà soát và xóa mã chết phát sinh từ các mục trên (event, handler, mã lỗi, DTO, key i18n, route FE không còn dùng). Không xóa bảng hay migration.

# GIAI ĐOẠN 4: KIỂM THỬ
Cập nhật/viết test, chạy toàn bộ BE + FE build:
1. Dependency lệch ngày: add/sửa ngày thành công + có `warnings`; kéo sang InProgress khi tiền nhiệm chưa xong được; kéo sang Done thì bị chặn `Task.PredecessorIncomplete`.
2. Subtask: hạn con > hạn cha được; cha sang Done khi con chưa Done bị chặn.
3. Reporter gia hạn task quá hạn thành công; Assignee thì `Task.FieldUpdateForbidden`.
4. Dự án Active quá hạn: tạo/import được kèm cảnh báo; `DueDate > Project.EndDate` vẫn bị `Task.DueDateAfterProject`.
5. Dự án Completed/Cancelled: Admin bị chặn, thông điệp hướng dẫn Reopen.
6. Complete dự án khi còn task: chặn nếu không `force`; có `force` thì thành công + Audit; FE dùng hộp xác nhận.
7. Không còn thông báo cho label/attachment/checklist/dependency; không có thông báo trùng cho Move→Done, Reject, Update nhiều trường, Import.
8. Job nhắc hạn vẫn không bắn lặp (DeduplicationKey + unique index trên PostgreSQL).
9. `WebPush:Enabled=false`: không gọi push, `/api/push/*` không dùng được, `/settings` không còn công tắc push, logout/login không gọi push.
10. Import 7 cột đúng thứ tự validate; không còn đọc cột 8.
11. Phần GIỮ NGUYÊN: chạy lại toàn bộ test hiện có của Review gate, tự duyệt, người ngoài dự án (`404`), quyền quản trị, gỡ thành viên, WIP, phân quyền theo trường.
12. Lịch: task không ngày hiển thị đúng; modal từ Lịch có cột và thành viên.

# ĐẦU RA BẮT BUỘC (hai file Markdown ở thư mục gốc repo, tiếng Việt, có mục lục)
## File 1: `SIMPLIFICATION_REPORT.md`
1. Tóm tắt điều hành (≤ 12 dòng): đã gỡ/nới gì, rủi ro lớn nhất.
2. Bảng kiểm chứng Giai đoạn 0 (S1–S16).
3. Bảng từng hạng mục: `ID | Trạng thái (Xong/Một phần/Bỏ qua + lý do) | File đã sửa | Hành vi TRƯỚC | Hành vi SAU`.
4. Bảng mã lỗi/thông báo/endpoint/tham số API đã gỡ hoặc đổi (phá vỡ hợp đồng).
5. Danh sách "Đã tắt, có thể xóa sau" (Web Push: file, bảng, endpoint, test).
6. Kết quả test (số pass/fail, test đã sửa/xóa/thêm và lý do).
7. Cấu hình mới/đổi (`WebPush:Enabled`, `TaskRules:*`).
8. Việc còn tồn đọng và rủi ro.
9. Checklist test thủ công (bảng, có cột Đạt ☐) cho: S1, S2, S3, S4, S5, S6, S7, S9, S12, S13, S15 và 5 mục GIỮ NGUYÊN quan trọng nhất (qua Review, tự duyệt, người ngoài dự án, gỡ thành viên, quyền quản trị).
## File 2: `SYSTEM_FLOW_SIMPLIFIED.md`
Tài liệu hiện trạng MỚI, chỉ ghi những gì đọc được trong code sau thay đổi, mỗi quy tắc kèm file + hàm: bảng trạng thái dự án × thao tác; ma trận phân quyền; trình tự validate CreateTask/BulkImport/UpdateTask/MoveTask; ma trận thông báo đầy đủ (event, nơi phát, code, người nhận, cờ setting, deep link); bảng mã lỗi; state diagram dự án và task; mục "Vấn đề còn lại".

# TỰ RÀ SOÁT TRƯỚC KHI KẾT THÚC
- Phần GIỮ NGUYÊN không bị thay đổi hành vi (test chứng minh).
- Không còn quy tắc nghiệp vụ nào chỉ tồn tại ở FE.
- Không còn event định nghĩa mà không có nơi phát, hoặc handler không có event.
- Không còn mã lỗi/tài liệu nhắc tới thứ đã gỡ.
- Build BE + FE xanh, test xanh.
- Hai file báo cáo khớp code (mở ngẫu nhiên 5 dẫn chứng file:dòng để kiểm tra lại).