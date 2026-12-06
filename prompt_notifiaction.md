# TASK: HOÀN THIỆN HỆ THỐNG NOTIFICATION MH EPM THEO BÁO CÁO AUDIT 25/11/2026

## 1. MỤC TIÊU

Hoàn thiện hệ thống Notification hiện tại của dự án MH EPM dựa trên báo cáo Audit ngày 25/11/2026.

Đây là dự án đã có sẵn:
- Backend ASP.NET Core / C#.
- Frontend React / TypeScript.
- Database và các Entity liên quan.
- SignalR.
- Notification Service và Event Handler.
- Notification Settings.
- Activity Log / Audit Log.

**Không xây dựng lại từ đầu. Không thay thế toàn bộ hệ thống hiện tại.**

Mục tiêu triển khai:

1. Khắc phục lỗi bảo mật và phân quyền người nhận Notification.
2. Đảm bảo Notification được gửi đúng người, đúng sự kiện, không gửi trùng.
3. Hoàn thiện hiển thị, lọc, điều hướng và trạng thái đã đọc trên Frontend.
4. Đơn giản hóa Notification Settings theo phương án A.
5. Giữ nguyên đúng hai tab: **Thông báo** và **Mention**.
6. Giữ Notification và Activity Log là hai hệ thống độc lập nhưng nhất quán về sự kiện.
7. Bổ sung Notification có chọn lọc cho Checklist và Attachment theo quyết định mới.
8. Kiểm thử Backend, Frontend, realtime và các nghiệp vụ liên quan trước khi kết thúc.

---

## 2. NGUYÊN TẮC BẮT BUỘC TRƯỚC KHI TRIỂN KHAI

Trước khi sửa code:

1. Đọc và phân tích toàn bộ cấu trúc Backend, Frontend liên quan đến Notification.
2. Đọc Entity, DTO, API, Service, Event Handler, SignalR, Notification Settings và Activity Log hiện có.
3. Xác định chính xác luồng phát sinh sự kiện, nơi tạo Notification, nơi xác định người nhận và nơi cập nhật trạng thái đã đọc.
4. Đối chiếu với báo cáo Audit và yêu cầu trong prompt này.
5. Lập danh sách file cần sửa, lý do sửa và rủi ro ảnh hưởng.
6. Không tự ý thay đổi nghiệp vụ đã được xác định trong prompt.
7. Không tạo thêm hệ thống Notification song song.
8. Không tự ý tạo bảng, Entity, API, DTO hoặc cơ chế mới nếu hệ thống hiện tại đã có thành phần đáp ứng được yêu cầu.

**Ưu tiên tái sử dụng kiến trúc hiện tại. Chỉ bổ sung hoặc chỉnh sửa tối thiểu khi thực sự cần thiết.**

### Các thành phần cần ưu tiên kiểm tra

Backend:
- Notification Entity.
- NotificationRecipient.
- NotificationService.
- NotificationSettingPolicy.
- NotificationNotifier.
- Notification Event Handlers.
- ChatHub / SignalR.
- TaskNotificationRecipientResolver.
- TaskChangeNotificationHandler.
- DeadlineNotificationService.
- NotificationsController.
- GetSystemNotificationsQueryHandler.
- SendMessageCommandHandler.
- RemoveProjectMemberCommandHandler.
- DeduplicationKey và các unique filtered index.

Frontend:
- src/types/notifications.ts.
- NotificationItem.tsx.
- NotificationFilters.tsx.
- Notification page / Notification components.
- Header notification badge.
- SignalR notification listener.
- Notification API / Service.
- src/views/settings/Settings.tsx.
- React Router và các trang Project, Kanban, Task Detail, Chat.

Tên file có thể khác trong repository. Hãy tìm đúng file thực tế, không tự tạo file trùng chức năng.

---

## 3. QUY ĐỊNH NGHIỆP VỤ NOTIFICATION

### 3.1. Giữ nguyên hai tab

Chỉ có hai tab:

- **Thông báo**
- **Mention**

Không tạo thêm tab:
- Project.
- Task.
- Deadline.
- Activity.
- Comment.

Mọi loại Notification được phân loại vào một trong hai tab hiện tại.

### 3.2. Tab Thông báo

Bao gồm các sự kiện nghiệp vụ:

**Task**
- TASK_CREATED.
- TASK_UPDATED.
- TASK_DELETED.
- TASK_MOVED.
- TASK_ASSIGNED.
- TASK_UNASSIGNED.
- TASK_APPROVED.
- TASK_REJECTED.
- COMMENTED.
- REPLIED.
- TASK_DUE_SOON.
- TASK_OVERDUE.

**Project**
- PROJECT_MEMBER_ADDED.
- PROJECT_MEMBER_REMOVED.
- PROJECT_STATUS_CHANGED.
- PROJECT_UPDATED.
- PROJECT_DUE_SOON.
- PROJECT_OVERDUE.

**Checklist và Attachment (đã quyết định khôi phục có chọn lọc)**
- Checklist hoàn thành.
- Checklist bỏ hoàn thành.
- Attachment được thêm vào Task.

Các sự kiện trên phải được đưa vào tab Thông báo, không được đưa sang Mention.

### 3.3. Tab Mention

Chỉ bao gồm:

