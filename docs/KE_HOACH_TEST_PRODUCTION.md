# Kế Hoạch Kiểm Thử Toàn Bộ Nghiệp Vụ Production (MH Work)

- **Frontend (Vercel):** `https://www.minhhiep2534.id.vn`
- **Backend (Ubuntu VPS + Docker + Nginx):** `https://api.minhhiep2534.id.vn`
- **Phạm vi:** Phủ **100% toàn bộ 22 màn hình, 6 tab chi tiết dự án và tất cả nhóm nghiệp vụ Backend/Frontend** đang chạy trên hệ thống.

---

## 0. Chuẩn bị trước khi kiểm thử

- [ ] **Chuẩn bị 4 tài khoản test theo vai trò:**
  1. **Admin** (`SUPER_ADMIN` / `ORG_ADMIN`)
  2. **Trưởng phòng / Phó phòng** (có ít nhất 1 Phó phòng **không** phải PM của dự án test)
  3. **PM (Quản lý dự án)**
  4. **Nhân viên (Employee)** (và thêm 1 nhân viên **không** thuộc dự án test để kiểm tra cô lập dữ liệu)
- [ ] **Nguyên tắc test 2 tài khoản song song:** Hệ thống dùng chung HttpOnly cookie `refresh_token` và `BroadcastChannel` đồng bộ phiên trên cùng một trình duyệt. Luôn mở tài khoản thứ 2 ở **cửa sổ Ẩn danh (Incognito)** hoặc **profile Chrome khác** — không mở 2 tài khoản ở 2 tab cùng cửa sổ.
- [ ] **Mạng ổn định:** Tránh mạng Multi-WAN / Wi-Fi đổi IP liên tục khi kiểm tra tốc độ và realtime WebSocket.
- [ ] **Mở sẵn F12 (Console + Network)** để ghi nhận ngay bất kỳ lỗi `401`, `403`, `404`, `500`, CORS hoặc rớt WebSocket nào.

---

## Bảng tổng quan các nhóm nghiệp vụ cần test

| Nhóm | Mức độ | Phạm vi màn hình / API |
| --- | :---: | --- |
| **A. Hạ tầng & Tích hợp ngoài** | P0 | HTTPS, CORS, `/health`, SignalR WS, Gmail SMTP, Cloudinary, Web Push, AI |
| **B. Xác thực & Phiên đăng nhập** | P0 | `/login`, `/register`, `/verify-email`, `/resend-verification`, `/forgot-password`, `/reset-password`, `/change-password`, `/sessions` |
| **C. Hồ sơ & Cài đặt cá nhân** | P1 | `/settings` (3 tab: Hồ sơ & Bảo mật, Thông báo, Giao diện) |
| **D. Tổ chức, Nhân sự & Phân quyền RBAC** | P1 | `/departments`, `/employees`, `/users`, `/roles`, `/permissions`, `/positionuser` |
| **E. Dự án & 6 Tab chi tiết dự án** | P1 | `/projects`, `/projects/:id` (`Tổng quan`, `Kanban`, `Công việc`, `Thành viên`, `Tài liệu`, `Cài đặt`) |
| **F. Công việc (Task), Kanban & Duyệt** | P1 | `/tasks`, `/tasks/:taskId`, Modal chi tiết task, Checklist, Labels, Watchers, Comments, Attachments, Dependencies |
| **G. Lịch công việc & Quá hạn UTC+7** | P1 | `/calendar` (Tuần, Tháng, Danh sách, Khối lượng công việc), Cần lưu ý, Quá hạn UTC+7 |
| **H. Thông báo, Web Push & Trò chuyện** | P2 | Chuông Header, `/notifications`, `/messages` (1-1 & Nhóm), Presence Online/Offline |
| **I. Tổng quan, Kho tệp, Báo cáo, Nhật ký, Thùng rác & AI** | P2 | `/dashboard`, `/files`, `/reports`, `/activities`, `/audit`, `/recycle-bin`, AI Chat, `/403`, `/404` |
| **J. Đa thiết bị & Sức khỏe VPS** | P3 | Mobile responsive, RAM/Swap/Disk/Logs/Backup trên VPS |

---

