# TASK: AUDIT TOÀN DIỆN TASK WORKFLOW, KANBAN PERMISSION & NOTIFICATION TRONG EPM

## 1. MỤC TIÊU

Thực hiện đọc, phân tích và đánh giá toàn bộ cơ chế xử lý Task Workflow hiện tại của hệ thống EPM.

Mục tiêu là xác định chính xác hệ thống đang hoạt động như thế nào, từ Frontend đến Backend, bao gồm:

- Kanban và cơ chế kéo thả Task.
- Các trạng thái Task và quy tắc chuyển trạng thái.
- Phân quyền Employee, Project Manager và Admin.
- Cơ chế Review, Approve, Reject và Reopen.
- Notification khi thay đổi trạng thái Task.
- Notification khi thay đổi trạng thái Project.
- Activity Log và lịch sử thay đổi.
- Các cơ chế chống Notification trùng lặp.
- Các Unit Test, Integration Test liên quan.

Đây là giai đoạn AUDIT ONLY.

**TUYỆT ĐỐI KHÔNG:**
- Sửa code Backend hoặc Frontend.
- Tạo, xóa hoặc chỉnh sửa file.
- Thay đổi Database, Migration hoặc Schema.
- Tự ý refactor hoặc tối ưu code.
- Đề xuất triển khai ngay khi chưa hoàn thành phân tích hiện trạng.

Chỉ đọc source code, truy vết luồng xử lý và lập báo cáo có bằng chứng cụ thể.

---

## 2. PHẠM VI AUDIT

### PHASE 1 – AUDIT TASK STATUS & KANBAN

Đọc toàn bộ code liên quan đến Kanban và Task Status.

Xác định:

1. Hệ thống hiện có những trạng thái Task nào?
2. Trạng thái được định nghĩa ở đâu?
   - Backend Enum/Constant.
   - Database.
   - Frontend Enum/Constant.
   - API DTO.
3. Frontend xử lý kéo thả Task như thế nào?
4. Khi Employee kéo Task từ cột này sang cột khác:
   - Component nào xử lý?
   - Handler nào được gọi?
   - API nào được gửi?
   - Backend Handler nào tiếp nhận?
   - Database được cập nhật như thế nào?
5. Có kiểm tra trạng thái cũ và trạng thái mới không?
6. Có kiểm tra chuyển đổi trạng thái hợp lệ không?
7. Có thể kéo Task trực tiếp từ Todo sang Done không?
8. Có thể kéo Task từ Review về In Progress không?
9. Có thể kéo Task đã Done về Todo, In Progress hoặc Review không?
10. Có cơ chế rollback UI khi Backend từ chối cập nhật không?

Hãy lập bảng Transition Matrix thực tế của hệ thống.

| Current Status | Target Status | Employee | Manager | Admin | Backend Validation |
|---|---|---|---|---|---|
| Todo | In Progress | ? | ? | ? | ? |
| Todo | Review | ? | ? | ? | ? |
| Todo | Done | ? | ? | ? | ? |
| In Progress | Todo | ? | ? | ? | ? |
| In Progress | Review | ? | ? | ? | ? |
| In Progress | Done | ? | ? | ? | ? |
| Review | Todo | ? | ? | ? | ? |
| Review | In Progress | ? | ? | ? | ? |
| Review | Done | ? | ? | ? | ? |
| Done | Todo | ? | ? | ? | ? |
| Done | In Progress | ? | ? | ? | ? |
| Done | Review | ? | ? | ? | ? |

Không suy đoán. Nếu chưa tìm thấy logic kiểm tra, ghi rõ NOT FOUND.

### PHASE 2 – AUDIT ROLE & PERMISSION

Phân tích chính xác ba nhóm quyền:

- Employee.
- Project Manager (PM).
- Admin (System Administrator).

Kiểm tra:

1. Role được định nghĩa và lưu trữ ở đâu?
2. Project Manager được xác định bằng cách nào?
3. Quan hệ giữa User, Project và Project Manager được lưu thế nào?
4. Có kiểm tra Manager thuộc đúng Project trước khi thao tác Task không?
5. Employee có được phép chỉnh sửa Task của người khác không?
6. Employee có được chuyển Task sang Review không?
7. Employee có được tự chuyển Task sang Done không?
8. Employee có thể tự mở lại Task Done không?
9. Manager có thể Approve, Reject và Reopen Task không?
10. Admin có quyền gì khác Manager?
11. Permission được kiểm tra ở Frontend, Backend hay cả hai?
12. Có API nào đang thiếu kiểm tra quyền?

Đặc biệt, phân biệt rõ:

- Ẩn nút trên Frontend.
- Vô hiệu hóa kéo thả trên Frontend.
- Backend thực sự chặn request trái quyền.

Không được xem việc ẩn nút hoặc ẩn thao tác là bằng chứng Backend đã bảo vệ nghiệp vụ.

### PHASE 3 – AUDIT REVIEW & APPROVAL WORKFLOW

Truy vết toàn bộ quá trình Task được chuyển sang Review.

Làm rõ:

1. Review hiện tại chỉ là Task Status hay đã có Approval Workflow riêng?
2. Có ApprovalStatus hay không?
3. Có trạng thái Pending Approval không?
4. Ai có quyền gửi Task sang Review?
5. Employee có thể kéo Task ra khỏi Review không?
6. Manager có cơ chế Approve và Reject riêng không?
7. Approve hiện đang được thực hiện bằng API hoặc Handler nào?
8. Reject có yêu cầu nhập lý do không?
9. Reject chuyển Task về trạng thái nào?
10. Sau khi Reject, Employee có thể gửi duyệt lại không?
11. Có lưu người duyệt, thời gian duyệt và lý do từ chối không?
12. Có lịch sử nhiều lần Submit/Reject/Approve không?
13. Có cơ chế ngăn Employee gửi yêu cầu duyệt nhiều lần khi Task đang Pending không?

Hãy truy vết bằng code thực tế, không chỉ đọc tên hàm hoặc tên Event.

### PHASE 4 – AUDIT NOTIFICATION

Đây là phần đặc biệt quan trọng.

Đọc toàn bộ cơ chế Notification liên quan đến Task và Project.

Kiểm tra:

A. Task Notification

- TASK_CREATED.
- TASK_UPDATED.
- TASK_ASSIGNED.
- TASK_STATUS_CHANGED (nếu có).
- TASK_COMPLETED.
- TASK_REOPENED.
- Các Event khác liên quan đến Task.

B. Project Notification

- PROJECT_CREATED.
- PROJECT_UPDATED.
- PROJECT_STARTED.
- PROJECT_PAUSED.
- PROJECT_COMPLETED.
- Các Event khác liên quan đến Project.

Đối với mỗi Event, hãy xác định:

1. Event được phát sinh ở đâu?
2. Điều kiện phát sinh là gì?
3. Handler nào tiếp nhận?
4. Người nhận được xác định như thế nào?
5. Có gửi cho toàn bộ thành viên Project không?
6. Có gửi cho chính người thực hiện thao tác không?
7. Có gửi cho Admin hoặc Manager không?
8. Có kiểm tra trạng thái cũ và trạng thái mới không?
9. Có phát sinh Notification khi chỉ cập nhật dữ liệu khác trạng thái không?
10. Có chống gửi trùng không?
11. Có hỗ trợ Read/Unread không?
12. Có lưu Activity Log riêng không?

Lập bảng:

| Event | Trigger | Recipient | Điều kiện | Chống trùng | Kết quả |
|---|---|---|---|---|---|

Đặc biệt kiểm tra tình huống:

- Employee kéo Todo → In Progress liên tục.
- Employee kéo In Progress → Todo liên tục.
- Employee gửi Task sang Review nhiều lần.
- Employee kéo Task trong cùng một cột.
- Task bị Reject rồi gửi Review lại.
- Manager Approve Task.
- Manager Reopen Task đã Done.
- Project thay đổi trạng thái liên tục.

Đánh giá trường hợp nào có nguy cơ Notification Spam, Notification trùng hoặc phát sai người nhận.

### PHASE 5 – AUDIT DATABASE & DATA MODEL

Kiểm tra các Entity và bảng Database liên quan:

- Task.
- Project.
- User.
- ProjectMember hoặc quan hệ thành viên dự án.
- Notification.
- NotificationRecipient (nếu có).
- ActivityLog.
- Approval/Review (nếu có).

Làm rõ:

1. Task Status được lưu như thế nào?
2. Có ApprovalStatus riêng không?
3. Có lưu người gửi yêu cầu Review không?
4. Có lưu người Approve/Reject không?
5. Có lưu lý do Reject không?
6. Có lưu thời điểm Submit và Approve không?
7. Có lưu lịch sử nhiều lần Review không?
8. Có khóa hoặc cơ chế chống Event trùng không?
9. Có Index hoặc Unique Constraint hỗ trợ chống trùng Notification không?
10. Có nguy cơ cập nhật Task thành công nhưng Notification thất bại không?

Không đề xuất thêm bảng hoặc Migration ở giai đoạn này. Chỉ đánh giá cấu trúc hiện tại.

### PHASE 6 – AUDIT FRONTEND

Kiểm tra:

- Kanban Board.
- Task Card.
- Drag & Drop Handler.
- Task Detail.
- Approval UI (nếu có).
- Notification Center.
- Notification Settings.
- Activity Timeline.

Làm rõ:

1. Frontend lấy Role từ đâu?
2. Điều kiện hiển thị các thao tác kéo thả.
3. Có phân biệt quyền Employee, Manager và Admin không?
4. Có hiển thị trạng thái Pending Review không?
5. Manager có thể Approve/Reject trực tiếp ở đâu?
6. Employee có biết Task đang chờ duyệt không?
7. Task Done có bị khóa giao diện không?
8. Khi Notification được nhấn, có điều hướng đúng Task/Project không?
9. Có cơ chế cập nhật UI sau khi Backend từ chối không?

### PHASE 7 – AUDIT TEST

Tìm tất cả Unit Test và Integration Test liên quan đến:

- Task Status.
- Task Move.
- Role Permission.
- Approval.
- Reject.
- Reopen.
- Notification Event.
- Notification Recipient.
- Project Status Notification.

Lập bảng:

| Test | Nội dung kiểm tra | Kết quả hiện có | File |
|---|---|---|---|

Nếu có thể chạy test an toàn mà không làm thay đổi dữ liệu môi trường, hãy chạy và ghi nhận kết quả.

Không tự ý sửa Test để làm cho Test PASS.

---

## 3. ĐỊNH HƯỚNG NGHIỆP VỤ MONG MUỐN ĐỂ ĐỐI CHIẾU

Đây là định hướng nghiệp vụ dự kiến của hệ thống, KHÔNG phải yêu cầu thay đổi ngay trong giai đoạn Audit.

### Vai trò

- Admin: System Administrator, quản trị toàn bộ hệ thống.
- Project Manager: Người quản lý và chịu trách nhiệm phê duyệt công việc trong Project được phân công.
- Employee: Người thực hiện công việc trong Project.

### Kanban

- Employee được phép chuyển đổi giữa Todo, In Progress và Review.
- Khi Task được gửi sang Review, phải có quy trình chờ PM/Admin xử lý.
- Employee không được tự ý rút Task đang Pending Approval.
- Employee không được tự chuyển Task sang Done.
- Employee không được tự kéo Task đã Done về các trạng thái khác.
- PM/Admin có quyền Approve, Reject và Reopen theo quy tắc nghiệp vụ.
- PM chỉ có quyền trong Project được phân công.
- Admin có quyền quản trị toàn hệ thống.

### Notification

- Khi Employee gửi Task sang Review: PM của Project nhận Notification.
- Khi PM Approve: Employee nhận Notification.
- Khi PM Reject: Employee nhận Notification kèm lý do.
- Khi PM Reopen Task Done: Employee nhận Notification.
- Todo ↔ In Progress: Không gửi Notification, chỉ ghi Activity Log.
- Project thay đổi trạng thái thực sự: Gửi Notification đến thành viên liên quan.
- Không phát Notification trùng hoặc gửi sai người nhận.

Hãy so sánh định hướng này với code hiện tại và chỉ ra điểm khác biệt. Không tự ý coi định hướng trên là nghiệp vụ đã được triển khai.

---

## 4. YÊU CẦU TRUY VẾT SOURCE CODE

