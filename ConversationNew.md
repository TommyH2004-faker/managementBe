# KẾ HOẠCH HOÀN THIỆN HỆ THỐNG CHAT – ENTERPRISETASKMANAGEMENT

## 1. MỤC TIÊU

Xây dựng hệ thống trò chuyện realtime cho EnterpriseTaskManagement có trải nghiệm tương tự các ứng dụng Messenger hiện nay, nhưng tập trung vào môi trường doanh nghiệp.

Hệ thống cuối cùng phải hỗ trợ:

* Tìm kiếm nhân viên để chat.
* Chat 1-1.
* Chat nhóm.
* Project chat.
* Department chat.
* Gửi tin nhắn text.
* Reply tin nhắn.
* Edit tin nhắn.
* Thu hồi/xóa mềm tin nhắn.
* Emoji reaction.
* @Mention.
* Gửi ảnh.
* Gửi file.
* Gửi video/audio nếu cần.
* Download file có kiểm tra quyền.
* Realtime message bằng SignalR.
* Realtime reaction.
* Realtime mention.
* Typing indicator.
* Online/offline.
* Read/Unread.
* Unread count.
* Unread mention.
* Pin conversation.
* Mute conversation.
* Quản lý thành viên group.
* Search người chat.
* Search message.
* Pagination lịch sử chat.
* Idempotency khi gửi message.
* Bảo mật file.
* Cleanup file upload chưa được gửi.
* React UI giống Messenger.

Không cố gắng sao chép toàn bộ Messenger. Mục tiêu là tạo một hệ thống chat enterprise hoàn chỉnh, có kiến trúc tốt và có realtime.

---

# 2. ENTITY ĐANG SỬ DỤNG

Không tự ý tạo thêm entity nếu chưa thực sự cần.

Cấu trúc chính:

Conversation
|
+-- ConversationMember
|
+-- Message
|
+-- MessageAttachment
|
+-- MessageReaction
|
+-- MessageMention

Message hiện tại:

* ConversationId
* SenderId
* Content
* MessageType
* ClientMessageId
* ReplyToMessageId
* SentAt
* EditedAt
* DeletedAt
* DeletedBy
* Attachments
* Reactions
* Mentions

MessageAttachment:

* ConversationId
* MessageId
* FileName
* OriginalFileName
* StoragePath
* ContentType
* FileSize
* ThumbnailPath
* Width
* Height
* DurationSeconds
* UploadedBy
* UploadedAt
* IsDeleted

MessageReaction:

* MessageId
* UserId
* ReactionType
* ReactedAt

MessageMention:

* MessageId
* MentionedUserId
* MentionedAt

BaseEntity chỉ chứa:

* Id
* DomainEvents

Message không có navigation tới User hoặc Conversation.

SenderId/UserId/MentionedUserId/UploadedBy đều dùng User.Id dưới dạng Guid.

EmployeeProfile chỉ được query khi cần lấy thông tin hiển thị như:

* FullName
* DepartmentId
* Department
* EmployeeCode
* Avatar

---

# 3. NGUYÊN TẮC IDENTITY

Toàn bộ hệ thống Chat dùng:

User.Id
↓
JWT sub
↓
ICurrentUser.UserId
↓
SignalR Context.UserIdentifier

Frontend không gửi currentUserId lên server.

Ví dụ frontend chỉ gửi:

* targetUserId
* conversationId
* messageId
* attachmentIds
* mentionedUserIds

Server tự xác định người đang đăng nhập bằng ICurrentUser.

Không tin currentUserId từ client.

---

# 4. SEARCH EMPLOYEE

Đã có SearchEmployeesAsync:

* Query Users.
* Join EmployeeProfiles.
* Chỉ lấy UserStatus.Active.
* Loại currentUser.
* EmployeeProfile nếu có phải IsActive.
* Có thể lọc DepartmentId.
* Search theo:

  * FirstName + LastName
  * Username
  * EmployeeProfile.FullName
  * EmployeeCode

Kết quả:

EmployeeSearchItem

gồm:

* UserId
* Name
* Username
* AvatarUrl
* DepartmentId
* DepartmentName

User.Id là identity chính của người chat.

---

# 5. GIAI ĐOẠN 0 – DATABASE

