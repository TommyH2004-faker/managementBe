# Luồng nghiệp vụ Chat – EnterpriseTaskManagement

## 0. Định danh (đã chốt)

```
EmployeeProfile ──(UserId)──▶ User.Id ──▶ JWT sub ──▶ ICurrentUser.UserId ──▶ SignalR Context.UserIdentifier
```

- Toàn bộ module chat dùng **UserId**: `ConversationMember.UserId`, `Message.SenderId`, `Conversation.CreatedBy`, `MessageReaction.UserId`, `MessageMention.MentionedUserId`.
- Muốn hiển thị tên/avatar/phòng ban: join `EmployeeProfile` theo `UserId`. Không đặt navigation trong domain chat.
- Frontend chỉ gửi `targetUserId`, `conversationId`, `content`. **Không bao giờ** gửi `currentUserId`.
- SignalR: cấu hình `IUserIdProvider` (hoặc claim mapping) để `Context.UserIdentifier = sub`.

## 1. Bao nhiêu entity là đủ?

| Giai đoạn | Entity | Tính năng |
|---|---|---|
| **MVP** | `Conversation`, `ConversationMember`, `Message` | Direct, group, gửi/nhận, lịch sử, unread, sửa/xóa mềm, reply (chỉ cần cột `ReplyToMessageId`), mute/pin, group theo project |
| Phase 3 | `MessageAttachment`, `MessageReaction`, `MessageMention` | Đính kèm, reaction, @mention |
| Không dùng | `MessageRead`, `MessageDraft` | Unread dùng `LastReadAt` của member; nháp lưu ở client |

Vậy 3 entity là đủ cho MVP chứ không phải cho toàn bộ hệ thống chat.

## 2. Vai trò & ma trận quyền

Vai trò (enum của bạn): `Owner = 1` (người tạo) > `Administrator = 2` > `Member = 3`.
"Manager" = Owner hoặc Administrator (`ConversationMember.IsManager`). Direct: cả hai đều là Member, không có manager.

| Thao tác | Direct | Group / Project / Department |
|---|---|---|
| Gửi tin | Active member | Active member, chưa archive |
| Sửa tin | Người gửi (tin Text, chưa xóa) | Người gửi (tin Text, chưa xóa) |
| Xóa tin | Người gửi | Người gửi hoặc Manager |
| Thêm thành viên, đổi tên, đổi mô tả/avatar | Không cho | Manager |
| Xóa thành viên | Không cho | Owner xóa được Administrator/Member; Administrator chỉ xóa được Member; không ai xóa được Owner |
| Đổi vai trò Administrator/Member | Không cho | Owner |
| Chuyển quyền Owner | Không cho | Owner |
| Archive/Unarchive | Không cho | Owner |
| Rời nhóm | Không cho | Mọi member (Owner rời thì tự chuyển Owner, xem UC-6) |
| Xem lịch sử | Active member, tin có `SentAt >= JoinedAt` | Như Direct |

## Loại conversation (enum của bạn)

| Type | Tạo bằng | Ràng buộc |
|---|---|---|
| `Direct` | `Conversation.CreateDirect(a, b)` | Đúng 2 member, có `DirectKey`, không `ProjectId/DepartmentId` |
| `Group` | `Conversation.CreateGroup(...)` | Không `ProjectId/DepartmentId` |
| `Project` | `Conversation.CreateProjectChat(..., projectId)` | Bắt buộc `ProjectId`; một project có thể có nhiều chat |
| `Department` | `Conversation.CreateDepartmentChat(..., departmentId)` | Bắt buộc `DepartmentId`; `DepartmentId` chỉ là nhãn, thành viên vẫn chọn tường minh trong `ConversationMember` |

## 3. Use case

### UC-1. Mở icon Chat (danh sách hội thoại)

`GET /api/v1/conversations?search=`

