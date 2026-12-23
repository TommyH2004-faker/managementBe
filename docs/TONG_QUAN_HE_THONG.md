# TỔNG QUAN HỆ THỐNG QUẢN LÝ CÔNG VIỆC DOANH NGHIỆP

> Tài liệu này mô tả hệ thống và các quy tắc nghiệp vụ **đang hoạt động thực tế**, được viết bằng ngôn ngữ nghiệp vụ để người không đọc mã nguồn vẫn nắm rõ hệ thống làm gì, ai được làm gì và xử lý các tình huống ra sao. Phần đối chiếu với mã nguồn nằm riêng ở **Phụ lục cuối tài liệu**.

---

## 1. Tổng quan hệ thống

### 1.1. Mục đích và đối tượng sử dụng
Hệ thống là nền tảng quản lý dự án, công việc và phối hợp nội bộ dành cho doanh nghiệp có cơ cấu nhiều phòng ban. Hệ thống giúp:
- Ban lãnh đạo và quản trị viên nắm tổng quan tiến độ, khối lượng công việc, báo cáo hiệu suất và nhật ký kiểm toán.
- Trưởng phòng, Phó phòng và Quản lý dự án lập kế hoạch, phân công việc, kiểm duyệt kết quả, kiểm soát hạn chót và xử lý tồn đọng.
- Bộ phận Nhân sự quản lý hồ sơ nhân viên và duyệt tài khoản đăng ký mới.
- Nhân viên theo dõi công việc được giao trên bảng Kanban và Lịch công việc, cập nhật checklist, trao đổi trực tiếp và nhận nhắc hạn.

### 1.2. Công nghệ chính
- **Máy chủ xử lý nghiệp vụ:** Nền tảng .NET 10 (ASP.NET Core Web API), xác thực bằng JWT kết hợp cookie phiên làm việc an toàn, cập nhật thời gian thực qua SignalR.
- **Cơ sở dữ liệu:** PostgreSQL (hỗ trợ khóa dòng giao dịch để chống ghi đè đồng thời và hỗ trợ tìm kiếm vector cho trợ lý AI).
- **Giao diện người dùng:** Ứng dụng web React 19 + TypeScript (đóng gói bằng Vite), bộ giao diện CoreUI, kéo thả Kanban, biểu đồ thống kê Chart.js và kết nối thời gian thực SignalR.
- **Thông báo ngoài ứng dụng:** Gửi email qua máy chủ SMTP khi người dùng không trực tuyến; cơ chế thông báo đẩy trình duyệt (Web Push) hiện đang tắt mặc định.

---

## 2. Vai trò và phân quyền

Hệ thống kết hợp **2 lớp vai trò**:
1. **Vai trò toàn hệ thống:** Quản trị tối cao, Quản trị tổ chức, Nhân sự, Nhân viên.
2. **Vai trò theo ngữ cảnh (Phòng ban & Dự án):** Trưởng phòng, Phó phòng, Quản lý dự án (PM), Thành viên dự án, Người xem (chỉ xem).

| Nhóm thao tác | Quản trị tối cao / Quản trị tổ chức | Nhân sự | Trưởng phòng | Phó phòng | Quản lý dự án (PM) | Nhân viên (Thành viên dự án) | Người xem dự án |
|---|---|---|---|---|---|---|---|
| Đăng nhập, xem/sửa hồ sơ cá nhân, đổi mật khẩu | Được | Được | Được | Được | Được | Được | Được |
| Quản lý vai trò, danh mục quyền, chức vụ, phiên đăng nhập, nhật ký kiểm toán | Được *(chỉ Quản trị tối cao mới đụng vào Quản trị tối cao)* | Không | Không | Không | Không | Không | Không |
| Tạo/sửa phòng ban, bổ nhiệm Trưởng phòng | Được | Không | Không | Không | Không | Không | Không |
| Tạo/sửa nhân viên, duyệt tài khoản đăng ký mới | Được | Được | Trong phạm vi phòng mình | Trong phạm vi phòng mình *(không được đổi vai trò phòng ban)* | Không | Không | Không |
| Xem danh sách & chi tiết dự án | Toàn hệ thống | Trong phạm vi được gán | Dự án thuộc phòng ban mình quản lý | **Chỉ dự án mình tham gia hoặc làm PM** *(không tự động thấy mọi dự án trong phòng)* | Dự án mình quản lý/tham gia | Chỉ dự án mình tham gia | Chỉ dự án mình tham gia |
| Tạo dự án mới | Được (mọi phòng ban) | Không | Được (phòng ban mình quản lý) | Được (phòng ban mình quản lý) *(lưu ý lệch giao diện ở Mục 8)* | Không (nếu không phải cấp lãnh đạo phòng) | Không | Không |
| Sửa thông tin / gia hạn dự án | Được | Không | Dự án thuộc phòng mình | Chỉ khi được gán làm PM dự án đó | Dự án mình quản lý | Không | Không |
| Đổi trạng thái dự án (Bắt đầu, Tạm dừng, Kích hoạt lại, Hủy, Hoàn thành thường) | Được | Không | Dự án thuộc phòng mình | Chỉ khi là PM dự án đó *(bị chặn cứng Lưu trữ & Xóa dự án)* | Dự án mình quản lý | Không | Không |
| Ép hoàn thành dự án sớm khi còn công việc chưa xong | Được (kèm lý do ≥ 5 ký tự) | Không | Được cho dự án phòng mình (kèm lý do ≥ 5 ký tự) | **Không** | Không | Không | Không |
| Mở lại dự án đã Hoàn thành | Được | Không | Được | Chỉ khi là PM dự án đó | Được | Không | Không |
| Mở lại dự án đã Hủy | **Chỉ Quản trị viên** | Không | Không | **Không** | Không | Không | Không |
| Xóa mềm / Lưu trữ dự án | Được | Không | Được (phòng mình) | **Không** *(bị chặn cứng kể cả khi đang là PM)* | Được (dự án mình quản lý) | Không | Không |
| Tạo bảng Kanban, quản lý thành viên dự án | Được | Không | Được | Chỉ khi là PM dự án đó *(ở cấp phòng ban không được đổi vai trò thành viên)* | Được | Không | Không |
| Tạo công việc, nhập hàng loạt Excel/CSV | Được | Theo dự án tham gia | Được | Trong dự án mình tham gia | Được | Được (khi dự án còn hạn & đang mở) | Không |
| Chuyển công việc qua lại giữa Cần làm ↔ Đang thực hiện ↔ Chờ duyệt | Được | Theo dự án tham gia | Được | Trong dự án mình tham gia (nếu là PM hoặc người nhận việc) | Được | Được (nếu là người nhận việc, hoặc người tạo khi chưa giao ai) | Không |
| Phê duyệt Chờ duyệt → Hoàn thành / Từ chối / Mở lại việc đã Hoàn thành | Được | Không | Được (dự án phòng mình) | **Chỉ khi là PM dự án đó** *(nếu không phải PM thì bị chặn như nhân viên thường)* | Được | Không | Không |
| Xem báo cáo tổng hợp & xuất báo cáo | Được | Theo quyền được cấp | Theo quyền được cấp | Theo quyền được cấp | Theo quyền được cấp | Không (bị chặn) | Không |
| Tìm đồng nghiệp để nhắn tin nội bộ | Toàn công ty | Toàn công ty | Toàn công ty | Toàn công ty | Toàn công ty | Toàn công ty | Toàn công ty |
| Xem thùng rác, khôi phục / xóa vĩnh viễn | Được | Không | Theo quyền xóa/khôi phục | Không | Theo quyền xóa/khôi phục | Không | Không |

---

## 3. Danh sách toàn bộ các module trong hệ thống

Hệ thống hiện gồm **16 module** hoạt động xuyên suốt từ giao diện đến máy chủ:

1. Xác thực, Tài khoản & Quản lý phiên đăng nhập
2. Phân quyền & Quản trị hệ thống (Người dùng, Vai trò, Quyền, Chức vụ)
3. Phòng ban & Hồ sơ Nhân sự
4. Bảng điều khiển Tổng quan (Dashboard)
5. Quản lý Dự án
6. Bảng Kanban (Quy trình công việc trực quan)
7. Quản lý Công việc (Task)
8. Danh sách kiểm tra (Checklist & Mục kiểm tra)
9. Tệp đính kèm & Tài liệu
10. Lịch công việc (Calendar)
11. Thông báo & Nhắc việc
12. Nhắn tin nội bộ (Chat)
13. Trợ lý AI (AI Chat & AI hỗ trợ nghiệp vụ)
14. Báo cáo & Thống kê
15. Nhật ký hoạt động & Nhật ký kiểm toán
16. Thùng rác (Khôi phục & Xóa vĩnh viễn)