Đã thực hiện.

ApplicationDbContext phải có:

DbSet<MessageAttachment>

DbSet<MessageReaction>

DbSet<MessageMention>

EF configuration:

MessageConfiguration

MessageAttachmentConfiguration

MessageReactionConfiguration

MessageMentionConfiguration

Attachment:

* index MessageId
* index ConversationId
* index ConversationId + MessageId
* HasMaxLength các string
* FK MessageId nullable
* FK ConversationId
* MessageId có thể SetNull khi Message bị xóa vật lý

Reaction:

* index MessageId
* UNIQUE MessageId + UserId

Mention:

* index MessageId
* index MentionedUserId + MentionedAt
* UNIQUE MessageId + MentionedUserId

Migration:

dotnet ef migrations add AddMessageExtras

Kiểm tra migration trước.

Sau đó:

dotnet ef database update

---

# 6. GIAI ĐOẠN 1 – REACTION

Đây là giai đoạn hiện tại.

Mục tiêu:

Người dùng có thể reaction vào message.

Quy tắc:

* Chỉ active member mới được reaction.
* Message phải tồn tại.
* Message chưa bị deleted.
* Không reaction vào System message.
* Một user chỉ có một reaction trên một message.
* Reaction khác loại => đổi reaction.
* Reaction cùng loại => có thể gỡ.
* DELETE dùng để remove reaction.

API:

PUT

/api/v1/conversations/messages/{messageId}/reaction

Body:

{
"reactionType": 1
}

DELETE:

/api/v1/conversations/messages/{messageId}/reaction

Backend cần có:

SetReactionCommand

SetReactionCommandHandler

RemoveReactionCommand

RemoveReactionCommandHandler

Flow:

Request
↓
CurrentUser
↓
Get Message
↓
Check active ConversationMember
↓
Check Message
↓
Check IsDeleted
↓
Check MessageType != System
↓
Find existing reaction
↓
Create / Change / Remove
↓
SaveChanges
↓
Broadcast ReactionChanged

Reaction database:

UNIQUE(MessageId, UserId)

Nếu có race condition khi tạo reaction:

DbUpdateException

do unique index

thì handler có thể xử lý retry một lần.

---

# 7. REACTION RESPONSE

MessageListItem phải có:

Reactions

Kiểu:

IReadOnlyList<ReactionSummary>

ReactionSummary:

* ReactionType
* Count
* ReactedByMe

Ví dụ:

[
{
"reactionType": 1,
"count": 5,
"reactedByMe": true
},
{
"reactionType": 2,
"count": 2,
"reactedByMe": false
}
]

GetMessagesAsync phải lấy reaction theo batch.

Không được:

message 1 -> query reaction
message 2 -> query reaction
message 3 -> query reaction

Phải:

messageIds
↓
1 query MessageReactions
↓
GroupBy MessageId
↓
map vào MessageListItem

---

# 8. REACTION REALTIME

SignalR event:

ReactionChanged

Gửi tới:

conversation:{conversationId}

Payload:

* conversationId
* messageId
* reactions

Frontend không reload toàn bộ conversation.

Frontend chỉ:

find messageId

→ replace Reactions

Ví dụ:

A reaction 👍

B đang mở chat:

B thấy:

👍 1

ngay lập tức.

---

# 9. GIAI ĐOẠN 2 – @MENTION

Sau khi Reaction hoàn chỉnh.

Client gửi:

mentionedUserIds[]

cùng content.

Server không tự parse @ từ text.

Quy tắc:

* Tối đa 20 user.
* Loại duplicate.
* Không được mention chính mình.
* Người được mention phải active.
* Người được mention phải là active member của conversation.
* Người bị mention vẫn nhận notification dù conversation đang mute.

SendMessageRequest thêm:

MentionedUserIds

SendMessageCommand thêm:

MentionedUserIds

SendMessageCommandHandler:

Validate Message

→ Validate MentionedUserIds

→ Check active members

→ Remove duplicate

→ Remove currentUser

→ Create Message

→ Create MessageMention

→ Save transaction

---

# 10. MENTION SEARCH

Khi người dùng gõ:

@Ngu

Frontend gọi:

GET

