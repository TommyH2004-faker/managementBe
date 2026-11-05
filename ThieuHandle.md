# TASK: COMPLETE ENTERPRISE NOTIFICATION SYSTEM

Bạn là Senior .NET Backend Architect, có kinh nghiệm thiết kế hệ thống Enterprise Notification sử dụng ASP.NET Core, Clean Architecture, CQRS, MediatR, Entity Framework Core, PostgreSQL, Background Jobs và SignalR.

Tôi đang phát triển dự án EnterpriseTaskManagement bằng .NET/C# với kiến trúc phân lớp.

## I. BỐI CẢNH HỆ THỐNG HIỆN TẠI

Backend đã có hệ thống Notification với các thành phần:

- Notification Entity.
- NotificationRecipient Entity.
- NotificationService.
- NotificationNotifier sử dụng SignalR.
- ChatHub tại `/hubs/chat`.
- MediatR và CQRS.
- PostgreSQL + Entity Framework Core.
- Notification Repository.
- Notification Controller.
- Notification DTO.
- Notification Type:
  - System = 1
  - Project = 2
  - Task = 3
  - Comment = 4
  - Mention = 5
  - Message = 6
  - Deadline = 7
  - Assignment = 8
  - Approval = 9.
- Notification có TaskId, ConversationId, MessageId và SenderUserId.
- NotificationRecipient.UserId lưu Users.Id, không phải EmployeeProfile.Id.
- Notification hỗ trợ Published, Draft, Cancelled.
- Notification hỗ trợ trạng thái đọc/chưa đọc.
- Realtime Notification sử dụng SignalR.
- Các nghiệp vụ sử dụng CQRS/MediatR.
- ApiController sử dụng HandleResult để chuẩn hóa response.
- Đã có Audit Trail và Activity Trail.

Lưu ý quan trọng:

1. User.Id = EmployeeProfile.UserId = JWT sub = ICurrentUser.UserId đối với tài khoản đã liên kết EmployeeProfile.
2. Một số tài khoản admin được tạo trực tiếp trong Users có thể không có EmployeeProfile.
3. TaskAssignment.EmployeeId tham chiếu EmployeeProfile.Id, không phải Users.Id.
4. Không được nhầm lẫn EmployeeId với UserId khi xác định người nhận notification.
5. TaskPriority hiện tại gồm Low, Medium, High; không tự ý thêm Urgent.
6. TaskStatus phải sử dụng đúng enum của Domain, tránh xung đột với System.Threading.Tasks.TaskStatus.
7. Không thay đổi những nghiệp vụ đang hoạt động nếu không thực sự cần thiết.

Trước khi lập trình, hãy đọc source code thực tế để xác định chính xác tên namespace, interface, entity, repository, handler và cách tổ chức project.

Không được tự giả định rằng một class hoặc method tồn tại nếu chưa kiểm tra source.

## II. CÁC HẠNG MỤC CẦN TRIỂN KHAI

### 1. TASK_DUE_SOON và TASK_OVERDUE

Mục tiêu:

Tự động gửi notification khi task sắp đến hạn hoặc đã quá hạn.

Yêu cầu:

- Xây dựng background job sử dụng công nghệ phù hợp với hệ thống hiện tại.
- Ưu tiên tận dụng Hangfire/Quartz.NET nếu đã được cài đặt; nếu chưa có, đánh giá và lựa chọn giải pháp phù hợp.
- TASK_DUE_SOON: task chưa hoàn thành và sắp đến hạn.
- TASK_OVERDUE: task đã quá DueDate nhưng chưa hoàn thành.
- Xác định người nhận dựa trên TaskAssignment và Recipient Policy.
- Chuyển EmployeeId sang đúng UserId trước khi tạo NotificationRecipient.
- Không gửi notification cho task đã hoàn thành, đã archive hoặc đã bị xóa.
- Không gửi trùng notification cho cùng task, cùng người nhận và cùng loại sự kiện.
- Có thể cấu hình thời gian nhắc trước deadline.
- Hỗ trợ UTC và timezone một cách nhất quán.
- Có cơ chế xử lý khi DueDate thay đổi hoặc task được hoàn thành trước deadline.

Thiết kế cơ chế chống gửi trùng ở tầng database, không chỉ dựa vào điều kiện kiểm tra trong code.

### 2. Transactional Outbox Pattern và Idempotency

Mục tiêu:

Đảm bảo sự kiện notification không bị thất lạc khi database hoặc quá trình gửi realtime gặp lỗi.

Yêu cầu:

- Xây dựng OutboxMessage Entity.
- Xây dựng Outbox Repository nếu kiến trúc yêu cầu.
- Tạo migration PostgreSQL.
- Lưu Business Data và OutboxMessage trong cùng một database transaction.
- Sử dụng EF Core transaction phù hợp với ApplicationDbContext hiện tại.
- Background Processor đọc các OutboxMessage chưa xử lý.
- Hỗ trợ trạng thái Pending, Processing, Processed, Failed.
- Hỗ trợ Retry với exponential backoff.
- Có MaxRetryCount.
- Có LastAttemptAt, ProcessedAt, ErrorMessage.
- Tránh nhiều worker xử lý cùng một message đồng thời.
- Xử lý được trường hợp worker bị crash giữa chừng.
- Có cơ chế phát hiện message bị mắc ở Processing quá lâu.
- Hỗ trợ Dead Letter hoặc trạng thái Failed để quản lý các message hết lượt retry.

