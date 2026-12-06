# TÀI LIỆU TRÍ TUỆ NHÂN TẠO & PWA WEB PUSH NOTIFICATION (GIAI ĐOẠN 3)

> **Dự án**: Enterprise Task Management System  
> **Kiến trúc**: .NET 8 Clean Architecture & React 19 + TypeScript + Vite + CoreUI  
> **Tài liệu**: Tổng kết tính năng, luồng nghiệp vụ và hướng dẫn API Giai đoạn 3 (AI & PWA)  

---

## 1. MỤC TIÊU VÀ PHẠM VI GIAI ĐOẠN 3

Theo định hướng chuẩn hóa doanh nghiệp và yêu cầu tinh gọn (*tạm hoãn 2FA TOTP và Google/Microsoft SSO để triển khai sau*), Giai đoạn 3 tập trung trang bị bộ công cụ thông minh nâng cao năng suất và trải nghiệm di động:

1. **AI Task Breakdown (Tự động phân rã công việc)**:
   - Sử dụng LLM (Google Gemini kết hợp mô hình heuristic dự phòng) phân tích tiêu đề và mô tả công việc.
   - Tự động sinh ra 3 - 6 đầu việc con (checklist items) cụ thể, có thể thực hiện theo chuẩn Agile.
   - Tùy chọn `autoApply: true` cho phép tự động chèn các đầu việc này vào Checklist của task và tính lại tỷ lệ tiến độ hoàn thành.
2. **AI Task Thread Summarizer (Tự động tóm tắt thảo luận)**:
   - Trích xuất toàn bộ bình luận trao đổi trong công việc theo dòng thời gian.
   - Tự động tổng hợp và cấu trúc hóa dưới dạng Markdown:
     - 📌 **Chủ đề thảo luận chính**
     - 💡 **Các thống nhất hoặc giải pháp quan trọng**
     - ⚡ **Hành động tiếp theo (Action items)**
   - Giúp các thành viên mới hoặc người quản lý nắm bắt nhanh diễn biến mà không cần đọc hàng chục tin nhắn/bình luận.
3. **AI Project Risk Forecasting (Dự báo rủi ro & tiến độ dự án)**:
   - Thu thập số liệu thời gian thực: Tổng công việc, tỷ lệ hoàn thành, số lượng task trễ hạn, tiến độ kỳ vọng so với thực tế, số ngày còn lại đến hạn chót.
   - Thuật toán định lượng rủi ro từ 0 đến 100% kèm phân loại mức độ: **Thấp**, **Trung bình**, **Cao**.
   - Trí tuệ nhân tạo đưa ra chẩn đoán sức khỏe dự án và danh sách khuyến nghị hành động cụ thể để PM điều phối nhân sự, cắt giảm phạm vi (descope) hoặc đàm phán gia hạn.
4. **PWA (Progressive Web App) & Web Push Notification**:
   - Thiết lập `manifest.json` và đăng ký Service Worker `sw.js` giúp web có thể cài đặt như ứng dụng gốc trên Desktop và Mobile.
   - Tích hợp chuẩn **VAPID Web Push (RFC 8292)**:
     - Cho phép người dùng cấp quyền và đăng ký nhận thông báo đẩy trực tiếp tới trình duyệt.
     - Nhận cảnh báo ngay lập tức ngay cả khi người dùng không mở tab hệ thống.
     - Tích hợp tính năng gửi thông báo thử nghiệm để kiểm tra kết nối thiết bị.

---

## 2. LUỒNG NGHIỆP VỤ & SƠ ĐỒ TUẦN TỰ (MERMAID)

### 2.1. Phân rã công việc bằng AI (Task Breakdown)

```mermaid
sequenceDiagram
    autonumber
    actor Dev as Người thực hiện / PM
    participant FE as TaskDetailModal / TaskAIAssistantModal
    participant BE as AIAssistantController
    participant AI as Gemini LLM / Heuristic Engine
    participant DB as SQL Server (Checklist & Items)

    Dev->>FE: Bấm "✨ Trợ lý AI" -> Chọn Tab "Phân rã công việc"
    FE->>BE: POST /api/v1/ai/tasks/{id}/breakdown (autoApply: false)
    BE->>AI: Gửi Prompt phân rã dựa trên Title & Description
    AI-->>BE: Danh sách 3-6 đầu việc con (Markdown/Text)
    BE-->>FE: Trả về TaskBreakdownDto (danh sách items đề xuất)
    FE-->>Dev: Hiển thị preview các bước thực hiện
    Dev->>FE: Bấm "Áp dụng vào Checklist"
    FE->>BE: POST /api/v1/ai/tasks/{id}/breakdown (autoApply: true)
    BE->>DB: Tạo Checklist mới hoặc dùng Checklist hiện tại
    BE->>DB: Thêm ChecklistItem cho từng mục & RecalculateProgress
    BE-->>FE: Thành công & Refresh giao diện Checklist ngay lập tức
```

### 2.2. Dự báo rủi ro dự án bằng AI (Project Risk Forecast)

```mermaid
sequenceDiagram
    autonumber
    actor PM as Quản lý dự án (PM)
    participant FE as KanbanHeader / ProjectRiskForecastModal
    participant BE as AIAssistantController
    participant DB as SQL Server (Project Statistics)
    participant AI as Gemini LLM Engine

    PM->>FE: Bấm "✨ Dự báo rủi ro AI" trên bảng Kanban
    FE->>BE: GET /api/v1/ai/projects/{id}/risk-forecast
    BE->>DB: Lấy thống kê: Tasks, Completed, Overdue, StartDate, EndDate
    BE->>BE: Tính toán RiskScore (0-100) & Lag giữa tiến độ kỳ vọng vs thực tế
    BE->>AI: Gửi Prompt phân tích rủi ro với số liệu dự án
    AI-->>BE: Chẩn đoán nguyên nhân & 3-4 khuyến nghị hành động
    BE-->>FE: Trả về ProjectRiskForecastDto
    FE-->>PM: Hiển thị bảng điều khiển rủi ro (Gauge rủi ro, Chỉ số, Chẩn đoán, Khuyến nghị)
```