/api/v1/conversations/{conversationId}/members?search=Ngu

Server trả:

* UserId
* Name
* AvatarUrl

Query EmployeeProfile/User.

Tên hiển thị nên thống nhất:

FirstName + " " + LastName

khi lấy từ Identity User.

---

# 11. MENTION DATA

MessageListItem thêm:

Mentions

Mỗi mention gồm:

* UserId
* Name

Frontend dùng UserId để highlight mention.

Content có thể lưu dạng token:

@[Nguyễn Văn A](userId)

Frontend render thành mention UI.

Không nên chỉ lưu tên vì tên có thể trùng.

---

# 12. MENTION UNREAD

ConversationListItem thêm:

HasUnreadMention

Logic:

MessageMention.MentionedUserId == currentUserId

và:

MentionedAt > LastReadAt ?? JoinedAt

Kết quả:

Conversation sidebar có thể hiển thị:

@ 1

để người dùng biết có mention chưa đọc.

---

# 13. MENTION REALTIME

Event:

MentionReceived

Không gửi cho toàn bộ conversation.

Gửi tới:

user:{mentionedUserId}

Ví dụ:

A tag B.

A
↓
MessageMention
↓
MentionReceived
↓
user:B

B nhận realtime.

Mute không chặn MentionReceived.

---

# 14. GIAI ĐOẠN 3 – FILE UPLOAD

File không gửi qua SignalR.

Sử dụng 2 bước.

Bước 1:

React chọn file.

POST:

/api/v1/conversations/{conversationId}/attachments

multipart/form-data

Server:

* kiểm tra currentUser
* kiểm tra active member
* kiểm tra extension
* kiểm tra magic bytes
* kiểm tra size
* lưu file
* tạo MessageAttachment
* MessageId = null

Response:

attachmentId

originalFileName

size

contentType

thumbnailUrl

Bước 2:

User bấm Send.

SendMessageRequest gửi:

AttachmentIds

Handler:

Create Message

→ lấy attachments

→ AttachToMessage

→ MessageId = message.Id

→ SaveChanges

---

# 15. FILE STORAGE

Application:

IFileStorage

Có:

SaveAsync

OpenReadAsync

DeleteAsync

Infrastructure:

LocalFileStorage

File được lưu ngoài wwwroot.

Không public trực tiếp.

Sau này có thể đổi:

LocalFileStorage

thành:

S3

hoặc:

Azure Blob

mà không cần sửa Handler.

---

# 16. FILE SECURITY

Giới hạn đề xuất:

25 MB/file

10 file/message

Cấu hình:

RequestSizeLimit

FormOptions.MultipartBodyLengthLimit

Không tin ContentType do browser gửi.

Kiểm tra:

extension

*

magic bytes

Chặn các loại nguy hiểm như:

.exe
.bat
.cmd
.js
.html
.svg
.ps1

Tên physical file phải là GUID/random name.

Không dùng originalFileName làm path.

Download:

GET

/api/v1/attachments/{id}/download

Server kiểm tra:

attachment tồn tại

→ lấy ConversationId

→ currentUser

→ active member

→ mới trả file.

Header:

Content-Disposition: attachment

X-Content-Type-Options: nosniff

---

# 17. IMAGE FILE

Nếu ContentType là image:

ImageSharp

→ Width

→ Height

→ Thumbnail

Sau đó:

SetMediaInfo()

Thumbnail không public.

Có thể tạo endpoint riêng để xem ảnh inline nhưng vẫn phải kiểm tra quyền.

---

# 18. ATTACHMENT CLEANUP

Có attachment:

MessageId == null

và:

UploadedAt < NOW - 24 hours

thì coi là file rác.

HostedService chạy mỗi giờ:

Tìm attachment rác

→ Delete physical file

→ Delete database record

Mục tiêu tránh:

User upload file

→ không gửi message

→ file nằm mãi trên server.

---

# 19. MESSAGE SEND HOÀN CHỈNH

Sau khi có reaction + mention + file.

SendMessageRequest cuối cùng:

* Content
* ClientMessageId
* ReplyToMessageId
* AttachmentIds
* MentionedUserIds

Flow:

SendMessage

```
↓
```

Validate conversation

```
↓
```