---

## 4. Mô tả chi tiết từng module

### 4.1. Xác thực, Tài khoản & Quản lý phiên đăng nhập
- **Mục đích:** Đăng nhập an toàn, đăng ký tài khoản mới, xác minh email, quên/đổi mật khẩu và kiểm soát các thiết bị đang đăng nhập.
- **Ai dùng:** Tất cả người dùng; riêng mục Quản lý phiên toàn hệ thống chỉ dành cho Quản trị viên.
- **Các bước thao tác:**
  - Người dùng đăng nhập bằng tài khoản/email và mật khẩu; hệ thống cấp phiên làm việc mới và tự động gia hạn ngầm qua cookie an toàn.
  - Người mới có thể đăng ký tài khoản, kiểm tra trùng email/tên đăng nhập ngay lúc nhập, xác minh email và chờ phê duyệt kích hoạt.
  - Khi đổi vai trò, đổi trạng thái hoặc đổi email tài khoản, hệ thống tự động thu hồi phiên đăng nhập cũ để bắt buộc đăng nhập lại.
- **Quy tắc nghiệp vụ:** Áp dụng giới hạn tần suất gọi đăng nhập để chống dò mật khẩu; kiểm tra nguồn gốc yêu cầu khi làm mới phiên hoặc đăng xuất để chống giả mạo phiên.
- **Trường hợp bị chặn:** Sai thông tin đăng nhập hoặc tài khoản đã xóa đều trả về thông báo xác thực chung (không lộ việc tài khoản có tồn tại hay không); Nhân viên thường truy cập trang Quản lý phiên bị chặn quyền.
- **Thông báo & lịch sử:** Gửi email xác minh/đặt lại mật khẩu; ghi nhật ký kiểm toán khi đăng nhập hoặc thay đổi bảo mật tài khoản.

### 4.2. Phân quyền & Quản trị hệ thống
- **Mục đích:** Quản lý danh sách người dùng, định nghĩa vai trò hệ thống, gán tập quyền chi tiết và quản lý danh mục chức vụ (dùng chung hoặc gắn riêng theo từng phòng ban).
- **Ai dùng:** Quản trị tối cao và Quản trị tổ chức.
- **Các bước thao tác:** Xem danh sách, tạo/sửa/xóa vai trò, bật/tắt quyền cho từng vai trò, thêm/sửa chức vụ dùng chung hoặc thuộc phòng ban cụ thể, cập nhật thông tin đăng nhập, trạng thái và vai trò/quyền của người dùng.
- **Quy tắc nghiệp vụ:**
  - Người thao tác phải đang ở trạng thái hoạt động và có quyền cập nhật người dùng.
  - **Bảo vệ Quản trị tối cao:** Chỉ Quản trị tối cao mới được chỉnh sửa tài khoản Quản trị tối cao khác; không cho phép khóa hoặc gỡ Quản trị tối cao cuối cùng.
  - **An toàn dữ liệu tài khoản:** Kiểm tra trùng tên đăng nhập và email trên cả danh sách Tài khoản lẫn Hồ sơ nhân viên; khi đổi sang địa chỉ email mới bắt buộc email mới đã được xác minh trước; thay đổi vai trò, trạng thái hoặc email sẽ tự động thu hồi phiên đăng nhập hiện hành.
  - Quyền quản lý phòng ban không suy diễn từ tên chức vụ mà căn cứ vào vai trò phòng ban thực tế.
- **Trường hợp bị chặn:** Nhân viên thường vào các màn hình quản trị người dùng, vai trò, quyền, chức vụ bị từ chối; Quản trị tổ chức chỉnh sửa Quản trị tối cao bị chặn; đổi sang email chưa xác minh bị từ chối.
- **Thông báo & lịch sử:** Ghi Nhật ký kiểm toán khi cập nhật quyền/tài khoản người dùng *(chi tiết hiển thị từng nút trên các màn hình giao diện quản trị Vai trò / Quyền / Chức vụ: Chưa xác minh hết)*.

### 4.3. Phòng ban & Hồ sơ Nhân sự
- **Mục đích:** Quản lý cơ cấu tổ chức theo phòng ban, phân công Trưởng phòng / Phó phòng / Thành viên, lưu trữ hồ sơ nhân viên và duyệt tài khoản đăng ký mới.
- **Ai dùng:** Quản trị viên, Nhân sự, Trưởng phòng và Phó phòng (trong phạm vi phòng ban mình); nhân viên thường chỉ xem thông tin cơ bản theo phạm vi cho phép.
- **Các bước thao tác:**
  - Tạo/sửa/xóa phòng ban; mở danh sách thành viên phòng ban để thêm người chưa thuộc phòng nào, đổi chức vụ (chỉ chọn trong chức vụ dùng chung hoặc chức vụ của chính phòng ban đó) và đổi vai trò phòng ban.
  - Quản lý nhân viên: tạo mới (có tự động gợi ý mã nhân viên kế tiếp), cập nhật, xóa, nhập hàng loạt từ tệp, hoặc duyệt danh sách tài khoản đăng ký đang chờ.
- **Quy tắc nghiệp vụ:** Email phải đúng định dạng hợp lệ (kiểm tra cả lỗi gõ nhầm tên miền phổ biến); mã nhân viên và email không được trùng; gán Trưởng phòng không tự động ghi đè chức vụ của người đó.
- **Trường hợp bị chặn:** Thao tác sang phòng ban ngoài phạm vi quyền bị từ chối; nhập trùng mã nhân viên hoặc email báo lỗi trực tiếp vào đúng ô nhập liệu.
- **Thông báo & lịch sử:** Ghi nhật ký hoạt động/kiểm toán khi tạo, sửa hoặc thay đổi thành viên *(chi tiết email chào mừng từng luồng: Chưa xác minh lại toàn bộ)*.

### 4.4. Bảng điều khiển Tổng quan (Dashboard)
- **Mục đích:** Cung cấp bức tranh nhanh về số lượng dự án, tổng số công việc, số việc hoàn thành, việc hoàn thành trong 28 ngày gần nhất và biểu đồ xu hướng theo tuần.
- **Ai dùng:** Tất cả người dùng đã đăng nhập (dữ liệu tự động lọc đúng phạm vi dự án người đó được xem).
- **Quy tắc nghiệp vụ:** Loại trừ các dự án đã bị xóa mềm; khi không chọn khoảng ngày vẫn tính đủ các công việc cũ còn hoạt động; biểu đồ tuần hiển thị số công việc tạo mới và hoàn thành.
- **Trường hợp bị chặn:** Không có (mọi người dùng đều chỉ thấy số liệu trong phạm vi quyền của mình).
- **Thông báo & lịch sử:** Chỉ đọc, không tạo thông báo hay lịch sử.

### 4.5. Quản lý Dự án
- **Mục đích:** Khởi tạo, theo dõi, điều phối thành viên, gia hạn thời gian và kiểm soát vòng đời dự án.
- **Ai dùng:** Quản trị viên, Trưởng phòng, Phó phòng, Quản lý dự án (quản trị); Nhân viên (xem và tham gia làm việc trong dự án của mình).
- **Các bước thao tác:**
  - Tạo dự án (chọn phòng ban chủ quản, Quản lý dự án, thành viên ban đầu, ngày bắt đầu, ngày kết thúc, độ ưu tiên) — Quản lý dự án tự động được thêm vào danh sách thành viên.
  - Xem trang Chi tiết dự án gồm các thẻ: Tổng quan, Kanban, Công việc, Thành viên, Tài liệu, Cài đặt.
  - Sửa thông tin / Gia hạn dự án nhanh; thêm hoặc gỡ thành viên (khi gỡ thành viên còn công việc dang dở, hệ thống kiểm tra trước và cho chọn chuyển giao sang người khác hoặc bỏ phân công); chuyển giao Quản lý dự án; đổi trạng thái dự án; xóa mềm dự án.
- **Quy tắc nghiệp vụ:**
  - **Biên thời gian cứng:** Ngày kết thúc dự án được tính theo ngày lịch (trong đúng ngày kết thúc vẫn chưa bị coi là quá hạn). Nếu dự án đang hoạt động mà đã qua ngày kết thúc, hệ thống khóa tạo/nhập công việc mới và khóa dời hạn công việc vượt quá ngày kết thúc cho đến khi quản lý gia hạn dự án. Các công việc cũ vẫn xử lý, duyệt và hoàn thành bình thường.
  - **Co khung ngày dự án:** Không cho thu hẹp ngày bắt đầu hoặc ngày kết thúc dự án nếu làm lọt ra ngoài bất kỳ công việc chưa hoàn thành nào (kiểm tra cả ngày bắt đầu lẫn hạn chót của công việc).
  - **Cảnh báo quản lý không hợp lệ:** Nếu Quản lý dự án bị chuyển phòng ban hoặc ngừng hoạt động, hệ thống hiện cảnh báo để Quản trị viên / Trưởng phòng chuyển giao người mới.
