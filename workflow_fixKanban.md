# PROMPT TRIỂN KHAI EPM WORKFLOW – 4 PHASE
## Chuẩn hóa Task Workflow, Approval Permission, ActivityLog, Notification và Frontend

Bạn là Senior Fullstack Engineer chịu trách nhiệm triển khai nâng cấp Task Workflow cho hệ thống EPM hiện tại.

Hãy đọc kỹ báo cáo Audit đã cung cấp và kiểm tra lại mã nguồn thực tế trước khi chỉnh sửa. Mục tiêu là hoàn thiện quy trình Kanban và phê duyệt Task theo đúng nghiệp vụ bên dưới, đồng thời giữ nguyên toàn bộ những chức năng đã hoàn thiện và đang hoạt động ổn định.

**Đây là yêu cầu IMPLEMENTATION, không phải AUDIT ONLY.** Tuy nhiên, phải audit lại từng điểm liên quan trước khi sửa, triển khai theo từng Phase, kiểm thử và báo cáo bằng chứng thực tế.

---

# I. QUYẾT ĐỊNH NGHIỆP VỤ ĐÃ CHỐT

Không tự ý thay đổi các quyết định sau:

1. **Xóa Task Done:** PM/Admin phải Reopen Task trước. Sau khi Task đã rời trạng thái Done mới được phép xóa.
2. **Lịch sử duyệt:** Trước mắt chỉ sử dụng ActivityLog hiện có. Không tạo bảng TaskReviewHistories, không thêm các cột Approval Metadata mới và không tạo ApprovalStatus độc lập.
3. **Reopen:** Khi PM/Admin Reopen một Task Done, trạng thái mặc định là InProgress.
4. **Workflow có đúng 4 trạng thái:** Todo, InProgress, Review, Done.
5. **Không tự động hoàn thành Project** khi tất cả Task trong Project chuyển sang Done.
6. **Employee không có quyền Approve, Reject hoặc Reopen chỉ vì là Reporter (người tạo Task).**

# II. WORKFLOW MỤC TIÊU

## 1. Ma trận chuyển trạng thái

| Trạng thái hiện tại | Trạng thái đích | Employee | PM | Admin |
|---|---|---|---|---|
| Todo | InProgress | Cho phép | Cho phép | Cho phép |
| InProgress | Todo | Cho phép | Cho phép | Cho phép |
| Todo | Review | Cho phép | Cho phép | Cho phép |
| InProgress | Review | Cho phép | Cho phép | Cho phép |
| Todo | Done | Cấm | Cấm | Cấm |
| InProgress | Done | Cấm | Cấm | Cấm |
| Review | Todo | Cấm | Theo nghiệp vụ riêng, không dùng thao tác thường để thay Reject | Theo nghiệp vụ riêng |
| Review | InProgress | Cấm | Chỉ qua Reject | Chỉ qua Reject |
| Review | Done | Cấm | Chỉ qua Approve | Chỉ qua Approve |
| Done | InProgress | Cấm | Cho phép Reopen | Cho phép Reopen |
| Done | Todo | Cấm | Không cho phép trong Workflow mặc định | Không cho phép trong Workflow mặc định |
| Done | Review | Cấm | Không cho phép trực tiếp | Không cho phép trực tiếp |

Lưu ý:

- Employee được kéo Task linh hoạt giữa Todo và InProgress.
- Employee được gửi duyệt trực tiếp từ Todo hoặc InProgress sang Review. Không bắt buộc phải đi qua InProgress.
- Khi Task đã vào Review, Employee không được tự rút Task ra khỏi Review.
- Chỉ PM/Admin được Approve hoặc Reject.
- Khi Task Done, chỉ PM/Admin được Reopen.
- Reopen mặc định đưa Task về InProgress.
- Không cho phép bypass Review Gateway để chuyển thẳng Todo/InProgress sang Done.
- Không cho phép Employee dùng API trực tiếp để vượt qua những giới hạn trên.

## 2. Quyền theo vai trò

### Admin
- Quản trị toàn hệ thống.
- Có quyền quản lý Task trong mọi Project.
- Có quyền Approve, Reject, Reopen.
- Có quyền Delete Task sau khi Task đã rời Done.
- Có quyền tạo Kanban Board.

### PM / Project Manager
- Chỉ có quyền quản lý Task trong Project mà mình thực sự là Manager.
- Có quyền Approve, Reject, Reopen Task trong Project mình quản lý.
- Có quyền Delete Task sau khi Task đã rời Done.
- Có quyền tạo Kanban Board trong Project mình quản lý.
- Không được sử dụng quyền PM của Project A để thao tác như PM trong Project B.

### Employee
- Có thể tạo Task theo quyền hiện có.
- Có thể kéo Task giữa Todo và InProgress.
- Có thể gửi Task sang Review.
- Không được tự rút Task khỏi Review.
- Không được Approve, Reject, Reopen.
- Không được Delete Task.
- Không được Create Kanban Board.
- Không được Delete Task Done.
- Việc là Reporter không làm Employee trở thành PM hoặc người có quyền phê duyệt.