Validate active member

```
↓
```

Validate reply

```
↓
```

Validate attachment

```
↓
```

Validate mention

```
↓
```

Create Message

```
↓
```

Attach attachments

```
↓
```

Create mentions

```
↓
```

Save transaction

```
↓
```

Build MessageListItem

```
↓
```

Broadcast MessageReceived

```
↓
```

Broadcast MentionReceived

```
↓
```

Update unread

---

# 20. MESSAGE TYPE

MessageType:

Text

Image

File

Video

Audio

System

Text:

Content bắt buộc.

System:

Content bắt buộc.

Image/File/Video/Audio:

Content có thể rỗng nếu có attachment.

Nếu toàn bộ attachment là image:

MessageType = Image

Nếu có file khác:

MessageType = File

---

# 21. MESSAGE RESPONSE CUỐI CÙNG

MessageListItem nên chứa:

Id

ConversationId

SenderId

SenderName

SenderAvatar

Content

MessageType

SentAt

EditedAt

IsDeleted

ReplyTo

Reactions

Mentions

Attachments

Message đã deleted:

Không trả nội dung thật cho client.

Hiển thị:

Tin nhắn đã bị thu hồi

Attachments cũng không trả ra nếu message đã deleted.

---

# 22. GIAI ĐOẠN 4 – SIGNALR

ChatHub là realtime layer.

Các method:

JoinConversation

LeaveConversation

SendMessage

React

Unreact

Typing

StopTyping

MarkRead

Server luôn kiểm tra quyền.

JoinConversation:

currentUser

→ ConversationMember

→ active?

→ add vào:

conversation:{conversationId}

Không cho client tự join conversation mà mình không phải member.

---

# 23. SIGNALR GROUP

Có hai loại group.

Conversation:

conversation:{conversationId}

Dùng cho:

MessageReceived

MessageChanged

MessageDeleted

ReactionChanged

TypingStarted

TypingStopped

ReadChanged

MemberChanged

User:

user:{userId}

Dùng cho:

ConversationUpdated

UnreadChanged

MentionReceived

---

# 24. SEND MESSAGE REALTIME

Frontend:

connection.invoke(
"SendMessage",
conversationId,
content,
clientMessageId,
replyToMessageId,
attachmentIds,
mentionedUserIds
)

Server:

ChatHub

→ Command

→ Handler

→ Database

→ ChatNotifier

→ SignalR

Database phải SaveChanges thành công trước khi broadcast.

Không broadcast message trước khi transaction thành công.

---

# 25. CLIENT MESSAGE IDEMPOTENCY

Client sinh:

ClientMessageId

Mỗi lần gửi một message có một ClientMessageId.

Database:

UNIQUE

ConversationId

*

SenderId

*

ClientMessageId

Nếu:

Send

→ network timeout

→ Retry

thì không tạo message thứ hai.

---

# 26. GIAI ĐOẠN 5 – REACT MESSENGER UI

Giao diện:

ChatPage

```
├── ConversationSidebar
│
└── ChatWindow
```

ChatWindow:

ChatHeader

MessageList

MessageComposer

---

# 27. CONVERSATION SIDEBAR

Hiển thị:

Avatar

Tên conversation

Last message

Last activity

Unread count

Mention badge

Pinned

Muted

Sort:

Pinned DESC

LastActivityAt DESC

---

# 28. MESSAGE LIST

Không load toàn bộ message.

Mỗi lần lấy khoảng:

30 messages

Khi scroll lên đầu:

load thêm messages cũ.

Nên sử dụng cursor pagination.

Ví dụ:

GET:

/messages?before={messageId}&limit=30

Hoặc cursor theo:

SentAt

---

# 29. MESSAGE BUBBLE

Message bubble cần hỗ trợ:

Text

Reply

Reaction

Mention

Image

File

Video

Audio

Deleted message

Edited message

Ví dụ:

Nguyễn Văn A

┌────────────────────────────┐
│ Kiểm tra task này nhé      │
│                            │
│ 👍 3   ❤️ 1                │
└────────────────────────────┘

20:35

Nếu deleted:

┌────────────────────────────┐
│ Tin nhắn đã bị thu hồi     │
└────────────────────────────┘