- TASK_MENTIONED.
- TASK_REPLY_MENTIONED (nếu hệ thống hiện tại có mã riêng; nếu đang dùng chung TASK_MENTIONED thì phải giữ tương thích).
- CHAT_MENTIONED.

Bao gồm:
- @Mention trong Task Comment.
- @Mention trong Task Reply.
- @Mention trong Chat.

Không được phân loại Chat Mention thành Message hoặc System nếu Backend không có loại tương ứng.

### 3.4. Ma trận quyết định Notification và Activity Log

Phải triển khai đúng bảng sau:

| Sự kiện | Notification | Activity Log |
|---|---|---|
| Task Created | Có | Có |
| Task Updated (thay đổi quan trọng) | Có | Có |
| Task Deleted | Có | Có |
| Task Moved (đổi trạng thái nghiệp vụ thực tế) | Có | Có |
| Task Assigned | Có | Có |
| Task Unassigned | Có | Có |
| Task Approved | Có | Có |
| Task Rejected | Có | Có |
| Task Comment | Có | Có |
| Task Reply | Có | Có |
| Task Comment Mention | Mention | Có |
| Task Reply Mention | Mention | Có |
| Chat Mention | Mention | Theo cơ chế hiện tại |
| Task Due Soon | Có | Theo cơ chế hiện tại |
| Task Overdue | Có | Theo cơ chế hiện tại |
| Project Member Added | Có | Có |
| Project Member Removed | Có | Có |
| Project Status Changed | Có | Có |
| Project Updated | Có | Có |
| Project Due Soon | Có | Theo cơ chế hiện tại |
| Project Overdue | Có | Theo cơ chế hiện tại |
| Checklist hoàn thành | Có | Có |
| Checklist bỏ hoàn thành | Có | Có |
| Attachment Added | Có | Có |
| Attachment Deleted | Không | Có |
| Label Added | Không | Có |
| Label Removed | Không | Có |
| Dependency Changed | Không | Có |

**Lưu ý quan trọng:**

- Notification và Activity Log là hai luồng độc lập.
- Không được dùng việc có hoặc không có Notification để quyết định có ghi Activity Log hay không.
- Các sự kiện được quy định chỉ ghi Activity Log vẫn phải hoạt động đầy đủ.
- Không được xóa hoặc làm mất lịch sử Activity Log khi chỉnh sửa Notification.
- Không khôi phục Notification cho Label Added/Removed, Attachment Deleted và Dependency Changed.
- Không gửi Notification cho những thay đổi Checklist không liên quan đến việc hoàn thành/bỏ hoàn thành, nếu có các thao tác khác trong hệ thống.

---

## 4. QUY TẮC TASK_UPDATED, TASK_MOVED VÀ COMMENT

### 4.1. TASK_UPDATED

Chỉ gửi Notification khi có thay đổi quan trọng:

- Title.
- Deadline.
- Assignee.
- Priority.
- Trạng thái nghiệp vụ thực tế.

Không gửi Notification TASK_UPDATED cho:
- Description hoặc metadata không quan trọng.
- Checklist.
- Label.
- Attachment.
- Dependency.
- Các thay đổi giao diện hoặc thao tác không làm thay đổi nghiệp vụ.

Phải so sánh giá trị trước và sau khi cập nhật.

Không gửi Notification nếu dữ liệu thực tế không thay đổi.

Nếu cùng một thao tác đã tạo Notification chuyên biệt như TASK_ASSIGNED, TASK_APPROVED hoặc TASK_REJECTED thì không tạo thêm TASK_UPDATED trùng lặp cho cùng nội dung nghiệp vụ.

### 4.2. TASK_MOVED

Chỉ gửi Notification khi Task thực sự chuyển trạng thái nghiệp vụ.

Không gửi Notification khi:
- Kéo thả đổi vị trí Task trong cùng một cột.
- Sắp xếp lại thứ tự Task.
- Thay đổi vị trí hiển thị nhưng không đổi trạng thái nghiệp vụ.

Tránh gửi trùng TASK_MOVED với TASK_APPROVED hoặc TASK_REJECTED.

### 4.3. COMMENTED VÀ REPLIED

Đây là hai sự kiện cần giữ Notification.

- Tạo Comment: phát sinh COMMENTED.
- Trả lời Comment: phát sinh REPLIED.
- @Mention trong Comment hoặc Reply: phát sinh Mention riêng.

**Quy tắc chống trùng Comment và Mention:**

Nếu một người vừa:
- Là người được @Mention.
- Đồng thời thuộc nhóm người nhận Notification COMMENTED hoặc REPLIED.

Thì người đó chỉ nhận Mention, không nhận thêm COMMENTED hoặc REPLIED cho cùng một nội dung.

Những người nhận Comment/Reply hợp lệ khác vẫn nhận Notification bình thường.

Ví dụ:
- A tạo Comment và @Mention B.
- B nhận Mention trong tab Mention.
- C là người liên quan hợp lệ khác nhận COMMENTED trong tab Thông báo.
- Không gửi hai Notification trùng nội dung cho B.

Quy tắc này áp dụng tương tự cho Reply.

---

## 5. KHÔI PHỤC NOTIFICATION CHECKLIST VÀ ATTACHMENT

