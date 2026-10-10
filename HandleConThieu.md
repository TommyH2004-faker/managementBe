trang task + file trong kanban dang bi xoa va chua co 
trang task + tep , nhan , the , hoat dong , nhat ki kiem toan , thong bao , conversation ngoai page chua xoa 


Application/Features/Chat/
├── ChatHandlerBase.cs
├── IChatRepository.cs
├── IChatNotifier.cs
├── Contracts/
│   ├── ConversationDetail.cs
│   ├── ConversationMemberDetail.cs
│   ├── ConversationListItem.cs
│   ├── LastMessageItem.cs
│   ├── MessageListItem.cs
│   ├── ReplyPreviewItem.cs
│   ├── EmployeeSearchItem.cs
│   └── Requests/
│       ├── CreateDirectRequest.cs
│       ├── CreateGroupRequest.cs
│       ├── AddMembersRequest.cs
│       ├── ChangeRoleRequest.cs
│       ├── TransferOwnershipRequest.cs
│       ├── UpdateConversationRequest.cs
│       ├── SendMessageRequest.cs
│       ├── EditMessageRequest.cs
│       └── MarkReadRequest.cs
├── Queries/
│   ├── GetConversations/
│   │   ├── GetConversationsQuery.cs
│   │   └── GetConversationsQueryHandler.cs
│   ├── SearchEmployees/
│   │   ├── SearchEmployeesQuery.cs
│   │   └── SearchEmployeesQueryHandler.cs
│   ├── GetConversation/
│   │   ├── GetConversationQuery.cs
│   │   └── GetConversationQueryHandler.cs
│   └── GetMessages/
│       ├── GetMessagesQuery.cs
│       └── GetMessagesQueryHandler.cs
└── Commands/
    ├── CreateDirect/
    ├── CreateGroup/
    ├── SendMessage/
    ├── EditMessage/
    ├── DeleteMessage/
    ├── MarkRead/
    ├── AddMembers/
    ├── RemoveMember/
    ├── ChangeMemberRole/
    ├── TransferOwnership/
    ├── UpdateConversation/
    ├── ArchiveConversation/
    └── SetConversationPreference/