### 2.3. Đăng ký & Gửi thông báo đẩy Web Push (PWA Web Push)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng trình duyệt
    participant SW as Service Worker (sw.js)
    participant FE as NotificationPage (Web Push Card)
    participant BE as NotificationsController (WebPushService)

    User->>FE: Bấm "Bật thông báo đẩy"
    FE->>BE: GET /api/notifications/push/public-key
    BE-->>FE: Trả về VAPID Public Key
    FE->>SW: PushManager.subscribe(VAPID Key)
    SW-->>FE: Trả về PushSubscription (Endpoint, P256DH, Auth)
    FE->>BE: POST /api/notifications/push/subscribe
    BE->>BE: Lưu Subscription vào danh sách thiết bị của UserId
    BE-->>FE: HTTP 200 - Đăng ký thành công
    FE->>BE: POST /api/notifications/push/test (Thử nghiệm)
    BE->>SW: Dispatch Push Notification
    SW-->>User: Hiển thị Notification trên góc màn hình Desktop/Mobile
```

---

## 3. DANH SÁCH API ENDPOINTS MỚI CỦA GIAI ĐOẠN 3

| Method | Endpoint | Quyền hạn | Mô tả chức năng |
|---|---|---|---|
| `POST` | `/api/v1/ai/tasks/{taskId}/breakdown` | Thành viên dự án | Dùng AI phân rã công việc thành checklist; hỗ trợ tự động lưu vào task |
| `POST` | `/api/v1/ai/tasks/{taskId}/summarize` | Thành viên dự án | Dùng AI tóm tắt diễn biến và các quyết định trong bình luận công việc |
| `GET` | `/api/v1/ai/projects/{projectId}/risk-forecast` | Thành viên dự án, PM | Dùng AI đánh giá rủi ro trễ hạn, tiến độ kỳ vọng và khuyến nghị khắc phục |
| `GET` | `/api/notifications/push/public-key` | Công khai / Authenticated | Lấy khóa công khai VAPID phục vụ đăng ký PushSubscription |
| `POST` | `/api/notifications/push/subscribe` | Authenticated User | Đăng ký thiết bị nhận thông báo đẩy từ Service Worker |
| `POST` | `/api/notifications/push/test` | Authenticated User | Bắn thông báo đẩy thử nghiệm tới các thiết bị đã đăng ký của tài khoản |

---

## 4. CHI TIẾT CÁC THÀNH PHẦN FRONTEND MỚI

1. **[aiAssistantService.ts](file:///d:/FeManagement/src/services/aiAssistantService.ts)**:
   - Các hàm gọi API: `breakdownTask`, `summarizeTask`, `forecastProjectRisk`.
2. **[webPushService.ts](file:///d:/FeManagement/src/services/webPushService.ts)**:
   - Kiểm tra hỗ trợ trình duyệt, chuyển đổi chuỗi Base64 URL sang `Uint8Array`, đăng ký với `navigator.serviceWorker.ready`, gửi thông báo thử.
3. **[TaskAIAssistantModal.tsx](file:///d:/FeManagement/src/views/TaskDetail/components/TaskAIAssistantModal.tsx)**:
   - Modal 2 tab: Phân rã công việc (Breakdown) và Tóm tắt bình luận (Summarizer).
   - Nút "Áp dụng vào Checklist" giúp thêm trực tiếp các mục vào task.
   - Tích hợp nút kích hoạt `✨ Trợ lý AI` trên thanh tiêu đề [TaskDetailModal.tsx](file:///d:/FeManagement/src/views/TaskDetail/components/TaskDetailModal.tsx).
4. **[ProjectRiskForecastModal.tsx](file:///d:/FeManagement/src/views/kanban/components/ProjectRiskForecastModal.tsx)**:
   - Bảng điều khiển trực quan: Thanh đo rủi ro (Xanh/Vàng/Đỏ), tiến độ %, số task trễ, chẩn đoán AI và danh sách việc cần làm ngay.
   - Tích hợp nút `✨ Dự báo rủi ro AI` trên [KanbanHeader.tsx](file:///d:/FeManagement/src/views/kanban/components/KanbanHeader.tsx) và [KanbanBoard.tsx](file:///d:/FeManagement/src/views/kanban/KanbanBoard.tsx).
5. **[sw.js](file:///d:/FeManagement/public/sw.js) & [manifest.json](file:///d:/FeManagement/public/manifest.json)**:
   - Service worker xử lý sự kiện `push` và `notificationclick`.
   - Đăng ký tự động qua [index.tsx](file:///d:/FeManagement/src/index.tsx).
6. **[NotificationPage.tsx](file:///d:/FeManagement/src/views/NotificationPage/NotificationPage.tsx)**:
   - Thêm banner kích hoạt Web Push Notification và nút gửi thử nghiệm.

---

## 5. KẾT QUẢ KIỂM THỬ XÂY DỰNG

- **Backend**: `EnterpriseTaskManagement.API` -> `Build succeeded. 0 Error(s), 0 Warning(s)`.
- **Frontend**: `FeManagement` -> `✓ built in 4.95s, 0 Error(s)`.