## A. Hạ tầng & Dịch vụ tích hợp ngoài (P0)

### A1. HTTPS, CORS, Health & SignalR
- [ ] Mở `https://api.minhhiep2534.id.vn/health` → trả về `200 OK` (`Healthy`).
- [ ] Mở `https://www.minhhiep2534.id.vn` → tải mượt, F12 Console không có lỗi CORS hoặc Mixed Content.
- [ ] F12 → Network → WS: kết nối `wss://api.minhhiep2534.id.vn/hubs/chat` báo `101 Switching Protocols` và giữ ổn định.

### A2. Gmail SMTP
- [ ] Đăng ký tài khoản mới bằng Gmail thật → nhận được mail `[MH Work] Kích hoạt tài khoản của bạn` trong 10–30 giây.
- [ ] Mail kích hoạt chỉ hiển thị **nút/link kích hoạt** (không có khung mã code thừa), ghi rõ hiệu lực **5 phút**.
- [ ] Quên mật khẩu → nhận được email đặt lại mật khẩu và đặt lại thành công.

### A3. Cloudinary (Ảnh đại diện & Tệp đính kèm)
- [ ] Upload ảnh đại diện (< 5 MB, JPG/PNG/WebP) ở `/settings` → thành công, ảnh cập nhật ở cả trang Hồ sơ và góc phải Header, F5 vẫn giữ nguyên.
- [ ] Upload tệp đính kèm trong chi tiết công việc (PDF/DOCX/ảnh) → thành công, tải xuống mở được đúng file gốc.
- [ ] Xóa tệp đính kèm → biến mất khỏi danh sách, F5 không còn.

### A4. Web Push Notification (Service Worker `sw.js`)
- [ ] `/settings?tab=notifications`: trạng thái Web Push hiện **Sẵn sàng** (đã cấu hình VAPID) → bật công tắc → trình duyệt hỏi quyền → bấm **Cho phép** → bật thành công.
- [ ] Đang mở và nhìn trực tiếp tab web → nhận thông báo mới → chỉ hiện **Toast trong web**, **không** hiện trùng thông báo góc màn hình OS.
- [ ] Thu nhỏ hoặc chuyển sang tab khác → nhận thông báo mới → hiện thông báo đẩy của OS ở góc màn hình; bấm vào mở đúng trang đích.

---

## B. Xác thực, Kích hoạt & Quản lý phiên (P0)

### B1. Đăng ký (`/register`) & Kích hoạt (`/verify-email`, `/resend-verification`)
- [ ] Đăng ký tài khoản mới (kiểm tra validate trùng username/email, định dạng email, độ mạnh mật khẩu).
- [ ] Thử đăng nhập khi **chưa kích hoạt** → bị chặn và có nút/link chuyển sang `/resend-verification`.
- [ ] Vào `/resend-verification` → nhập Gmail của tài khoản **chưa kích hoạt** → gửi lại thành công, nhận được link mới qua Gmail.
- [ ] Bấm **link cũ** (trước khi gửi lại) → báo lỗi liên kết đã bị vô hiệu hóa / hết hạn.
- [ ] Bấm **link mới nhất** trong vòng 5 phút → kích hoạt thành công, về `/login` đăng nhập được.
- [ ] Nhập Gmail của tài khoản **đã kích hoạt** vào `/resend-verification` → báo thành công trung lập và **không gửi Gmail** (đúng cơ chế chống dò email).
- [ ] *(Tùy chọn)* Để quá 5 phút mới bấm link → báo hết hạn, phải gửi lại link mới.

### B2. Đăng nhập (`/login`), Giữ phiên & Đổi/Quên mật khẩu
- [ ] Đăng nhập bằng **Nhân viên** trên cả **Máy tính** và **Điện thoại** → vào thẳng `/dashboard`, **không** bị chuyển nhầm sang `/403`.
- [ ] Nhấn **F5** ở bất kỳ trang nào (`/dashboard`, `/projects`, `/calendar`, `/settings`) → tự khôi phục phiên qua HttpOnly cookie `refresh_token`, không văng ra `/login`.
- [ ] Tài khoản được Admin tạo mới (bắt buộc đổi mật khẩu lần đầu) → đăng nhập xong tự điều hướng sang `/change-password`, không cho vào `/dashboard` trước khi đổi; đổi xong vào `/dashboard` bình thường.
- [ ] Quên mật khẩu (`/forgot-password` → `/reset-password`): đặt mật khẩu mới xong đăng nhập được bằng mật khẩu mới, mật khẩu cũ bị từ chối.
- [ ] Bấm **Đăng xuất** → xóa sạch phiên & lịch sử AI Chat cục bộ, văng về `/login`; bấm nút Back trình duyệt không xem lại được dữ liệu cũ.

