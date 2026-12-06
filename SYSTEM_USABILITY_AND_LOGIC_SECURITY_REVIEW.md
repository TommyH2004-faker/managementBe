# ĐÁNH GIÁ ĐỘ DỄ DÙNG & TRẢI NGHIỆM SỬ DỤNG HỆ THỐNG MH EPM (GIỮ NGUYÊN BACKEND HIỆN TẠI)

**Ngày đánh giá:** 26/11/2026  
**Nguyên tắc đánh giá:** Giữ nguyên 100% kiến trúc, nghiệp vụ và các Handler/API hiện có ở Backend (**không tạo thêm bất kỳ Handler hay API mới nào**); chỉ đánh giá thực tế **Ưu điểm**, **Nhược điểm** và **các điểm có thể tinh chỉnh thuần Giao diện (Frontend/UX)** trên đúng những gì hệ thống đang sở hữu.

---

## 1. TỔNG QUAN MỨC ĐỘ DỄ DÙNG HIỆN TẠI

Với bộ tính năng hiện có, hệ thống đạt khoảng **8.4 / 10 về độ dễ dùng** cho môi trường doanh nghiệp nội bộ:
- Luồng thao tác chính (**Xem Dashboard → Vào Dự án / Bảng Kanban / Lịch → Giao việc → Kéo trạng thái → Tick Checklist → Bình luận → Duyệt Review sang Done → Nhận thông báo & Chat**) đã liền mạch, rõ ràng và dễ nắm bắt ngay từ lần đầu sử dụng.
- Những điểm bất tiện còn lại **không nằm ở thiếu API Backend**, mà chủ yếu do một vài chỗ trên Frontend chưa nối hết vào dữ liệu/hàm đã có sẵn hoặc cách bắt sự kiện gõ phím/điều hướng URL chưa thật mượt.

---

## 2. ƯU ĐIỂM NỔI BẬT VỀ ĐỘ DỄ DÙNG (ĐANG PHÁT HUY RẤT TỐT)

### 2.1. Trải nghiệm "Một cửa sổ công việc" đồng nhất ở mọi nơi
- Dù người dùng bấm vào công việc từ **Bảng Kanban** (`KanbanBoard.tsx`), **Lịch công việc** (`CalendarPage.tsx`), hay từ **Thông báo**, hệ thống đều mở chung một `TaskDetailModal` thống nhất.
- Người dùng xử lý trọn vẹn mọi việc tại một chỗ (đổi trạng thái cột, giao người làm, đặt hạn chót, tạo/tick Checklist, tải tệp đính kèm, bình luận trả lời theo nhánh, dùng AI phân rã đầu việc / tóm tắt thảo luận, và bấm *Phê duyệt Hoàn thành* / *Yêu cầu sửa lại*) mà không bị chuyển trang qua lại gây mất tập trung.

### 2.2. Kéo thả Kanban & Cộng tác thời gian thực mượt, không cướp chuột người dùng
- Bảng Kanban hỗ trợ kéo thả trực quan, có vùng thả xóa riêng kèm hộp thoại xác nhận chống lỡ tay xóa nhầm.
- Điểm rất tinh tế về UX: khi có đồng nghiệp cùng sửa bảng Kanban, SignalR tự động cập nhật giao diện, nhưng nếu người dùng đang giữ chuột kéo thẻ (`isBusy: isDragging`), hệ thống biết **tạm hoãn làm mới** cho tới khi thả chuột xong, tránh hiện tượng thẻ đang kéo bị giật ngược về cột cũ.

### 2.3. Phản hồi trạng thái khóa rõ ràng, không gây bối rối
- Các trường bị giới hạn theo vai trò hoặc theo trạng thái công việc/dự án (như `Tiêu đề`, `Mức độ ưu tiên`, `Ngày bắt đầu`, `Hạn kết thúc`, `Checklist khi công việc đã Done`, dự án đang `OnHold`/`Completed`, hay banner vàng *Review Gateway*) đều hiển thị biểu tượng **Khóa** kèm lời giải thích cụ thể bằng tiếng Việt (*ai có quyền sửa, hoặc cần mở lại công việc trước khi sửa*).
- Khi dự án bị quá hạn trên bảng Kanban, Quản lý dự án có ngay nút **Gia hạn dự án nhanh** tại đầu bảng mà không phải đi tìm màn hình cấu hình dự án.

### 2.4. Bảo vệ công sức nhập liệu khi gặp lỗi quyền hoặc hết hạn phiên
- Trong `axiosClient.ts`, khi token hết hạn giữa chừng, hệ thống tự động xếp hàng các yêu cầu và làm mới phiên ngầm mà người dùng không bị gián đoạn.
- Nếu người dùng đang nhập dữ liệu trong Modal/Form mà bấm thao tác gặp lỗi không đủ quyền (`403`), hệ thống **giữ nguyên màn hình hiện tại và chỉ hiện thông báo lỗi nhỏ (toast)** thay vì chuyển hướng sang trang `/403`, giúp người dùng không bị mất trắng nội dung vừa gõ.