Idempotency:

- Mỗi event có EventId hoặc IdempotencyKey duy nhất.
- Thiết kế unique constraint/index ở PostgreSQL.
- Retry cùng một event không được tạo notification trùng.
- Kiểm tra tính idempotent ở cả tầng application và database.
- Không phụ thuộc hoàn toàn vào việc kiểm tra tồn tại trước khi insert.

Lưu ý:

Không được hiểu Outbox là đảm bảo gửi đúng một lần tuyệt đối.

Thiết kế theo hướng At-least-once delivery kết hợp Idempotent Consumer.

SignalR là kênh realtime, không phải nơi lưu trữ notification chính.

Notification phải được persist trước khi phát realtime.

Không để lỗi SignalR làm mất Notification đã lưu thành công.

### 3. Notification Preferences API

Mục tiêu:

Cho phép từng người dùng cấu hình loại notification muốn nhận.

Thiết kế NotificationPreference Entity với các trường phù hợp, tối thiểu:

- Id.
- UserId.
- NotificationType.
- IsEnabled.
- CreatedAt.
- UpdatedAt.

Yêu cầu:

- Mỗi User có cấu hình riêng cho từng NotificationType.
- Có unique constraint UserId + NotificationType.
- Mặc định bật thông báo nếu người dùng chưa cấu hình, trừ khi có chính sách khác được xác định.
- API lấy cấu hình hiện tại.
- API cập nhật cấu hình.
- Không cho phép người dùng sửa preference của người khác.
- Sử dụng ICurrentUser để lấy UserId.
- Tuân thủ CQRS/MediatR.
- Có Validator.
- Có DTO riêng cho Request và Response.
- Controller chỉ gửi command/query qua IMediator.
- Sử dụng ApiController.HandleResult.

Đề xuất API:

GET /api/v1/notification-preferences

PUT /api/v1/notification-preferences

Tích hợp Preferences vào Recipient Notification Pipeline.

Phải phân biệt:
- Lưu notification trong database.
- Gửi realtime SignalR.
- Gửi email hoặc push notification nếu sau này có.

Không tự ý xóa notification đã lưu chỉ vì người dùng tắt một kênh nhận thông báo.

### 4. Notification Retention / Archive

Mục tiêu:

Quản lý vòng đời notification và hạn chế dữ liệu tăng trưởng không kiểm soát.

Yêu cầu:

- Xây dựng chính sách retention có thể cấu hình.
- Có Background Job thực hiện archive.
- Hỗ trợ phân biệt notification thông thường và notification quan trọng.
- Không archive notification chưa đọc nếu chưa có chính sách cho phép.
- Không xóa dữ liệu Audit Log.
- Không làm mất quan hệ NotificationRecipient.
- Không phá vỡ các API phân trang hiện có.
- Có cơ chế archive và truy vấn notification đã archive nếu cần.
- Có cơ chế xóa dữ liệu hết thời hạn lưu trữ theo chính sách.
- Xử lý transaction và batch để tránh khóa bảng quá lâu.

Không hardcode thời hạn lưu trữ nếu có thể đưa vào cấu hình.

Phân tích kỹ xem nên dùng:
- IsArchived trong bảng hiện tại.
- Bảng ArchivedNotifications riêng.
- Hoặc giải pháp phù hợp hơn.

Chọn phương án ít ảnh hưởng nhất đến kiến trúc hiện có.

### 5. Automated Tests

Mục tiêu:

Đảm bảo Recipient Policy và Outbox hoạt động chính xác trong điều kiện bình thường và khi xảy ra lỗi.

Sử dụng xUnit và framework mock phù hợp với source code hiện tại.

A. Recipient Policy Tests:

- Người được assign nhận notification.
- Người không được assign không nhận notification.
- Không nhầm EmployeeId với UserId.
- Admin không có EmployeeProfile vẫn được xử lý đúng theo chính sách.
- Không gửi notification cho user không hợp lệ hoặc đã vô hiệu hóa.
- Không tạo recipient trùng.
- Preferences được áp dụng đúng.
- Sender exclusion được áp dụng đúng nếu nghiệp vụ yêu cầu.

B. Outbox Tests:

- Lưu nghiệp vụ và Outbox thành công trong cùng transaction.
- Transaction rollback thì cả hai đều rollback.
- Process thành công thì đánh dấu Processed.
- Process thất bại thì Retry.
- Retry không tạo Notification trùng.
- Worker crash và xử lý lại message.
- Nhiều worker không xử lý trùng cùng message.
- Message hết MaxRetryCount được đánh dấu Failed.
- SignalR lỗi không làm mất Notification đã persist.

C. Deadline Tests:

- Task sắp đến hạn được gửi TASK_DUE_SOON.
- Task quá hạn được gửi TASK_OVERDUE.
- Task Done không nhận cảnh báo.
- Task Archived không nhận cảnh báo.
- Không gửi trùng khi job chạy nhiều lần.
- DueDate thay đổi được xử lý chính xác.
- Kiểm tra các trường hợp sát ranh giới thời gian.

Ưu tiên Integration Tests sử dụng PostgreSQL thật thông qua Testcontainers cho transaction, unique constraint và concurrency.

## III. YÊU CẦU KIẾN TRÚC

Bắt buộc tuân thủ kiến trúc hiện tại:

- Domain không phụ thuộc Infrastructure.
- Application chứa Command, Query, Handler, DTO, Interface và Validator.
- Infrastructure triển khai Repository, Background Processor và persistence.
- API Controller chỉ tiếp nhận request và gửi IMediator.
- Không đưa business logic vào Controller.
- Không gọi trực tiếp DbContext từ Controller.
- Tận dụng ApplicationDbContext hiện có.
- Không tạo thêm DbContext nếu không có lý do kiến trúc thực sự.
- Không duplicate NotificationService.
- Không duplicate NotificationNotifier.
- Không bỏ qua Audit Trail và Activity Trail ở những nghiệp vụ cần ghi nhận.
- Không làm hỏng SignalR ChatHub hiện tại.
- Không thay đổi contract API đang được Frontend sử dụng nếu không có lý do cần thiết.

## IV. QUY TRÌNH THỰC HIỆN

Không được triển khai toàn bộ một cách vội vàng.

Hãy thực hiện theo từng phase:

PHASE 1: SOURCE CODE AUDIT

Đọc và phân tích:

- Domain Notification.
- NotificationRecipient.
- NotificationService.
- NotificationNotifier.
- Notification Repository.
- Notification Controller.
- ApplicationDbContext.
- TaskItem.
- TaskAssignment.
- Các Handler giao task, cập nhật task, thay đổi DueDate.
- Dependency Injection.
- Background Jobs hiện có.
- Migration hiện có.
- Các test project hiện có.

Xuất báo cáo:

1. Những thành phần đã có.
2. Những thành phần còn thiếu.
3. Những thành phần cần chỉnh sửa.
4. Những thành phần cần tạo mới.
5. Các rủi ro khi triển khai.
6. Dependency giữa các hạng mục.
7. Kế hoạch triển khai theo thứ tự.

Không sửa code trong phase này.

PHASE 2: OUTBOX + IDEMPOTENCY

Triển khai Outbox trước.

Xuất danh sách file đã tạo/sửa, giải thích từng file.

PHASE 3: DEADLINE NOTIFICATIONS

Triển khai TASK_DUE_SOON và TASK_OVERDUE sử dụng cơ chế Outbox và idempotency.

PHASE 4: NOTIFICATION PREFERENCES

Triển khai Entity, Migration, Repository, CQRS, Validator, API và tích hợp pipeline.

PHASE 5: RETENTION / ARCHIVE

Triển khai chính sách lưu trữ và background job.

PHASE 6: AUTOMATED TESTS

Viết Unit Tests và Integration Tests cho tất cả những yêu cầu nêu trên.

PHASE 7: FINAL VERIFICATION

- Build toàn bộ solution.
- Chạy toàn bộ automated tests.
- Kiểm tra migration.
- Kiểm tra DI registration.
- Kiểm tra transaction.
- Kiểm tra concurrency.
- Kiểm tra idempotency.
- Kiểm tra retry.
- Kiểm tra SignalR.
- Kiểm tra các API cũ không bị ảnh hưởng.

## V. QUY TẮC LÀM VIỆC

1. Không tự ý viết lại những phần đã hoàn thành.
2. Không tạo class trùng với class đang có.
3. Không đoán tên file, namespace hoặc method.
4. Phải đọc source trước khi sửa.
5. Phải giải thích rõ tại sao cần sửa từng file.
6. Không chỉ đưa code minh họa, phải triển khai code thực tế vào đúng project.
7. Sau mỗi phase phải build và kiểm tra lỗi.
8. Nếu thiếu thông tin, hãy hỏi tôi trước khi đưa ra quyết định ảnh hưởng đến kiến trúc.
9. Không chuyển sang phase tiếp theo nếu phase hiện tại chưa đạt yêu cầu.
10. Không tuyên bố hoàn thành nếu chưa thực sự build và chạy test.

## VI. FORMAT BÁO CÁO SAU MỖI PHASE

Trình bày:

### 1. Mục tiêu đã hoàn thành

### 2. Danh sách file tạo mới

### 3. Danh sách file chỉnh sửa

### 4. Giải thích chức năng từng file

### 5. Luồng xử lý nghiệp vụ sau khi triển khai

### 6. Database thay đổi

### 7. API mới hoặc API thay đổi

### 8. Build và Test Results

### 9. Những vấn đề còn tồn tại

### 10. Phase tiếp theo

Bắt đầu bằng PHASE 1: SOURCE CODE AUDIT.

Tuyệt đối chưa sửa code cho đến khi hoàn thành báo cáo phân tích source code thực tế và thống nhất phương án triển khai.