### B3. Quản lý phiên đăng nhập (`/sessions` — Admin)
- [ ] Admin vào `/sessions` → xem danh sách các phiên đăng nhập đang hoạt động (user, thiết bị, IP, thời gian).
- [ ] Thu hồi 1 phiên cụ thể đang mở ở cửa sổ Ẩn danh → cửa sổ kia tự bị đăng xuất ở lần gọi API kế tiếp.
- [ ] Thử chức năng đăng xuất tất cả thiết bị của 1 tài khoản → mọi phiên của tài khoản đó bị vô hiệu hóa.
- [ ] Nhân viên truy cập `/sessions` → bị chặn sang `/403`.

---

## C. Hồ sơ & Cài đặt cá nhân (`/settings`) (P1)

### C1. Tab Hồ sơ & Mật khẩu
- [ ] Cập nhật Họ tên, Email, SĐT (validate 10 số VN), Giới tính, Ngày sinh (không lớn hơn hôm nay) → lưu thành công.
- [ ] Kiểm tra đồng bộ DB trigger `Users → EmployeeProfiles`: mở `/employees` bằng Admin → thấy Họ tên, Email, SĐT nhân viên tự cập nhật khớp 100%.
- [ ] Đổi mật khẩu ở tab **Bảo mật** (kiểm tra sai mật khẩu cũ, mật khẩu mới trùng cũ, xác nhận không khớp) → đổi thành công.
- [ ] Thử chọn file không phải ảnh hoặc ảnh > 5 MB làm avatar → bị chặn cảnh báo rõ ràng.

### C2. Tab Thông báo
- [ ] Bật/tắt từng tùy chọn: Web Push, Email khi không trực tuyến, Cập nhật dự án, Nhắc hạn công việc & dự án, Nhắc tên `@mention` → bấm **Lưu tùy chọn** → F5 vẫn giữ đúng trạng thái đã lưu.

### C3. Tab Giao diện
- [ ] Đổi qua lại 3 chế độ **Sáng / Tối / Tự động** → áp dụng ngay toàn trang, đồng bộ với icon sáng/tối trên Header, F5 vẫn giữ nguyên.

---

## D. Tổ chức, Nhân sự & Phân quyền RBAC (P1)

### D1. Phòng ban (`/departments`)
- [ ] Tạo phòng ban mới, sửa thông tin, ngừng hoạt động / xóa phòng ban.
- [ ] Gán **Trưởng phòng** và **Phó phòng** cho phòng ban.
- [ ] Mở modal **Thành viên phòng ban** → thêm nhân viên vào phòng ban, gỡ nhân viên khỏi phòng ban → số lượng thành viên cập nhật đúng.
- [ ] Nhân viên không có quyền quản lý phòng ban truy cập `/departments` → bị chặn `/403`.

### D2. Nhân viên (`/employees`)
- [ ] Tạo hồ sơ nhân viên mới (kiểm tra validate từng trường: mã NV, họ tên, email, SĐT, phòng ban, chức vụ, ngày vào làm).
- [ ] Tìm kiếm, lọc theo phòng ban / trạng thái hoạt động, chuyển đổi tab đang làm / ngừng hoạt động.
- [ ] Chỉnh sửa phòng ban, chức vụ, thông tin nhân viên.
- [ ] Ngừng hoạt động / kích hoạt lại nhân viên → kiểm tra đồng bộ trạng thái đăng nhập của tài khoản tương ứng.