1. `userId` lấy từ JWT.
2. Chọn các conversation mà `userId` là member `IsActive = true`, `IsArchived = false`.
3. Với mỗi conversation lấy: last message, `unreadCount`, `memberCount`, pin của riêng user.
4. Direct: tên/avatar = của **người còn lại** (join `EmployeeProfile` theo `UserId`). Group: `Conversation.Name`, `AvatarUrl`.
5. Sắp xếp: `IsPinned DESC, LastActivityAt DESC`.

```csharp
var me = _currentUser.UserId;

var query =
    from m in _db.ConversationMembers
    where m.UserId == me && m.IsActive
    join c in _db.Conversations on m.ConversationId equals c.Id
    where !c.IsArchived
    select new
    {
        c.Id, c.ConversationType, c.Name, c.AvatarUrl, c.ProjectId, c.LastActivityAt,
        m.IsPinned, m.IsMuted,
        LastMessage = _db.Messages
            .Where(x => x.Id == c.LastMessageId)
            .Select(x => new { x.Content, x.SentAt, x.SenderId, x.DeletedAt })
            .FirstOrDefault(),
        UnreadCount = _db.Messages.Count(x =>
            x.ConversationId == c.Id &&
            x.SentAt > (m.LastReadAt ?? m.JoinedAt) &&
            x.SenderId != me &&
            x.DeletedAt == null),
        MemberCount = _db.ConversationMembers.Count(x => x.ConversationId == c.Id && x.IsActive)
    };
```

Direct: truy vấn thêm một lượt cho các id Direct để lấy người còn lại:

```csharp
from om in _db.ConversationMembers
where directIds.Contains(om.ConversationId) && om.UserId != me
join e in _db.EmployeeProfiles on om.UserId equals e.UserId
select new { om.ConversationId, om.UserId, /* FullName, AvatarUrl theo EmployeeProfile của bạn */ };
```

Nếu `LastMessage.DeletedAt != null` thì hiển thị "Tin nhắn đã bị thu hồi". Hiển thị unread dạng `99+` khi quá lớn.

### UC-2. Tìm nhân viên (New Chat / New Group)

`GET /api/v1/employees?search=&departmentId=`

- Chỉ trả nhân viên Active, **loại chính mình**, trả `UserId, FullName, Username, AvatarUrl, DepartmentName`.
- `departmentId` chỉ là filter hiển thị, không phải ranh giới quyền.
- Tìm hội thoại (`/conversations?search=`) và tìm nhân viên là hai API khác nhau.

### UC-3. Tạo/Mở chat 1-1

`POST /api/v1/conversations/direct` body `{ "targetUserId": "..." }`

1. `me = JWT.sub`. Kiểm tra `me != targetUserId`.
2. Kiểm tra target tồn tại và Active (và rule "được phép chat" nếu có).
3. `key = Conversation.BuildDirectKey(me, target)`; tìm conversation theo `DirectKey`.
4. Có rồi: nếu `me` hoặc target đã inactive/archived thì xử lý theo rule, còn không trả conversation cũ.
5. Chưa có: `Conversation.CreateDirect(me, target)`, `Add`, `SaveChanges`.
6. **Race condition:** hai người bấm cùng lúc → unique index `DirectKey` làm một bên lỗi. Bắt `DbUpdateException` (unique violation), query lại theo `DirectKey` và trả conversation hiện có.
7. Realtime: đẩy `ConversationUpdated` tới `user:{target}` để sidebar của target hiện cuộc mới (khi có tin đầu tiên cũng được; chọn một cách và dùng thống nhất).
8. Trả `ConversationDetail`.

### UC-4. Tạo group

`POST /api/v1/conversations/group` body `{ name, type: "Group"|"Project"|"Department", projectId?, departmentId?, memberUserIds[] }`

1. `me = JWT.sub` (backend tự thêm `me`, không phụ thuộc body).
2. Kiểm tra mọi `memberUserIds` tồn tại và Active.
3. `type = Project`: bắt buộc `projectId`; kiểm tra project tồn tại, `me` có quyền, và các member đáp ứng rule project (thường là `ProjectMember`). `type = Department`: bắt buộc `departmentId` và kiểm tra quyền tạo kênh phòng ban. Member **không cần cùng phòng ban**.
4. Gọi factory theo `type`: `CreateGroup` / `CreateProjectChat(…, projectId)` / `CreateDepartmentChat(…, departmentId)` → `me` là **Owner**, còn lại là Member.
5. (Tùy chọn) tạo tin System "A đã tạo nhóm" bằng `Message.CreateSystem`.
6. `SaveChanges` → đẩy `ConversationUpdated` tới `user:{id}` của từng thành viên.
7. Trả `ConversationDetail` kèm members.