Đây là thay đổi mới so với quyết định S9 trước đó. Chỉ khôi phục đúng phạm vi dưới đây.

### 5.1. Checklist

Khôi phục Notification cho hai hành động:

- Checklist item được đánh dấu hoàn thành.
- Checklist item được bỏ đánh dấu hoàn thành.

Yêu cầu:
- Xác định chính xác sự kiện thay đổi trạng thái hoàn thành.
- Không gửi Notification khi chỉ sửa tên hoặc nội dung checklist item.
- Không gửi Notification khi thêm hoặc xóa checklist item nếu không thuộc hai hành động trên.
- Không gửi Notification nếu trạng thái trước và sau giống nhau.
- Không gửi Notification cho chính người thực hiện.
- Chọn người nhận theo quyền truy cập và quan hệ hợp lệ với Project/Task.
- Không tạo Notification trùng khi một thao tác phát sinh nhiều Event.
- Vẫn ghi Activity Log theo cơ chế hiện tại.

Sử dụng cơ chế Notification hiện tại nếu có thể. Không tự ý tạo một hệ thống Event hoặc Notification riêng cho Checklist.

### 5.2. Attachment

Khôi phục Notification duy nhất cho:

- Attachment được thêm vào Task.

Không khôi phục Notification cho:

- Attachment bị xóa.

Yêu cầu:
- Khi thêm Attachment thành công mới phát sinh Notification.
- Không phát Notification trước khi thao tác lưu thành công.
- Không phát Notification khi upload thất bại.
- Loại trừ người thực hiện.
- Chọn đúng người nhận hợp lệ.
- Chống gửi trùng.
- Không làm ảnh hưởng chức năng upload/download/delete hiện tại.
- Attachment Deleted vẫn chỉ ghi Activity Log.

### 5.3. Không khôi phục các sự kiện còn lại

Các sự kiện sau vẫn chỉ ghi Activity Log:

- TASK_LABEL_ADDED.
- TASK_LABEL_REMOVED.
- TASK_DEPENDENCY_CHANGED.
- ATTACHMENT_DELETED.
- Những thay đổi Checklist không thuộc hoàn thành/bỏ hoàn thành.

Không khôi phục TaskPriorityChangedEvent hoặc TaskDueDateChangedEvent nếu hệ thống đã gộp các thay đổi này vào TaskUpdatedEvent.

Không khôi phục TASK_COMPLETED IsApproved=false nếu đã bị loại bỏ trong quyết định trước đó.

---

## 6. BACKEND – CÁC HẠNG MỤC CẦN SỬA

### 6.1. Bảo mật API GET /api/notifications/system

Kiểm tra:

- NotificationsController.cs.
- GetSystemNotificationsQueryHandler.cs.
- Các Permission/Authorization Policy liên quan.

Yêu cầu:

1. Chỉ Admin hoặc tài khoản có quyền phù hợp mới được truy cập System Notifications.
2. Người dùng thông thường không có quyền phải nhận HTTP 403.
3. Không được chỉ kiểm tra quyền ở Frontend.
4. Controller và Query Handler phải bảo đảm quyền truy cập theo kiến trúc hiện tại.
5. Không để lộ Notification của Company cho tài khoản không đủ quyền.
6. Không để lộ Private Chat Mention.
7. Không để lộ danh sách NotificationRecipient hoặc dữ liệu người nhận không thuộc phạm vi được phép.
8. Không làm thay đổi API Notification cá nhân nếu không cần thiết.

Viết test cho cả trường hợp có quyền và không có quyền.

### 6.2. TaskNotificationRecipientResolver

Kiểm tra toàn bộ logic xác định người nhận:

Các nhóm người nhận hiện tại cần xem xét:
- Reporter.
- Project Manager.
- Active Assignees.
- Active Watchers.

Yêu cầu:

1. Kiểm tra Project Membership còn hiệu lực.
2. Project Manager phải hợp lệ và còn quyền trong Project.
3. Assignee phải là người hợp lệ, còn hoạt động và có quyền liên quan.
4. Watcher phải còn hoạt động và còn quan hệ hợp lệ.
5. Reporter phải tuân thủ chính sách nhận Notification hiện tại.
6. Loại trừ Actor (người thực hiện sự kiện).
7. Loại trừ thành viên đã bị vô hiệu hóa hoặc bị remove khỏi Project đối với các Notification phát sinh trong tương lai.
8. Loại bỏ recipient trùng lặp khi một người có nhiều vai trò.

**Ngoại lệ bắt buộc:**

Không áp dụng bộ lọc Active Project Membership một cách máy móc cho:
- PROJECT_MEMBER_REMOVED.
- TASK_UNASSIGNED phát sinh do thao tác remove member.

Người vừa bị xóa khỏi Project vẫn phải có cơ hội nhận Notification thông báo việc bị xóa hoặc việc được gỡ khỏi Task.

Phải thiết kế thứ tự xử lý phù hợp để không làm mất người nhận trước khi tạo Notification.

### 6.3. RemoveProjectMemberCommandHandler

Kiểm tra quy trình remove member:

1. Khi remove thành viên, xử lý các Task Assignee liên quan.
2. Vô hiệu hóa hoặc hủy quan hệ TaskWatcher liên quan theo cơ chế hiện có.
3. Không xóa vật lý lịch sử Watcher nếu hệ thống cần lưu lịch sử.
4. Không ảnh hưởng các Project khác.
5. Không thay đổi Project Manager ngoài ý muốn.
6. Notification PROJECT_MEMBER_REMOVED phải đến được người vừa bị remove nếu nghiệp vụ hiện tại yêu cầu.
7. Notification TASK_UNASSIGNED do thao tác remove member phải được xử lý đúng.
8. Đảm bảo thứ tự thao tác và transaction không làm mất recipient trước khi Notification được tạo.

### 6.4. SendMessageCommandHandler – Chat Mention

Hiện tại Chat Mention có thể đang tự tạo Notification trực tiếp và bỏ qua NotificationService/Policy.

Cần kiểm tra và điều chỉnh:

1. Không tạo một hệ thống Chat Notification độc lập.
2. Sử dụng NotificationService hoặc cơ chế chung hiện tại.
3. Áp dụng MentionNotificationEnabled.
4. Loại trừ người gửi.
5. Loại bỏ recipient ID trùng nhau.
6. Chỉ gửi Mention cho người được tag hợp lệ.
7. Không gửi cho người không có quyền truy cập cuộc hội thoại.
8. Duy trì chính xác Message, Chat, SignalR và transaction.
9. Không làm hỏng chức năng gửi tin nhắn.
10. Giữ đúng NotificationType hiện có hoặc bổ sung CHAT_MENTIONED nếu cần và tương thích với Backend/Frontend.

Nếu bổ sung notificationCode CHAT_MENTIONED, phải bảo đảm Frontend phân loại vào tab Mention.

### 6.5. NotificationSettingPolicy

Kiểm tra và sửa mapping giữa Setting và Notification Code.

Không dùng điều kiện prefix PROJECT_ một cách máy móc vì Project Deadline phải sử dụng TaskReminderEnabled, không phải ProjectNotificationEnabled.

Mapping bắt buộc:

**ProjectNotificationEnabled**
- PROJECT_STATUS_CHANGED.
- PROJECT_UPDATED.

Không áp dụng cho:
- PROJECT_MEMBER_ADDED.
- PROJECT_MEMBER_REMOVED.
- PROJECT_DUE_SOON.
- PROJECT_OVERDUE.

**TaskReminderEnabled**
- TASK_DUE_SOON.
- TASK_OVERDUE.
- PROJECT_DUE_SOON.
- PROJECT_OVERDUE.

**MentionNotificationEnabled**
- TASK_MENTIONED.
- TASK_REPLY_MENTIONED nếu có mã riêng.
- CHAT_MENTIONED.

Các Notification nghiệp vụ khác không thuộc ba nhóm trên phải tiếp tục hoạt động theo chính sách hiện có, không được vô tình bị tắt do thiếu mapping.

Checklist và Attachment Added cũng không được vô tình bị ảnh hưởng bởi các setting trên nếu không có quy định riêng.

Không tạo thêm toggle cho Checklist hoặc Attachment.

### 6.6. TaskChangeNotificationHandler – TASK_CREATED

Kiểm tra cách gửi Notification khi tạo Task.

Yêu cầu:

1. Không broadcast TASK_CREATED cho toàn bộ thành viên Project một cách không cần thiết.
2. Nếu người tạo không phải Project Manager, ưu tiên Project Manager làm người nhận chính theo chính sách hiện tại.
3. Loại trừ Actor.
4. Nếu người tạo là Project Manager thì không gửi Notification cho chính họ.
5. Không gửi trùng với TASK_ASSIGNED.
6. Nếu Task được tạo kèm Assignee, phải kiểm tra luồng Assignment để tránh gửi hai thông báo không cần thiết.
7. Kiểm tra cả luồng tạo Task có Assignee và không có Assignee.
8. Không tạo Notification nếu không có recipient hợp lệ.

Không thay đổi nghiệp vụ tạo Task hiện tại.

### 6.7. DeadlineNotificationService

Kiểm tra cả Task Deadline và Project Deadline.

Yêu cầu:

1. Dùng NotificationSettingPolicy để kiểm tra setting.
2. Task Deadline và Project Deadline đều sử dụng TaskReminderEnabled.
3. Sender phải là System theo mô hình hiện tại.
4. Không tạo User giả làm người gửi.
5. Giữ DeduplicationKey.
6. Giữ unique filtered index hiện tại nếu đang có.
7. Không gửi trùng khi job chạy lại.
8. Không gửi lặp mỗi 60 giây nếu cùng một deadline và cùng một loại cảnh báo đã được phát.
9. PROJECT_OVERDUE cần có cơ chế deduplication phù hợp theo ngày hoặc chu kỳ nghiệp vụ hiện tại.
10. Không gửi cho Task đã Done, Deleted hoặc Archived.
11. Không gửi cho Project đã Completed hoặc Cancelled.
12. Kiểm tra các điều kiện thời gian, timezone và trạng thái hiện tại.
13. Không làm mất Notification lịch sử.

---

## 7. FRONTEND – HOÀN THIỆN HIỂN THỊ NOTIFICATION

### 7.1. Đồng bộ Type với Backend

Kiểm tra:

src/types/notifications.ts

Đảm bảo TypeScript Type phản ánh đúng API Response và Backend Notification Type.