### D3. Người dùng (`/users`), Vai trò (`/roles`), Quyền (`/permissions`), Chức vụ (`/positionuser`)
- [ ] `/users`: Tạo người dùng mới, sửa thông tin, gán/gỡ Vai trò, khóa/mở khóa tài khoản (`IsActive` đồng bộ sang `EmployeeProfiles`), reset mật khẩu, xóa mềm.
- [ ] `/roles`: Tạo vai trò mới, gán/bỏ các quyền (`permissions`) cho vai trò, sửa/xóa vai trò.
- [ ] `/permissions`: Xem danh mục quyền hệ thống hiển thị đầy đủ, tìm kiếm/lọc hoạt động.
- [ ] `/positionuser`: Tạo/sửa/xóa chức vụ, liên kết chức vụ với vai trò/quyền (chỉ Admin có `POSITION.VIEW` truy cập được).
- [ ] Kiểm tra bảo mật: tài khoản thường nhập trực tiếp `/users`, `/roles`, `/permissions`, `/positionuser` → đều bị chặn về `/403`.

---

## E. Dự án (`/projects`) & 6 Tab chi tiết (`/projects/:projectId`) (P1)

### E1. Danh sách dự án (`/projects`) & Phân quyền Phó phòng
- [ ] Xem dạng lưới (Grid) và danh sách (List), tìm kiếm, lọc theo trạng thái / phòng ban / PM, sắp xếp, phân trang.
- [ ] **Kiểm tra quyền Phó phòng:**
  - Có nút **Tạo dự án** và tạo được dự án mới trong phòng ban.
  - **Không** hiển thị nút **Xóa dự án** (và gọi API xóa trực tiếp bị Backend trả 403).
  - Nếu Phó phòng **không phải PM** của dự án → không được tự ý Bắt đầu / Tạm dừng / Hủy / Hoàn thành dự án.
- [ ] **Kiểm tra cô lập dữ liệu:** Nhân viên không tham gia dự án A → không thấy dự án A ở `/projects`, nhập thẳng URL `/projects/<id-du-an-A>` bị chặn.
- [ ] Realtime danh sách: Tab 1 tạo/sửa/đổi trạng thái dự án → Tab 2 tự cập nhật mà không cần F5.

### E2. Vòng đời dự án & Banner hoàn thành 100%
- [ ] Thử các trạng thái: **Chưa bắt đầu → Bắt đầu (Đang thực hiện) → Tạm dừng → Tiếp tục → Hoàn thành** và thử **Hủy dự án**.
- [ ] **Quy tắc tiến độ & Hoàn thành:**
  - Dự án còn bất kỳ task nào chưa `Done` (kể cả khi tất cả task con đã `Done` nhưng **task cha chưa `Done`**) → tiến độ dự án tối đa **99%** và **không hiện banner** gợi ý hoàn thành (kiểm tra đồng nhất ở Danh sách dự án, Tổng quan dự án, Kanban và Báo cáo).
  - Khi **tất cả** task (gồm cả task cha) đã `Done` → tiến độ lên **100%**, hiện **duy nhất 1** banner gợi ý hoàn thành (không bị trùng 2 hộp thông báo ở tab Kanban).
  - Dự án **không tự chuyển** sang Hoàn thành; bấm nút Hoàn thành hiện hộp xác nhận, đồng ý mới chuyển sang `Completed`.
- [ ] Khi dự án hết hạn / đã hoàn thành / bị hủy: kiểm tra các quy tắc ràng buộc hạn công việc (`dueDate` task không vượt quá hạn dự án).

### E3. Kiểm tra đủ 6 Tab trong Chi tiết dự án (`/projects/:projectId/...`)
- [ ] **Tab 1 — Tổng quan (index):** hiển thị đúng thông tin, PM, số thành viên, tiến độ, nút đổi trạng thái, chỉnh sửa thông tin dự án; chuyển từ Kanban quay về Tổng quan tiến độ tự làm mới ngầm.
- [ ] **Tab 2 — Kanban (`kanban`):** xem chi tiết ở **Mục F**.
- [ ] **Tab 3 — Công việc (`tasks`):** danh sách công việc trong dự án dạng bảng, lọc/tìm kiếm, tạo task mới, mở chi tiết task, import công việc (nếu dùng).
- [ ] **Tab 4 — Thành viên (`members`):** thêm thành viên mới vào dự án, đổi vai trò thành viên, đổi PM dự án, gỡ thành viên (kiểm tra cảnh báo/xử lý nếu thành viên đang được giao task).
- [ ] **Tab 5 — Tài liệu (`files`):** liệt kê toàn bộ tệp đính kèm của các task trong dự án, tìm kiếm, tải xuống, xóa tệp.
- [ ] **Tab 6 — Cài đặt (`settings`):** sửa cấu hình dự án, quản lý **Nhãn (Labels)** dự án (tạo/sửa/xóa màu nhãn), quản lý cấu hình bảng/cột Kanban (tên cột, giới hạn WIP), xóa/lưu trữ dự án.