### UC-5. Thêm thành viên

`POST /api/v1/conversations/{id}/members` body `{ userIds[] }`

1. Load conversation **kèm Members**.
2. Với từng `userId`: kiểm tra user Active, rule project (nếu có), rồi `conversation.AddMember(me, userId)` (Owner/Administrator; người từng rời sẽ `Rejoin`).
3. Tạo tin System "A đã thêm B", cập nhật `RecordMessage`.
4. `SaveChanges`, rồi:
   - `ConversationUpdated` tới `user:{newMember}` (cuộc mới xuất hiện trong sidebar).
   - `MemberAdded` tới `conversation:{id}`.
   - Nếu người mới đang online, server tự `AddToGroup` cho connection của họ khi họ mở cuộc (UC-9).

### UC-6. Xóa thành viên / Rời nhóm

`DELETE /api/v1/conversations/{id}/members/{userId}`

1. Load conversation kèm Members.
2. `conversation.RemoveMember(me, userId)` (xem ma trận quyền ở mục 2). Nếu `me == userId` thì thực chất là `Leave`.
3. Nếu **Owner** rời: hệ thống **tự chuyển Owner** cho Administrator vào sớm nhất (không có thì Member vào sớm nhất); nếu hết người thì conversation bị archive.
3b. Đổi vai trò: `conversation.ChangeMemberRole(me, userId, Administrator|Member)` (Owner). Chuyển quyền: `conversation.TransferOwnership(me, newOwnerUserId)` (Owner cũ thành Administrator).
4. Tin System "A đã xóa B / B đã rời nhóm" → `SaveChanges`.
5. Realtime: `MemberRemoved` tới `conversation:{id}`; `ConversationRemoved` tới `user:{removed}`; server `RemoveFromGroup` các connection của người đó (cần theo dõi connection theo user, hoặc để client tự `LeaveConversation` khi nhận `ConversationRemoved`; **server vẫn phải kiểm tra member ở mọi lệnh**, không dựa vào việc đã vào SignalR group).

### UC-7. Mở một conversation + lịch sử

`GET /api/v1/conversations/{id}/messages?before={sentAt}&limit=30`

1. Kiểm tra `me` là active member (query nhanh trên `ConversationMembers`). Không phải → 403/404.
2. Lấy member row để biết `JoinedAt`.
3. `WHERE ConversationId = id AND SentAt >= JoinedAt AND SentAt < before ORDER BY SentAt DESC LIMIT 30`.
4. Tin đã xóa: trả `isDeleted = true`, **không trả nội dung**.
5. Reply: join lấy preview tin gốc (cũng ẩn nếu đã xóa).
6. Frontend đảo thứ tự khi hiển thị; kéo lên đầu thì gọi tiếp với `before = SentAt` của tin cũ nhất đang có.

### UC-8. Kết nối SignalR

1. React kết nối `/hubs/chat` với `accessTokenFactory`. Backend đọc token từ query `access_token` trong `JwtBearerEvents.OnMessageReceived` khi path bắt đầu bằng `/hubs`.
2. `OnConnectedAsync`: lấy `userId`, `Groups.AddToGroupAsync(connectionId, "user:{userId}")`. Cập nhật presence (đếm số connection của user).
3. `OnDisconnectedAsync`: giảm đếm; về 0 mới coi là offline.
4. Nhóm `user:{id}` dùng cho: `ConversationUpdated`, `UnreadChanged`, được thêm/xóa khỏi nhóm. **Nhờ nhóm này sidebar luôn cập nhật kể cả với cuộc đang không mở.**

### UC-9. Vào/rời conversation đang mở