Kiểm tra các nhóm:
- Task.
- Assignment.
- Comment.
- Reply.
- Mention.
- Project.
- Deadline.
- Checklist.
- Attachment.
- Chat Mention.

Không tự ý giữ Message/System nếu Backend không có các loại đó.

Nếu có notificationCode hoặc metadata thì phải đồng bộ đúng kiểu.

Các metadata cần kiểm tra:
- projectId.
- taskId.
- boardId.
- conversationId.
- notificationCode.

Không được tự giả định Backend trả về field mà thực tế không có.

### 7.2. NotificationItem.tsx

Hoàn thiện hiển thị:

1. Có icon phù hợp theo nhóm sự kiện:
   - Task.
   - Assignment.
   - Comment/Reply.
   - Mention.
   - Project.
   - Deadline.
   - Checklist.
   - Attachment.
2. Nội dung hiển thị bằng tiếng Việt dễ hiểu.
3. Không hiển thị raw enum hoặc notificationCode cho người dùng.
4. Hiển thị Actor phù hợp.
5. Notification do hệ thống phát sinh phải hiển thị tên hệ thống hoặc System theo thiết kế hiện tại.
6. Hiển thị thời gian dễ đọc.
7. Phân biệt trạng thái đã đọc/chưa đọc.
8. Có trạng thái hover và click hợp lý.
9. Không làm mất nội dung quan trọng của Notification.
10. Không hiển thị sai tên người gửi hoặc người được Mention.

### 7.3. NotificationFilters.tsx

Giữ nguyên hai tab chính:

- Thông báo.
- Mention.

Các bộ lọc bên trong phải tương ứng với loại Notification thực tế.

Có thể bổ sung bộ lọc Project/Deadline nếu cấu trúc hiện tại cần thiết, nhưng:
- Không tạo tab mới.
- Không tạo bộ lọc trùng lặp.
- Không hiển thị Message/System nếu Backend không hỗ trợ.
- Không làm sai số lượng Notification của từng tab.

### 7.4. Điều hướng khi click Notification

Kiểm tra React Router hiện tại và sử dụng route có sẵn.

Quy tắc:

- Có taskId: điều hướng đến đúng Task Detail.
- Có projectId: điều hướng đến Project tương ứng.
- Có cả projectId và taskId: mở đúng Project/Kanban và tập trung vào Task.
- Có conversationId: mở đúng cuộc hội thoại Chat.
- Notification không có metadata điều hướng: không được tự tạo URL sai hoặc gây lỗi.

Không tự ý tạo route mới nếu chưa kiểm tra cấu trúc router.

Khi không thể điều hướng:
- Hiển thị thông tin phù hợp.
- Không làm crash ứng dụng.
- Không để click gây lỗi không kiểm soát.

### 7.5. Đồng bộ Badge và Read State

Kiểm tra Header Notification Badge và Notification Page.

Hiện tượng cần tránh:
- Header đã cập nhật nhưng trang Notification chưa cập nhật.
- Trang Notification đã đọc nhưng Badge vẫn còn số cũ.
- Một Notification SignalR làm tăng Badge nhiều lần.
- Reconnect SignalR làm cộng trùng số lượng.

Yêu cầu:

1. Mark as Read cập nhật ngay trên giao diện.
2. Mark All as Read cập nhật ngay Badge.
3. Header và Notification Page phải đồng bộ trạng thái.
4. Dùng shared state hoặc cơ chế event hiện có.
5. Không thêm thư viện state management mới nếu không cần.
6. Nếu SignalR đang hỗ trợ đồng bộ thì tiếp tục tận dụng.
7. Khi SignalR reconnect, refetch dữ liệu cần thiết.
8. Không cộng trùng Notification sau reconnect.
9. Không làm mất Notification nếu đang mất kết nối.
10. Không để hai màn hình có hai nguồn trạng thái mâu thuẫn.

### 7.6. Loading, Empty, Error

Hoàn thiện các trạng thái:

- Loading.
- Empty.
- Error.
- Retry.

Không được âm thầm swallow lỗi khiến người dùng không biết dữ liệu không tải được.

Không để lỗi tải Notification làm crash Header hoặc toàn bộ ứng dụng.

---

## 8. NOTIFICATION SETTINGS – PHƯƠNG ÁN A

Đơn giản hóa Settings, chỉ giữ đúng ba toggle.

Không tạo thêm toggle riêng cho từng loại Task Event, Checklist hoặc Attachment.

### 8.1. Ba Setting bắt buộc

**1. Project Notifications – ProjectNotificationEnabled**

Điều khiển:
- PROJECT_STATUS_CHANGED.
- PROJECT_UPDATED.

Không điều khiển:
- PROJECT_MEMBER_ADDED.
- PROJECT_MEMBER_REMOVED.
- Project Deadline.

**2. Task Reminders – TaskReminderEnabled**

Điều khiển:
- TASK_DUE_SOON.
- TASK_OVERDUE.
- PROJECT_DUE_SOON.
- PROJECT_OVERDUE.

**3. Mention Notifications – MentionNotificationEnabled**

Điều khiển:
- TASK_MENTIONED.
- TASK_REPLY_MENTIONED nếu có.
- CHAT_MENTIONED.

### 8.2. Yêu cầu UI

File cần kiểm tra:

src/views/settings/Settings.tsx

Yêu cầu:

1. Chỉ hiển thị ba toggle trên.
2. Tên hiển thị bằng tiếng Việt.
3. Có mô tả ngắn gọn về tác dụng của từng Setting.
4. Có trạng thái Loading khi lấy dữ liệu.
5. Có trạng thái Saving khi cập nhật.
6. Có thông báo lưu thành công.
7. Có thông báo lỗi khi lưu thất bại.
8. Không cập nhật UI thành công giả khi API thất bại.
9. Dùng API hiện tại nếu đã có.
10. Không tạo thêm bảng hoặc API không cần thiết.

### 8.3. Backend Settings

- Giữ nguyên các property hiện có.
- GET/PUT chỉ xử lý ba toggle cần thiết.
- Không tự ý xóa property cũ nếu còn được sử dụng.
- Không thay đổi API contract tùy tiện.
- Kiểm tra default setting cho tài khoản mới trước khi thay đổi.
- Tắt một setting không được xóa Notification lịch sử.
- Khi bật lại setting, chỉ áp dụng cho Notification phát sinh sau đó, trừ khi nghiệp vụ hiện tại quy định khác.

---

## 9. ACTIVITY LOG – BẢO TOÀN TÍNH ĐỘC LẬP

Activity Log phải tiếp tục hoạt động độc lập với Notification.

Các sự kiện sau vẫn phải được ghi Activity Log dù không có Notification:

- Attachment Deleted.
- Label Added.
- Label Removed.
- Dependency Changed.
- Checklist các thao tác không thuộc hoàn thành/bỏ hoàn thành.

Các sự kiện Checklist hoàn thành/bỏ hoàn thành và Attachment Added vừa có Notification vừa có Activity Log.

Không được:
- Xóa Activity Log cũ.
- Dùng Notification làm nguồn thay thế Activity Log.
- Gộp hai hệ thống thành một.
- Làm mất thông tin Actor, thời gian hoặc đối tượng thay đổi.
- Tạo hai bản ghi Activity Log cho một thao tác chỉ vì bổ sung Notification.

Sau khi triển khai, kiểm tra lại các màn hình Activity Log hiện có để bảo đảm không bị ảnh hưởng.

---

## 10. KẾ HOẠCH TRIỂN KHAI THEO GIAI ĐOẠN

Không triển khai tất cả trong một lần thiếu kiểm soát.

### GIAI ĐOẠN 0 – AUDIT SOURCE CODE

Thực hiện:

1. Đọc toàn bộ các file liên quan.
2. Vẽ lại luồng tạo Notification.
3. Xác định các Event đang hoạt động.
4. Xác định nơi tạo Recipient.
5. Xác định nơi áp dụng Setting Policy.
6. Xác định luồng SignalR.
7. Xác định API và Frontend đang sử dụng.
8. Đối chiếu từng lỗi trong báo cáo Audit.

Đầu ra:
- Danh sách lỗi xác nhận được.
- Danh sách file cần sửa.
- Đề xuất cách sửa tối thiểu.
- Các rủi ro và phụ thuộc giữa các thành phần.

Không sửa code khi chưa hoàn thành việc kiểm tra này.

### GIAI ĐOẠN 1 – BACKEND

Thứ tự thực hiện:

1. Sửa bảo mật GET System Notifications.
2. Sửa TaskNotificationRecipientResolver.
3. Sửa RemoveProjectMemberCommandHandler.
4. Sửa SendMessageCommandHandler cho Chat Mention.
5. Sửa NotificationSettingPolicy.
6. Sửa TaskChangeNotificationHandler.
7. Sửa DeadlineNotificationService.
8. Khôi phục Notification Checklist hoàn thành/bỏ hoàn thành.
9. Khôi phục Notification Attachment Added.
10. Kiểm tra Comment, Reply và Mention chống trùng.
11. Kiểm tra DeduplicationKey và transaction.

Sau mỗi nhóm thay đổi:
- Build Backend.
- Chạy Unit Test liên quan.
- Chạy Integration Test nếu có.
- Sửa lỗi phát sinh trước khi chuyển sang nhóm tiếp theo.

### GIAI ĐOẠN 2 – FRONTEND

Thứ tự:

1. Đồng bộ notification types.
2. Hoàn thiện NotificationItem.
3. Hoàn thiện NotificationFilters.
4. Sửa điều hướng Notification.
5. Đồng bộ Badge và Read State.
6. Kiểm tra SignalR và reconnect.
7. Hoàn thiện Loading, Empty, Error và Retry.

Sau mỗi nhóm:
- Chạy TypeScript check.
- Chạy ESLint nếu dự án đang cấu hình.
- Build Frontend.
- Kiểm tra các màn hình liên quan.

### GIAI ĐOẠN 3 – NOTIFICATION SETTINGS

1. Kiểm tra Backend GET/PUT Settings.
2. Kiểm tra NotificationSettingPolicy.
3. Hoàn thiện UI ba toggle.
4. Kiểm tra lưu và tải lại Setting.
5. Kiểm tra từng nhóm Notification chịu ảnh hưởng.
6. Kiểm tra Notification không thuộc Setting vẫn hoạt động.

### GIAI ĐOẠN 4 – REGRESSION TEST VÀ HOÀN THIỆN