---

## F. Công việc (Task), Kanban & Quy trình phê duyệt (P1)

### F1. Danh sách công việc toàn cục (`/tasks`) & Trang chi tiết (`/tasks/:taskId`)
- [ ] Mở `/tasks`: lọc theo dự án, trạng thái, ưu tiên, người thực hiện, quá hạn, tìm kiếm từ khóa, phân trang.
- [ ] Bấm vào 1 task mở trang chi tiết riêng `/tasks/:taskId` → đầy đủ thông tin, có nút nhảy nhanh sang bảng Kanban của dự án.
- [ ] Deep-link `?taskId=...` trên Kanban (ví dụ bấm từ Thông báo hoặc Lịch) → mở thẳng modal chi tiết đúng công việc đó.

### F2. Tạo, Sửa, Gán người, Checklist, Nhãn, Watchers, Subtask, Phụ thuộc
- [ ] Tạo công việc mới (tiêu đề, mô tả, ưu tiên, ngày bắt đầu, hạn kết thúc, người thực hiện, nhãn).
- [ ] **Gán người thực hiện (`Assignees`):** chọn 1 hoặc nhiều người → bấm Lưu → **không bị nháy loading toàn modal** → đóng modal mở lại thấy **ô tích (checkbox)** đúng những người đã chọn, ngoài Kanban hiện đúng avatar/tên.
- [ ] **Checklist & Checklist Item:** thêm checklist, sửa tên, thêm các mục con, kéo/đổi thứ tự mục, tích hoàn thành / mở lại mục, xóa mục/checklist → tiến độ task tự cập nhật nhưng **khi task chưa `Done` tối đa 95%** (áp dụng cả task cha).
- [ ] **Task cha – Task con (Subtask) & Task tiền nhiệm (Dependencies):** tạo task con dưới task cha; gắn task tiền nhiệm A cho task B → thử đưa B sang `InProgress`/`Review` khi A chưa xong → bị chặn đúng quy tắc.
- [ ] **Nhãn (Labels):** gắn / gỡ nhãn cho task, hiện màu nhãn trên thẻ Kanban.
- [ ] **Người theo dõi (Watchers):** bấm Theo dõi / Bỏ theo dõi 1 công việc → khi công việc có cập nhật, người theo dõi nhận thông báo.
- [ ] **Bình luận (Comments):** thêm bình luận, trả lời bình luận (reply), sửa/xóa bình luận của mình, `@mention` đồng nghiệp → đồng nghiệp nhận thông báo.
- [ ] **Tệp đính kèm & Lịch sử hoạt động của Task:** tải tệp lên/xuống/xóa; tab Lịch sử ghi đủ các mốc tạo, đổi trạng thái, gán người, duyệt/từ chối.

### F3. Kéo thả Kanban, Realtime & Quy trình Phê duyệt
- [ ] **Realtime cùng xem bảng:** Mở cùng 1 bảng Kanban bằng 2 tài khoản (2 cửa sổ) → thấy avatar đồng nghiệp đang xem (`viewers`); bên A kéo thẻ/sửa task → bên B tự đồng bộ ngầm mà không nháy trang; nếu bên B đang giữ chuột kéo thẻ thì chờ thả chuột xong mới đồng bộ.
- [ ] **Xung đột cập nhật đồng thời (Concurrency 409):** 2 người mở cùng 1 task và cùng sửa/lưu → người lưu sau nhận cảnh báo xung đột dữ liệu (409) và tự tải lại bản mới nhất, không ghi đè mất dữ liệu.
- [ ] **Kéo thả tự do & Cổng duyệt:**
  - Kéo tự do giữa **Cần làm (Todo) ↔ Đang làm (InProgress) ↔ Chờ duyệt (Review)** (kể cả `Todo → Review` vẫn chạy đủ kiểm tra WIP, task tiền nhiệm và ghi nhận ngày bắt đầu).
  - Kéo thẳng vào **Hoàn thành (Done)** → bị chặn, bắt buộc đi qua nút Phê duyệt.
