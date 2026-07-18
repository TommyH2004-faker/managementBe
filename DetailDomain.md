1. IEntity.cs
public interface IEntity
{
    Guid Id { get; }
}
Tác dụng

Đánh dấu đây là một Entity.

Ví dụ

User
Department
Project
TaskItem
Message

đều là Entity.

Nó đảm bảo mọi Entity đều có

Id

Sau này Generic Repository có thể làm

where T : IEntity

Ví dụ

Task<T> GetByIdAsync(Guid id)
where T : IEntity
2. IAggregateRoot.cs
public interface IAggregateRoot
{
}
Marker Interface

Không có thuộc tính.

Nó chỉ để đánh dấu

Ví dụ

User

Project

TaskItem

Conversation

là Aggregate Root.

Còn

TaskLabel

ChecklistItem

MessageRead

không phải Aggregate.

DDD có quy tắc

Repository chỉ dành cho Aggregate Root.

Nghĩa là

IUserRepository

được.

Nhưng

IChecklistItemRepository

thường không cần.

ChecklistItem sẽ đi qua Task.

3. IAuditable
CreatedAt

CreatedBy

UpdatedAt

UpdatedBy
Tác dụng

EF Core SaveChanges

↓

tự điền

CreatedAt

CreatedBy

Ví dụ

Bạn tạo Project.

Không cần

project.CreatedAt = DateTime.UtcNow;

DbContext sẽ tự làm.

4. ISoftDelete
IsDeleted

DeletedAt

DeletedBy

Tác dụng

Không xóa vật lý.

Ví dụ

DELETE FROM Users

KHÔNG.

Mà

UPDATE Users

IsDeleted=true

Nghiệp vụ của bạn có

Không xóa nhân viên.

Chính là dùng Soft Delete.

5. IDomainEvent

Đây là trái tim của DDD.

Ví dụ

Task được tạo.

Task

↓

TaskCreatedEvent

Domain chỉ biết

TaskCreated

không biết Email.

Không biết Notification.

Không biết SignalR.

Không biết Outbox.

Sau đó

Infrastructure

↓

Handler

↓

Outbox

↓

Notification

↓

SignalR

↓

Email

DDD rất thích kiểu này.

6. DomainEvent
public abstract class DomainEvent

Tác dụng

Khỏi phải viết

OccurredOn

cho từng Event.

Ví dụ

TaskCreatedEvent

↓

DomainEvent

đã có

OccurredOn
7. IDomainEventDispatcher

Đây là cầu nối.

Ví dụ

Task

↓

AddDomainEvent()

↓

SaveChanges()

↓

Dispatcher

↓

MediatR

↓

Handler


Bạn không bao giờ gọi Handler trong Domain.

---

# 8. BaseEntity

Đây là lớp gốc.

```text
Id

DomainEvents

Nó giúp

Mọi Entity

↓

đều có Id.

Mọi Entity

↓

đều có thể Raise Event.

Ví dụ

AddDomainEvent(new TaskCompletedEvent(Id));
9. AuditableEntity

Thêm

CreatedAt

UpdatedAt

DeletedAt

RowVersion

Không cần viết

CreatedAt

42 lần.

10. AggregateRoot

Đây là lớp quan trọng nhất.

Ví dụ

Project

là Aggregate.

Có thể

Project

↓

ProjectMember

↓

KanbanBoard

↓

KanbanColumn

Muốn sửa Member.

↓

Thông qua Project.

DDD cấm

ProjectMemberRepository

trừ trường hợp đặc biệt.

11. ValueObject

Ví dụ

Email.

Sai

string Email

Đúng

Email Email

Email tự kiểm tra

@

Domain

...

12. DomainException

Ví dụ

DepartmentStillHasEmployeesException

thay vì

throw new Exception()
Luồng hoạt động trong dự án của bạn

Ví dụ người dùng tạo Task.

API

↓

CreateTaskCommand

↓

Handler

↓

Task.Create()

↓

Task Aggregate

↓

AddDomainEvent(TaskCreatedEvent)

↓

Repository.Save()

↓

DbContext.SaveChanges()

↓

DispatchDomainEvents()

↓

TaskCreatedEventHandler

↓

OutboxMessage

↓

BackgroundService

↓

SignalR

↓

Notification

↓

ReactJS nhận realtime

Đây là lý do các lớp IDomainEvent, DomainEvent, AggregateRoot, BaseEntity tồn tại.

Sau khi hoàn thành Common

Bạn sẽ có sơ đồ kế thừa như sau:

                     IEntity
                        ▲
                        │
                  BaseEntity
                        ▲
                        │
               AuditableEntity
                        ▲
                        │
        ┌───────────────┴────────────────┐
        │                                │
   AggregateRoot                  Entity thường
        ▲                                ▲
        │                                │
 ┌──────┼───────────┐              ┌─────┼─────────┐
 │      │           │              │     │         │
User  Project   TaskItem     ChecklistItem TaskLabel MessageRead

Đây là một cấu trúc phổ biến trong các dự án DDD + Clean Architecture. Nó giúp bạn tái sử dụng logic chung (audit, soft delete, domain events) và giữ cho các entity nghiệp vụ như User, Project, TaskItem chỉ tập trung vào quy tắc nghiệp vụ của chính chúng. Khi bạn bắt đầu viết 42 entity, bạn sẽ thấy lợi ích của việc này là không phải lặp lại cùng một đoạn mã trong mỗi lớp.


Entities
│
├── Identity
│   ├── User.cs
│   ├── Role.cs
│   ├── Permission.cs
│   ├── UserRole.cs
│   ├── RolePermission.cs
│   ├── RefreshToken.cs
│   ├── UserSession.cs              // NEW
│   ├── LoginHistory.cs
│   ├── PasswordResetToken.cs
│   ├── EmailInvitation.cs
│   └── NotificationSetting.cs      // NEW
│
├── Organization
│   ├── Department.cs
│   ├── Position.cs
│   └── EmployeeProfile.cs
│
├── ProjectManagement
│   ├── Project.cs
│   ├── ProjectMember.cs
│   ├── ProjectAttachment.cs
│   ├── ProjectMilestone.cs
│   └── ProjectRole.cs              // NEW
│
├── Kanban
│   ├── KanbanBoard.cs
│   └── KanbanColumn.cs
│
├── TaskManagement
│   ├── TaskItem.cs
│   ├── TaskAssignment.cs
│   ├── TaskWatcher.cs              // NEW
│   ├── TaskDependency.cs           // NEW
│   ├── WorkLog.cs                  // NEW
│   ├── TaskComment.cs
│   ├── CommentMention.cs
│   ├── Checklist.cs
│   ├── ChecklistItem.cs
│   ├── Label.cs
│   ├── TaskLabel.cs
│   ├── Tag.cs
│   ├── TaskTag.cs
│   ├── TaskAttachment.cs
│   ├── TaskHistory.cs
│   └── TaskActivity.cs
│
├── Communication
│   ├── Conversation.cs
│   ├── ConversationMember.cs
│   ├── Message.cs
│   ├── MessageAttachment.cs
│   └── MessageRead.cs
│
├── Notification
│   ├── Notification.cs
│   └── NotificationRecipient.cs
│
├── FileManagement
│   └── FileObject.cs
│
├── Audit
│   ├── ActivityLog.cs
│   └── AuditLog.cs
│
└── Outbox
    └── OutboxMessage.cs