- `JoinConversation(id)`: gọi `IsActiveMember(me, id)` qua MediatR; hợp lệ mới `AddToGroupAsync("conversation:{id}")`.
- `LeaveConversation(id)`: `RemoveFromGroupAsync`.
- Nhóm `conversation:{id}` chỉ dùng cho typing và read receipt của cuộc đang mở.

### UC-10. Gửi tin (SignalR)

`connection.invoke("SendMessage", conversationId, content, clientMessageId, replyToMessageId?)`

1. Hub lấy `me` từ `Context.UserIdentifier`, gọi `SendMessageCommand` (Hub không chứa logic).
2. Handler:
   1. Load `Conversation` **không Include Members**; kiểm tra tồn tại và `!IsArchived`.
   2. Kiểm tra `me` là active member bằng query `ConversationMembers.AnyAsync(...)`.
   3. Nếu `clientMessageId` đã tồn tại cho `(conversationId, me)`: **trả lại tin cũ** (idempotent), không tạo mới.
   4. `replyToMessageId` có thì kiểm tra thuộc cùng conversation.
   5. `Message.Create(...)` (validate nội dung ≤ 4000, không rỗng với Text).
   6. `conversation.RecordMessage(message.Id, message.SentAt)`.
   7. `SaveChanges`. **Thất bại → trả lỗi cho sender, không broadcast.**
3. Sau `SaveChanges` thành công: `IChatNotifier.MessageReceived(conversationId, dto)` → `conversation:{id}`.
4. Với thành viên không mở cuộc này: đẩy `ConversationUpdated` (lastMessage, unread +1) tới `user:{id}` của họ (bỏ qua người gửi, và có thể bỏ thông báo khi `IsMuted`).
5. Trả `SendMessageResult { success, messageId, sentAt, error }` cho sender (ACK). Client dùng `clientMessageId` để thay tin "đang gửi" bằng tin chính thức.
6. Mất kết nối khi gửi: client retry **cùng `clientMessageId`** (qua SignalR hoặc `POST /conversations/{id}/messages` fallback).

### UC-11. Sửa / Xóa tin

- `PUT /messages/{id}`: `message.Edit(me, content)` → `SaveChanges` → `MessageEdited`.
- `DELETE /messages/{id}`: handler tính `canDeleteOthers` = `ConversationMember.IsManager` của `me` (Owner/Administrator) → `message.Delete(me, canDeleteOthers)` → `SaveChanges` → `MessageDeleted`. Nếu đó là `LastMessageId` thì sidebar hiển thị "Tin nhắn đã bị thu hồi".

### UC-12. Đã đọc / Unread

`MarkAsRead(conversationId, lastMessageId)`

1. Lấy message (cùng conversation) để lấy `SentAt`.
2. Member của `me`: `UpdateLastRead(messageId, message.SentAt)` (chỉ tiến lên, nên gọi lại nhiều lần vẫn an toàn).
3. `SaveChanges`; đẩy `UnreadChanged(conversationId, 0)` tới `user:{me}` (đồng bộ nhiều tab) và `MessageRead` tới `conversation:{id}` nếu muốn hiển thị "đã xem".
4. "Ai đã xem tin X" (nếu cần) suy ra từ `LastReadAt >= message.SentAt` của các member, không cần bảng MessageRead.

### UC-13. Typing / Presence

- `Typing(id)` / `StopTyping(id)`: kiểm tra đã join conversation, broadcast cho `conversation:{id}` (trừ caller), không lưu DB. Client tự hết hạn sau ~3–5 giây nếu không nhận thêm.
- Online/offline: theo UC-8, thông báo tới những người liên quan (ví dụ chỉ các Direct) để tránh phát tán quá rộng.

## 4. Sự kiện realtime (server → client)

