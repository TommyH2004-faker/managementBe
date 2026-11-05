Nhóm A — Hạ tầng Notification hiện tại (bắt buộc gửi trước)
- Entity Notification và entity liên kết người nhận, nếu có.
- Enum loại notification, trạng thái đọc/chưa đọc và loại sự kiện, nếu có.
- DbContext phần cấu hình các bảng Notification.
- Repository/interface và implementation liên quan đến Notification.
- Service tạo/gửi Notification, nếu có.
- GetNotificationsQueryHandler.cs
- GetUnreadCountQueryHandler.cs
- MarkNotificationReadCommandHandler.cs
- MarkAllNotificationsReadCommandHandler.cs
- Controller chứa các API Notification.
- Phần cấu hình SignalR hoặc nơi phát sự kiện Notification realtime.
Mục tiêu: xác định hệ thống đã lưu thông báo cho từng người dùng chưa, và realtime đang được phát theo cách nào.



Nhóm B — Task assignment
- CreateTaskCommandHandler.cs
- Handler tạo, thêm, xóa hoặc cập nhật TaskAssignment (hãy tìm các file có TaskAssignment, AssignTask, UnassignTask hoặc tên tương tự).
- MoveTaskCommandHandler.cs — gửi sau, nếu muốn bổ sung thông báo trạng thái task.
Mục tiêu: xác định chính xác ai giao task, ai nhận task, và cách lấy UserId của người nhận.



Nhóm C — Bình luận và mention
- CreateCommentHandler.cs
- Entity Comment và quan hệ Comment–Task, nếu chưa thể hiện rõ trong handler.
- Các file xử lý mention trong bình luận task, nếu có.
- Mã hiện tại nhận sự kiện mention chat và phát NOTIFICATION_RECEIVED_EVENT ở frontend, nếu cần truy vết luồng realtime.
Mục tiêu: gửi đúng người được nhắc tên hoặc người liên quan, tránh thông báo trùng.