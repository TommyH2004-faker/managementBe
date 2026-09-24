Các API sau chưa được triển khai, frontend không nên gọi chúng cho đến khi backend bổ sung:

```http
GET /api/v1/employees/{id}
GET /api/v1/employees/me
GET /api/v1/departments/options
GET /api/v1/positions/options
PUT /api/v1/employees/{id}
PATCH /api/v1/employees/{id}/activate
PATCH /api/v1/employees/{id}/deactivate
```

Frontend dùng các API danh sách ở trên thay cho endpoint `/options`. Endpoint `/options` chưa có và không nên gọi.
CHECKLIST
GET     /api/v1/tasks/{taskId}/checklists
GET     /api/v1/checklists/{id}
POST    /api/v1/tasks/{taskId}/checklists
PUT     /api/v1/checklists/{id}
DELETE  /api/v1/checklists/{id}
PUT     /api/v1/checklists/{id}/complete
PUT     /api/v1/checklists/{id}/reopen


CHECKLIST ITEM
GET     /api/v1/checklists/{checklistId}/items
GET     /api/v1/checklist-items/{id}
POST    /api/v1/checklists/{checklistId}/items
PUT     /api/v1/checklist-items/{id}
DELETE  /api/v1/checklist-items/{id}
PUT     /api/v1/checklist-items/{id}/complete
PUT     /api/v1/checklist-items/{id}/reopen
PUT     /api/v1/checklist-items/{id}/order

GET    /api/v1/tasks/{taskId}/comments
POST   /api/v1/tasks/{taskId}/comments
PUT    /api/v1/comments/{id}
DELETE /api/v1/comments/{id}
6. Comment
   ├── TaskComment
   ├── CommentMention
   ├── Repository
   ├── CreateComment
   ├── UpdateComment
   ├── DeleteComment
   ├── GetTaskComments
   └── Controller
dotnet add package CloudinaryDotNet
7. Attachment
   ├── TaskAttachment
   ├── Repository
   ├── UploadAttachment
   ├── DeleteAttachment
   ├── GetTaskAttachments
   └── Controller

8. Label
   ├── Label CRUD
   ├── TaskLabel
   ├── Assign Label
   ├── Remove Label
   ├── Get Task Labels
   └── Controller

9. Activity
   ├── ActivityLog Repository
   ├── Get Task Activities
   └── Controller
Project
   │
   └── Label
         │
         │
TaskItem ─────── TaskLabel ─────── Label
   │
   ├── TaskComment
   │       │
   │       └── CommentMention
   │
   ├── TaskAttachment
   │
   └── Checklist
           │
           └── ChecklistItem