---

# 30. REACTION UI

Hover message:

😊 👍 ❤️ 😂 😮 😢

Chọn emoji:

Backend reaction

→ SignalR

→ update message.

Reaction chip:

👍 3

❤️ 1

Click reaction của mình lần nữa:

Remove.

---

# 31. REPLY UI

Click Reply.

Composer hiển thị:

↩ Nguyễn Văn A

Nội dung tin nhắn cũ

Sau khi gửi:

Message.ReplyToMessageId

MessageListItem.ReplyTo

Frontend render preview.

---

# 32. MENTION UI

User nhập:

@Ngu

Hiện:

Nguyễn Văn A

Nguyễn Văn B

Nguyễn Văn C

Chọn:

Nguyễn Văn A

Frontend:

content:

@[Nguyễn Văn A](userId)

và:

mentionedUserIds:

[userId]

Message render:

@Nguyễn Văn A

với highlight riêng.

---

# 33. FILE UI

Composer có:

📎

Cho phép:

* chọn file
* drag & drop
* preview
* progress
* cancel upload
* remove attachment trước khi send

Upload:

0%

→ 30%

→ 70%

→ 100%

Sau đó:

report.pdf ✓

User mới bấm Send để tạo message.

---

# 34. GIAI ĐOẠN 6 – UNREAD / READ

Không cần tạo MessageRead entity.

Dùng:

ConversationMember.LastReadAt

Khi user mở conversation:

MarkRead(conversationId)

Server:

LastReadAt = DateTime.UtcNow

---

# 35. UNREAD LOGIC

Message unread nếu:

SentAt > LastReadAt ?? JoinedAt

và:

SenderId != currentUserId

và:

IsDeleted == false

Tính unread count theo batch.

Không query từng conversation.

---

# 36. REALTIME UNREAD

Khi B nhận message mới từ A:

MessageReceived

*

UnreadChanged

Sidebar update:

Nguyễn Văn A       3

Không cần reload toàn bộ inbox.

---

# 37. TYPING INDICATOR

Không lưu database.

SignalR:

TypingStarted

TypingStopped

UI:

Nguyễn Văn A đang nhập...

Khi ngừng nhập một khoảng thời gian:

TypingStopped.

---

# 38. ONLINE / OFFLINE

Không cần entity database cho MVP.

Theo dõi SignalR connection.

User:

userId

có connection:

Online

không có:

Offline

UI:

🟢 Nguyễn Văn A

Có thể xử lý reconnect khi mất mạng.

---

# 39. GIAI ĐOẠN 7 – GROUP MANAGEMENT

Các chức năng:

CreateGroup

AddMembers

RemoveMember

ChangeRole

TransferOwnership

UpdateConversation

LeaveGroup

RenameGroup

Mute

Pin

Role:

Owner

Administrator

Member

Owner:

* toàn quyền

Administrator:

* quản lý member theo rule

Member:

* chat

Server kiểm tra role trước các hành động quản trị.

---

# 40. DIRECT CHAT

Direct chat chỉ có:

2 members.

Dùng:

Conversation.BuildDirectKey(UserId1, UserId2)

để đảm bảo:

A → B

và:

B → A

là cùng một conversation.

Không tạo hai direct conversation khác nhau.

---

# 41. GROUP CHAT

Group có:

Conversation

*

ConversationMember[]

*

Message[]

---

# 42. PROJECT CHAT

Project chat:

Conversation.ProjectId

Members được quản lý theo conversation.

Không nhất thiết tất cả member phải cùng Department.

---

# 43. DEPARTMENT CHAT

Department chat:

Conversation.DepartmentId

Nhưng Chat vẫn dùng UserId làm identity.

Department chỉ phục vụ context/quyền.

---

# 44. SEARCH MESSAGE

Sau khi core chat ổn định:

GET:

/api/v1/conversations/{id}/messages/search?search=report

Kết quả:

* MessageId
* Sender
* Content
* SentAt

Click kết quả:

→ scroll tới message.

---

# 45. PERFORMANCE

Các query message:

AsNoTracking.

Không Include hàng loạt entity nếu chỉ cần DTO.

Dùng projection.

Reaction:

1 batch query.

Mention:

1 batch query.

