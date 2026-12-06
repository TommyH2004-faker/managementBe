# TASK: AUDIT TOÀN BỘ HỆ THỐNG NOTIFICATION HIỆN TẠI

## 1. Mục tiêu

Kiểm tra toàn bộ hệ thống Notification của dự án MH EPM từ Backend đến Frontend.

Mục tiêu là xác định chính xác:

1. Hiện tại hệ thống có những loại Notification nào?
2. Những thao tác nghiệp vụ nào thực sự phát sinh Notification?
3. Ai là người nhận từng loại Notification?
4. Notification được hiển thị ở tab nào?
5. Có Notification nào bị thiếu, gửi trùng hoặc gửi sai người không?
6. Có những event nào đã bị xóa hoặc ngừng phát?
7. Có những sự kiện quan trọng nào hiện chỉ được ghi ActivityLog mà chưa có Notification?
8. Cơ chế Notification Settings hiện tại có hoạt động đúng không?

**Đây chỉ là nhiệm vụ kiểm tra và báo cáo. Tuyệt đối không sửa code hoặc thay đổi bất kỳ thành phần nào.**

## 2. Bối cảnh hệ thống hiện tại

Chuông Notification trên Header hiện có 2 tab:

### Tab 1: Thông báo

Hiển thị các thông báo liên quan đến hoạt động Project và Task, ví dụ:

- Task được tạo.
- Task được cập nhật.
- Task bị xóa.
- Task được giao hoặc gỡ người phụ trách.
- Task thay đổi trạng thái.
- Task được duyệt hoặc từ chối.
- Có người bình luận hoặc trả lời.
- Deadline sắp đến hoặc quá hạn.
- Project thay đổi thông tin.
- Project thêm hoặc xóa thành viên.
- Các sự kiện nghiệp vụ liên quan khác nếu đang được triển khai.

### Tab 2: Mention

Hiển thị các thông báo khi người dùng được @mention trong bình luận hoặc nội dung trao đổi.

Phải kiểm tra xem Mention đang sử dụng Notification riêng hay dùng chung hệ thống Notification với một loại Notification Code riêng.

Không tự ý đề xuất thêm tab mới hoặc thay đổi cấu trúc hai tab hiện tại.

### Activity Log là hệ thống riêng

Trang `/activities` đã có cơ chế:

- Ghi nhận lịch sử hoạt động.
- Phân quyền dữ liệu theo Admin, PM, Department Manager và Member.
- Đếm hoạt động mới.
- Badge trên Sidebar và Header.
- Theo dõi mốc đã xem.
- Polling và cập nhật realtime.

Không được nhầm Activity Log với Notification.

Cần đối chiếu hai hệ thống để biết:
- Hoạt động nào chỉ ghi ActivityLog.
- Hoạt động nào vừa ghi ActivityLog vừa gửi Notification.
- Hoạt động nào gửi Notification nhưng không cần tạo ActivityLog.
- Có trường hợp hai hệ thống ghi nhận trùng lặp không cần thiết không.

## 3. Kiểm tra Backend

Tìm và truy vết toàn bộ các thành phần:

- Notification Entity.
- Notification DTO.
- Notification Type / Enum / Constants.
- NotificationService.
- NotificationRepository.
- NotificationSettingPolicy.
- NotificationSettingService.
- Domain Events.
- Event Handlers.
- Command Handlers gọi Publish.
- SignalR Hub.
- DeadlineNotificationService.
- Background Jobs.
- DeduplicationKey.
- Notification API.
- Các cơ chế xác định người nhận.

Phải truy vết thực tế:

Command → Publish Event → Event Handler → NotificationService → Database → SignalR.

Không được kết luận một Notification đang hoạt động chỉ vì tìm thấy Enum hoặc Constant.

Phải xác minh có đường gọi thực tế.

## 4. Lập danh sách toàn bộ Notification đang tồn tại

Kiểm tra tất cả các nhóm sau:

### Task
- TASK_CREATED
- TASK_UPDATED
- TASK_DELETED
- TASK_MOVED
- TASK_APPROVED
- TASK_REJECTED
- TASK_COMPLETED nếu còn tồn tại.

### Assignment
- TASK_ASSIGNED
- TASK_UNASSIGNED