- **Trường hợp bị chặn:**
  - Người ngoài dự án không xem được (bị từ chối quyền).
  - Chỉ xóa mềm được dự án ở trạng thái Đang lên kế hoạch hoặc Đã hủy.
  - Dự án đang Tạm dừng, Hoàn thành hoặc Đã hủy bị khóa chỉnh sửa công việc; riêng Hoàn thành và Đã hủy bị khóa hoàn toàn (kể cả Quản trị viên) cho tới khi Mở lại.
- **Thông báo & lịch sử:** Thông báo khi thêm/gỡ thành viên dự án, khi đổi trạng thái dự án, khi có đề xuất kích hoạt dự án từ thành viên (chặn gửi trùng); ghi đầy đủ Nhật ký kiểm toán và Nhật ký hoạt động.

### 4.6. Bảng Kanban
- **Mục đích:** Quản lý trực quan các công việc theo từng cột quy trình (Cần làm, Đang thực hiện, Chờ duyệt, Hoàn thành) và đồng bộ thay đổi thời gian thực giữa nhiều người đang mở cùng lúc.
- **Ai dùng:** Thành viên dự án, Quản lý dự án, Quản trị viên.
- **Các bước thao tác:**
  - Chọn bảng (một dự án có thể có nhiều bảng), lọc theo tên, độ ưu tiên hoặc chế độ "Việc của tôi".
  - Kéo thả thẻ công việc giữa các cột hoặc sắp xếp lại thứ tự trong cùng cột; kéo vào vùng xóa (chỉ hiện với Quản lý dự án / Quản trị viên).
  - Xem danh sách đồng nghiệp đang cùng mở bảng theo thời gian thực.
  - Khi 100% công việc của dự án đã Hoàn thành, quản lý thấy dải gợi ý màu xanh lá để xác nhận đóng dự án bằng 1 cú nhấp chuột.
- **Quy tắc nghiệp vụ:**
  - Mỗi cột có thể đặt giới hạn số công việc tối đa (giới hạn WIP); máy chủ dùng khóa giao dịch cơ sở dữ liệu nên kể cả nhiều người kéo cùng lúc cũng không vượt quá giới hạn.
  - Kéo thả tự do giữa 3 cột **Cần làm ↔ Đang thực hiện ↔ Chờ duyệt** đối với người có quyền; cột **Hoàn thành** được bảo vệ bằng cổng kiểm duyệt.
  - Đồng bộ chống ghi đè bằng phiên bản bản ghi (nếu 2 người thao tác đồng thời trên 1 thẻ, đúng 1 người thành công, người kia nhận báo xung đột và bảng tự tải lại).
- **Trường hợp bị chặn:** Vượt giới hạn WIP; dự án đang Tạm dừng / Hoàn thành / Đã hủy; dự án quá hạn (khóa nút thêm mới / nhập mới); nhân viên kéo thẳng vào hoặc kéo ra khỏi cột Hoàn thành; vi phạm công việc tiền nhiệm.
- **Thông báo & lịch sử:** Ghi Nhật ký kiểm toán và Nhật ký hoạt động mỗi lần đổi cột; gửi thông báo khi gửi Chờ duyệt, khi người khác rút khỏi Chờ duyệt, khi được phê duyệt Hoàn thành hoặc khi Mở lại (không gửi thông báo khi chỉ chuyển qua lại giữa Cần làm và Đang thực hiện).

### 4.7. Quản lý Công việc (Task)
- **Mục đích:** Tạo, phân công, theo dõi chi tiết, trao đổi và hoàn thiện từng đầu việc.
- **Ai dùng:** Tất cả thành viên dự án (trừ Người xem bị giới hạn chỉ đọc).
- **Các bước thao tác:**
  - Tạo công việc đơn lẻ (chọn tiêu đề, mô tả, loại việc, ưu tiên, ngày bắt đầu, hạn chót, người thực hiện, nhãn, checklist) hoặc nhập hàng loạt từ tệp Excel/CSV (7 cột tiêu chuẩn).
  - Mở chi tiết công việc để sửa nội dung, đổi thời hạn, phân công người làm, gắn nhãn, thêm công việc con, gắn công việc tiền nhiệm, thêm người theo dõi, viết bình luận (hỗ trợ trả lời theo luồng và nhắc tên đồng nghiệp `@`).
  - Ở bước Chờ duyệt: Quản lý dự án / Quản trị viên bấm **Phê duyệt** (sang Hoàn thành) hoặc **Yêu cầu sửa lại** (trả về Đang thực hiện kèm lý do tối thiểu 5 ký tự).
- **Quy tắc nghiệp vụ:**
  - **Giới hạn thời gian:** Hạn chót không được nhỏ hơn ngày bắt đầu; ngày bắt đầu và hạn chót không được nằm ngoài khung ngày của dự án; khi tạo mới hạn chót không được nằm trong quá khứ.
  - **Phân quyền chỉnh sửa:** Chỉ Quản lý dự án / Quản trị viên / Người tạo việc (theo phạm vi quyền) được sửa thời hạn và phân công; người nhận việc được cập nhật tiến độ, checklist, bình luận và di chuyển công việc trong vùng làm việc.
  - **Phụ thuộc & Công việc con:** Không cho Hoàn thành công việc nếu còn công việc tiền nhiệm chưa Hoàn thành hoặc còn công việc con chưa Hoàn thành. Công việc con được tự do đặt ngày trong phạm vi dự án; lệch ngày giữa hai công việc phụ thuộc chỉ hiện cảnh báo vàng, không chặn.
  - **Nhập hàng loạt (Excel/CSV):** Kiểm tra theo thứ tự: tiêu đề hợp lệ → không trùng tiêu đề → ngày hợp lệ → còn chỗ trống WIP; dòng nào lỗi chỉ loại riêng dòng đó và báo chi tiết, các dòng hợp lệ vẫn nhập thành công.
- **Trường hợp bị chặn:** Chỉnh sửa thiếu phiên bản hiện tại (chống ghi đè); chuyển thẳng sang Hoàn thành mà chưa qua Chờ duyệt; Từ chối kiểm duyệt với lý do dưới 5 ký tự; Phê duyệt khi người nhận việc vừa rút công việc khỏi Chờ duyệt (báo xung đột).
- **Thông báo & lịch sử:** Thông báo khi được giao/gỡ việc, khi công việc thay đổi (nhất là đổi hạn chót/ưu tiên), khi có bình luận hoặc bị nhắc tên `@`, khi gửi Chờ duyệt / Phê duyệt / Từ chối / Mở lại, và 1 thông báo tổng hợp cho PM khi nhập hàng loạt. Mọi thay đổi đều ghi Nhật ký hoạt động.

### 4.8. Danh sách kiểm tra (Checklist & Mục kiểm tra)
- **Mục đích:** Chia nhỏ một công việc thành các bước cụ thể để theo dõi tiến độ thực hiện chi tiết.
- **Ai dùng:** Người thực hiện công việc, Quản lý dự án, Quản trị viên.
- **Các bước thao tác:** Tạo nhóm danh sách kiểm tra trong công việc → thêm các mục kiểm tra → tick hoàn thành hoặc bỏ tick (mở lại) → đổi thứ tự hoặc xóa mục.
- **Quy tắc nghiệp vụ:**
  - Công việc **không bắt buộc** phải có checklist mới được chuyển sang Hoàn thành.
  - Mỗi khi thêm, xóa, tick hoặc bỏ tick mục kiểm tra, hệ thống tự tính lại phần trăm tiến độ của công việc đó và lan truyền lên công việc cha (nếu có).
  - Nếu tất cả mục trong một nhóm checklist đã được tick, nhóm đó tự đánh dấu hoàn thành; bỏ tick bất kỳ mục nào thì nhóm tự mở lại.
  - Nếu công việc vẫn còn mục checklist chưa tick khi PM phê duyệt Hoàn thành, hệ thống vẫn cho Hoàn thành nhưng ghi chú rõ số mục còn tồn vào Nhật ký hoạt động.
- **Trường hợp bị chặn:** Công việc đã ở trạng thái Hoàn thành hoặc dự án đang Chỉ đọc sẽ khóa thao tác chỉnh sửa checklist.
- **Thông báo & lịch sử:** Chỉ gửi 1 thông báo khi cả nhóm checklist chuyển từ chưa xong sang hoàn thành 100% (hoặc mở lại), tránh gửi thông báo rác cho từng dấu tick lẻ; ghi Nhật ký hoạt động cho mỗi mục được tick.

### 4.9. Tệp đính kèm & Tài liệu
- **Mục đích:** Lưu trữ, xem trước và chia sẻ tệp tài liệu gắn với từng công việc và tổng hợp theo kho tài liệu dự án / toàn hệ thống.
- **Ai dùng:** Thành viên trong dự án (theo phạm vi quyền xem/sửa công việc).
- **Các bước thao tác:** Tải tệp lên công việc (tối đa 25 MB mỗi tệp), xem danh sách tệp trong công việc hoặc trong thẻ Tài liệu của dự án, mở xem trực tiếp hoặc tải xuống, xóa tệp.
- **Quy tắc nghiệp vụ:**
  - **An toàn khi mở tệp:** Hệ thống không tin kiểu tệp do trình duyệt tự khai báo: chỉ tệp PDF và ảnh (PNG, JPG, GIF, WebP, BMP) được mở xem trực tiếp trên trình duyệt; mọi định dạng khác bị ép tải về máy để tránh rủi ro chạy mã độc.
  - **Quyền và quy trình xóa tệp:** Chỉ **người đã tải tệp lên**, **Quản lý dự án** hoặc **Quản trị viên** mới được xóa tệp đính kèm (và dự án không được ở trạng thái Chỉ đọc). Hệ thống đánh dấu xóa trong cơ sở dữ liệu và ghi Nhật ký hoạt động **trước**, sau đó mới xóa tệp vật lý trên kho lưu trữ đám mây (nếu kho lưu trữ lỗi chỉ ghi log lỗi, không làm mất tệp trước khi cơ sở dữ liệu lưu thành công).
- **Trường hợp bị chặn:** Tệp rỗng hoặc vượt quá 25 MB; người ngoài dự án không tải được tệp; thành viên khác không phải người tải lên (và không phải PM/Admin) bấm xóa tệp bị từ chối; dự án ở chế độ Chỉ đọc bị chặn xóa tệp.
- **Thông báo & lịch sử:** Gửi thông báo cho người liên quan khi có tệp đính kèm mới trên công việc; ghi Nhật ký hoạt động khi tải lên và khi xóa tệp.

### 4.10. Lịch công việc (Calendar)
- **Mục đích:** Giúp người dùng quan sát tiến độ theo trục thời gian, nhận diện nhanh việc quá hạn hoặc chưa xếp lịch, và điều chỉnh lịch chỉ bằng thao tác kéo thả.
- **Ai dùng:** Tất cả người dùng đã đăng nhập (dữ liệu tự động giới hạn theo phạm vi quyền).
- **Các bước thao tác:**
  - Chuyển đổi 4 chế độ xem: **Tuần**, **Tháng**, **Danh sách**, và **Khối lượng công việc** (dành cho cấp quản lý có quyền xem thống kê).
  - Lọc trực quan theo phạm vi (Cá nhân / Cả dự án / Toàn hệ thống), vai trò với công việc (Việc tôi được giao / Việc tôi giao), dự án, thành viên, trạng thái, độ ưu tiên, tìm kiếm không dấu theo tên công việc.
  - Xem thanh thẻ tóm tắt KPI (Tổng, Đang làm, Chờ duyệt, Quá hạn, Chưa xếp lịch). Bấm thẻ **Quá hạn** hoặc **Chưa xếp lịch** mở ngăn trượt bên phải liệt kê đầy đủ toàn bộ các việc đó (không bị cắt bởi tháng đang xem).
  - Bấm vào 1 ngày để tạo nhanh công việc; bấm vào 1 thẻ để mở hộp xem nhanh (đổi nhanh trạng thái Cần làm ↔ Đang thực hiện ↔ Chờ duyệt, đổi nhanh hạn chót, nhắc việc); kéo thả thẻ sang ngày khác để dời hạn; dùng **Tóm tắt lịch bằng AI**.
- **Quy tắc nghiệp vụ:**
  - Số đếm trên thẻ **Quá hạn**, **Chưa xếp lịch** và số trong ngăn trượt luôn khớp 100% (chỉ tính các công việc chưa Hoàn thành, không bị ảnh hưởng bởi bộ lọc trạng thái/ưu tiên trên lưới).
  - Các công việc chưa có ngày bắt đầu và chưa có hạn chót được tách riêng sang danh sách **Chưa xếp lịch**, không hiển thị giả theo ngày tạo.
  - Tạo nhanh và dời hạn trên Lịch vẫn bị ràng buộc chặt bởi khung ngày của dự án (dự án quá hạn bị khóa tạo mới và khóa dời hạn vượt ngày kết thúc dự án).
- **Trường hợp bị chặn:** Nhân viên không xem được lịch của dự án mình không tham gia; không dời hạn được công việc mình không có quyền sửa hoặc khi dự án quá hạn / chỉ đọc; chỉ Quản lý dự án / Quản trị viên (người có quyền giao việc) mới được bấm **Nhắc tiến độ & hạn chót**.
- **Thông báo & lịch sử:** Bấm nhắc việc gửi ngay thông báo nhắc hạn theo thời gian thực tới người liên quan.

### 4.11. Thông báo & Nhắc việc
- **Mục đích:** Cập nhật kịp thời các sự kiện công việc, dự án, nhắc tên và nhắc hạn chót, cả khi người dùng đang trực tuyến lẫn khi đã rời ứng dụng.
- **Ai dùng:** Tất cả người dùng; riêng mục xem thông báo toàn hệ thống chỉ dành cho Quản trị viên.
- **Các bước thao tác:** Xem chuông thông báo (số chưa đọc cập nhật thời gian thực), phân loại theo tab Chung và Nhắc tên, đánh dấu đã đọc từng mục hoặc tất cả; vào Cài đặt để bật/tắt 4 công tắc: Nhận email khi ngoại tuyến, Nhắc hạn công việc, Thông báo dự án, Thông báo khi được nhắc tên `@`.
- **Quy tắc nghiệp vụ:** Chi tiết đầy đủ ở **Mục 7**.
- **Trường hợp bị chặn:** Nhân viên thường không xem được danh sách thông báo toàn hệ thống; các chức năng Web Push trả về trạng thái "đang tắt".

### 4.12. Nhắn tin nội bộ (Chat)
- **Mục đích:** Trao đổi nhanh giữa các nhân viên trong công ty qua hội thoại 1-1 hoặc nhóm chat.
- **Ai dùng:** Tất cả người dùng có quyền xem tin nhắn.
- **Các bước thao tác:** Tìm kiếm đồng nghiệp trên toàn công ty (chỉ hiện tên và ảnh đại diện để bảo vệ thông tin nhạy cảm), tạo hội thoại 1-1 hoặc nhóm chat (nếu có quyền tạo nhóm), gửi tin nhắn kèm tệp đính kèm, trả lời tin nhắn, nhắc tên `@`, thả biểu cảm (reaction), sửa/xóa tin nhắn, đánh dấu đã đọc, ẩn/hiện hội thoại, quản lý thành viên và chuyển quyền trưởng nhóm.
- **Quy tắc nghiệp vụ:**
  - Tin nhắn gửi và nhận theo thời gian thực qua SignalR; chỉ thành viên đang hoạt động trong hội thoại mới xem/gửi/sửa/xóa được tin nhắn.
  - **Giới hạn nội dung:** Tối đa **4.000 ký tự** mỗi tin nhắn (tin dạng văn bản bắt buộc có nội dung; tin kèm ảnh/tệp có thể không có chữ).
  - **Giới hạn sửa & xóa tin nhắn:** Chỉ người gửi mới sửa được tin nhắn dạng văn bản chưa bị xóa (hiện **không giới hạn thời gian sửa**). Xóa tin nhắn là **xóa mềm** (giữ nội dung trong cơ sở dữ liệu để kiểm toán, giao diện ẩn nội dung thành trạng thái đã thu hồi); người gửi tự xóa được tin của mình, trưởng nhóm/quản trị nhóm xóa được tin của thành viên khác (hiện **không giới hạn thời gian xóa**).
  - **Tệp đính kèm trong Chat:** Tối đa **20 MB** mỗi tệp; máy chủ tự kiểm tra theo danh sách đuôi cho phép (ảnh JPG/PNG/GIF/WebP, PDF, TXT, CSV, Word, Excel, PowerPoint, ZIP — chặn SVG/HTML/EXE). Nếu lưu cơ sở dữ liệu thất bại sau khi tải tệp lên kho lưu trữ, hệ thống tự xóa tệp vừa tải để tránh tệp rác.
- **Thông báo & lịch sử:** Nhắc tên `@` trong tin nhắn gửi thông báo nhắc tên (nếu người nhận bật cài đặt nhận thông báo nhắc tên).

### 4.13. Trợ lý AI (AI Chat & AI Hỗ trợ nghiệp vụ)
- **Mục đích:** Hỗ trợ hỏi đáp thông tin dự án/công việc bằng ngôn ngữ tự nhiên và tăng tốc thao tác nghiệp vụ.
- **Ai dùng:** Người dùng đã đăng nhập, phạm vi dữ liệu AI trả lời bị giới hạn đúng theo quyền của người đang hỏi.
- **Các tính năng thực có:**
  1. **Hội thoại AI (AI Chat):** Tạo nhiều cuộc hội thoại riêng tư (chỉ chủ sở hữu hội thoại mới xem/gửi được), lấy tối đa **10 tin nhắn gần nhất** làm ngữ cảnh, phân tích câu hỏi thành kế hoạch truy vấn dữ liệu theo đúng phạm vi quyền, trả lời kèm nguồn tham chiếu. Tin nhắn người dùng chỉ lưu cùng lúc với câu trả lời để tránh trùng tin nếu gặp lỗi phải gửi lại.
  2. **AI Tạo việc nhanh:** Mô tả công việc bằng lời tự nhiên để AI trích xuất tiêu đề, mô tả, ưu tiên, hạn chót, người nhận việc.
  3. **AI Phân rã công việc:** Tự động gợi ý các mục checklist chi tiết cho một công việc (có thể chọn tự động áp dụng).
  4. **AI Tóm tắt thảo luận:** Tóm tắt nhanh các bình luận dài trong một công việc.
  5. **AI Dự báo rủi ro dự án:** Kiểm tra quyền xem dự án, tự chấm điểm rủi ro (0–100, mức Thấp / Trung bình / Cao) từ tiến độ, thời gian còn lại, số việc quá hạn và số việc Chờ duyệt, rồi gọi AI đưa ra chẩn đoán và 3–4 khuyến nghị hành động (chỉ dành cho người có quyền xem thống kê dự án).
  6. **AI Tóm tắt lịch công việc:** Tổng hợp nhanh lịch làm việc từ 100% dữ liệu thật theo đúng phạm vi quyền của kỳ đang mở trên trang Lịch (giao diện lưu bộ nhớ đệm tạm theo kỳ để tránh gọi lại liên tục, kèm nút làm mới).
- **Quy tắc nghiệp vụ & kiểm soát chi phí:**
  - Áp dụng giới hạn tần suất gọi AI theo từng người dùng ở máy chủ để chống quá tải.
  - Trong AI Chat, câu hỏi ngoài phạm vi nghiệp vụ bị từ chối ngay sau bước phân loại mà không gọi thêm lượt AI trả lời.
  - Máy chủ chưa có bộ nhớ đệm dùng chung cho AI Chat / Dự báo rủi ro và chưa có hạn mức token hoặc chi phí theo ngày cho từng người dùng.
- **Trường hợp bị chặn:** Gửi quá nhiều yêu cầu AI liên tiếp bị giới hạn tạm thời; người ngoài cuộc hội thoại AI bị chặn; không có quyền xem thống kê dự án sẽ không dùng được Dự báo rủi ro; dự án quá hạn hoặc chỉ đọc sẽ khóa nút AI Tạo việc nhanh trên giao diện Kanban.

### 4.14. Báo cáo & Thống kê (Reports)
- **Mục đích:** Tổng hợp số liệu phục vụ đánh giá tiến độ và hiệu suất làm việc theo khoảng thời gian, phòng ban, dự án hoặc nhân viên.
- **Ai dùng:** Quản trị viên và các vai trò được cấp quyền Xem báo cáo / Xuất báo cáo.
- **Các bước thao tác:** Chọn bộ lọc (từ ngày – đến ngày, phòng ban, dự án, nhân viên) để xem 6 nhóm báo cáo: Tổng quan, Tiến độ dự án (kèm mức sức khỏe: Đúng tiến độ / Có rủi ro / Chậm tiến độ / Đã hủy), Hiệu suất nhân viên, Công việc theo thời gian, Hiệu suất phòng ban, Báo cáo tùy chỉnh theo nhóm; bấm Xuất tệp (Excel/CSV) nếu có quyền.
- **Quy tắc nghiệp vụ:** Người không phải Quản trị viên chỉ thấy số liệu trong phạm vi các dự án và phòng ban mình được phép xem. Tiến độ dự án trong báo cáo cũng chặn trần 99% nếu vẫn còn công việc chưa Hoàn thành.
- **Trường hợp bị chặn:** Nhân viên thường không có quyền Xem báo cáo bị chặn truy cập.

### 4.15. Nhật ký hoạt động & Nhật ký kiểm toán
- **Mục đích:**
  - **Nhật ký hoạt động (Activity Logs):** Theo dõi diễn biến công việc hàng ngày (tạo việc, kéo cột, duyệt/từ chối, bình luận, tick checklist, đổi trạng thái dự án...) kèm số hoạt động mới chưa xem.
  - **Nhật ký kiểm toán (Audit Logs):** Lưu vết thay đổi dữ liệu quan trọng ở mức hệ thống (giá trị cũ → giá trị mới, người thực hiện, thời điểm) phục vụ kiểm tra và truy vết.
- **Ai dùng:** Nhật ký hoạt động dành cho mọi người dùng theo phạm vi quyền; Nhật ký kiểm toán chỉ dành cho người có quyền xem kiểm toán (Quản trị viên).
- **Quy tắc nghiệp vụ:** Nhật ký hoạt động lọc chặt theo phạm vi quyền (không lộ dự án ngoài quyền ở danh sách, bộ lọc, thống kê lẫn số đếm chưa xem; số đếm chưa xem tự loại trừ thao tác do chính mình làm).

### 4.16. Thùng rác (Recycle Bin)
- **Mục đích:** Chứa tạm các dự án và công việc đã xóa mềm để có thể khôi phục khi xóa nhầm hoặc xóa vĩnh viễn khi chắc chắn không dùng nữa.
- **Ai dùng:** Quản trị viên và người được cấp quyền Khôi phục / Xóa dự án hoặc Xóa công việc.
- **Các bước thao tác:** Xem danh sách mục đã xóa mềm (có phân trang), chọn **Khôi phục** hoặc **Xóa vĩnh viễn**.
- **Quy tắc nghiệp vụ:** Khi khôi phục một công việc về lại cột cũ trên Kanban, hệ thống vẫn kiểm tra giới hạn WIP của cột đó bằng khóa giao dịch; nếu cột đã đầy thì từ chối khôi phục và báo vượt WIP.
- **Trường hợp bị chặn:** Không đủ quyền truy cập thùng rác; khôi phục công việc vào cột đã đạt giới hạn WIP.

---

## 5. Luồng trạng thái của Công việc và Dự án

### 5.1. Luồng trạng thái Dự án

```mermaid
flowchart LR
    P["Đang lên kế hoạch"] -->|Bắt đầu| A["Đang hoạt động"]
    P -->|Hủy có lý do| X["Đã hủy"]
    A -->|Tạm dừng có lý do| H["Tạm dừng"]
    H -->|Kích hoạt lại| A
    H -->|Hủy có lý do| X
    A -->|Hoàn thành| C["Hoàn thành"]
    A -->|Hủy có lý do| X
    C -->|Mở lại| A
    X -->|Khởi động lại - Chỉ Admin| A
```

| Từ → Đến | Ai được làm | Điều kiện bắt buộc | Hệ thống tự làm gì |
|---|---|---|---|
| Đang lên kế hoạch → Đang hoạt động | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Dự án chưa bị xóa | Ghi lịch sử trạng thái, nhật ký kiểm toán, nhật ký hoạt động; gửi thông báo cho thành viên & đồng bộ thời gian thực |
| Đang lên kế hoạch / Tạm dừng / Đang hoạt động → Đã hủy | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Bắt buộc nhập lý do hủy | Khóa toàn bộ thao tác ghi trên dự án và công việc; lưu lý do hủy, ghi nhật ký & gửi thông báo |
| Đang hoạt động → Tạm dừng | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Bắt buộc nhập lý do tạm dừng | Khóa tạo/sửa/nhập/kéo thả công việc (vẫn cho quản lý sửa dự án & thành viên); lưu lý do, ghi nhật ký & gửi thông báo |
| Tạm dừng → Đang hoạt động | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Không | Mở khóa lại thao tác công việc; ghi nhật ký & gửi thông báo |
| Đang hoạt động → Hoàn thành (thường) | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Còn **0 công việc chưa Hoàn thành** *(đếm cả công việc cha lẫn công việc con)* | Khóa toàn bộ dự án sang chế độ Chỉ đọc; ghi nhật ký & gửi thông báo *(không tự động đóng khi đạt 100%, chỉ hiện dải gợi ý có hộp xác nhận)* |
| Đang hoạt động → Hoàn thành (ép đóng sớm) | **Chỉ Admin hoặc Trưởng phòng chủ quản** | Còn công việc chưa xong + **lý do tối thiểu 5 ký tự** | Chuyển dự án sang Hoàn thành (Chỉ đọc); lưu lý do và số công việc tồn đọng vào hồ sơ dự án, Nhật ký kiểm toán và Nhật ký hoạt động |
| Hoàn thành → Đang hoạt động (Mở lại) | PM, Trưởng phòng, Admin *(Phó phòng chỉ được nếu là PM dự án)* | Không | Mở khóa lại dự án về Đang hoạt động; ghi nhật ký & gửi thông báo |
| Đã hủy → Đang hoạt động (Khởi động lại) | **Chỉ Admin hệ thống** | Không | Mở khóa lại dự án; ghi nhật ký & gửi thông báo |

---

### 5.2. Luồng trạng thái Công việc (Task)

```mermaid
flowchart LR
    T["Cần làm"] <--> I["Đang thực hiện"]
    I <--> R["Chờ duyệt"]
    T <--> R
    R -->|Phê duyệt - PM hoặc Admin| D["Hoàn thành"]
    R -->|Từ chối có lý do - PM hoặc Admin| I
    D -->|Mở lại - PM hoặc Admin| I
```

| Từ → Đến | Ai được làm | Điều kiện bắt buộc | Hệ thống tự làm gì |
|---|---|---|---|
| Cần làm ↔ Đang thực hiện ↔ Chờ duyệt *(mọi chiều giữa 3 cột)* | Người nhận việc, Người tạo (khi chưa giao ai), PM, Admin | Dự án không ở chế độ Chỉ đọc; cột đích chưa vượt giới hạn WIP; nếu bật cấu hình chặt thì công việc tiền nhiệm phải xong trước khi vào Đang thực hiện / Chờ duyệt | Khóa giao dịch 2 cột liên quan; cập nhật vị trí và trạng thái; tính lại tiến độ công việc; ghi Nhật ký hoạt động & đồng bộ Kanban thời gian thực. Vào Chờ duyệt: gửi thông báo cho PM (chống spam theo vòng duyệt + khung 10 phút). Người khác rút khỏi Chờ duyệt: báo cho người nhận việc |
| Chờ duyệt → Hoàn thành (Phê duyệt) | **Chỉ PM hoặc Admin** | Công việc vẫn đang ở Chờ duyệt; cột Hoàn thành chưa đầy WIP; mọi công việc con và công việc tiền nhiệm đã Hoàn thành; phiên bản dữ liệu khớp | Chuyển sang Hoàn thành, đặt tiến độ = 100%, lưu ngày hoàn thành, tính lại tiến độ công việc cha; ghi Nhật ký kiểm toán & hoạt động (ghi rõ "Tự duyệt" nếu PM/Admin tự duyệt việc mình nhận); gửi thông báo Phê duyệt cho người nhận việc *(không tự đóng dự án)* |
| Chờ duyệt → Đang thực hiện (Từ chối chính thức) | **Chỉ PM hoặc Admin** | Công việc vẫn ở Chờ duyệt; lý do chỉnh sửa **tối thiểu 5 ký tự**; cột Đang thực hiện chưa đầy WIP | Trả về Đang thực hiện, tính lại tiến độ; ghi lý do vào Nhật ký kiểm toán & hoạt động; gửi thông báo Từ chối kèm lý do cho người nhận việc; tăng vòng kiểm duyệt để lần gửi duyệt lại tiếp theo chắc chắn báo cho PM |
| Hoàn thành → Đang thực hiện (Mở lại) | **Chỉ PM hoặc Admin** | **Chỉ được mở lại về duy nhất cột Đang thực hiện** (bị chặn nếu kéo sang Cần làm hoặc Chờ duyệt); cột Đang thực hiện chưa đầy WIP | Xóa ngày hoàn thành, tính lại tiến độ theo checklist/công việc con (tối đa 95%) và cập nhật lên công việc cha; ghi nhật ký; gửi thông báo Mở lại cho người nhận việc |
| Cần làm / Đang thực hiện → Hoàn thành *(nhảy cóc)* | **Không ai được phép** (kể cả Admin) | Bị chặn cứng | Từ chối thao tác và yêu cầu đi qua bước Chờ duyệt |

---

## 6. Cách tính tiến độ công việc và dự án

### 6.1. Quy tắc tính
1. **Công việc đơn lẻ (không có công việc con):**
   - Đã ở trạng thái **Hoàn thành**: tiến độ luôn bằng **100%** (dù có hay không có checklist).
   - **Chưa Hoàn thành** và **không có mục checklist nào**: tiến độ bằng **0%**.
   - **Chưa Hoàn thành** và **có mục checklist**: tiến độ = `(Số mục đã tick / Tổng số mục đang hoạt động) × 100%`, làm tròn số nguyên, và **chặn trần tối đa 95%**.
2. **Công việc cha (có ít nhất 1 công việc con đang hoạt động):**
   - Đã ở trạng thái **Hoàn thành**: tiến độ bằng **100%**.
   - **Chưa Hoàn thành**: lấy trung bình cộng tiến độ các công việc con (không tính checklist riêng của công việc cha), làm tròn số nguyên, và **chặn trần tối đa 95%**.
3. **Tiến độ Dự án:**
   - Tính trên tất cả các **công việc lá** (công việc không có công việc con, chưa xóa, chưa lưu trữ) để không đếm trùng cha và con.
   - Ở trang chi tiết tiến độ dự án: lấy trung bình cộng đồng đều tiến độ các công việc lá. Ở danh sách dự án: nếu dự án có gán điểm khối lượng (Story Point > 0) cho công việc lá thì tính trung bình có trọng số theo điểm khối lượng; nếu không có điểm khối lượng thì tính trung bình đồng đều.
   - **Quy tắc chặn trần dự án (thống nhất trên Danh sách dự án, Chi tiết dự án, Kanban và Báo cáo):** Nếu dự án vẫn còn **bất kỳ công việc nào chưa Hoàn thành (kể cả công việc cha lẫn công việc con)**, tiến độ dự án hiển thị tối đa **99%** và **không hiện banner gợi ý hoàn thành dự án**. Chỉ khi **tất cả** công việc trong dự án đều đã Hoàn thành (và dự án có ít nhất 1 công việc), tiến độ dự án mới đạt tròn **100%** và hiển thị banner gợi ý đóng dự án.

### 6.2. Ví dụ minh họa bằng số
- **Ví dụ 1 — Công việc có checklist nhưng chưa được duyệt Hoàn thành:**
  - Công việc A đang ở cột *Chờ duyệt*, có 4 mục checklist và nhân viên đã tick xong cả 4/4 mục.
  - Tính thô: `4 / 4 × 100% = 100%` → áp dụng trần công việc chưa Hoàn thành → **Tiến độ công việc A = 95%**.
  - Sau khi PM bấm Phê duyệt sang cột *Hoàn thành* → **Tiến độ công việc A = 100%**.
- **Ví dụ 2 — Công việc cha có 2 công việc con:**
  - Công việc cha P đang ở *Đang thực hiện*; có Con 1 đã *Hoàn thành* (100%) và Con 2 đã *Hoàn thành* (100%).
  - Tính thô: `(100 + 100) / 2 = 100%` → áp dụng trần công việc cha chưa Hoàn thành → **Tiến độ công việc cha P = 95%**.
  - Nếu Con 2 bị mở lại về *Đang thực hiện* và chỉ tick 1/2 mục checklist (50%) → tiến độ Con 2 = 50% → **Tiến độ cha P = (100 + 50) / 2 = 75%**.
- **Ví dụ 3 — Dự án có 20 công việc đã xong và 1 công việc chưa xong:**
  - 20 công việc đã *Hoàn thành* (100%), 1 công việc đang *Đang thực hiện* đã tick hết checklist (95%).
  - Trung bình thô: `(20 × 100 + 95) / 21 = 99,76%`, làm tròn lên thành `100%`.
  - Vì vẫn còn 1 công việc chưa Hoàn thành → áp dụng trần dự án → **Tiến độ dự án = 99%**.
  - Khi công việc thứ 21 được PM duyệt sang *Hoàn thành* → **Tiến độ dự án = 100%** và banner gợi ý hoàn thành dự án xuất hiện.

---

## 7. Hệ thống Thông báo

### 7.1. Các kênh gửi thông báo
1. **Trong ứng dụng (In-App + Thời gian thực SignalR):** Lưu vào danh sách thông báo và bật ngay lên chuông thông báo của người đang mở trình duyệt.
2. **Email ngoại tuyến:** Với các sự kiện quan trọng, nếu người nhận đang không trực tuyến, có bật công tắc nhận email và địa chỉ email hợp lệ (không phải đuôi email thử nghiệm nội bộ), hệ thống tự động gửi email nhắc.
3. **Thông báo đẩy trình duyệt (Web Push):** Hiện đang **tắt mặc định** trên toàn hệ thống.

### 7.2. Bảng sự kiện thông báo

| Sự kiện | Gửi cho ai | Kênh gửi | Khi nào KHÔNG gửi |
|---|---|---|---|
| Tạo công việc mới | Quản lý dự án | Trong ứng dụng | Người tạo chính là PM, hoặc PM đã được giao việc trực tiếp trong cùng lần tạo (đã nhận thông báo giao việc) |
| Giao công việc mới | Người được giao | Trong ứng dụng + Email khi ngoại tuyến | Người tự giao cho chính mình |
| Gỡ phân công công việc | Người bị gỡ (hoặc PM & người tạo nếu gỡ do loại thành viên khỏi dự án) | Trong ứng dụng | Người tự thao tác trên chính mình |
| Cập nhật công việc (đổi hạn chót, ưu tiên, nội dung...) | Người liên quan đến công việc (người nhận, người tạo, người theo dõi đang còn trong dự án) | Trong ứng dụng | Không gửi cho chính người vừa sửa; không gửi cho thành viên đã bị gỡ khỏi dự án |
| Gửi công việc sang Chờ duyệt | Quản lý dự án | Trong ứng dụng + Email khi ngoại tuyến | Chính PM tự gửi duyệt; hoặc nhân viên tự kéo ra kéo vào Chờ duyệt liên tục trong cùng khung 10 phút khi chưa có quyết định Từ chối / Phê duyệt hoặc thao tác rút khỏi Chờ duyệt từ người khác (như PM tự kéo thẻ ra) |
| Kéo công việc ra khỏi Chờ duyệt (rút duyệt) | Các người nhận việc đang hoạt động | Trong ứng dụng | Chính người nhận việc tự kéo công việc của mình ra; hoặc khi thực hiện qua nút Từ chối chính thức (vì đã có thông báo Từ chối riêng) |
| Phê duyệt công việc Hoàn thành | Người nhận việc đang hoạt động | Trong ứng dụng + Email khi ngoại tuyến | Người duyệt chính là người nhận việc (tự duyệt) |
| Từ chối kiểm duyệt (kèm lý do) | Người nhận việc đang hoạt động | Trong ứng dụng + Email khi ngoại tuyến | Người từ chối tự thao tác trên mình |
| Mở lại công việc đã Hoàn thành | Người nhận việc đang hoạt động | Trong ứng dụng + Email khi ngoại tuyến | Người mở lại tự thao tác trên mình |
| Nhập công việc hàng loạt (Excel/CSV) | Quản lý dự án (1 thông báo tổng hợp) | Trong ứng dụng | Chính PM là người nhập tệp, hoặc không có dòng nào nhập thành công |
| Hoàn thành / Mở lại cả nhóm Checklist | Người liên quan đến công việc | Trong ứng dụng | Không gửi cho từng dấu tick lẻ khi nhóm checklist chưa đạt 100% |
| Đính kèm tệp mới | Người liên quan đến công việc | Trong ứng dụng | Không gửi cho chính người tải tệp |
| Bình luận & Nhắc tên `@` trong công việc / Chat | Người được nhắc tên / người liên quan | Trong ứng dụng + Email khi ngoại tuyến (với nhắc tên `@`) | Người nhận tắt công tắc "Thông báo khi được nhắc tên" (với nhóm nhắc tên) hoặc tự nhắc chính mình |
| Nhắc tiến độ / Nhắc hạn sắp tới hoặc quá hạn | Người nhận việc / thành viên phạm vi được chọn | Trong ứng dụng + Email khi ngoại tuyến | Người nhận tắt công tắc "Nhắc hạn công việc" |
| Đổi trạng thái / Cập nhật dự án | Thành viên dự án | Trong ứng dụng | Người nhận tắt công tắc "Thông báo dự án" |
| Thêm / Gỡ thành viên dự án | Thành viên được thêm / bị gỡ | Trong ứng dụng (+ Email khi được thêm) | Người tự thao tác trên chính mình |
| Đề xuất kích hoạt dự án (khi ở trạng thái Đang lên kế hoạch) | Quản lý dự án | Trong ứng dụng | Chỉ cho gửi 1 lần cho mỗi dự án để chống làm phiền |
| Chuyển qua lại Cần làm ↔ Đang thực hiện | Không gửi thông báo | Chỉ ghi Nhật ký hoạt động & cập nhật Kanban thời gian thực | Luôn không gửi thông báo để tránh nhiễu |

---

## 8. Điểm cần lưu ý & Rủi ro hiện tại (xếp theo mức độ)

### Mức CAO (ưu tiên xử lý trước — liên quan phân quyền, kiểm soát nội bộ và độ tin cậy dữ liệu)

1. **Lệch cách nhận diện Phó phòng khi tạo dự án giữa Giao diện và Máy chủ:**
   - Giao diện trang Dự án xác định Phó phòng để hiển thị nút Tạo dự án bằng cách dò **tên/mã chức vụ** có chứa chữ *"phó phòng"* hoặc *"deputy"*, trong khi máy chủ **không suy quyền từ tên chức vụ** mà kiểm tra **vai trò phòng ban thực tế**.
   - **Hệ quả:** Phó phòng mang chức vụ khác bị ẩn nút Tạo dự án trên giao diện dù máy chủ cho phép; ngược lại nhân viên thường mang tên chức vụ chứa chữ *"phó phòng"* lại thấy nút Tạo dự án nhưng bấm lưu bị máy chủ từ chối.
2. **Quản lý dự án (PM) / Quản trị viên tự duyệt được công việc do chính mình thực hiện:**
   - Nếu PM hoặc Quản trị viên đồng thời là người nhận việc, họ vẫn tự bấm Phê duyệt từ Chờ duyệt sang Hoàn thành được (hệ thống chỉ ghi chú *"Tự duyệt hoàn thành công việc"* trong Nhật ký hoạt động). Cần cân nhắc nếu doanh nghiệp yêu cầu tách bạch người làm và người duyệt.
3. **Dữ liệu tiến độ cũ trong cơ sở dữ liệu thật chưa được chạy chuẩn hóa:**
   - Quy tắc chặn trần 95% cho công việc chưa Hoàn thành chỉ chạy khi có thao tác tính lại tiến độ mới. Các công việc cũ đang lưu sẵn `100%` khi chưa Hoàn thành cần chạy tệp lệnh SQL chuẩn hóa một lần trên PostgreSQL thật (đã chuẩn bị sẵn, chưa chạy lên cơ sở dữ liệu máy bạn).
4. **5 bài kiểm thử tích hợp PostgreSQL thật & kịch bản đua tranh Rút/Duyệt đồng thời chưa được chạy trên DB test riêng:**
   - 231 bài kiểm thử đơn vị (bộ nhớ giả lập) đều đạt, nhưng nhóm kiểm thử trên PostgreSQL thật (khóa dòng, ràng buộc trùng khóa thông báo, phân quyền truy vấn thực tế và đua tranh Rút/Duyệt) chưa chạy trong phiên này do chưa trỏ biến môi trường tới cơ sở dữ liệu test riêng.

### Mức TRUNG BÌNH (ảnh hưởng trải nghiệm, tính nhất quán số liệu và chi phí vận hành)

5. **Phó phòng đang làm PM vẫn thấy nút Xóa dự án trên giao diện dù máy chủ chặn:**
   - Danh sách hành động khả dụng do máy chủ trả về cho giao diện hiện chỉ kiểm tra quyền PM mà chưa loại trừ trường hợp Phó phòng, nên Phó phòng làm PM của dự án Đang lên kế hoạch / Đã hủy vẫn thấy nút Xóa, bấm vào mới nhận thông báo lỗi từ chối từ máy chủ.
6. **Công thức tiến độ dự án lệch nhẹ giữa trang Danh sách dự án và trang Chi tiết tiến độ dự án:**
   - Trang Chi tiết tiến độ dự án luôn tính trung bình đồng đều tiến độ tất cả công việc lá. Trang Danh sách dự án ưu tiên tính trung bình có trọng số theo điểm khối lượng (Story Point) nếu có công việc gắn Story Point > 0. Khi các công việc có điểm khối lượng khác nhau, con số % ở hai màn hình có thể lệch nhau nhẹ (cả hai đều đã chặn trần 99% khi còn bất kỳ việc nào chưa xong).
7. **Chat nội bộ không giới hạn thời gian sửa hoặc xóa tin nhắn:**
   - Người gửi có thể sửa lại nội dung tin nhắn đã gửi từ rất lâu (ghi đè trực tiếp nội dung cũ, chỉ lưu mốc thời gian đã sửa); thao tác xóa thì an toàn hơn vì dùng xóa mềm và giữ nội dung trong cơ sở dữ liệu để kiểm toán.
8. **Chưa có hạn mức chi phí/token AI theo ngày và chưa có bộ nhớ đệm phía máy chủ cho AI Chat / Dự báo rủi ro:**
   - Hiện chủ yếu kiểm soát bằng giới hạn tần suất gọi theo người dùng và cắt nhánh câu hỏi ngoài phạm vi; chưa có hạn mức tiêu thụ theo ngày hoặc bộ nhớ đệm dùng chung phía máy chủ cho AI Chat và Dự báo rủi ro.

### Mức THẤP (nợ kỹ thuật & bảo trì mã nguồn)

9. **Tầng kiểm tra quyền tổng quát mở sẵn quyền xóa công việc cho Phó phòng:**
   - Lớp kiểm tra quyền ở cổng API cho phép Phó phòng đi qua với thao tác xóa công việc, phụ thuộc lớp xử lý chi tiết bên trong mới chặn lại nếu Phó phòng không phải PM của dự án đó.
10. **Tính năng Web Push đã tắt mặc định nhưng mã nguồn, bảng dữ liệu và 6 bài kiểm thử bị bỏ qua vẫn còn tồn tại.**
11. **Lệnh kiểm tra chuẩn mã giao diện (ESLint) chưa chạy được** do thiếu tệp cấu hình ESLint v9 (biên dịch TypeScript và đóng gói bản phát hành vẫn chạy thành công).
12. **Một số tệp giao diện lớn vẫn còn lưu hàng trăm dòng mã cũ bị chú thích** ở đầu tệp, dễ gây nhầm lẫn khi bảo trì.

---

## Phụ lục: Đối chiếu từng module với mã nguồn chính

| # | Module | Mã nguồn Backend (`d:\EnterpriseTaskManagement`) | Mã nguồn Frontend (`d:\FeManagement`) |
|---|---|---|---|
| 1 | Xác thực, Tài khoản & Phiên | `API/Controllers/Authentication/AuthController.cs`, `SessionManagementController.cs`, `API/Controllers/User/ProfileController.cs` | `src/views/pages/login/Login.tsx`, `Register.tsx`, `ForgotPassword.tsx`, `ResetPassword.tsx`, `ChangePassword.tsx`, `SessionManagement/SessionManagementPage.tsx` |
| 2 | Phân quyền & Quản trị hệ thống | `API/Controllers/Role/RoleController.cs`, `Permission/PermissionController.cs`, `Position/PositionController.cs`, `User/UserPermissionsController.cs` | `src/routes.ts`, `src/views/RolePage/RolePage.tsx`, `PermissionPage/PermissionPage.tsx`, `PositionPage/PositonRoleUser.tsx`, `UserDetailPage/UserPage.tsx` |
| 3 | Phòng ban & Nhân sự | `API/Controllers/Deparment/DepartmentController.cs`, `Employee/EmployeeController.cs` | `src/views/departments/Departments.tsx`, `DepartmentMembersModal.tsx`, `src/views/employees/Employees.tsx` |
| 4 | Tổng quan (Dashboard) | `API/Controllers/DashboardController/DashboardController.cs`, `Infrastructure/Repositories/DashboardRepository.cs` | `src/views/dashboard/Dashboard.tsx` |
| 5 | Quản lý Dự án | `API/Controllers/Project/ProjectController.cs`, `Domain/Entities/ProjectManagement/Project.cs`, `ProjectPolicy.cs`, `Domain/Services/ProjectGuard.cs`, `Application/Handle/Project/Command/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs`, `Infrastructure/Repositories/ProjectRepository.cs` | `src/services/projectService.ts`, `src/views/projects/Projects.tsx`, `components/ProjectStatusModal.tsx`, `hooks/useProjectActions.ts`, `hooks/useProjectPermissions.ts`, `src/views/ProjectDetail/ProjectDetail.tsx` và các tab trong `ProjectDetail/tabs/` |
| 6 | Bảng Kanban | `API/Controllers/BoardController/BoardController.cs`, `KanbanController/KanbanController.cs`, `Application/Common/Services/TaskColumnTransitionService.cs`, `Infrastructure/Security/ColumnConcurrencyGuard.cs` | `src/views/kanban/KanbanBoard.tsx`, `hooks/useKanban.ts`, `components/KanbanHeader.tsx`, `components/KanbanColumnView.tsx` |
| 7 | Quản lý Công việc (Task) | `API/Controllers/TaskController/TaskController.cs`, `CommentController.cs`, `LabelController.cs`, `TaskWatchersController.cs`, `Application/Common/Services/TaskScheduleValidator.cs`, `Handle/Tasks/Command/MoveTask/MoveTaskCommandHandler.cs`, `ReviewApproval/ApproveTaskReviewCommandHandler.cs`, `RejectTaskReviewCommandHandler.cs`, `Infrastructure/Configuration/TaskItemConfiguration.cs`, `Repositories/TaskItemRepository.cs` | `src/services/taskService.ts`, `src/views/tasks/Tasks.tsx`, `TaskDetailPage.tsx`, `src/views/TaskDetail/components/TaskDetailModal.tsx`, `TaskDetailRightSidebar.tsx`, `TaskMoveSection.tsx`, `hooks/useTaskDetail.ts`, `src/views/kanban/components/create-task/CreateTaskMetaFields.tsx` |
| 8 | Checklist & Mục kiểm tra | `API/Controllers/TaskController/CheckListController.cs`, `CheckListItemController.cs`, `Infrastructure/Repositories/ChecklistRepository.cs`, `docs/recalculate_non_done_task_progress.sql` | Nằm trong luồng chi tiết công việc `src/views/TaskDetail/` |
| 9 | Tệp đính kèm & Tài liệu | `API/Controllers/TaskController/TaskAttachmentController.cs` | `src/views/files/Files.tsx`, `src/views/ProjectDetail/tabs/ProjectFiles.tsx` |
| 10 | Lịch công việc | `API/Controllers/CalendarController.cs`, `Infrastructure/Repositories/CalendarRepository.cs` | `src/views/calendar/CalendarPage.tsx`, `hooks/useCalendarController.ts`, `components/CalendarToolbar.tsx`, `CalendarLegend.tsx`, `CalendarSidePanel.tsx`, `TaskPeekModal.tsx`, `QuickCreateCalendarTaskModal.tsx` |
| 11 | Thông báo & Nhắc việc | `API/Controllers/NotificationChatController/NotificationsController.cs`, `PushController.cs`, `Domain/Services/NotificationSettingPolicy.cs`, `Application/HandlerEvents/Tasks/TaskAssignmentNotificationHandler.cs`, `TaskChangeNotificationHandler.cs`, `TaskMovedEventHandler.cs` | `src/views/NotificationPage/NotificationPage.tsx`, `src/views/settings/Settings.tsx` |
| 12 | Nhắn tin nội bộ (Chat) | `API/Controllers/Communication/ConversationController.cs`, `MessageController.cs`, `EmployeeSearchController.cs` | `src/views/messages/Messages.tsx`, `src/services/chatService.ts` |
| 13 | Trợ lý AI | `API/Controllers/AIChatController/AIChatController.cs`, `AIAssistantController.cs` | `src/api/Aichat.config.ts`, `src/views/kanban/components/AIQuickCreateTaskModal.tsx`, `ProjectRiskForecastModal.tsx`, `src/views/calendar/components/CalendarAiSummaryModal.tsx` |
| 14 | Báo cáo & Thống kê | `API/Controllers/ReportController/ReportsController.cs`, `Infrastructure/Repositories/ReportRepository.cs` | `src/views/reports/Reports.tsx` |
| 15 | Nhật ký hoạt động & Kiểm toán | `API/Controllers/ActivityLogsController.cs`, `TaskController/TaskActivityController.cs`, `AuditLogController/AuditLogController.cs`, `Infrastructure/Repositories/ActivityLogRepository.cs` | `src/views/activities/ActivityLogsPage.tsx`, `src/views/audit/AuditLogsPage.tsx` |
| 16 | Thùng rác | `API/Controllers/RecycleBinController.cs` | `src/views/recycleBin/RecycleBinPage.tsx` |
