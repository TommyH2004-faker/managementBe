# HƯỚNG DẪN TÍCH HỢP FRONTEND - HỆ THỐNG THÔNG BÁO (NOTIFICATION)

Tài liệu này tổng kết toàn bộ các thay đổi backend đã thực hiện và mô tả chi tiết các trường dữ liệu, API endpoints, sự kiện SignalR Realtime để phục vụ việc xây dựng trang thông báo (Notification Page) và chuông thông báo (Notification Bell).

---

## I. TỔNG KẾT CÁC CÔNG VIỆC BACKEND ĐÃ THỰC HIỆN

1. **Hạ tầng Notification (Database & Realtime)**:
   - Thêm cột `TaskId` (UUID, nullable) và index vào bảng `Notifications`.
   - Đã tạo và áp dụng Migration `20261027140339_AddTaskIdToNotification`.
   - Cập nhật `NotificationDto`, `NotificationItem`, và `NotificationRepository` để trả về `TaskId`.
   - Tạo `INotificationService` và `NotificationService` dùng chung: tự động map `EmployeeId -> UserId`, lưu DB và bắn realtime SignalR.

2. **Phân công & Trạng thái Task (Clean Architecture Events)**:
   - `CreateTaskCommandHandler`: Bắn `TaskAssignedEvent` khi tạo task có người thực hiện.
   - `AssignTaskCommandHandle`: Bắn `TaskAssignedEvent` khi thêm hoặc khôi phục assignee.
   - `MoveTaskCommandHandler`: Bắn `TaskMovedEvent` khi chuyển cột/trạng thái task.
   - `TaskAssignedEventHandler` & `TaskMovedEventHandler`: Tự động gửi thông báo phân công hoặc cập nhật tiến độ tới đúng tài khoản.

3. **Bình luận & Mention**:
   - `TaskComment`: Thêm phương thức `AddMention(Guid employeeId)` và lưu vào bảng `CommentMentions`.
   - `CommentController`: Cập nhật `CreateCommentRequest` nhận danh sách `MentionedEmployeeIds`.
   - `CreateCommentHandler`: Lưu bình luận + mention và bắn `TaskCommentAddedEvent`.
   - `TaskCommentAddedEventHandler`: Gửi thông báo `Mention` cho người được tag và gửi thông báo `Comment` cho những người liên quan (Reporter + Assignees). **Đã có cơ chế lọc bỏ người vừa comment và loại trừ người được tag để không bị nhận trùng thông báo**.

---

## II. DANH SÁCH API ENDPOINTS

Base URL: `/api/notifications`  
Yêu cầu Header: `Authorization: Bearer <access_token>`

### 1. Lấy danh sách thông báo (Phân trang)
- **Endpoint**: `GET /api/notifications`
- **Query Parameters**:
  | Tham số | Kiểu | Mặc định | Mô tả |
  |---|---|---|---|
  | `kind` | `string` | `"general"` | Bộ lọc: `"general"` (thông báo chung/task) hoặc `"mention"` (thông báo nhắc tên). |
  | `page` | `int` | `1` | Số trang (tối thiểu 1). |
  | `pageSize` | `int` | `20` | Số lượng item mỗi trang (tối đa 50). |