| Event | Kênh | Khi nào |
|---|---|---|
| `MessageReceived` | `conversation:{id}` | Có tin mới (sau SaveChanges) |
| `MessageEdited` / `MessageDeleted` | `conversation:{id}` | Sửa / xóa tin |
| `ConversationUpdated` | `user:{id}` | Cuộc mới, tin mới ở cuộc không mở, đổi tên/avatar |
| `UnreadChanged` | `user:{id}` | Đọc/nhận tin |
| `MemberAdded` / `MemberRemoved` | `conversation:{id}` | Thay đổi thành viên |
| `ConversationRemoved` | `user:{id}` | Bị xóa khỏi nhóm |
| `Typing` | `conversation:{id}` | Đang nhập |
| `PresenceChanged` | `user:{id}` của người liên quan | Online/offline |

## 5. DbContext & Migration

```csharp
public DbSet<Conversation> Conversations => Set<Conversation>();
public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
public DbSet<Message> Messages => Set<Message>();
// Phase 3: MessageAttachments, MessageReactions, MessageMentions
```

```
dotnet ef migrations add AddChatModule -p <Infrastructure> -s <API>
dotnet ef database update -p <Infrastructure> -s <API>
```

Dùng `modelBuilder.ApplyConfigurationsFromAssembly(...)` nếu chưa có. Kiểm tra migration sinh ra có đủ 3 unique index: `(ConversationId, UserId)`, `DirectKey`, `(ConversationId, SenderId, ClientMessageId)`.

## 6. Đã đối chiếu với code của bạn & còn cần kiểm tra

**Đã khớp (không cần làm gì):**
- `Result`/`Result<T>`/`Error(Code, Description, Type)`: dùng đúng `Result.Success()`, `Result.Failure(error)`, `Result.Failure<T>(error)`, `IsFailure`, `Error`, `Value`.
- Enum của bạn được **giữ nguyên**: `ConversationMemberRole {Owner, Administrator, Member}`, `ConversationType {Direct, Group, Project, Department}`, `MessageType {…, System = 6}`, `MessageReactionType`.
- `Conversation : AggregateRoot : AuditableEntity` → đã có `CreatedBy (Guid?)`, soft delete `IsDeleted/DeletedAt/DeletedBy`. Không khai báo lại.
- `AggregateRoot` nằm ở global namespace nên không cần `using`.

**Cần bạn kiểm tra (mình chưa thấy file):**
1. **`BaseEntity.Id` phải được gán ngay khi khởi tạo** (ví dụ `Guid.NewGuid()`). Factory của `Conversation` dùng `Id` để tạo member; nếu `Id` đang rỗng cho tới khi lưu DB thì member bị từ chối (`InvalidUser`). Đây là mục quan trọng nhất; nếu không chắc hãy gửi mình file `BaseEntity`.
2. **`ErrorType`**: `ChatErrors` dùng `Validation`, `NotFound`, `Forbidden`, `Conflict`. Nếu tên khác thì sửa trong `ChatErrors.cs`.
3. **`AggregateRoot.Version`**: nếu bạn cấu hình nó (hoặc `xmin`) làm concurrency token thì **không `Raise()` sự kiện ở đường gửi tin**, và nếu có `xmin` thì mỗi tin nhắn cập nhật hàng `Conversation` có thể gây `DbUpdateConcurrencyException` khi hai người gửi cùng lúc. Cách an toàn: cập nhật `LastMessageId/LastActivityAt` bằng `ExecuteUpdateAsync` (có điều kiện `LastActivityAt <= sentAt`) trong cùng transaction với việc thêm `Message`, thay vì sửa qua aggregate.
4. **Global query filter của `ISoftDelete`** (nếu có) áp cho `Conversation`; EF có thể cảnh báo (10622) vì `ConversationMember`/`Message` là phía phụ thuộc không có filter. Chỉ là cảnh báo; các query ở đây đều join tường minh với `Conversations`. Nếu muốn, thêm filter tương ứng cho hai bảng này.
5. Interceptor audit có thể ghi đè `CreatedBy/UpdatedAt` khi `SaveChanges`; không ảnh hưởng vì cùng giá trị.

**Giá trị mặc định đang dùng (đổi ở hằng số/ rule domain):** người vào sau chỉ thấy tin từ `JoinedAt`; Manager được thêm thành viên; tối đa 200 thành viên; nội dung tối đa 4000 ký tự.