- [ ] **Quy trình Phê duyệt / Từ chối / Kéo ngược Review:**
  - Nhân viên đẩy task sang `Review` → PM nhận thông báo.
  - **PM bấm Từ chối** → nhân viên nhận thông báo + lý do → nhân viên gửi duyệt lại ngay (trong vòng 10 phút) → **PM vẫn nhận được thông báo mới**.
  - **PM kéo thẻ khỏi cột `Review`** (không bấm nút Từ chối) → nhân viên nhận thông báo → nhân viên gửi duyệt lại ngay → **PM vẫn nhận được thông báo mới**.
  - **Nhân viên tự rút khỏi `Review`** rồi đẩy lại liên tục trong 10 phút → không gửi trùng thông báo cho PM.
  - **PM bấm Phê duyệt** → task sang `Done`, tiến độ lên `100%`. (Nếu ngay trước đó assignee vừa rút khỏi `Review`, thao tác duyệt phải thất bại an toàn).
  - **Mở lại từ `Done`:** chỉ mở lại về cột **Đang làm (InProgress)**.
- [ ] **Kéo vào vùng xóa trên Kanban:** kéo thẻ vào vùng xóa → hiện hộp xác nhận, xác nhận thì chuyển vào Thùng rác.

---

## G. Lịch công việc (`/calendar`) & Quy tắc Quá hạn UTC+7 (P1)

### G1. Thanh công cụ, Bộ lọc, Tìm kiếm & 4 Chế độ xem
- [ ] Mở `/calendar` bằng tài khoản Nhân viên → mặc định bật việc mình tạo (`Liên quan đến tôi`), thấy cả việc được giao và việc mình tạo giao cho người khác.
- [ ] Công tắc phạm vi nằm ngay trước ô Dự án: chuyển **Liên quan đến tôi / Giao cho tôi** ↔ **Cả dự án** (hoặc **Toàn hệ thống** với Admin) → dữ liệu cập nhật đúng phạm vi.
- [ ] Chọn bộ lọc (Dự án, Trạng thái, Ưu tiên, Thành viên, tắt "Gồm cả việc tôi tạo") → dải tag **"Đang lọc: ..."** hiện dưới thanh công cụ; bấm từng dấu `×` gỡ đúng 1 điều kiện; nút `Bộ lọc` đếm đúng số điều kiện (không đếm đôi khi chọn thẻ Chưa giao).
- [ ] Bấm icon kính lúp → gõ tiếng Việt **không dấu** (vd `hop dong`) → tìm được việc có dấu (`Hợp đồng`); bấm `Esc` hoặc `×` đóng và xóa tìm kiếm.
- [ ] Kiểm tra đủ **4 chế độ xem:** **Tuần**, **Tháng**, **Danh sách** (không còn chữ "Lịch biểu"), và **Khối lượng công việc (`workload`)** (ẩn công tắc phạm vi & ô tìm kiếm ở `workload`).
- [ ] Lọc ra kết quả rỗng ở Tuần/Tháng/Danh sách → hiện dải gợi ý đổi phạm vi rộng hơn hoặc xóa bộ lọc.
- [ ] Bấm vào 1 thẻ trên lịch → mở hộp xem nhanh (`TaskPeekModal`), có nút mở sang Kanban.