- **Response Payload (`NotificationPage`)**:
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "type": "Assignment",
      "title": "Phân công công việc mới",
      "content": "Bạn đã được phân công vào task 'Thiết kế giao diện Dashboard'.",
      "conversationId": null,
      "messageId": null,
      "taskId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "senderName": "Nguyễn Văn A",
      "createdAt": "2026-10-27T14:15:30.123Z",
      "isRead": false
    }
  ],
  "total": 42
}
```

---

### 2. Lấy số lượng thông báo chưa đọc (Unread Count)
- **Endpoint**: `GET /api/notifications/unread-count`
- **Mục đích**: Hiển thị badge số đỏ trên icon chuông thông báo và từng tab (Chung / Nhắc tên).
- **Response Payload (`UnreadCountDto`)**:
```json
{
  "general": 5,
  "mention": 2
}
```
> **Ghi chú trên FE**: Tổng số badge chuông = `general + mention`.

---

### 3. Đánh dấu một thông báo đã đọc
- **Endpoint**: `POST /api/notifications/{id}/read`
- **URL Parameters**: `id` (GUID của thông báo)
- **Response**: `200 OK` (hoặc Result success)

---

### 4. Đánh dấu tất cả thông báo đã đọc
- **Endpoint**: `POST /api/notifications/read-all`
- **Query Parameters**:
  | Tham số | Kiểu | Mô tả |
  |---|---|---|
  | `kind` | `string` | Tùy chọn: `"general"` hoặc `"mention"`. Nếu không truyền sẽ đánh dấu đọc theo nhóm general. |
- **Response**: `200 OK` (hoặc Result success)

---

### 5. API Tạo bình luận (Kèm Mention)
- **Endpoint**: `POST /api/v1/tasks/{taskId}/comments`
- **Request Body**:
```json
{
  "content": "Chào @Nguyễn Văn B, bạn kiểm tra lại API phần này nhé!",
  "mentionedEmployeeIds": [
    "5a7d5668-3691-450f-a9cb-b20fb1410111"
  ]
}
```

---

## III. CHI TIẾT CÁC TRƯỜNG DỮ LIỆU (DATA MODEL CHO FE)

### 1. `NotificationDto` (Phần tử trong danh sách thông báo)
| Tên trường | Kiểu dữ liệu | Nullable | Ý nghĩa & Hướng dẫn sử dụng trên Frontend |
|---|---|:---:|---|
| `id` | `string (UUID)` | Không | ID của thông báo (dùng để gọi API `markRead`). |
| `type` | `string` | Không | Loại thông báo: `"Assignment"`, `"Task"`, `"Comment"`, `"Mention"`, `"Message"`, `"System"`. Dùng để hiển thị badge/icon tương ứng. |
| `title` | `string` | Không | Tiêu đề thông báo. |
| `content` | `string` | Không | Nội dung xem trước của thông báo. |
| `conversationId` | `string (UUID)` | Có | ID cuộc trò chuyện. Có giá trị khi thông báo đến từ Chat. |
| `messageId` | `string (UUID)` | Có | ID tin nhắn liên quan trong cuộc trò chuyện. |
| `taskId` | `string (UUID)` | Có | **ID của Task**. Có giá trị khi thông báo là Task, Phân công (Assignment), Bình luận (Comment), hoặc Mention trong Task. Dùng để click mở modal hoặc điều hướng tới task. |
| `senderName` | `string` | Có | Tên đầy đủ của người thực hiện hành động (người giao việc, người bình luận, người nhắc tên). |
| `createdAt` | `string (ISO 8601)` | Không | Thời gian thông báo dạng UTC (FE hiển thị format thời gian tương đối: *5 phút trước*, *hôm qua*...). |
| `isRead` | `boolean` | Không | Trạng thái đã đọc (`true` = đã đọc, `false` = chưa đọc - in đậm/hiển thị chấm xanh). |

---

### 2. Các giá trị của `type` (`NotificationType`) và Icon khuyến nghị trên FE:
| Type | Tên hiển thị | Hành động khi Click | Icon khuyến nghị |
|---|---|---|---|
| `"Assignment"` | Phân công công việc | Mở Task Drawer/Modal với `taskId` | 👤 UserPlus / ClipboardCheck |
| `"Task"` | Cập nhật công việc | Mở Task Drawer/Modal với `taskId` | 📋 Task / RefreshCw |
| `"Comment"` | Bình luận mới | Mở Task Drawer/Modal với `taskId` và focus tab Bình luận | 💬 MessageSquare |
| `"Mention"` | Được nhắc tên | Nếu có `taskId`: mở Task và focus comment.<br>Nếu có `conversationId`: mở Chat. | 🔔 AtSign |
| `"Message"` | Tin nhắn mới | Mở hộp thoại chat `conversationId` | ✉️ Mail / Send |
| `"System"` | Hệ thống | Mở chi tiết thông báo hệ thống | ⚙️ Bell / Info |

---

## IV. TÍCH HỢP SIGNALR REALTIME CHO FE

### 1. Kết nối Hub
- **Hub URL**: `/hubs/chat` (Backend dùng chung hub realtime cho cả Chat và Notification).
- Cần đính kèm JWT token vào connection query hoặc accessTokenFactory:
```typescript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://<backend-url>/hubs/chat", {
    accessTokenFactory: () => authService.getAccessToken()
  })
  .withAutomaticReconnect()
  .build();

await connection.start();
```

### 2. Lắng nghe sự kiện thông báo mới
Tên sự kiện: **`NotificationReceived`**

```typescript
export interface NotificationItem {
  id: string;
  type: string;
  title: string;
  content: string;
  conversationId: string | null;
  messageId: string | null;
  taskId: string | null;
  senderId: string | null;
  senderName: string | null;
  createdAt: string;
}

connection.on("NotificationReceived", (item: NotificationItem) => {
  console.log("Thông báo mới nhận được realtime:", item);

  // 1. Tăng badge số lượng chưa đọc (Unread Count)
  if (item.type === "Mention") {
    unreadCount.mention += 1;
  } else {
    unreadCount.general += 1;
  }

  // 2. Chèn thông báo mới vào đầu danh sách đang hiển thị
  notificationsList.unshift({
    ...item,
    isRead: false
  });

  // 3. Hiển thị Toast thông báo góc màn hình
  toast.info(`${item.title}: ${item.content}`);
});
```

---

## V. HƯỚNG DẪN XÂY DỰNG TRANG NOTIFICATION TRÊN FRONTEND

### 1. Cấu trúc Tab khuyến nghị:
- **Tab 1: Tất cả / Chung (`kind="general"`)**: Chứa thông báo Task, Phân công, Bình luận, Tin nhắn.
- **Tab 2: Được nhắc tên (`kind="mention"`)**: Chứa thông báo bạn được `@mention` trong Chat hoặc trong Bình luận công việc.

### 2. Hành vi khi người dùng click vào một thông báo:
```typescript
const handleNotificationClick = async (notif: NotificationDto) => {
  // 1. Gọi API đánh dấu đã đọc nếu chưa đọc
  if (!notif.isRead) {
    await markAsReadApi(notif.id);
    notif.isRead = true;
  }

  // 2. Điều hướng theo ngữ cảnh dữ liệu
  if (notif.taskId) {
    // Điều hướng hoặc mở Task Modal
    openTaskDetailModal(notif.taskId);
  } else if (notif.conversationId) {
    // Điều hướng tới phòng Chat
    navigate(`/chat/${notif.conversationId}?messageId=${notif.messageId || ""}`);
  }
};
```

### 3. Nút "Đánh dấu tất cả đã đọc":
- Gọi `POST /api/notifications/read-all?kind=${currentTab}`.
- Reset `unreadCount` tương ứng về 0 và cập nhật `isRead = true` cho toàn bộ danh sách trên giao diện.