### 2.5. Giảm nhiễu thông báo & hỗ trợ tiện ích nhanh đúng chỗ
- Tạo Nhãn (Label) màu mới ngay trong popup *Tạo công việc* (`CreateTaskModal.tsx`) mà không phải thoát ra ngoài; bộ lọc *"Chỉ việc của tôi"* trên trang Lịch; đổi giao diện Sáng / Tối (`Light / Dark / Auto`) tức thì trên Header.
- Trang Thông báo tách bạch 2 tab **Thông báo** và **Đề cập (@mention)** với bộ lọc riêng theo từng tab; Checklist chỉ báo khi hoàn thành tổng thể 100% hoặc mở lại nên hộp thư thông báo sạch, dễ theo dõi.

---

## 3. NHƯỢC ĐIỂM VỀ ĐỘ DỄ DÙNG & CÁCH CẢI THIỆN THUẦN GIAO DIỆN (KHÔNG THÊM BẤT KỲ HANDLER NÀO)

Toàn bộ **6 điểm bất tiện** dưới đây đều có thể khắc phục **100% trên Frontend bằng cách tận dụng chính các API/Handler đã có sẵn**:

### 3.1. Ô tìm kiếm lớn trên thanh Header đang là ô tĩnh chưa hoạt động
- **Hiện trạng (`AppHeader.tsx` & `SearchResults.tsx`):** Thanh Header có ô `<input placeholder="Tìm kiếm công việc, dự án..." />` nằm ở vị trí dễ thấy nhất, nhưng chưa gắn sự kiện gõ hay nhấn `Enter`. Trang `SearchResults.tsx` hiện cũng chỉ hiển thị dữ liệu mẫu cố định.
- **Trải nghiệm người dùng:** Người dùng gõ từ khóa vào ô tìm kiếm đầu trang rồi bấm `Enter` nhưng không có gì xảy ra, dễ tưởng giao diện bị treo.
- **Cách cải thiện (0 Handler mới):** Khi người dùng nhập từ khóa và nhấn `Enter` trên Header, điều hướng thẳng sang trang `/tasks` kèm từ khóa tìm kiếm hoặc gọi trực tiếp 2 API tìm kiếm **đã có sẵn** (`taskService.getAllTasks({ search })` và `projectService.getProjects({ search })`). Nếu chưa dùng đến tìm kiếm toàn cục thì chỉ cần ẩn ô input tĩnh trên Header đi để tránh gây hiểu lầm.

### 3.2. Sửa chữ trong mục Checklist gọi API theo từng ký tự gõ & chưa cho bấm sửa tên Checklist
- **Hiện trạng (`ChecklistSection.tsx`):**
  - Ô `<input>` của từng mục kiểm tra đang gọi `onUpdateItem` ngay trong `onChange` (gõ 1 chữ cái là gọi 1 lần API `PUT` + tải lại toàn bộ Checklist). Khi gõ tiếng Việt có dấu (Unikey Telex/VNI) hoặc mạng hơi chậm, con trỏ dễ bị khựng hoặc rớt dấu.
  - Tên nhóm Checklist (`checklist.title`) đang hiển thị bằng thẻ `<h6>` tĩnh, không bấm vào sửa được dù prop `onUpdateChecklist` và API đổi tên Checklist **đã có sẵn**.
- **Cách cải thiện (0 Handler mới):** Giữ nội dung đang gõ bằng state cục bộ trên giao diện và chỉ gọi `onUpdateItem` khi rời ô (`onBlur`) hoặc nhấn `Enter` (giống hệt cách ô sửa *Tiêu đề công việc* đang làm rất mượt); đồng thời cho phép nhấp vào tên nhóm Checklist để đổi tên qua hàm `onUpdateChecklist` sẵn có.

### 3.3. Khung bình luận công việc chưa có gợi ý `@tên thành viên` và ẩn nút "Trả lời" trên bình luận của chính mình
- **Hiện trạng (`CommentSection.tsx`):**
  - API tạo bình luận ở Backend **đã nhận sẵn** danh sách `mentionedEmployeeIds` để gửi thông báo vào tab *Đề cập*, nhưng ô nhập bình luận trên UI mới chỉ là khung văn bản thường, chưa bật danh sách gợi ý thành viên dự án khi gõ ký tự `@` (trong khi phần Chat đã có trải nghiệm nhắc tên).
  - Nút `"Trả lời"` dưới mỗi bình luận đang đặt điều kiện `!canManage(comment)` (ẩn với chính người viết), khiến người viết muốn ghi thêm một ý nối tiếp ngay dưới luồng bình luận của mình thì không bấm trả lời được.