Attachment:

1 batch query.

Không N+1.

Message history:

cursor pagination.

Conversation list:

batch unread.

---

# 46. SECURITY

Mọi Chat API đều phải xác định:

currentUserId

bằng:

ICurrentUser.UserId.

Không tin:

currentUserId

từ frontend.

Mọi resource phải kiểm tra:

currentUser là active member?

Ví dụ:

Reaction

Mention

Send message

Upload

Download

Read

Join SignalR

Edit

Delete

Reply

đều phải authorization.

---

# 47. FILE SECURITY

Không public upload folder.

Không:

/uploads/abc.pdf

cho client truy cập trực tiếp.

Phải:

GET /api/v1/attachments/{id}/download

Server authorization.

File name physical:

GUID

không dùng:

../../../file.exe

Không tin:

Content-Type

Kiểm tra magic bytes.

---

# 48. ERROR HANDLING

Handler phải trả Result thống nhất.

Ví dụ:

InvalidMessage

MessageNotFound

MessageDeleted

MessageNotOwned

InvalidUser

AttachmentNotFound

AttachmentAlreadyUsed

NotConversationMember

InvalidReaction

PermissionDenied

Không để exception nghiệp vụ chạy thẳng ra client.

---

# 49. TRANSACTION

Các operation liên quan nhiều entity phải transaction.

SendMessage:

Message

*

MessageAttachment

*

MessageMention

phải được commit cùng nhau.

Nếu mention fail:

không được có Message dở dang.

Nếu attachment attach fail:

không được gửi message thành công một phần.

---

# 50. GIAI ĐOẠN 8 – TEST

Test Direct Chat:

A → B

B → A

không tạo duplicate conversation.

Test Group:

A tạo group

→ add B

→ add C

→ gửi message.

Test Message:

Text

Reply

Edit

Delete

Retry ClientMessageId.

Test Reaction:

A reaction

B thấy realtime.

A đổi reaction.

A remove reaction.

Hai request cùng lúc.

Test Mention:

A tag B.

B nhận realtime.

C không nhận.

Tag người ngoài conversation:

Reject.

Tag duplicate:

Remove duplicate.

Tag chính mình:

Reject.

Quá 20 người:

Reject.

Test File:

PDF.

JPG.

PNG.

DOCX.

File quá 25 MB:

Reject.

10 file:

Accept.

11 file:

Reject.

.exe:

Reject.

Đổi:

virus.exe

thành:

image.jpg

vẫn phải reject nếu magic bytes không phải image.

Upload nhưng không Send:

cleanup sau 24h.

Download bởi member:

Success.

Download bởi non-member:

403.

---

# 51. TEST REALTIME BẰNG 2–3 ACCOUNT

Có thể login:

Account A

trong tab 1.

Account B

trong tab 2.

Account C

trong tab 3.

Test:

A → B

A → Group B+C

A reaction

B thấy realtime.

A mention B

B nhận notification.

A gửi file

B thấy file.

B reply.

A thấy reply.

B typing.

A thấy typing.

B mark read.

A nhận trạng thái read nếu triển khai.

---

# 52. RECONNECT SIGNALR

Nếu Internet mất:

SignalR disconnect.

Frontend phải:

* reconnect
* rejoin conversation
* không tạo duplicate message
* đồng bộ lại conversation/message nếu cần

ClientMessageId giúp chống duplicate khi retry.

---

# 53. THỨ TỰ CODE CHÍNH XÁC

Không làm tất cả cùng lúc.

Thứ tự:

1. Reaction Domain/Command/Handler
2. Reaction API
3. Reaction query trong MessageListItem
4. Swagger test Reaction
5. ReactionChanged SignalR
6. React Reaction UI
7. Mention domain/command
8. Mention validation
9. Mention API
10. Mention search
11. Mention realtime
12. React Mention UI
13. FileStorage
14. UploadAttachment
15. DownloadAttachment
16. File security
17. Image thumbnail
18. AttachToMessage
19. SendMessage hỗ trợ attachment
20. React File UI
21. Hoàn thiện MessageListItem
22. SignalR SendMessage
23. Typing
24. MarkRead
25. Unread
26. Online
27. Group management
28. Search message
29. Cursor pagination
30. Security review
31. Performance review
32. Full testing

---

# 54. TRẠNG THÁI HOÀN THÀNH CUỐI CÙNG

Khi hoàn thành toàn bộ kế hoạch, hệ thống sẽ có luồng:

User login
↓
Inbox
↓
Search employee
↓
Create Direct / Group
↓
Open Conversation
↓
SignalR connect
↓
Load message history
↓
Send message
↓
Realtime MessageReceived
↓
Reply / Edit / Delete
↓
Reaction
↓
Mention
↓
Upload file
↓
Send attachment
↓
Typing
↓
Read
↓
Unread
↓
Notification
↓
Search
↓
Pagination

Hệ thống lúc này đã vượt xa CRUD chat thông thường và có cấu trúc gần với một ứng dụng messaging thực tế.

---

# 55. QUY TẮC KHI TIẾP TỤC CODE

Mỗi khi triển khai một tính năng mới, phải hoàn thành đủ:

Domain
→ Command
→ Handler
→ Repository/query
→ API
→ DTO
→ SignalR nếu realtime
→ React
→ Test

Không làm UI trước backend.

Không làm SignalR trước khi REST/domain logic chạy ổn.

Không query từng message.

Không tin UserId từ frontend.

Không public file.

Không thêm entity chỉ để giải quyết một vấn đề nhỏ nếu entity hiện tại đã đủ.

---

# 56. ĐIỂM ĐANG LÀM

Hiện tại:

Giai đoạn 0: HOÀN THÀNH

Entity:

* MessageAttachment: HOÀN THÀNH
* MessageReaction: HOÀN THÀNH
* MessageMention: HOÀN THÀNH

Configuration:

* MessageConfiguration: HOÀN THÀNH
* MessageAttachmentConfiguration: HOÀN THÀNH
* MessageReactionConfiguration: HOÀN THÀNH
* MessageMentionConfiguration: HOÀN THÀNH

Database migration:

AddMessageExtras

đã/đang hoàn thiện.

Giai đoạn hiện tại:

GIAI ĐOẠN 1 – REACTION

Việc tiếp theo:

SetReactionCommand
→ SetReactionCommandHandler
→ RemoveReactionCommand
→ RemoveReactionCommandHandler
→ Controller
→ ReactionSummary
→ GetMessagesAsync batch reaction
→ Swagger test
→ ChatNotifier.ReactionChanged
→ React UI

Chỉ sau khi Reaction chạy hoàn chỉnh mới chuyển sang Mention.

---

# 57. KIẾN TRÚC CUỐI

JWT
↓
ICurrentUser
↓
┌─────────────────────┐
│ REST Controller     │
│        +            │
│ ChatHub SignalR     │
└──────────┬──────────┘
↓
MediatR
↓
Handler
↓
┌──────────────────────────────┐
│ Conversation                │
│ ConversationMember           │
│ Message                      │
│ MessageAttachment            │
│ MessageReaction              │
│ MessageMention               │
└──────────────┬───────────────┘
↓
PostgreSQL
↓
ChatNotifier
↓
SignalR WebSocket
↓
React Chat UI

User identity:

User.Id

→ SenderId

→ UserId

→ MentionedUserId

→ UploadedBy

→ SignalR UserIdentifier

Không tạo navigation trực tiếp tới Identity User.

---

# 58. KẾT QUẢ MONG MUỐN

Sau khi hoàn thiện toàn bộ roadmap, người dùng có thể:

* Mở icon hòm thư.
* Thấy toàn bộ conversation của mình.
* Tìm nhân viên.
* Tạo direct chat.
* Tạo group.
* Chat realtime.
* Gửi text.
* Reply.
* Edit.
* Thu hồi.
* Reaction.
* Mention.
* Gửi ảnh.
* Gửi file.
* Download file.
* Thấy typing.
* Thấy online.
* Biết unread.
* Biết mình bị mention.
* Pin chat.
* Mute chat.
* Quản lý group.
* Search message.
* Scroll lịch sử vô hạn.
* Reconnect khi mất mạng.
* Không bị duplicate message khi retry.

Đây là phiên bản mục tiêu của hệ thống Chat EnterpriseTaskManagement.