Kiểm thử toàn bộ luồng nghiệp vụ.

Không kết thúc chỉ vì Build thành công.

Phải kiểm tra cả:
- Backend.
- Frontend.
- Database.
- SignalR.
- Notification Settings.
- Activity Log.
- Điều hướng.
- Phân quyền.
- Chống gửi trùng.

---

## 11. TEST CASE BẮT BUỘC

### 11.1. Security

- User thường gọi GET /api/notifications/system → 403.
- User có quyền phù hợp → truy cập thành công.
- Không leak Company Notification.
- Không leak Private Chat Mention.
- Không leak Recipient của người khác.

### 11.2. Recipient và Project Membership

- Thành viên đang hoạt động nhận Notification theo chính sách.
- Thành viên đã bị remove không nhận Task Notification phát sinh trong tương lai.
- Người vừa bị remove vẫn nhận PROJECT_MEMBER_REMOVED nếu nghiệp vụ yêu cầu.
- Người vừa bị remove vẫn nhận TASK_UNASSIGNED phát sinh từ thao tác remove member.
- Watcher đã bị vô hiệu hóa không tiếp tục nhận Notification.
- Người có nhiều vai trò chỉ nhận một Notification cho cùng một sự kiện.
- Actor không tự nhận Notification của chính hành động mình.

### 11.3. Task Created / Updated / Moved

- Tạo Task không có Assignee.
- Tạo Task có Assignee.
- Creator là Project Manager.
- Creator không phải Project Manager.
- Không gửi trùng TASK_CREATED và TASK_ASSIGNED.
- Đổi Title → có TASK_UPDATED.
- Đổi Deadline → có TASK_UPDATED.
- Đổi Priority → có TASK_UPDATED.
- Đổi Assignee → xử lý TASK_ASSIGNED/TASK_UNASSIGNED đúng.
- Đổi trạng thái nghiệp vụ → có Notification phù hợp.
- Không gửi Notification khi chỉ đổi Description hoặc metadata không quan trọng.
- Kéo Task trong cùng cột → không có TASK_MOVED.
- Chuyển Task sang trạng thái nghiệp vụ khác → có TASK_MOVED nếu không trùng Approve/Reject.

### 11.4. Comment / Reply / Mention

- Tạo Comment → người nhận hợp lệ nhận COMMENTED.
- Tạo Reply → người nhận hợp lệ nhận REPLIED.
- Mention trong Comment → người được tag nhận Mention.
- Mention trong Reply → người được tag nhận Mention.
- Một người vừa được Mention vừa thuộc nhóm nhận Comment → chỉ nhận Mention.
- Những người nhận khác vẫn nhận Comment.
- Không gửi Mention cho chính người gửi.
- Không gửi Mention cho người không có quyền truy cập Task.
- Không tạo Notification trùng cho nhiều lần xử lý cùng Event.

### 11.5. Checklist và Attachment

- Đánh dấu Checklist hoàn thành → có Notification.
- Bỏ đánh dấu Checklist hoàn thành → có Notification.
- Sửa nội dung Checklist → không có Notification.
- Thêm Checklist item → không có Notification.
- Xóa Checklist item → không có Notification.
- Thêm Attachment thành công → có Notification.
- Upload Attachment thất bại → không có Notification.
- Xóa Attachment → không có Notification.
- Không gửi Notification cho Actor.
- Không gửi trùng khi một thao tác phát sinh nhiều Event.
- Các thao tác trên vẫn ghi Activity Log theo ma trận đã quy định.

### 11.6. Label và Dependency

- Label Added → chỉ Activity Log.
- Label Removed → chỉ Activity Log.
- Dependency Changed → chỉ Activity Log.
- Không phát sinh Notification ngoài ý muốn.

### 11.7. Project

- PROJECT_MEMBER_ADDED → có Notification.
- PROJECT_MEMBER_REMOVED → có Notification.
- PROJECT_STATUS_CHANGED → có Notification.
- PROJECT_UPDATED → có Notification.
- Tắt ProjectNotificationEnabled → chỉ tắt Status Changed và Project Updated.
- Project Member Added/Removed vẫn hoạt động khi tắt ProjectNotificationEnabled.

### 11.8. Deadline

- Task Due Soon → có Notification khi TaskReminderEnabled bật.
- Task Overdue → có Notification khi TaskReminderEnabled bật.
- Project Due Soon → có Notification khi TaskReminderEnabled bật.
- Project Overdue → có Notification khi TaskReminderEnabled bật.
- Tắt TaskReminderEnabled → các Deadline Notification trên không được phát sinh.
- Job chạy lại → không tạo Notification trùng.
- Task Done/Deleted/Archived → không gửi Deadline Notification.
- Project Completed/Cancelled → không gửi Deadline Notification.
- Kiểm tra timezone và thời điểm chạy Job.

### 11.9. Chat Mention

- Chat @Mention → có Notification.
- Tắt MentionNotificationEnabled → không tạo Chat Mention Notification.
- Người gửi không nhận Mention của chính mình.
- Người không thuộc cuộc hội thoại không nhận Mention.
- Nhiều lần tag cùng một người trong một Message không tạo nhiều Notification.
- Chat Message vẫn gửi thành công khi Mention Notification bị tắt.