### G2. Khớp số liệu Cần lưu ý & Quy tắc Quá hạn (Giờ Việt Nam UTC+7)
- [ ] Số trên thẻ **Quá hạn** khớp 100% với số việc trong ngăn **Cần lưu ý → tab Quá hạn** (gồm cả việc quá hạn nằm ở tháng khác).
- [ ] Số trên thẻ **Chưa xếp lịch** khớp 100% với ngăn **Cần lưu ý → tab Chưa xếp lịch** (không tính việc `Done`); thử xếp lịch 1 việc từ tab này.
- [ ] Nút **Cần lưu ý** mở ngăn bên và có nút `×` đóng lại gọn gàng.
- [ ] Chọn bộ lọc `Trạng thái = Chờ duyệt` → số trên 2 thẻ Quá hạn & Chưa xếp lịch không bị đổi sai.
- [ ] **Quy tắc quá hạn giờ VN (UTC+7):**
  - Task chưa `Done` có hạn là **ngày hôm nay** → **KHÔNG** hiện quá hạn (kiểm tra đồng nhất ở Kanban, Lịch, Danh sách task, Chi tiết task, Dashboard, Báo cáo).
  - Task chưa `Done` có hạn là **ngày hôm qua** → hiện **Quá hạn** đồng nhất ở mọi màn hình.
  - Task đã `Done` → không bao giờ báo quá hạn.

---

## H. Thông báo & Trò chuyện nội bộ (P2)

### H1. Trung tâm thông báo (Chuông Header & `/notifications`)
- [ ] Chuông Header hiển thị đúng số chưa đọc, tăng ngay khi có sự kiện mới (có âm thanh nếu bật) + hiện Toast.
- [ ] Chuyển tab trình duyệt hoặc SignalR nối lại → danh sách thông báo đồng bộ ngầm, **không bị nháy vòng xoay loading**.
- [ ] Bấm **Đánh dấu đã đọc** / **Đọc tất cả** ở chuông Header → đồng bộ tức thì với `/notifications` (và ngược lại).
- [ ] Bấm vào từng thông báo → điều hướng đúng đích (task / dự án / cuộc trò chuyện).
- [ ] Kiểm tra lọc theo loại, trạng thái đọc, tìm kiếm, phân trang ở `/notifications`.
- [ ] **Chống trùng kênh khi offline (Quy tắc 1A):**
  - User offline & **chưa bật Web Push** → nhận **Email (Gmail)**.
  - User offline & **đã bật Web Push** → nhận **Web Push**, **không gửi trùng Email** (riêng thông báo nhắc hạn deadline vẫn gửi Email).

### H2. Trò chuyện nội bộ (`/messages`)
- [ ] Tạo cuộc trò chuyện **1-1** → gửi/nhận tin nhắn realtime giữa 2 cửa sổ không cần F5.
- [ ] Tạo **nhóm chat** → thêm thành viên, đổi tên nhóm, gửi tin nhắn nhóm, gỡ thành viên / rời nhóm.
- [ ] Kiểm tra badge số tin chưa đọc trên icon phong bì ở Header tăng khi có tin mới và giảm về 0 khi mở đọc.
- [ ] Kiểm tra trạng thái Online/Offline (`UserPresenceChanged`) của người dùng khác.
- [ ] Thử sửa / xóa tin nhắn hoặc gửi đính kèm (nếu có trong UI).

---

## I. Tổng quan, Kho tệp, Báo cáo, Nhật ký, Thùng rác, AI & Trang lỗi (P2)

### I1. Tổng quan (`/dashboard`)
- [ ] Số liệu 4 thẻ thống kê (Dự án, Đang thực hiện, Hoàn thành, Quá hạn) khớp dữ liệu thực tế theo vai trò.
- [ ] Bấm vào từng thẻ thống kê → điều hướng đúng trang `/projects` hoặc `/tasks?status=...`.
- [ ] Biểu đồ, danh sách việc sắp đến hạn, thông báo gần đây, checklist onboarding Admin (nếu là Admin) hiển thị đầy đủ, không lỗi console.

### I2. Kho tệp toàn hệ thống (`/files`)
- [ ] Xem danh sách tệp được phép truy cập (nhân viên không thấy tệp của dự án mình không tham gia).
- [ ] Lọc theo dự án, loại tệp, từ khóa, sắp xếp, phân trang.
- [ ] Bấm tên công việc nhảy sang `/tasks/:taskId`; bấm tải xuống mở được file gốc; xóa tệp đúng quyền.