### Collaboration
- TASK_COMMENTED
- TASK_COMMENT_REPLIED
- TASK_MENTIONED

### Deadline
- TASK_DUE_SOON
- TASK_OVERDUE

### Project
- PROJECT_MEMBER_ADDED
- PROJECT_MEMBER_REMOVED
- PROJECT_STATUS_CHANGED
- PROJECT_UPDATED
- PROJECT_DUE_SOON
- PROJECT_OVERDUE

### Import
- TASK_IMPORTED

### Các sự kiện khác

Tìm thêm tất cả Notification Code đang tồn tại trong source code, không giới hạn danh sách phía trên.

Đặc biệt kiểm tra các sự kiện đã từng bị ngừng phát:

- TASK_ATTACHMENT_ADDED
- TASK_ATTACHMENT_DELETED
- TASK_CHECKLIST_CHANGED
- TASK_LABEL_ADDED
- TASK_LABEL_REMOVED
- TASK_DEPENDENCY_CHANGED
- TASK_COMPLETED (IsApproved = false)
- TaskPriorityChangedEvent.
- TaskDueDateChangedEvent.

Xác minh trạng thái thực tế của từng sự kiện, không giả định theo tài liệu cũ.

## 5. Lập bảng chi tiết từng Notification

Bắt buộc có bảng:

| Notification Code | Thao tác kích hoạt | Event | Handler | Người nhận | Điều kiện gửi | Tab hiển thị | In-App | SignalR | Web Push | Trạng thái |
|---|---|---|---|---|---|---|---|---|---|---|

Trạng thái phải phân biệt:

- ACTIVE: Đang hoạt động.
- DISABLED: Đã chủ động tắt.
- DEAD: Còn khai báo nhưng không có đường gọi.
- REMOVED: Đã xóa khỏi hệ thống.
- UNKNOWN: Chưa đủ bằng chứng.

Với mỗi Notification, phải nêu rõ:
- Ai nhận?
- Ai không nhận?
- Có loại trừ người thực hiện không?
- Có loại trừ người đã được @mention không?
- Có kiểm tra quyền truy cập Project không?
- Có điều kiện chống gửi trùng không?

## 6. Kiểm tra Frontend

Kiểm tra toàn bộ giao diện chuông Notification:

- Notification Dropdown.
- Hai tab Thông báo và Mention.
- Notification List.
- Notification Badge.
- Notification Settings.
- Mark as Read.
- Mark All as Read.
- Delete Notification.
- SignalR realtime.
- Điều hướng khi click Notification.
- Loading / Empty State / Error State.
- Phân loại Notification theo Task và Project.

Đặc biệt:

1. Backend phát những mã nào?
2. Frontend nhận diện những mã nào?
3. Có mã nào Backend phát nhưng Frontend không hiển thị?
4. Có mã nào Frontend xử lý nhưng Backend không còn phát?
5. Notification có hiển thị đúng nội dung tiếng Việt không?
6. Click Notification có điều hướng đúng Task hoặc Project không?
7. Tab Mention có bị lẫn với tab Thông báo không?
8. Badge tổng và badge từng tab có đếm chính xác không?
9. SignalR có gây thông báo trùng không?

## 7. Đối chiếu Notification với Activity Log

Đây là phần đặc biệt quan trọng.

Activity Log và Notification là hai chức năng khác nhau.

Hãy lập bảng:

| Thao tác nghiệp vụ | ActivityLog | Notification | Đánh giá |
|---|---|---|---|
| Tạo Task | Có/Không | Có/Không | Nhận xét |
| Cập nhật Task | Có/Không | Có/Không | Nhận xét |
| Assign Task | Có/Không | Có/Không | Nhận xét |
| Unassign Task | Có/Không | Có/Không | Nhận xét |
| Comment | Có/Không | Có/Không | Nhận xét |
| Reply | Có/Không | Có/Không | Nhận xét |
| Mention | Có/Không | Có/Không | Nhận xét |
| Approve / Reject | Có/Không | Có/Không | Nhận xét |
| Attachment | Có/Không | Có/Không | Nhận xét |
| Checklist | Có/Không | Có/Không | Nhận xét |
| Label | Có/Không | Có/Không | Nhận xét |
| Dependency | Có/Không | Có/Không | Nhận xét |
| Deadline | Có/Không | Có/Không | Nhận xét |
| Project Member | Có/Không | Có/Không | Nhận xét |
| Project Update | Có/Không | Có/Không | Nhận xét |

Không đề xuất gửi Notification cho tất cả hoạt động chỉ vì ActivityLog đang ghi nhận chúng.

Hãy đánh giá sự kiện nào thực sự cần người dùng được thông báo.

## 8. Kiểm tra các lỗi nghiệp vụ

Kiểm tra cụ thể:

1. Người thực hiện có nhận thông báo của chính mình không?
2. Assign Task có gửi đúng cho người được giao không?
3. Unassign có gửi cho người bị gỡ không?
4. Assignee không thay đổi có gửi thông báo không?
5. Comment có @mention có gửi trùng TASK_COMMENTED không?
6. Reply có gửi đúng TASK_COMMENT_REPLIED không?
7. Mention có xuất hiện ở đúng tab Mention không?
8. Reject Review có gửi trùng TASK_MOVED không?
9. Approve có gửi trùng TASK_COMPLETED không?
10. Deadline Job có gửi nhiều lần không?
11. Người không thuộc Project có nhận Notification không?
12. Người bị gỡ khỏi Project có tiếp tục nhận thông báo không?
13. Notification có bị mất khi SignalR mất kết nối không?
14. Khi kết nối lại có đồng bộ Notification bị bỏ lỡ không?
15. Đánh dấu đã đọc ở một thiết bị có đồng bộ đúng không?

Nếu chưa xác minh được, ghi UNKNOWN.

## 9. Đánh giá và phân loại

Sau khi kiểm tra, phân loại Notification thành:

- CORE: Quan trọng, nên bật mặc định.
- OPTIONAL: Có giá trị nhưng nên cho phép tùy chỉnh.
- ACTIVITY ONLY: Chỉ cần ghi ActivityLog.
- UNNECESSARY: Không có giá trị rõ ràng hoặc bị trùng lặp.

Đặc biệt đánh giá:
- Attachment.
- Checklist.
- Label.
- Dependency.
- Comment.
- Reply.
- Mention.
- Assignment.
- Approval / Rejection.
- Deadline.
- Project Update.

Không tự động đề xuất khôi phục các Notification đã xóa. Phải giải thích giá trị nghiệp vụ và người nhận nếu muốn bổ sung.

## 10. Báo cáo đầu ra

Xuất báo cáo trực tiếp trong câu trả lời, không tạo file.

### PHẦN 1: Tổng quan kiến trúc Notification.

### PHẦN 2: Danh sách toàn bộ Notification Code thực tế.

### PHẦN 3: Bản đồ Command → Event → Handler → Notification.

### PHẦN 4: Bảng người nhận Notification.

### PHẦN 5: Đánh giá hai tab Thông báo và Mention.

### PHẦN 6: Đối chiếu Notification với ActivityLog.

### PHẦN 7: Notification Settings và khả năng tùy chỉnh.

### PHẦN 8: Các lỗi và rủi ro.
Phân loại Critical / High / Medium / Low.

### PHẦN 9: Danh sách Notification nên giữ, bổ sung, tùy chọn hoặc không cần thiết.

### PHẦN 10: Danh sách file cần sửa nếu triển khai cải thiện sau này.

## 11. Nguyên tắc bắt buộc

- Chỉ kiểm tra, không sửa code.
- Không tạo file.
- Không xóa file.
- Không thay đổi API.
- Không chạy Migration.
- Không thay đổi Database.
- Không thay đổi cấu hình.
- Không tự ý thêm tab Notification.
- Không tự ý thay đổi giao diện.
- Không gộp Notification với ActivityLog.
- Không đưa ra kết luận khi chưa có bằng chứng.
- Mọi kết luận quan trọng phải có đường dẫn file, class và method cụ thể.
- Phân biệt rõ hiện trạng thực tế và đề xuất cải thiện.

**KẾT QUẢ CUỐI CÙNG:**

Tôi muốn biết chính xác chuông Notification hiện tại đang thông báo những gì, thông báo cho ai, hiển thị ở đâu, còn thiếu sự kiện nào quan trọng và có sự kiện nào đang thông báo dư thừa.

Chưa triển khai bất kỳ thay đổi nào. Chờ báo cáo Audit để đưa ra quyết định ở bước tiếp theo.