### 11.10. Frontend

- Hai tab Thông báo và Mention hiển thị đúng.
- Comment/Reply nằm trong tab Thông báo.
- Checklist/Attachment Added nằm trong tab Thông báo.
- Task Mention và Chat Mention nằm trong tab Mention.
- Filter không làm sai số lượng.
- Click Notification điều hướng đúng.
- Mark as Read cập nhật Badge ngay.
- Mark All as Read cập nhật Badge ngay.
- SignalR không cộng trùng Badge.
- Reconnect không tạo Notification trùng.
- Loading/Empty/Error/Retry hoạt động.
- Lỗi API Notification không làm crash Header.

### 11.11. Settings

- GET Settings trả đúng ba toggle.
- PUT Settings lưu đúng ba toggle.
- Tắt ProjectNotificationEnabled chỉ ảnh hưởng Project Status Changed và Project Updated.
- Tắt TaskReminderEnabled chỉ ảnh hưởng bốn loại Deadline.
- Tắt MentionNotificationEnabled chỉ ảnh hưởng các loại Mention.
- Notification khác vẫn hoạt động.
- Notification lịch sử không bị xóa khi tắt Setting.
- UI phản ánh đúng trạng thái sau khi tải lại trang.

---

## 12. YÊU CẦU VỀ CODE VÀ PHẠM VI THAY ĐỔI

Bắt buộc tuân thủ:

1. Không rewrite NotificationService nếu không có lý do kỹ thuật rõ ràng.
2. Không rewrite toàn bộ Event Handler.
3. Không thay đổi API contract/DTO tùy tiện.
4. Không tạo bảng Database mới nếu không cần thiết.
5. Không xóa Notification hoặc Activity Log lịch sử.
6. Không thêm tab Notification mới.
7. Không thêm toggle Settings mới ngoài ba toggle đã chốt.
8. Không thêm Email/SMS/Push Notification.
9. Không bật Web Push.
10. Không thêm thư viện Frontend nếu không thực sự cần.
11. Không sửa các module không liên quan.
12. Không hardcode User ID hoặc Project ID.
13. Không bỏ qua Authorization ở Backend.
14. Không swallow Exception.
15. Không dùng cách tạo Notification trực tiếp ở nhiều nơi nếu đã có NotificationService chung.
16. Không làm thay đổi chức năng Task, Project, Chat, Collaboration hoặc Activity Log đang hoạt động.

Nếu phát hiện cần thay đổi Database:
- Giải thích rõ lý do.
- Kiểm tra migration hiện tại.
- Không tự ý xóa dữ liệu.
- Đảm bảo tương thích dữ liệu cũ.

Nếu phát hiện yêu cầu không thể triển khai đúng bằng kiến trúc hiện tại:
- Dừng tại phần đó.
- Nêu rõ nguyên nhân.
- Đưa ra phương án thay đổi tối thiểu.
- Không tự ý mở rộng phạm vi.

---

## 13. BÁO CÁO KẾT QUẢ SAU TRIỂN KHAI

Sau khi hoàn thành, xuất báo cáo theo cấu trúc:

### A. Tổng quan
- Các lỗi Audit đã được xử lý.
- Các hạng mục đã hoàn thành.
- Các hạng mục chưa hoàn thành.

### B. Backend
- Danh sách file đã sửa.
- Nội dung thay đổi từng file.
- Logic Recipient đã sửa.
- Logic Policy đã sửa.
- Logic Deduplication đã sửa.
- Security đã xử lý như thế nào.

### C. Frontend
- Danh sách file đã sửa.
- Những thay đổi UI.
- Điều hướng.
- Badge và Read State.
- SignalR.

### D. Notification Matrix
Xác nhận lại từng sự kiện:
- Có Notification.
- Chỉ Activity Log.
- Tab nhận tương ứng.
- Setting nào điều khiển.

### E. Test Report
Với từng Test Case, ghi:
- PASS.
- FAIL.
- BLOCKED.
- Chưa chạy.

Không được ghi PASS nếu chưa thực sự chạy kiểm thử.

### F. Build Report
- Backend Build.
- Backend Tests.
- Frontend TypeScript Check.
- Frontend Build.
- Các lỗi còn tồn tại.

### G. Rủi ro và việc còn lại
Nêu rõ những phần:
- Chưa triển khai.
- Chưa kiểm thử.
- Phụ thuộc môi trường.
- Cần xác nhận thêm.

---

## 14. LỆNH THỰC THI CUỐI CÙNG

Hãy bắt đầu từ GIAI ĐOẠN 0 – AUDIT SOURCE CODE.

Không sửa code ngay khi chưa hiểu luồng hiện tại.

Sau khi hoàn thành Giai đoạn 0, báo cáo:
- Kiến trúc Notification hiện tại.
- Các lỗi thực tế xác nhận được.
- File cần sửa.
- Phương án sửa tối thiểu.
- Thứ tự triển khai.

Sau đó triển khai tuần tự từng giai đoạn.

Không bỏ qua kiểm thử. Không tự ý thay đổi các quyết định nghiệp vụ trong prompt.

**Ưu tiên tính đúng đắn, bảo mật, không gửi trùng, tương thích hệ thống hiện tại và không làm ảnh hưởng các chức năng đang hoạt động của MH EPM.**