### I3. Báo cáo (`/reports`)
- [ ] Tài khoản có quyền `REPORT.VIEW` (Admin/Quản lý): mở `/reports`, lọc theo khoảng thời gian / phòng ban / dự án, kiểm tra số liệu tiến độ & quá hạn khớp với Kanban/Lịch; thử xuất báo cáo / in (nếu có).
- [ ] Tài khoản **không** có quyền `REPORT.VIEW` truy cập `/reports` → chuyển sang `/403` thân thiện kèm nút về Dashboard.

### I4. Nhật ký hoạt động (`/activities`) & Nhật ký kiểm toán (`/audit`)
- [ ] `/activities`: xem danh sách hoạt động gần đây, thống kê, lọc theo nhân viên / loại hoạt động / khoảng ngày; thao tác ở tab khác tự cập nhật realtime.
- [ ] `/audit` (yêu cầu `AUDIT_LOG.VIEW`): kiểm tra ghi nhận các sự kiện quan trọng (đăng nhập, đổi quyền, sửa/xóa dữ liệu); tài khoản không có quyền bị chặn `/403`.

### I5. Thùng rác (`/recycle-bin`)
- [ ] Xóa mềm 1 công việc và 1 dự án → mở `/recycle-bin` thấy cả 2 mục.
- [ ] Bấm **Khôi phục** → công việc/dự án quay lại bình thường ở danh sách gốc.
- [ ] Bấm **Xóa vĩnh viễn** (có xác nhận) → biến mất hoàn toàn khỏi Thùng rác.
- [ ] Tài khoản không có quyền `PROJECT.RESTORE` / `PROJECT.DELETE` / `TASK.DELETE` truy cập `/recycle-bin` → bị chặn `/403`.

### I6. Trợ lý AI (AI Chat & AI Assistant)
- [ ] Mở khung AI Chat góc màn hình → hỏi thông tin dự án/công việc/hạn chót → trả lời đúng phạm vi quyền của tài khoản đang đăng nhập.
- [ ] Đổi sang tài khoản khác trên cùng trình duyệt (sau khi đăng xuất) → không còn lịch sử chat AI của tài khoản cũ.

### I7. Trang lỗi (`/403`, `/404`)
- [ ] Nhập URL không tồn tại (vd `https://www.minhhiep2534.id.vn/khong-ton-tai`) → hiện trang `404` gọn gàng, có nút quay lại Dashboard.
- [ ] Truy cập trang không đủ quyền → hiện trang `403` giải thích thân thiện, không lộ mã nội bộ.

---

## J. Kiểm tra Đa thiết bị & Sức khỏe VPS (P3)

### J1. Giao diện Mobile (iOS Safari / Android Chrome)
- [ ] Đăng nhập → vào thẳng `/dashboard` (không nhảy `/403`).
- [ ] Mở/đóng Sidebar, Header, Chuông thông báo, Dropdown hồ sơ gọn gàng.
- [ ] Kiểm tra không vỡ layout / không tràn ngang ở: Dashboard, Dự án, Kanban, Chi tiết công việc, Lịch, Tin nhắn, Hồ sơ/Cài đặt.

### J2. Kiểm tra sức khỏe VPS sau khi chạy hết checklist
Chạy trên SSH VPS:
```bash
# 1. RAM, Swap và Ổ đĩa (cảnh báo nếu Disk > 80%)
free -h; df -h /

# 2. Container phải running, OOM=false, Restarts=0
docker inspect -f '{{.Name}}: Status={{.State.Status}} OOM={{.State.OOMKilled}} Restarts={{.RestartCount}}' etm_backend_api etm_postgres_db
docker stats --no-stream

# 3. Kiểm tra lỗi [ERR] phát sinh trong ngày
grep "\[ERR\]" /opt/etm/logs/etm-$(date +%Y%m%d).log | tail -n 25

# 4. Kiểm tra Nginx error log và file sao lưu DB tự động
sudo tail -n 15 /var/log/nginx/error.log
ls -lh /opt/etm/backups/
```

---

## Mẫu ghi nhận lỗi khi phát hiện vấn đề

| STT | Mục test (VD: F3) | Vai trò / Thiết bị | URL | Mô tả lỗi thực tế | Lỗi F12 Console / Network / Log VPS | Trạng thái |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | | | | | | |
