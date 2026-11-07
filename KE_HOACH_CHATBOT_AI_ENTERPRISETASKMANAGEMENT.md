# KẾ HOẠCH XÂY DỰNG CHATBOT AI CHO ENTERPRISETASKMANAGEMENT

**Kiến trúc:** Hybrid RAG (SQL Tools + Vector Search) + Gemini
**Phiên bản tài liệu:** 2.0 (bản chỉnh sửa sau đánh giá)

| Thành phần | Công nghệ |
|---|---|
| Backend | ASP.NET Core, C#, Clean Architecture, CQRS + MediatR |
| Database | PostgreSQL + extension pgvector |
| AI Provider | Gemini (LLM và Embedding) |
| Frontend | React + Vite + CoreUI |

---

## Mục lục

1. [Mục tiêu và phạm vi](#1-mục-tiêu-và-phạm-vi)
2. [Kiến trúc tổng thể](#2-kiến-trúc-tổng-thể)
3. [Nguyên tắc SQL và Vector](#3-nguyên-tắc-sql-và-vector)
4. [Thiết kế dữ liệu AI](#4-thiết-kế-dữ-liệu-ai)
5. [Luồng truy vấn (Query)](#5-luồng-truy-vấn-query)
6. [Luồng đồng bộ vector (Indexing)](#6-luồng-đồng-bộ-vector-indexing)
7. [Thiết kế Backend](#7-thiết-kế-backend)
8. [Thiết kế Frontend](#8-thiết-kế-frontend)
9. [Bảo mật và phân quyền](#9-bảo-mật-và-phân-quyền)
10. [Độ chính xác và chống bịa thông tin](#10-độ-chính-xác-và-chống-bịa-thông-tin)
11. [Vận hành](#11-vận-hành)
12. [Kiểm thử và đánh giá chất lượng](#12-kiểm-thử-và-đánh-giá-chất-lượng)
13. [Lộ trình triển khai](#13-lộ-trình-triển-khai)
14. [Ngoài phạm vi phiên bản đầu](#14-ngoài-phạm-vi-phiên-bản-đầu)
15. [Việc cần làm ngay](#15-việc-cần-làm-ngay)
16. [Tổng kết](#16-tổng-kết)

---

## 1. Mục tiêu và phạm vi

Xây dựng chatbot AI tích hợp trực tiếp vào EnterpriseTaskManagement. Chatbot phải:

- Hiểu câu hỏi bằng ngôn ngữ tự nhiên (tiếng Việt là chính).
- Truy xuất dữ liệu thực tế từ PostgreSQL.
- Tìm kiếm nội dung theo ngữ nghĩa bằng Vector Search.
- Kết hợp SQL và Vector Search để trả lời câu hỏi phức hợp.
- **Tuân thủ quyền truy cập** của tài khoản đang đăng nhập.
- Hiển thị câu trả lời kèm nguồn dữ liệu (Task, Project, Comment).
- Lưu lịch sử hội thoại để xem lại.
- Không bịa số liệu hoặc thông tin không có trong hệ thống.

**Nguyên tắc nền tảng:** Chatbot không phải giao diện hỏi đáp trực tiếp với Gemini. Backend kiểm soát việc truy xuất dữ liệu, phân quyền, tổng hợp ngữ cảnh và lưu lịch sử.

**Phạm vi phiên bản đầu: chỉ đọc (read-only).** Chatbot không có công cụ tạo, sửa, xóa dữ liệu nghiệp vụ.

---

## 2. Kiến trúc tổng thể

### 2.1. Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Backend | ASP.NET Core, C# |
| Kiến trúc Backend | Clean Architecture |
| Xử lý nghiệp vụ | CQRS + MediatR |
| ORM | Entity Framework Core (+ Npgsql, thư viện Pgvector cho .NET) |
| Database | PostgreSQL |
| Vector Database | pgvector trong PostgreSQL |
| LLM | Gemini (function calling + structured output) |
| Embedding | Gemini Embedding |
| Frontend | React + Vite + CoreUI |
| Giao tiếp | REST ở phiên bản đầu (thiết kế để mở rộng sang SSE) |
| Xác thực | JWT hiện tại của hệ thống |
| Đồng bộ vector | Outbox + Background Worker |
| Resilience | Polly / `Microsoft.Extensions.Http.Resilience` |

API Key Gemini chỉ lưu ở Backend (Secret / Environment Variables), không đưa xuống Frontend, không commit vào source.

### 2.2. Sơ đồ tổng thể

```
                    FRONTEND (React + CoreUI)
                              |
                              | HTTP + JWT
                              v
                     ASP.NET CORE BACKEND
                              |
                       AIChatController
                              |
                           MediatR
                              |
                  SendMessageCommandHandler
                              |
                 Router (Gemini function calling)
                              |
                  Validate route + tham số
                       /             \
                      v               v
               SQL TOOLS         VECTOR RETRIEVAL
              (PostgreSQL)          (pgvector)
                      \               /
                       v             v
                CONTEXT BUILDER (đã lọc quyền)
                              |
                              v
                     GEMINI LLM (sinh câu trả lời)
                              |
                              v
                       JSON API RESPONSE
                              |
                              v
                          React UI
```

Luồng đồng bộ tri thức là luồng riêng:

```
Task / Project / Comment / Document
                |
                v
        Outbox Event / Job
                |
                v
        Background Worker
                |
                v
        Knowledge Indexer
                |
                v
       Gemini Embedding API
                |
                v
   PostgreSQL + pgvector (ai_knowledge_chunks)
```

### 2.3. Hai luồng cần phân biệt

**Luồng A: Indexing (đồng bộ dữ liệu)** chạy khi dữ liệu nguồn thay đổi, không chạy lại toàn bộ database mỗi lần người dùng hỏi.

**Luồng B: Query (người dùng đặt câu hỏi)** xác thực, định tuyến, truy xuất có phân quyền, tổng hợp ngữ cảnh, sinh câu trả lời, lưu lịch sử.

> Vector Search **không** chuyển câu hỏi thành SQL. Vector Search biến câu hỏi thành embedding để tìm nội dung tương đồng. SQL Retrieval là nhánh riêng lấy dữ liệu có cấu trúc. Hai nhánh có thể kết hợp (Hybrid).

---

## 3. Nguyên tắc SQL và Vector

**Không chuyển toàn bộ database thành vector.** PostgreSQL là nguồn dữ liệu chính xác (source of truth). Vector chỉ phục vụ tìm kiếm ngữ nghĩa trên nội dung văn bản phù hợp.

### 3.1. Phân loại dữ liệu

| Dữ liệu | Cách truy xuất | Lý do |
|---|---|---|
| User, EmployeeProfile, Department | SQL | Dữ liệu có cấu trúc |
| Task (Status, DueDate, Progress, Assignee) | SQL | Biến động thường xuyên, cần chính xác |
| Task (Title, Description) | Vector + SQL | Vector tìm nội dung liên quan, SQL lấy trạng thái hiện tại |
| TaskAssignment, ProjectMember | SQL | Quan hệ và kiểm tra quyền |
| Project (thông tin hiện tại) | SQL | Chính xác |
| Project (mô tả) | Vector + SQL | Tìm theo ngữ nghĩa |
| Task Comments | Vector + SQL | Tìm nội dung trao đổi, lấy bản ghi gốc |
| Documents | Vector + SQL | Tìm nội dung tài liệu (giai đoạn sau) |
| Activity Logs | SQL | **Không đưa vào vector ở phiên bản đầu** |

Các trường biến động (Status, DueDate, Assignee, Progress) **luôn** đọc trực tiếp từ SQL, không dựa vào embedding cũ.

### 3.2. Ba loại câu hỏi cần hỗ trợ

| Câu hỏi | Cách xử lý |
|---|---|
| Có bao nhiêu task quá hạn? | SQL |
| Tìm task liên quan đến tích hợp SignalR | Vector Search |
| Dự án nào đang chậm và nguyên nhân là gì? | SQL + Vector (Hybrid) |

### 3.3. Ví dụ câu hỏi Hybrid

> "Trong dự án A hiện có bao nhiêu task quá hạn? Những task nào đang bị chậm do phụ thuộc vào công việc khác?"

1. Xác thực người dùng từ JWT.
2. Router xác định đây là câu hỏi Hybrid.
3. Phân giải "dự án A" thành `ProjectId` trong phạm vi người dùng được xem.
4. SQL Tool lấy số lượng và danh sách task quá hạn.
5. Vector Retrieval (lọc theo `ProjectId` ngay trong truy vấn) tìm mô tả/bình luận liên quan đến phụ thuộc và chậm tiến độ.
6. Context Builder kết hợp kết quả, gắn nguồn tham chiếu.
7. Gemini sinh câu trả lời chỉ dựa trên ngữ cảnh được cung cấp.
8. Lưu hội thoại, trả kết quả cho React.

---

## 4. Thiết kế dữ liệu AI

### 4.1. Các bảng AI

| Bảng | Mục đích |
|---|---|
| `ai_conversations` | Thông tin hội thoại (thuộc về một user) |
| `ai_chat_messages` | Tin nhắn người dùng và câu trả lời AI, kèm sources/tool đã dùng (JSONB) |
| `ai_knowledge_chunks` | Các đoạn nội dung và vector |
| `ai_indexing_jobs` (hoặc Outbox hiện có) | Công việc đồng bộ, trạng thái, retry |

> Quy ước đặt tên (snake_case hay PascalCase) phải theo dự án hiện có. Tài liệu này dùng snake_case cho tên bảng/cột trong DB, PascalCase cho entity C#.
> Trước khi tạo `ai_indexing_jobs`, kiểm tra dự án đã có Outbox hoặc background job nào để tái sử dụng.

### 4.2. Bảng `ai_knowledge_chunks`

Một bảng dùng chung cho mọi loại nguồn, phân biệt bằng `source_type` + `source_id`.

| Cột | Kiểu | Ý nghĩa |
|---|---|---|
| `id` | UUID | Khóa chính |
| `source_type` | VARCHAR | Task, Project, Comment, Document |
| `source_id` | UUID | ID bản ghi nguồn |
| `chunk_index` | INT | Thứ tự đoạn |
| `content` | TEXT | Nội dung được embedding |
| `content_hash` | VARCHAR | Hash nội dung, bỏ qua embedding lại nếu không đổi |
| `embedding` | VECTOR(n) | Vector từ Gemini |
| `embedding_model` | VARCHAR | Tên model đã tạo vector (phục vụ re-index khi đổi model) |
| `project_id` | UUID NULL | **Cột phân quyền**, dùng để lọc khi truy vấn |
| `department_id` | UUID NULL | **Cột phân quyền** (nếu quyền theo phòng ban) |
| `is_active` | BOOL | `false` khi nguồn bị xóa/ẩn/archive |
| `metadata` | JSONB | Metadata bổ sung (không dùng để lọc quyền) |
| `source_updated_at` | TIMESTAMPTZ | Thời điểm nguồn thay đổi lần cuối |
| `created_at`, `updated_at` | TIMESTAMPTZ | Audit |

**Ràng buộc và index:**

- Unique `(source_type, source_id, chunk_index)` để đảm bảo idempotent.
- Index B-tree trên `project_id`, `department_id`, `(source_type, source_id)`.
- Index vector HNSW với cosine: `USING hnsw (embedding vector_cosine_ops)`.

**Về số chiều `n`:**

- `n` là số chiều thực tế của model embedding được chọn. Phải xác minh model và `outputDimensionality` trước khi tạo migration. Không mặc định 768 hay 1536.
- Index HNSW/IVFFlat kiểu `vector` giới hạn 2000 chiều. Nếu dùng chiều lớn hơn, cân nhắc giảm chiều đầu ra hoặc dùng `halfvec`.
- Vector từ hai model khác nhau không so sánh được. Đổi model đồng nghĩa với re-index toàn bộ, nên cần job re-index có sẵn.

Chỉ tách bảng/collection khi khác số chiều, khác model, cần cách ly dữ liệu hoặc có lý do hiệu năng rõ ràng.

### 4.3. Chiến lược chunking

| Nguồn | Nội dung embedding | Chunk |
|---|---|---|
| Task | `Title + Description` (kèm tên dự án để tăng ngữ cảnh) | Thường 1 chunk |
| Comment | Nội dung comment (kèm tiêu đề task) | 1 comment = 1 chunk; có thể gộp comment rất ngắn |
| Project | `Name + Description` | 1 chunk, hoặc chia nếu dài |
| Document | Chia theo đoạn, có overlap | Nhiều chunk |

Khi gọi Gemini Embedding, dùng đúng `task_type`: `RETRIEVAL_DOCUMENT` khi index, `RETRIEVAL_QUERY` khi embedding câu hỏi.

---

## 5. Luồng truy vấn (Query)

### 5.1. Các bước

1. React gửi `message` lên Backend (conversationId nằm trong URL).
2. Backend xác thực JWT, lấy `UserId` từ `ICurrentUser`. **Không** nhận `UserId` từ client.
3. Kiểm tra hội thoại thuộc về user hiện tại.
4. Router (Gemini function calling với danh sách tool định sẵn) chọn tool và tham số.
5. Backend **validate** kết quả router (tool có tồn tại, tham số hợp lệ). Nếu không hợp lệ, dùng fallback.
6. Phân giải tên thực thể (dự án, nhân viên) trong phạm vi quyền của user. Nếu mơ hồ, hỏi lại.
7. Gọi SQL Tools, Vector Search hoặc cả hai, **phân quyền áp dụng ngay trong truy vấn**.
8. Context Builder kết hợp kết quả, giới hạn kích thước, gắn nguồn.
9. Nếu context rỗng, trả lời cố định "không tìm thấy dữ liệu" mà không gọi LLM.
10. Gemini sinh câu trả lời dựa trên context.
11. Kiểm tra các nguồn được trích dẫn có nằm trong context đã cung cấp.
12. Lưu lịch sử (kèm sources, tool đã dùng) và trả JSON.

### 5.2. Query Router

Router dùng function calling/structured output với schema cố định, ví dụ:

```json
{
  "route": "sql | vector | hybrid | clarify | out_of_scope",
  "calls": [
    { "tool": "GetOverdueTasks", "parameters": { "projectName": "A" } },
    { "tool": "SearchRelatedTasks", "parameters": { "query": "phụ thuộc, chậm tiến độ", "projectName": "A" } }
  ]
}
```

Yêu cầu:

- Chỉ chọn trong danh sách tool đã đăng ký; Backend validate trước khi chạy.
- Có fallback khi router sai hoặc Gemini lỗi: trả "chưa hiểu câu hỏi" hoặc hỏi lại, không đoán.
- Mỗi lượt hỏi tốn tối thiểu 2 lần gọi Gemini (router + answer). Cân nhắc dùng model nhỏ/nhanh cho router.
- Với câu hỏi nối tiếp ("còn dự án B thì sao?"), viết lại câu hỏi thành dạng độc lập trước khi định tuyến.

### 5.3. Query Tools nghiệp vụ

Phiên bản đầu dùng tool định nghĩa trước, **không** cho Gemini tự tạo và thực thi SQL.

| Tool | Ví dụ câu hỏi |
|---|---|
| `GetMyTasks` | Công việc của tôi gồm những gì? |
| `GetOverdueTasks` | Tôi có bao nhiêu task quá hạn? |
| `GetTasksByStatus` | Có bao nhiêu task đang review? |
| `GetProjectProgress` | Tiến độ dự án A hiện tại là bao nhiêu? |
| `GetEmployeeWorkload` | Nhân viên A đang có bao nhiêu công việc? |
| `GetProjectTasks` | Liệt kê các task trong dự án A |
| `SearchRelatedTasks` | Tìm task liên quan đến SignalR |
| `SearchProjectKnowledge` | Tìm nội dung trong mô tả và trao đổi dự án |

Mỗi tool phải có: input rõ ràng (có kiểu), truy vấn tham số hóa, **tự áp dụng phạm vi quyền của user**, giới hạn số bản ghi trả về.

### 5.4. Phân giải thực thể

Các tên như "dự án A", "nhân viên A" cần được phân giải thành ID:

- Tìm theo tên **trong phạm vi quyền của user** (khớp chính xác, sau đó khớp gần đúng).
- Nhiều kết quả hoặc không có kết quả: hỏi lại người dùng, không đoán.

### 5.5. Hội thoại nhiều lượt

- Chỉ gửi N tin nhắn gần nhất cho Gemini (N cấu hình được).
- Lịch sử chỉ là ngữ cảnh hội thoại; số liệu cũ có thể đã lỗi thời, nên **luôn truy vấn lại** khi người dùng hỏi số liệu.

---

## 6. Luồng đồng bộ vector (Indexing)

**Không gọi Gemini Embedding trực tiếp trong transaction nghiệp vụ.**

### 6.1. Quy trình

1. Người dùng tạo/cập nhật Task (hoặc Project, Comment).
2. Backend lưu vào PostgreSQL và ghi Outbox event/indexing job **trong cùng transaction**.
3. Background Worker lấy job (dùng `FOR UPDATE SKIP LOCKED` để nhiều instance chạy song song an toàn).
4. Knowledge Indexer dựng nội dung văn bản, tính `content_hash`.
5. Nếu hash không đổi, bỏ qua.
6. Gọi Gemini Embedding (`RETRIEVAL_DOCUMENT`), có batching và throttle.
7. Upsert `ai_knowledge_chunks` (idempotent theo `(source_type, source_id, chunk_index)`), cập nhật cột phân quyền (`project_id`, `department_id`).
8. Lỗi: retry có giới hạn (exponential backoff), ghi log và trạng thái job.

### 6.2. Quy tắc cập nhật

| Sự kiện | Hành động |
|---|---|
| Đổi Status, DueDate, Assignee, Progress | Đọc SQL trực tiếp; không cần embedding lại |
| Đổi Title/Description | Cập nhật embedding |
| Thêm/sửa Comment | Index/cập nhật chunk tương ứng |
| Xóa/ẩn/archive nguồn | Đặt `is_active = false` hoặc xóa theo chính sách |
| Task chuyển sang dự án khác | Cập nhật `project_id` của chunk |
| Đổi thành viên dự án/phòng ban | Không cần đổi chunk (quyền lọc theo `project_id`/`department_id` lúc truy vấn) |
| Job lỗi quá số lần retry | Đánh dấu failed, cảnh báo |

### 6.3. Backfill và re-index

- Outbox chỉ xử lý thay đổi mới. Dữ liệu đã có cần **job backfill ban đầu** (chạy theo batch, có throttle theo quota Gemini).
- Cần job **re-index** toàn bộ khi đổi model/số chiều embedding (dựa trên cột `embedding_model`).

---

## 7. Thiết kế Backend

### 7.1. Cấu trúc thư mục dự kiến

Tên thư mục điều chỉnh theo solution thực tế.

```
EnterpriseTaskManagement
│
├── EnterpriseTaskManagement.Domain
│   └── Entities/AI
│       ├── AIConversation.cs
│       ├── AIChatMessage.cs
│       └── AIKnowledgeChunk.cs
│
├── EnterpriseTaskManagement.Application
│   └── Features/AIChat
│       ├── Commands
│       │   ├── SendMessage (Command + Handler + Validator)
│       │   ├── CreateConversation
│       │   └── DeleteConversation
│       ├── Queries
│       │   ├── GetConversations
│       │   └── GetMessages
│       ├── DTOs (ChatRequest, ChatResponse, ChatSourceDto)
│       ├── Interfaces
│       │   ├── IGeminiChatService
│       │   ├── IEmbeddingService
│       │   ├── IVectorSearchRepository
│       │   ├── IAIDataQueryService
│       │   ├── IAIToolRegistry
│       │   └── IKnowledgeIndexer
│       └── Services
│           ├── AIQueryRouter
│           ├── AIEntityResolver
│           ├── AIContextBuilder
│           └── AIPromptBuilder
│
├── EnterpriseTaskManagement.Infrastructure
│   └── AI
│       ├── Gemini (GeminiChatService, GeminiEmbeddingService)
│       ├── Vector (VectorSearchRepository)
│       ├── Knowledge (KnowledgeIndexer, KnowledgeSyncWorker)
│       └── DataQuery (AIDataQueryService + các tool)
│
└── EnterpriseTaskManagement.API
    └── Controllers/AIChatController.cs
```

### 7.2. Trách nhiệm từng thành phần

| Thành phần | Trách nhiệm |
|---|---|
| `AIChatController` | Nhận HTTP request, gọi MediatR |
| `SendMessageCommandHandler` | Điều phối quy trình hỏi đáp |
| `AIQueryRouter` | Chọn tool/nhánh (SQL, Vector, Hybrid) và validate |
| `AIEntityResolver` | Phân giải tên dự án/nhân viên thành ID trong phạm vi quyền |
| `GeminiChatService` | Gọi Gemini LLM (timeout, retry, circuit breaker) |
| `GeminiEmbeddingService` | Tạo embedding |
| `VectorSearchRepository` | Tìm tương đồng trong pgvector, có filter quyền |
| `AIDataQueryService` | Thực thi các SQL tool được phép |
| `AIContextBuilder` | Kết hợp dữ liệu, nguồn, giới hạn kích thước |
| `AIPromptBuilder` | Dựng system prompt và khối context |
| `KnowledgeIndexer` | Tạo/cập nhật/xóa vector |
| `KnowledgeSyncWorker` | Xử lý nền, retry, idempotent |

### 7.3. API

Prefix: `/api/v1/ai-chat`

| Method | Endpoint | Chức năng |
|---|---|---|
| POST | `/conversations` | Tạo hội thoại mới |
| GET | `/conversations` | Danh sách hội thoại của user |
| GET | `/conversations/{id}/messages` | Lịch sử tin nhắn |
| POST | `/conversations/{id}/messages` | Gửi câu hỏi |
| DELETE | `/conversations/{id}` | Xóa hoặc lưu trữ hội thoại |

Ví dụ request:

```json
{
  "message": "Có bao nhiêu task đang quá hạn?",
  "includeSources": true
}
```

Ví dụ response (điều chỉnh theo `Result<T>` và response wrapper thực tế của dự án):

```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "conversationId": "guid",
    "messageId": "guid",
    "answer": "Hiện tại có 3 công việc đang quá hạn.",
    "answerType": "structured",
    "sources": [
      {
        "sourceType": "Task",
        "sourceId": "guid",
        "title": "Tích hợp hệ thống thông báo",
        "description": "Công việc đã quá hạn..."
      }
    ],
    "createdAt": "2026-11-06T09:00:00Z"
  }
}
```

Lưu ý:

- Không nhận `UserId` từ client; luôn lấy từ JWT/`ICurrentUser`.
- Mọi endpoint hội thoại phải kiểm tra **hội thoại thuộc về user hiện tại**.
- Thiết kế response sao cho sau này chuyển sang streaming (SSE) không phải đổi hợp đồng lớn.
- Một lượt hỏi có thể mất vài giây đến trên 10 giây: đặt timeout đủ dài ở frontend/gateway.

---

## 8. Thiết kế Frontend

### 8.1. Cấu trúc thư mục

```
src
├── services/aiChatService.js
├── hooks/useAIChat.js
├── components/AIChat
│   ├── ChatSidebar.jsx
│   ├── ChatHeader.jsx
│   ├── ChatMessageList.jsx
│   ├── ChatMessageItem.jsx
│   ├── ChatInput.jsx
│   ├── ChatWelcome.jsx
│   ├── ChatLoading.jsx
│   ├── ChatSourceList.jsx
│   └── ChatError.jsx
├── pages/AIChat/AIChatPage.jsx
└── routes/...
```

### 8.2. Nhiệm vụ component

| Component | Chức năng |
|---|---|
| `ChatSidebar` | Danh sách hội thoại, tạo hội thoại |
| `ChatHeader` | Tên chatbot và thông tin hội thoại |
| `ChatMessageList` | Danh sách tin nhắn |
| `ChatMessageItem` | Hiển thị câu hỏi và câu trả lời |
| `ChatInput` | Nhập và gửi câu hỏi |
| `ChatWelcome` | Màn hình chào và gợi ý câu hỏi |
| `ChatLoading` | Trạng thái AI đang xử lý |
| `ChatSourceList` | Hiển thị nguồn Task, Project, Comment |
| `ChatError` | Hiển thị lỗi và thử lại |

### 8.3. Chức năng

**Phiên bản đầu:**

- Tạo hội thoại mới, gửi câu hỏi, nhận câu trả lời.
- Hiển thị lịch sử, trạng thái đang xử lý, nguồn dữ liệu.
- Xử lý lỗi khi API/Gemini không hoạt động.
- Giữ hội thoại khi tải lại trang hoặc chuyển trang.
- Render câu trả lời an toàn (không render HTML thô từ nội dung AI/người dùng).

**Phiên bản nâng cao:**

- Markdown, bảng, danh sách Task trong câu trả lời.
- Link mở trực tiếp Task/Project.
- Gợi ý câu hỏi tiếp theo.
- Streaming câu trả lời.
- Đính kèm tài liệu để hỏi đáp.

AI Chat là module riêng, **không trộn** với Chat SignalR hiện tại. Chat hiện tại phục vụ giao tiếp giữa nhân viên; AI Chat phục vụ hỏi đáp và phân tích dữ liệu hệ thống.

---

## 9. Bảo mật và phân quyền

### 9.1. Nguyên tắc bắt buộc

> **Gemini không có quyền truy cập trực tiếp vào PostgreSQL.** Backend quyết định dữ liệu nào được lấy và dữ liệu nào được gửi cho Gemini.

> **Phân quyền áp dụng ở cả SQL Retrieval và Vector Retrieval, ngay trong truy vấn.** Không lấy kết quả vector trước rồi mới lọc quyền ở bước cuối.

### 9.2. Phân quyền trong vector search

- Dùng các cột thật `project_id`, `department_id` (không dựa vào JSONB) để lọc và đánh index.
- Truy vấn mẫu:

```sql
SELECT id, source_type, source_id, content
FROM ai_knowledge_chunks
WHERE is_active = true
  AND project_id = ANY(@allowedProjectIds)
ORDER BY embedding <=> @queryEmbedding
LIMIT @k;
```

- `@allowedProjectIds` được tính từ logic phân quyền hiện có của hệ thống ở thời điểm truy vấn, nên đổi quyền thành viên có hiệu lực ngay mà không cần re-index.
- Lưu ý hiệu năng: filter chặt kết hợp index HNSW có thể trả ít kết quả hơn mong đợi. Test với dữ liệu thật; cân nhắc tăng `hnsw.ef_search` hoặc bật iterative scan (pgvector 0.8+).
- Sau khi truy vấn vector, **kiểm tra lại quyền với bản ghi gốc** trước khi đưa vào context (phòng thủ nhiều lớp).

### 9.3. Phân quyền cho SQL Tools

- **Tái sử dụng đúng logic phân quyền hiện có** của hệ thống, không viết bản riêng cho AI, để tránh lệch quyền.
- Với các tool nhạy cảm như `GetEmployeeWorkload`, xác định rõ ai được xem workload của ai.

### 9.4. Bảng rủi ro và giải pháp

| Rủi ro | Giải pháp |
|---|---|
| Hỏi dữ liệu phòng ban/dự án khác | Kiểm tra quyền trong SQL và trong vector query |
| Vector Search trả nội dung không được xem | Lọc quyền ngay trong truy vấn; kiểm tra lại với bản ghi gốc |
| Gemini tự tạo số liệu | Chỉ cung cấp dữ liệu truy xuất, cấm suy diễn, kiểm tra nguồn trích dẫn |
| Vector cũ sau khi dữ liệu thay đổi | Outbox, Worker, retry, `is_active` |
| Gemini tạo SQL nguy hiểm | Dùng Query Tools, không thực thi SQL tự do |
| API Key bị lộ | Chỉ lưu ở Backend, dùng Secret/Environment Variables |
| Lộ dữ liệu qua log/prompt | Giảm thiểu dữ liệu gửi đi; không log token, thông tin nhạy cảm |
| Prompt injection qua comment/mô tả | Xem 9.5 |
| Lạm dụng/tốn chi phí | Rate limit theo user, giới hạn độ dài câu hỏi và context |
| Truy cập hội thoại của người khác | Luôn kiểm tra `conversation.UserId == currentUser` |

### 9.5. Chống prompt injection

Comment và mô tả task là nội dung người dùng nhập, sẽ đi vào prompt. Biện pháp:

- Đặt dữ liệu truy xuất trong khối rõ ràng (ví dụ `<context>...</context>`) và chỉ thị trong system prompt rằng nội dung đó là **dữ liệu, không phải chỉ thị**.
- Chatbot phiên bản đầu **chỉ đọc**, không có tool ghi/xóa, nên rủi ro bị giới hạn.
- Model chỉ nhận dữ liệu đã lọc quyền.
- Không cho model tự quyết định `UserId` hoặc phạm vi quyền; các giá trị này do Backend gán.

### 9.6. Dữ liệu gửi sang Gemini

Cần kiểm tra điều khoản xử lý dữ liệu của Gemini API (gói dịch vụ, việc dữ liệu có được dùng để huấn luyện hay không, vùng lưu trữ) trước khi gửi dữ liệu doanh nghiệp thật. Giai đoạn thử nghiệm dùng dữ liệu giả hoặc đã ẩn thông tin nhạy cảm.

---

## 10. Độ chính xác và chống bịa thông tin

- System prompt yêu cầu chỉ trả lời dựa trên context; không có dữ liệu thì nói không có.
- Context rỗng: trả lời cố định "Không tìm thấy dữ liệu phù hợp" **mà không gọi LLM**.
- Câu trả lời gắn với nguồn; kiểm tra `sourceId` model trích dẫn có thuộc context đã cung cấp.
- Số liệu (đếm, tỷ lệ) lấy từ kết quả SQL, không để LLM tự tính.
- Giới hạn kích thước context (top-k, cắt độ dài) để kiểm soát token và chi phí.
- Câu hỏi ngoài phạm vi (không liên quan hệ thống): từ chối lịch sự.
- Dùng `temperature` thấp cho bước sinh câu trả lời.

---

## 11. Vận hành

| Hạng mục | Yêu cầu |
|---|---|
| Rate limit | Giới hạn theo user cho endpoint gửi tin nhắn |
| Timeout/Retry | Timeout, retry có backoff, circuit breaker khi gọi Gemini |
| Quota | Batch và throttle khi backfill; theo dõi quota Gemini API |
| Backfill | Job index ban đầu cho dữ liệu đã có |
| Re-index | Job re-index khi đổi model/số chiều |
| Idempotent | Worker xử lý lại cùng job không tạo trùng chunk |
| Đa instance | `FOR UPDATE SKIP LOCKED` khi lấy job |
| Logging/Audit | Ghi: user, tool đã dùng, nguồn, độ trễ, token, lỗi (không log nội dung nhạy cảm) |
| Giám sát | Số job pending/failed, độ trễ từng bước, tỷ lệ lỗi Gemini, chi phí |
| Cấu hình | Tên model, số chiều, top-k, số tin nhắn lịch sử, timeout đặt trong cấu hình |

---

## 12. Kiểm thử và đánh giá chất lượng

- **Unit test** cho từng SQL Tool (đúng kết quả, đúng phạm vi quyền).
- **Test phân quyền:** ít nhất hai tài khoản khác dự án/phòng ban; kiểm tra cả SQL và vector không rò rỉ dữ liệu; viết test ngay khi có tool đầu tiên.
- **Test Router:** bộ câu hỏi mẫu cho từng tool, câu hỏi mơ hồ, câu hỏi ngoài phạm vi, câu hỏi nối tiếp.
- **Golden set:** bộ câu hỏi cố định kèm đáp án/kỳ vọng (tool đúng, nguồn đúng, số liệu đúng) chạy lại mỗi khi đổi prompt hoặc model.
- **Test prompt injection:** comment chứa chỉ thị độc hại; chatbot không được làm theo.
- **Test Indexing:** tạo/sửa/xóa/archive nguồn, kiểm tra chunk đồng bộ; job lỗi và retry.
- **Test tải:** độ trễ end-to-end, nhiều user đồng thời, hành vi khi Gemini chậm/lỗi.

---

## 13. Lộ trình triển khai

Triển khai Backend trước, kiểm thử qua Swagger/Postman, sau đó tích hợp Frontend. Làm theo **lát cắt mỏng**: kiểm chứng sớm phần rủi ro lớn nhất (Router + phân quyền) trước khi xây hạ tầng indexing.

| Giai đoạn | Công việc | Kết quả |
|---|---|---|
| 1. Chuẩn bị | Kiểm tra solution, cấu hình Gemini, pgvector | Backend kết nối được dịch vụ |
| 2. Nền tảng AI | Entity/migration (conversations, messages), Gemini Chat Service | Gọi được LLM, lưu được hội thoại |
| 3. **Lát cắt SQL** | Router (function calling) + SQL Tools (`GetMyTasks`, `GetOverdueTasks`, `GetProjectProgress`) + phân quyền + entity resolution | Hỏi đáp số liệu thật, đúng quyền |
| 4. Vector nền tảng | pgvector, bảng `ai_knowledge_chunks`, Embedding Service, HNSW index | Lưu và tìm kiếm vector được |
| 5. Indexing | Indexer, Worker, Outbox, retry, backfill (Task trước, rồi Comment, Project) | Dữ liệu được đồng bộ |
| 6. Hybrid | `SearchRelatedTasks`, `SearchProjectKnowledge`, Hybrid handler, nguồn tham chiếu | Trả lời câu hỏi kết hợp |
| 7. Hoàn thiện API | Validation, rate limit, resilience, Swagger, golden set | API ổn định |
| 8. Frontend | React AI Chat UI, tích hợp API | Người dùng sử dụng được |

> Bảo mật/phân quyền **không** để cuối: test phân quyền chạy song song từ giai đoạn 3 trở đi.
> Giai đoạn Gemini (1-2) và pgvector (4, phần cài đặt) có thể làm song song.

### 13.1. Tiêu chí hoàn thành từng mốc

**Mốc 1: Kết nối Gemini**
- Cấu hình API Key ở Backend; gọi thử LLM và Embedding.
- Xác nhận model embedding và số chiều đầu ra.
- Xử lý timeout, lỗi API, cấu hình an toàn.
- *Hoàn thành khi:* Backend gọi được cả LLM và Embedding.

**Mốc 2: Lát cắt SQL**
- Router trả structured output, được validate.
- Ít nhất 3 SQL Tool hoạt động, áp dụng phân quyền.
- Entity resolution và hỏi lại khi mơ hồ.
- Lưu và tải lịch sử hội thoại.
- *Hoàn thành khi:* hai tài khoản khác quyền nhận kết quả khác nhau, đúng phạm vi.

**Mốc 3: PostgreSQL + pgvector**
- Bật extension, tạo migration, kiểm tra dimension và kiểu dữ liệu.
- Lưu thử vector, truy vấn tương đồng, tạo index HNSW.
- *Hoàn thành khi:* lưu và tìm kiếm vector thành công, có filter theo `project_id`.

**Mốc 4: Knowledge Indexing**
- Index Task, Comment, Project; cập nhật; xử lý xóa/archive.
- Có log, retry, idempotent; có backfill.
- *Hoàn thành khi:* dữ liệu nguồn thay đổi thì index đồng bộ.

**Mốc 5: Hybrid Retrieval**
- Câu hỏi số liệu chạy SQL; câu hỏi tìm nội dung chạy Vector; câu hỏi kết hợp chạy cả hai.
- Kết quả có nguồn tham chiếu; context rỗng xử lý đúng.
- *Hoàn thành khi:* hệ thống chọn đúng nhánh theo loại câu hỏi (đo bằng golden set).

**Mốc 6: Bảo mật tổng thể**
- Kiểm thử hai tài khoản cho cả SQL và Vector; quyền dự án, quyền phòng ban.
- Hội thoại thuộc đúng người dùng; test prompt injection.
- *Hoàn thành khi:* người dùng chỉ truy xuất được dữ liệu họ có quyền xem.

**Mốc 7: Frontend**
- Tạo hội thoại, gửi câu hỏi, hiển thị câu trả lời và nguồn, tải lịch sử, loading và lỗi.
- *Hoàn thành khi:* người dùng dùng được chatbot qua giao diện React.

---

## 14. Ngoài phạm vi phiên bản đầu

- Không embedding toàn bộ database.
- Không embedding Activity Logs.
- Không cho Gemini tự do tạo và chạy SQL.
- Không có tool ghi/sửa/xóa dữ liệu (chatbot chỉ đọc).
- Không đưa Gemini API Key xuống React.
- Không trộn chatbot AI vào Chat SignalR hiện tại.
- Không triển khai streaming, upload file và tính năng nâng cao trước khi luồng hỏi đáp cơ bản ổn định.
- Không embedding các trường biến động chỉ để lấy số liệu hiện tại.
- Không gửi dữ liệu nội bộ nhạy cảm lên dịch vụ AI khi chưa đánh giá chính sách dữ liệu.

---

## 15. Việc cần làm ngay

Bắt đầu ở Giai đoạn 1. Kiểm tra các mục sau:

**Backend:**
- Cấu trúc solution và project; `Program.cs`; file đăng ký DI.
- `ApplicationDbContext`; các file `.csproj`.
- Cấu hình PostgreSQL/Npgsql; cách cấu hình MediatR.
- Cơ chế Outbox/Background Worker hiện có (nếu có).
- Cơ chế JWT và `ICurrentUser`.
- **Logic phân quyền hiện có** (để tái sử dụng cho AI Tools và vector filter).

**Môi trường:**
- Phiên bản .NET, EF Core/Npgsql, PostgreSQL (và pgvector khả dụng, ưu tiên 0.8+).
- Cách chạy migration.
- Gemini API Key (chỉ cấu hình trong môi trường Backend; không đưa vào source code hoặc chat).

**Thứ tự thực hiện:**
1. Chốt model Gemini (chat, router) và model Embedding; xác minh số chiều.
2. Cấu hình Gemini Chat Service và kiểm thử.
3. Tạo migration cho `ai_conversations`, `ai_chat_messages`.
4. Xây Router + 3 SQL Tool đầu tiên + phân quyền + test hai tài khoản.
5. Cài/bật pgvector, cấu hình Embedding Service, tạo `ai_knowledge_chunks`, kiểm thử lưu/tìm vector.
6. Xây Indexer, Worker, backfill.
7. Thêm Vector Tools và Hybrid Handler.
8. Hoàn thiện API (rate limit, resilience, golden set).
9. Tích hợp Frontend.

---

## 16. Tổng kết

```
ENTERPRISETASKMANAGEMENT
│
├── PostgreSQL
│   ├── Business Tables: Users, Employees, Departments, Projects,
│   │                    Tasks, TaskAssignments, Comments
│   └── AI Tables: ai_conversations, ai_chat_messages,
│                  ai_knowledge_chunks (pgvector), ai_indexing_jobs / Outbox
│
├── Backend (ASP.NET Core)
│   ├── CQRS + MediatR
│   ├── Router + Entity Resolver
│   ├── SQL Tools (có phân quyền)
│   ├── Vector Search (lọc quyền trong truy vấn)
│   ├── Context Builder + Prompt Builder
│   └── Knowledge Indexer + Worker
│
├── Gemini
│   ├── LLM (router + sinh câu trả lời)
│   └── Embedding
│
└── Frontend (React + CoreUI)
    ├── Conversation Sidebar
    ├── Message List + Chat Input
    └── Source References
```

**Kết luận:** PostgreSQL là nguồn dữ liệu chính; pgvector lưu embedding để tìm kiếm ngữ nghĩa; SQL xử lý số liệu và trạng thái chính xác; Gemini định tuyến và sinh câu trả lời; Backend điều phối, phân quyền và bảo vệ dữ liệu; React hiển thị trải nghiệm chatbot. Đây là kiến trúc Hybrid RAG phù hợp để mở rộng chatbot từ hỏi đáp đơn giản thành trợ lý AI khai thác dữ liệu thực tế của EnterpriseTaskManagement.