---

# III. NGUYÊN TẮC BẮT BUỘC TRƯỚC KHI CODE

1. Đọc báo cáo Audit và đối chiếu lại các file trong repository hiện tại.
2. Không giả định đường dẫn hoặc nội dung code trong Audit vẫn còn nguyên vẹn. Kiểm tra trạng thái code mới nhất trước khi sửa.
3. Xác định đầy đủ luồng Backend, Frontend, Database, Permission, ActivityLog, Notification và Test đang liên quan.
4. Tận dụng Domain Entity, Command Handler, Permission Checker, ProjectAccessBehavior, Notification Handler và ActivityLog hiện có.
5. Không tạo thêm cơ chế song song nếu hệ thống đã có cơ chế tương ứng.
6. Không thay đổi kiến trúc Clean Architecture, CQRS/MediatR, EF Core, SignalR hoặc cách quản lý trạng thái hiện tại nếu không cần thiết.
7. Không chỉnh sửa lan sang các module không liên quan.
8. Không xóa hoặc làm hỏng chức năng đang hoạt động.
9. Không tự ý thay đổi API contract nếu không thực sự cần thiết. Nếu phải thay đổi, cập nhật đồng bộ Backend, Frontend và kiểm thử tương thích.
10. Không dùng Frontend để thay thế Backend Authorization. Backend luôn là nguồn quyết định quyền cuối cùng.
11. Không tự động chạy migration lên môi trường thật. Nếu không cần thay đổi schema thì tuyệt đối không tạo migration.
12. Không báo PASS nếu chưa thực sự chạy kiểm thử.

**Quy tắc triển khai:** Hoàn thành từng Phase, chạy test tương ứng và ghi nhận kết quả trước khi chuyển Phase tiếp theo. Không được bỏ qua lỗi Phase trước để tiếp tục Phase sau.

---

# IV. PHASE 1 – BACKEND WORKFLOW & PERMISSION

**Mục tiêu:** Khóa chặt toàn bộ quy tắc nghiệp vụ và lỗ hổng phân quyền ở Backend.

## 1.1. Sửa quyền Approve / Reject / Reopen

Kiểm tra và sửa các thành phần:

- MoveTaskCommandHandler.cs
- ApproveTaskReviewCommandHandler.cs
- RejectTaskReviewCommandHandler.cs
- Các Permission/Authorization Handler liên quan.

Yêu cầu:

- Chỉ Admin hoặc PM thực sự của Project được phép Approve.
- Chỉ Admin hoặc PM thực sự của Project được phép Reject.
- Chỉ Admin hoặc PM thực sự của Project được phép Reopen.
- Xóa toàn bộ ngoại lệ cấp quyền theo `isReporter`.
- Employee là Reporter nhưng không phải PM vẫn bị từ chối.
- Employee là Assignee không được tự duyệt Task.
- Employee không thể gọi API trực tiếp để thực hiện những thao tác trên.
- Trả về lỗi 403 phù hợp khi không đủ quyền.

## 1.2. Khóa Employee rút Task khỏi Review

Trong MoveTaskCommandHandler:

- Nếu `OldStatus == Review` và `NewStatus != Review`, chỉ Admin/PM được thực hiện theo đúng nghiệp vụ.
- Employee không được chuyển Review → Todo.
- Employee không được chuyển Review → InProgress.
- Không cho phép Employee lách quy tắc bằng API MoveTask.
- Approve và Reject vẫn phải đi qua Command chuyên biệt hiện có.
- Không làm mất các điều kiện WIP Limit, Dependency, Subtask, ProjectGuard và Review Gateway.

Phân biệt rõ:
- Employee không được tự rút Task khỏi Review.
- PM/Admin sử dụng Approve hoặc Reject để ra quyết định.
- Reject phải đưa Task về InProgress.

## 1.3. Sửa quyền Delete Task

Audit đã phát hiện PermissionChecker đang cấp quyền `TASK.*` theo ngữ cảnh thành viên dự án, khiến Employee có thể được cấp cả quyền Delete.

Kiểm tra:

- PermissionChecker.cs
- DeleteTaskHandler.cs
- DeleteTaskCommandHandler.cs (nếu tên thực tế khác thì xác định đúng handler)
- TaskController.cs
- Các Permission Constants và Authorization Behavior.

Yêu cầu:

- Chỉ Admin hoặc PM của Project được xóa Task.
- Employee không được Delete Task dù là Reporter, Assignee hoặc thành viên dự án.
- Nếu Task đang ở Done thì từ chối Delete.
- PM/Admin phải Reopen Task về InProgress trước khi Delete.
- Không chỉ ẩn nút Delete ở Frontend; Backend phải kiểm tra lại quyền và trạng thái.
- Giữ nguyên cơ chế Soft Delete, quan hệ dữ liệu và các xử lý liên quan đang có.
- Không ảnh hưởng đến các quyền TASK khác như xem, tạo, sửa, di chuyển nếu những quyền đó hiện đang hợp lệ.

Đặc biệt: Không sửa theo hướng thu hồi toàn bộ `TASK.*` của Employee nếu chỉ cần tách riêng `TASK.DELETE`. Phải tránh làm hỏng quyền đang hoạt động.

## 1.4. Sửa quyền Create Kanban Board

Kiểm tra:

- KanbanController.cs
- CreateBoardCommandHandler.cs
- PermissionChecker.cs
- Các lớp Authorization liên quan.

Yêu cầu:

- Chỉ Admin hoặc PM của Project được tạo Board.
- Employee không được tạo Board.
- Backend phải chặn cả request trực tiếp.
- Không ảnh hưởng đến quyền xem Board, kéo Task hoặc sử dụng Board hiện có.

## 1.5. Chuẩn hóa kiểm tra Project Manager

Audit đã ghi nhận một số nơi so sánh trực tiếp `project.ManagerId == currentUserId`, trong khi ProjectAccessService có khả năng xử lý cả UserId và EmployeeProfile.Id.

Yêu cầu:

- Kiểm tra lại cơ chế xác định PM.
- Ưu tiên tái sử dụng helper/service hiện có.
- Nếu cần, chuẩn hóa thành một phương thức kiểm tra PM thống nhất.
- Không tự tạo một cách ánh xạ ID khác với cơ chế chuẩn của hệ thống.
- Đảm bảo PM chỉ có quyền quản lý trong đúng Project mình phụ trách.
- Không cấp nhầm quyền PM khi user chỉ là Member trong Project khác.

## 1.6. Kiểm thử Phase 1

Bổ sung hoặc cập nhật test cho các trường hợp:

1. Employee thường không thể Approve.
2. Employee là Reporter nhưng không phải PM không thể Approve.
3. Employee không thể Reject.
4. Employee là Reporter không thể Reject.
5. Employee không thể Reopen.
6. Employee không thể chuyển Review → Todo.
7. Employee không thể chuyển Review → InProgress.
8. Employee không thể gọi API chuyển trực tiếp sang Done.
9. Employee không thể Delete Task.
10. Employee không thể Delete Task Done.
11. PM không thể Delete Task Done trước khi Reopen.
12. PM Reopen Task Done thành công với trạng thái InProgress.
13. PM có thể Delete Task sau khi Reopen.
14. PM Project A không thể thao tác với quyền PM trên Project B.
15. Admin có thể quản lý Task trên toàn hệ thống.
16. Employee không thể Create Kanban Board.
17. PM có thể Create Board trong Project mình quản lý.
18. Các quy tắc WIP, Dependency, Subtask và ProjectGuard hiện có vẫn hoạt động.

Test cũ `MoveTask_ReviewToDone_ByReporterWhoIsNotAssignee_Succeeds` phải được cập nhật theo quy tắc mới: Reporter không có quyền PM/Admin phải bị từ chối.

**Điều kiện nghiệm thu Phase 1:**
- Không còn lỗ hổng Employee tự duyệt, tự rút Review, Reopen, Delete Task hoặc Create Board.
- PM bị giới hạn đúng Project.
- Admin vẫn có quyền toàn hệ thống.
- Test mới và test cũ liên quan đều được chạy và có kết quả rõ ràng.

---

# V. PHASE 2 – ACTIVITYLOG & REVIEW DECISION

**Mục tiêu:** Sử dụng ActivityLog hiện có làm nguồn lịch sử duy nhất cho quá trình gửi duyệt, phê duyệt, từ chối và mở lại Task.

## 2.1. Không bổ sung Approval Metadata

Đây là quyết định đã chốt.

Không thực hiện:
- Không tạo bảng TaskReviewHistories.
- Không thêm SubmittedForReviewAt.
- Không thêm SubmittedForReviewBy.
- Không thêm LastReviewedAt.
- Không thêm LastReviewedBy.
- Không thêm LastRejectReason.
- Không thêm ApprovalStatus.
- Không tạo migration chỉ để lưu lịch sử duyệt.

Tiếp tục sử dụng:

- TaskItem.Status = Review để xác định Task đang chờ duyệt.
- ActivityLog để lưu lịch sử hành động.
- Các trường metadata/details hiện có của ActivityLog nếu phù hợp.

## 2.2. Chuẩn hóa các ActivityLog

Đảm bảo các nghiệp vụ có lịch sử hoạt động rõ ràng:

| Hành động | ActivityLog mong muốn |
|---|---|
| Todo → InProgress | TaskMoved |
| InProgress → Todo | TaskMoved |
| Todo → Review | TaskMoved hoặc ActivityType chuyên biệt hiện có nếu phù hợp |
| InProgress → Review | TaskMoved hoặc ActivityType chuyên biệt hiện có nếu phù hợp |
| Approve Review → Done | TaskApproved |
| Reject Review → InProgress | TaskRejected |
| Reopen Done → InProgress | TaskMoved hoặc ActivityType chuyên biệt hiện có nếu phù hợp |
| Delete Task | Giữ ActivityLog hiện tại nếu đã có |

Yêu cầu:

- Ưu tiên tái sử dụng ActivityType hiện có.
- Nếu cần bổ sung loại ActivityLog thì phải kiểm tra toàn bộ nơi đọc và hiển thị ActivityLog.
- Không tạo thêm một hệ thống Audit Log song song.
- Lịch sử phải thể hiện được người thực hiện, Task, hành động và thời điểm.
- Reject phải lưu lý do trong phần metadata/details của ActivityLog hiện có nếu cấu trúc hỗ trợ.
- Nếu không có cấu trúc phù hợp, hãy đề xuất cách lưu tương thích trong ActivityLog, không tự ý tạo bảng mới.

## 2.3. Xử lý ActivityLog bị ghi trùng

Audit phát hiện Approve/Reject có nguy cơ ghi hai bản ghi:

- Một bản ghi TaskMoved từ MoveTask nội bộ.
- Một bản ghi TaskApproved hoặc TaskRejected từ Command chuyên biệt.

Yêu cầu:

- Mỗi thao tác Approve chỉ ghi đúng một ActivityLog TaskApproved.
- Mỗi thao tác Reject chỉ ghi đúng một ActivityLog TaskRejected.
- Không ghi thêm TaskMoved trùng cho cùng một hành động duyệt.
- Reopen ghi nhận đúng một hoạt động.
- Các thao tác Todo ↔ InProgress vẫn ghi TaskMoved bình thường.
- Không làm mất ActivityLog của các thao tác khác.

Kiểm tra cơ chế SuppressMovedNotification hoặc cơ chế tương tự đang có. Nếu cần bổ sung cơ chế SuppressActivityLog thì phải thiết kế phù hợp với luồng Command hiện tại, tránh ghi đúp và tránh bỏ sót ActivityLog.

## 2.4. Tính nhất quán dữ liệu

- Approve/Reject phải cập nhật trạng thái và ghi ActivityLog nhất quán.
- Không để trạng thái đã thay đổi nhưng ActivityLog không phản ánh được thao tác do lỗi luồng xử lý.
- Kiểm tra transaction và SaveChanges hiện có.
- Chỉ điều chỉnh phạm vi liên quan nếu thực sự cần.
- Không tái cấu trúc toàn bộ UnitOfWork hoặc Outbox trong Phase này.

## 2.5. Kiểm thử Phase 2

1. Approve tạo đúng một ActivityLog.
2. Reject tạo đúng một ActivityLog.
3. Reopen tạo đúng một ActivityLog.
4. Không có TaskMoved trùng khi Approve.
5. Không có TaskMoved trùng khi Reject.
6. Reject lưu được lý do.
7. ActivityLog hiển thị đúng người thực hiện và hành động.
8. Các ActivityLog cũ vẫn đọc được.
9. Không cần migration hoặc thay đổi schema nếu cấu trúc hiện tại đáp ứng yêu cầu.

**Điều kiện nghiệm thu Phase 2:**
- ActivityLog phản ánh chính xác toàn bộ thao tác Workflow.
- Không ghi đúp.
- Không phát sinh bảng lịch sử duyệt hoặc Approval Metadata mới.
- Không phá vỡ trang Activities và Task Detail Timeline.

---

# VI. PHASE 3 – NOTIFICATION: ĐÚNG SỰ KIỆN, ĐÚNG NGƯỜI NHẬN, KHÔNG SPAM

**Mục tiêu:** Chuẩn hóa Notification theo hành động nghiệp vụ, không gửi thông báo cho những thao tác không cần thiết.

## 3.1. Ma trận Notification mục tiêu

| Hành động | Notification Code | Người nhận |
|---|---|---|
| Todo ↔ InProgress | Không gửi | Không có |
| Todo → Review | TASK_SUBMITTED_FOR_REVIEW | PM của Project |
| InProgress → Review | TASK_SUBMITTED_FOR_REVIEW | PM của Project |
| Review → Done | TASK_APPROVED | Assignees |
| Review → InProgress qua Reject | TASK_REJECTED | Assignees |
| Done → InProgress qua Reopen | TASK_REOPENED | Assignees |

Yêu cầu:

- Todo ↔ InProgress chỉ ghi ActivityLog, tuyệt đối không gửi TASK_MOVED.
- Không gửi Notification chung TASK_MOVED cho các thao tác đã có event nghiệp vụ riêng.
- Notification Submit Review chỉ gửi đến PM của đúng Project.
- Notification Approve gửi đến Assignees.
- Notification Reject gửi đến Assignees và phải có lý do từ chối trong nội dung hoặc metadata phù hợp.
- Notification Reopen gửi đến Assignees.
- Không gửi thông báo ngược cho chính người thực hiện hành động nếu họ nằm trong danh sách người nhận.
- Không tự mở rộng recipient sang Reporter hoặc Watchers nếu không có yêu cầu nghiệp vụ và không phù hợp với ma trận đã chốt.
- Chỉ gửi cho người nhận hợp lệ, active và thuộc đúng Project theo các resolver hiện có.

## 3.2. Tách event nghiệp vụ

Kiểm tra và cập nhật:

- MoveTaskCommandHandler.cs
- TaskMovedEventHandler.cs
- ApproveTaskReviewCommandHandler.cs
- RejectTaskReviewCommandHandler.cs
- Các Task Notification Event Handler liên quan.
- TaskNotificationRecipientResolver.cs
- NotificationSettingPolicy.cs
- Frontend types/notifications.ts.

Yêu cầu:

### Submit for Review
- Phát event `TASK_SUBMITTED_FOR_REVIEW`.
- Người nhận là PM của Project.
- Nếu người gửi chính là PM thì không gửi Notification cho chính họ.
- Employee gửi Review phải tạo được Notification đến đúng PM.

### Approve
- Phát event `TASK_APPROVED`.
- Người nhận là Assignees.
- Không gửi Notification cho PM vừa Approve nếu PM đó đồng thời nằm trong danh sách Assignee.

### Reject
- Phát event `TASK_REJECTED`.
- Người nhận là Assignees.
- Nội dung phải có lý do Reject.
- Không làm mất validation lý do tối thiểu 5 ký tự hiện có.

### Reopen
- Phát event `TASK_REOPENED`.
- Người nhận là Assignees.
- Trạng thái đích là InProgress.

## 3.3. Chống Notification trùng theo chu kỳ duyệt

Không sử dụng giải pháp dedup chung theo cửa sổ thời gian 2–5 phút để thay thế việc xác định chu kỳ duyệt.

Yêu cầu:

- Mỗi lần Task được gửi vào Review là một chu kỳ duyệt mới.
- Một chu kỳ chỉ tạo một Notification Submit Review cho PM.
- Retry cùng một request hoặc cùng một event không được tạo Notification trùng.
- Một chu kỳ mới sau khi Reject rồi gửi Review lại phải được phép tạo Notification mới.
- Không được để dedup của chu kỳ trước chặn Notification hợp lệ của chu kỳ tiếp theo.

Vì quyết định hiện tại chỉ sử dụng ActivityLog, hãy kiểm tra khả năng sử dụng định danh bản ghi ActivityLog của lần Submit Review làm correlation/deduplication key cho chu kỳ duyệt.

Nếu cơ chế này không phù hợp với cấu trúc hiện có, hãy phân tích và đề xuất cách tạo key ổn định, duy nhất theo từng chu kỳ mà không phải tạo bảng lịch sử duyệt mới.

Không tự ý sử dụng timestamp làm khóa duy nhất nếu có nguy cơ trùng hoặc không bảo đảm idempotency.

## 3.4. Giữ nguyên Notification đã hoàn thiện

Đây là phạm vi rất quan trọng.

Không được làm hỏng:

- Notification Center.
- Notification Page.
- Mention Notification.
- Notification Settings.
- SignalR realtime.
- Read/Unread.
- Mark as Read.
- Mark All as Read.
- Điều hướng khi click Notification.
- Checklist Notification.
- Project Notification.
- Deadline Notification.
- Các Notification khác đang hoạt động ổn định.

Chỉ cập nhật những thành phần trực tiếp liên quan đến Task Workflow.

Kiểm tra mapping của `NotificationSettingPolicy.cs` để hai mã mới `TASK_SUBMITTED_FOR_REVIEW` và `TASK_REOPENED` được phân loại và hiển thị đúng.

Không tự ý thêm nhiều công tắc mới vào Notification Settings. Giữ cấu trúc cài đặt đơn giản hiện tại.

## 3.5. Outbox và độ tin cậy

Audit ghi nhận Notification hiện có nguy cơ mất nếu Publish thất bại sau SaveChanges.

Tuy nhiên:

- Không tái cấu trúc toàn bộ Notification Pipeline trong Phase này.
- Không thay đổi toàn bộ các Notification Project, Checklist, Mention hoặc Deadline.
- Trước tiên kiểm tra khả năng idempotency và cơ chế lưu Notification hiện có.
- Nếu cần xử lý lỗi Publish cho các event Workflow mới, chỉ thay đổi phạm vi tối thiểu.
- Nếu cần tích hợp Outbox, phải chứng minh được tính cần thiết, khả năng tương thích và tác động đến các luồng hiện có trước khi triển khai.
- Không được đánh đổi tính đúng đắn của Workflow để thực hiện một cuộc refactor Notification diện rộng.

## 3.6. Kiểm thử Phase 3

1. Todo → InProgress không gửi Notification.
2. InProgress → Todo không gửi Notification.
3. Todo → Review gửi TASK_SUBMITTED_FOR_REVIEW cho PM.
4. InProgress → Review gửi TASK_SUBMITTED_FOR_REVIEW cho PM.
5. Submit Review không gửi cho Reporter hoặc Watcher ngoài quy tắc đã chốt.
6. PM gửi Review thì không tự nhận Notification.
7. Approve gửi TASK_APPROVED cho Assignees.
8. Reject gửi TASK_REJECTED cho Assignees và có lý do.
9. Reopen gửi TASK_REOPENED cho Assignees.
10. Người thực hiện không nhận Notification của chính mình.
11. PM Project A không nhận Notification của Project B.
12. Retry cùng một chu kỳ không tạo Notification trùng.
13. Reject rồi Submit Review lại tạo Notification mới.
14. Notification Settings phân loại đúng mã mới.
15. SignalR realtime vẫn hoạt động.
16. Checklist và Project Notification không bị ảnh hưởng.
17. Không phát sinh TASK_MOVED trùng với TASK_APPROVED, TASK_REJECTED hoặc TASK_REOPENED.

**Điều kiện nghiệm thu Phase 3:**
- Notification đúng mã, đúng người nhận và đúng chu kỳ.
- Không spam khi kéo Todo ↔ InProgress.
- Không mất các Notification đã hoàn thiện trước đó.
- Các test Notification liên quan đều chạy thành công.

---

# VII. PHASE 4 – FRONTEND WORKFLOW & UX

**Mục tiêu:** Đồng bộ giao diện theo quyền Backend, giúp người dùng hiểu rõ Task đang ở trạng thái nào và họ có thể thực hiện thao tác gì.

Kiểm tra các file đã được Audit xác định:

- KanbanBoard.tsx
- useKanban.ts
- KanbanTaskCard.tsx
- KanbanColumnView.tsx
- TaskDetailModal.tsx
- TaskMoveSection.tsx
- ActivitySection.tsx
- Các DTO, type và service liên quan.

## 4.1. Kanban Drag & Drop

Employee:

- Được kéo Task giữa Todo và InProgress.
- Được kéo Task từ Todo/InProgress sang Review.
- Không được kéo Task ra khỏi Review.
- Không được kéo Task ra khỏi Done.
- Không được kéo Task vào Done nếu không thông qua Approve.
- Không được sử dụng vùng Delete Task.
- Không được thao tác tạo Board.

PM/Admin:

- Được quản lý Task theo quyền và trạng thái hợp lệ.
- Có thể thực hiện thao tác duyệt thông qua chức năng chuyên biệt.
- Có thể Reopen Task Done về InProgress.
- Có thể Delete Task sau khi Reopen.

Yêu cầu:

- Dùng `isDragDisabled` hoặc cơ chế phù hợp hiện có ở KanbanTaskCard.
- Không khóa toàn bộ kéo thả của Employee.
- Chỉ khóa đúng những trường hợp không được phép.
- Giữ nguyên khả năng kéo thả và sắp xếp vị trí trong cùng cột.
- Giữ nguyên WIP Limit và các điều kiện đang có.
- Khi Backend trả 403, giao diện phải đồng bộ lại dữ liệu và không để Task nằm sai cột.

## 4.2. Task Detail – TaskMoveSection

- Employee mở Task ở Review: không được chọn Todo hoặc InProgress.
- Employee mở Task ở Done: không được thay đổi trạng thái.
- Employee không thấy hoặc không thể sử dụng chức năng Delete.
- Employee không thấy chức năng Approve, Reject hoặc Reopen.
- PM/Admin thấy các thao tác tương ứng với trạng thái hiện tại.
- Reopen đưa Task về InProgress.
- Approve/Reject vẫn sử dụng API chuyên biệt hiện có.
- Không tạo thêm một luồng đổi trạng thái khác bypass Backend.

## 4.3. Sửa nhận diện quyền PM

Audit phát hiện `TaskDetailModal.tsx` có trường hợp PM không thấy nút Approve khi PM tự assign Task cho mình do thiếu hoặc sai dữ liệu `isProjectManager` trong DTO.

Yêu cầu:

- Kiểm tra nguồn dữ liệu quyền PM.
- Bổ sung hoặc chuẩn hóa dữ liệu quyền trong DTO nếu cần.
- Không suy luận PM chỉ dựa trên Assignee, Reporter hoặc Role chung.
- PM phải nhìn thấy chức năng Approve/Reject/Reopen trong đúng Project mình quản lý.
- Employee là Reporter không được nhìn thấy chức năng duyệt.
- Admin vẫn có đầy đủ quyền.

## 4.4. ActivitySection

- Hiển thị tên người thực hiện thay vì UUID employeeId nếu dữ liệu hiện tại hỗ trợ.
- Hiển thị đúng hành động Submit Review, Approve, Reject, Reopen.
- Hiển thị lý do Reject nếu ActivityLog có lưu.
- Không hiển thị trùng ActivityLog.
- Giữ nguyên timeline hiện có.

## 4.5. Toast và lỗi API

Audit ghi nhận nguy cơ Axios Interceptor và component cùng hiển thị một lỗi, gây hai toast liên tiếp.

Yêu cầu:

- Kiểm tra axiosClient.ts và các component liên quan.
- Chuẩn hóa trách nhiệm hiển thị lỗi.
- Một request thất bại chỉ nên có một thông báo lỗi phù hợp.
- Không nuốt lỗi khiến người dùng tưởng thao tác thành công.
- Không làm thay đổi cơ chế xử lý lỗi của các module không liên quan.

## 4.6. Kiểm thử Phase 4

1. Employee kéo Todo → InProgress thành công.
2. Employee kéo InProgress → Todo thành công.
3. Employee kéo Todo → Review thành công.
4. Employee kéo InProgress → Review thành công.
5. Employee không kéo được Task ra khỏi Review.
6. Employee không kéo được Task ra khỏi Done.
7. Employee không kéo Task trực tiếp vào Done.
8. Employee không thấy chức năng Delete.
9. Employee không thấy chức năng Approve/Reject/Reopen.
10. PM nhìn thấy Approve/Reject đúng Project.
11. PM tự assign Task vẫn nhìn thấy chức năng duyệt.
12. Admin nhìn thấy các chức năng quản trị hợp lệ.
13. Reopen hiển thị trạng thái InProgress.
14. ActivitySection hiển thị đúng người và hành động.
15. Không có hai toast lỗi cho cùng một request.
16. Các chức năng Kanban, Task Detail và Notification hiện có vẫn hoạt động.

**Điều kiện nghiệm thu Phase 4:**
- Giao diện phản ánh chính xác quyền Backend.
- Không khóa nhầm thao tác hợp lệ của Employee.
- Không cho người dùng thao tác UI trái với Workflow.
- Không phát sinh lỗi TypeScript, build hoặc runtime.

---

# VIII. CÁC CHỨC NĂNG PHẢI GIỮ NGUYÊN

Đây là danh sách Regression bắt buộc.

Không được làm hỏng hoặc vô tình thay đổi:

1. Bốn trạng thái Task: Todo, InProgress, Review, Done.
2. TaskStatusMapper và ánh xạ ColumnType.
3. Review Gateway.
4. WIP Limit.
5. Dependency và Predecessor.
6. Subtask validation.
7. ProjectGuard.
8. Checklist và cơ chế khóa Checklist khi Task Done.
9. Task Create/Update/Assign theo quyền hiện tại.
10. Task Comment.
11. Task Attachment.
12. Task Watcher.
13. Notification Center.
14. Mention Notification.
15. Notification Settings.
16. SignalR realtime.
17. Checklist Notification.
18. Project Notification.
19. Deadline Notification.
20. ActivityLog và trang Activities.
21. Project Access và Project Member.
22. Kanban Board và thứ tự Position.
23. Cơ chế đồng bộ dữ liệu sau kéo thả.
24. Soft Delete hiện tại, ngoại trừ việc siết quyền và điều kiện Delete Task theo yêu cầu mới.

**Đặc biệt: Không tự động chuyển Project sang Completed khi tất cả Task Done.**

---

# IX. KẾ HOẠCH KIỂM THỬ TỔNG THỂ

## 1. Backend

Chạy:

- Các Unit Test liên quan MoveTask.
- Approval Gate Tests.
- Authorization và Project Member Tests.
- Delete Task Tests.
- Create Board Tests.
- ActivityLog Tests.
- Notification Tests.
- ProjectGuard và Lifecycle Tests.
- Toàn bộ Backend Test Suite nếu môi trường cho phép.

Không chỉ viết test mới. Phải chạy cả test cũ để phát hiện Regression.

## 2. Frontend

Chạy:

- TypeScript type check.
- ESLint nếu project đang cấu hình.
- Frontend unit/component tests hiện có.
- Build production.
- Các test liên quan Kanban Drag & Drop.
- Task Detail Permission.
- Notification Types và Notification UI.

## 3. Ma trận kiểm thử nghiệp vụ cuối

Phải có test chứng minh tối thiểu:

| Nhóm | Kết quả bắt buộc |
|---|---|
| Employee Todo ↔ InProgress | PASS |
| Employee Todo/InProgress → Review | PASS |
| Employee tự rút khỏi Review | BLOCKED |
| Employee tự Approve | BLOCKED |
| Employee Reporter tự Approve | BLOCKED |
| Employee tự Reject | BLOCKED |
| Employee tự Reopen | BLOCKED |
| PM Approve trong Project mình quản lý | PASS |
| PM Reject trong Project mình quản lý | PASS |
| PM Reopen Done → InProgress | PASS |
| PM thao tác Project ngoài phạm vi | BLOCKED |
| Admin quản lý toàn hệ thống | PASS |
| Employee Delete Task | BLOCKED |
| PM Delete Task Done chưa Reopen | BLOCKED |
| PM Reopen rồi Delete | PASS |
| Employee Create Board | BLOCKED |
| Todo ↔ InProgress Notification | Không gửi |
| Submit Review Notification | Đúng PM |
| Approve Notification | Đúng Assignees |
| Reject Notification | Đúng Assignees, có lý do |
| Reopen Notification | Đúng Assignees |
| Notification Dedup | PASS theo từng chu kỳ |
| ActivityLog Approve/Reject | Mỗi hành động đúng một bản ghi |
| Project tự động Completed | Không xảy ra |
| Existing Checklist/Project Notifications | Regression PASS |

---

# X. QUY TẮC BÁO CÁO NGHIỆM THU

Sau khi hoàn thành từng Phase, phải báo cáo theo mẫu:

## Phase N – Tên Phase

### 1. Phạm vi đã thực hiện
- Những nghiệp vụ đã sửa.
- Những file Backend đã thay đổi.
- Những file Frontend đã thay đổi.
- Những file Test đã thêm hoặc cập nhật.

### 2. Kết quả kiểm thử

| Test | Kết quả | Bằng chứng |
|---|---|---|
| Tên test | PASS/FAIL/SKIPPED | Tên test hoặc output thực tế |

Phân biệt rõ:
- PASS: Đã thực sự chạy và thành công.
- FAIL: Đã chạy nhưng thất bại.
- SKIPPED: Có test nhưng bị bỏ qua.
- NOT RUN: Chưa thực hiện.

Không được đánh đồng SKIPPED hoặc NOT RUN thành PASS.

### 3. Database / Migration
- Có thay đổi schema không?
- Có migration không?
- Nếu có, lý do và nội dung thay đổi.
- Nếu không có, xác nhận không thay đổi schema.

Theo quyết định hiện tại, không tạo migration cho lịch sử duyệt.

### 4. Regression
- Các chức năng đã kiểm tra.
- Kết quả.
- Vấn đề còn tồn tại.

### 5. Vấn đề cần xử lý
- Những lỗi chưa giải quyết.
- Nguyên nhân.
- Mức độ ảnh hưởng.
- Đề xuất bước tiếp theo.

### 6. Kết luận Phase
- PASS / PASS WITH ISSUES / FAIL.
- Có đủ điều kiện chuyển sang Phase tiếp theo hay không.

---

# XI. YÊU CẦU KẾT THÚC TOÀN BỘ DỰ ÁN

Sau khi hoàn thành 4 Phase, lập báo cáo tổng hợp:

1. Workflow trước và sau khi nâng cấp.
2. Permission Matrix cuối cùng.
3. Danh sách toàn bộ file thay đổi.
4. Danh sách API thay đổi nếu có.
5. Danh sách Notification Code mới hoặc thay đổi.
6. Cách ActivityLog ghi nhận Submit Review, Approve, Reject và Reopen.
7. Kết quả kiểm thử Backend.
8. Kết quả kiểm thử Frontend.
9. Kết quả Regression.
10. Migration và Database impact.
11. Các vấn đề còn tồn tại.
12. Kết luận nghiệm thu cuối cùng.

**Điều kiện hoàn thành:**

- Backend chặn đúng mọi thao tác trái quyền.
- Frontend phản ánh đúng quyền và trạng thái.
- Notification đúng người nhận, đúng sự kiện, không spam.
- ActivityLog không ghi đúp.
- Không tạo bảng lịch sử duyệt hoặc Approval Metadata mới.
- Không tạo ApprovalStatus mới.
- Không làm hỏng các chức năng đã hoàn thiện.
- Toàn bộ test liên quan đã chạy và có bằng chứng.
- Build Backend và Frontend thành công.

---

# XII. CÁCH BẮT ĐẦU THỰC HIỆN

Trước tiên:

1. Đọc lại báo cáo Audit toàn diện.
2. Kiểm tra code hiện tại của Backend và Frontend.
3. Xác định các điểm khác biệt giữa Audit và code hiện tại.
4. Lập danh sách file dự kiến thay đổi cho cả 4 Phase.
5. Bắt đầu triển khai Phase 1.

Không cần hỏi lại những quyết định nghiệp vụ đã chốt trong prompt.

Nếu phát hiện vấn đề ngoài phạm vi hoặc có nguy cơ ảnh hưởng dữ liệu/chức năng đang hoạt động, hãy dừng đúng phần đó, báo cáo nguyên nhân và đề xuất giải pháp trước khi mở rộng phạm vi.

**Ưu tiên số một: Đúng nghiệp vụ, đúng quyền Backend, không phá vỡ hệ thống hiện tại.**