Mỗi kết luận phải có bằng chứng.

Yêu cầu ghi rõ:

- Tên file.
- Class/Component.
- Method/Function.
- Dòng code nếu xác định được.
- Luồng gọi từ Frontend đến Backend.
- API Endpoint liên quan.
- Event và Handler liên quan.

Ví dụ:

| Kết luận | Bằng chứng |
|---|---|
| Employee có thể kéo Task sang Done | `KanbanBoard.tsx`, hàm handleDragEnd, dòng ... |
| Backend chưa chặn Employee chuyển Done | `MoveTaskCommandHandler.cs`, dòng ... |
| Notification được gửi khi Task đổi trạng thái | `TaskStatusChangedHandler.cs`, dòng ... |

Nếu chưa tìm thấy bằng chứng, phải ghi NOT FOUND hoặc NOT VERIFIED.

Không được khẳng định một chức năng hoạt động chỉ dựa trên tên class hoặc tên method.

---

## 5. CẤU TRÚC BÁO CÁO CUỐI CÙNG

Xuất báo cáo Markdown với cấu trúc:

### 1. Executive Summary
Tóm tắt kiến trúc hiện tại và mức độ hoàn thiện.

### 2. Current Task Workflow
Mô tả toàn bộ trạng thái và luồng chuyển đổi hiện tại.

### 3. Current Permission Matrix
Bảng quyền Employee, PM, Admin thực tế.

### 4. Current Approval Workflow
Mô tả quy trình Review, Approve, Reject, Reopen hiện tại.

### 5. Current Notification Architecture
Sơ đồ Event → Handler → Recipient → Notification.

### 6. Current Project Notification
Mô tả cách xử lý Notification khi Project đổi trạng thái.

### 7. Database & Entity Analysis
Các Entity, quan hệ và trường dữ liệu liên quan.

### 8. Frontend Analysis
Các Component và cách xử lý Drag & Drop, Approval, Notification.

### 9. Test Coverage
Các Test hiện có, kết quả và khoảng trống kiểm thử.

### 10. Gap Analysis
Bảng so sánh giữa hiện trạng và định hướng nghiệp vụ mong muốn.

| Hạng mục | Hiện trạng | Mong muốn | Khoảng cách | Mức độ |
|---|---|---|---|---|

### 11. Risk Analysis
Phân tích các nguy cơ:

- Employee tự ý chuyển Task Done.
- Employee tự mở lại Task đã Done.
- Employee gửi Review liên tục.
- Manager nhận Notification trùng.
- Notification gửi sai Manager.
- PM thao tác Task ngoài Project được giao.
- Task và ApprovalStatus không đồng bộ.
- Notification phát sinh khi cập nhật dữ liệu không liên quan.
- Event hoặc Notification thất bại sau khi cập nhật Database.

### 12. Recommended Implementation Plan
Đề xuất kế hoạch triển khai theo Phase.

Chỉ đưa ra kế hoạch và phân tích tác động. Không triển khai code.

### 13. Files Inventory
Liệt kê những file quan trọng đã đọc và vai trò của từng file.

---

## 6. NGUYÊN TẮC KẾT THÚC

Báo cáo phải giúp người đọc trả lời được 5 câu hỏi:

1. Hiện tại hệ thống thực sự đang xử lý Task Workflow như thế nào?
2. Employee, PM và Admin hiện có những quyền gì?
3. Notification hiện phát sinh theo cơ chế nào và có nguy cơ spam ở đâu?
4. Những phần nào đang hoạt động đúng, phần nào thiếu hoặc sai nghiệp vụ?
5. Nếu muốn xây dựng lại theo mô hình Workflow của Jira thì cần thay đổi những gì và có nguy cơ ảnh hưởng đến chức năng nào?

**Ưu tiên độ chính xác và bằng chứng source code hơn số lượng kết luận.**

Nếu không tìm thấy code hoặc chưa đủ bằng chứng, phải ghi rõ chưa xác minh.

SAU KHI HOÀN THÀNH BÁO CÁO, DỪNG LẠI VÀ CHỜ YÊU CẦU TIẾP THEO. KHÔNG TỰ Ý TRIỂN KHAI.