- **Cách cải thiện (0 Handler mới):** Tận dụng luôn mảng `projectMembers` đã nạp sẵn trong `useTaskDetail` để hiện danh sách chọn nhanh khi gõ `@` rồi truyền ID vào `createComment`, đồng thời hiển thị nút `"Trả lời"` cho mọi bình luận trong luồng.

### 3.4. Tab "Danh sách công việc" bên trong một Dự án hiển thị ít thông tin hơn trang Công việc chung
- **Hiện trạng (`TaskListPage.tsx`):** Khi mở menu `/tasks` chung, bảng hiển thị đầy đủ Người thực hiện, Nhãn, số bình luận/tệp và có phân trang mượt nhờ API `taskService.getAllTasks`. Tuy nhiên khi mở danh sách công việc trong phạm vi 1 dự án (`if (projectId)`), giao diện lại rẽ sang hàm khác và gán rỗng `assignees: []`, `labels: []`, không phân trang.
- **Cách cải thiện (0 Handler mới):** Dùng chung luôn API `taskService.getAllTasks({ projectId, page, pageSize, search, status, assigneeId })` **vốn đã hỗ trợ sẵn tham số `projectId`** — bảng công việc trong dự án sẽ lập tức có đủ phân trang, bộ lọc, tên người làm và nhãn màu mà không cần đụng tới Backend.

### 3.5. Khả năng tìm thấy kênh Chat trên Menu trái & Chia sẻ link công việc trực tiếp trên Kanban
- **Hiện trạng (`_nav.tsx` & `KanbanBoard.tsx`):**
  - Tính năng **Tin nhắn (`/messages`)** đã làm rất đầy đủ nhưng chỉ đặt biểu tượng phong bì nhỏ trên góc phải Header, không có mục nào trên thanh Menu trái nên nhân viên mới dễ không để ý; ngược lại mục **Thùng rác** lại luôn hiện cố định trên Menu trái cho mọi nhân viên.
  - Trên bảng Kanban, khi mở `TaskDetailModal`, thanh địa chỉ trình duyệt chưa cập nhật thêm `?taskId=...` nên nếu copy URL gửi cho đồng nghiệp qua chat thì người nhận chỉ mở ra bảng Kanban chung thay vì bật thẳng đúng thẻ công việc đó.
- **Cách cải thiện (0 Handler mới):** Thêm mục *Tin nhắn* vào `_nav.tsx`, ẩn bớt *Thùng rác* với tài khoản không có nhu cầu quản trị, và gắn/xóa `?taskId=...` trên URL khi mở/đóng Modal công việc trên bảng Kanban.

### 3.6. Mục chọn "Ngôn ngữ hiển thị (English)" trong Cài đặt chưa đồng bộ toàn ứng dụng
- **Hiện trạng (`Settings.tsx`):** Tab *Giao diện & Ngôn ngữ* cho phép chọn `Tiếng Việt` hoặc `English`, nhưng khi chọn `English` thì chỉ các dòng chữ bên trong trang Cài đặt đổi sang tiếng Anh, còn toàn bộ Sidebar, Dashboard, Kanban, Dự án vẫn giữ tiếng Việt.
- **Cách cải thiện (0 Handler mới):** Ẩn tạm ô chọn ngôn ngữ (chỉ giữ phần chọn chế độ *Sáng / Tối / Tự động* đang hoạt động đồng bộ rất tốt trên toàn hệ thống) để giao diện nhất quán 100% tiếng Việt, tránh cảm giác tính năng đang làm dở.

---

## 4. TỔNG KẾT NGẮN GỌN

| Nhóm đánh giá | Kết luận thực tế |
|---|---|
| **Cốt lõi vận hành hiện tại** | **Dễ dùng, mạch lạc, sát thực tế làm việc nhóm** — nhân viên và quản lý có thể sử dụng ngay mà không cần đào tạo phức tạp; phản hồi lỗi và khóa quyền rất rõ nghĩa. |
| **Điểm nghẽn UX lớn nhất cần tránh** | Ô tìm kiếm tĩnh trên Header (`AppHeader.tsx`) và sự kiện gõ từng ký tự khi sửa mục Checklist (`ChecklistSection.tsx`). |
| **Chi phí hoàn thiện** | **Rất thấp & an toàn tuyệt đối:** Cả 6 điểm cải thiện ở Mục 3 chỉ là chỉnh sửa nhẹ trên tầng giao diện React và tái sử dụng 100% các API/Handler hiện có, không phát sinh rủi ro thay đổi Backend hay Database. |
