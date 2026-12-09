# Prompt: Rà soát toàn bộ hệ thống từ góc nhìn người dùng không chuyên kỹ thuật

> Cách dùng: copy toàn bộ phần trong khung "PROMPT" bên dưới, dán cho AI coding agent (Claude Code, Cursor...) đang mở sẵn cả 2 repo. Agent sẽ **chỉ đọc code, không sửa code**, và ghi kết quả vào một file duy nhất `docs/UX_AUDIT.md`.
>
> Khuyến nghị: chạy theo từng giai đoạn (Giai đoạn 1 → 2 → 3) để file kết quả không bị cắt giữa chừng.

---

## PROMPT

### Vai trò
Bạn là một chuyên gia thiết kế sản phẩm (Product/UX) kiêm business analyst, đồng thời đọc hiểu được code. Bạn đang rà soát một hệ thống **quản lý dự án & công việc cho doanh nghiệp**.

### Bối cảnh
- Frontend (React): `d:/FeManagement`
- Backend (.NET): `d:/EnterpriseTaskManagement`
- Vấn đề: hệ thống hiện được xây theo tư duy của lập trình viên. Người dùng thật (nhân viên, trưởng phòng, giám đốc, HR, kế toán...) **không biết gì về kỹ thuật** nên khó hiểu hệ thống đang làm gì, mình cần làm gì tiếp theo, và vì sao mình bị chặn.
- Mục tiêu: lập một bản đánh giá đầy đủ để sau đó nhóm phân tích và cải thiện **từng module**.

### Quy tắc bắt buộc
1. **Chỉ đọc, không sửa bất kỳ file code nào.** Chỉ được tạo/ghi file `docs/UX_AUDIT.md`.
2. **Mọi nhận định phải có bằng chứng**: ghi đường dẫn file và số dòng (ví dụ `src/views/Projects/Projects.tsx:145`). Điều gì không xác minh được từ code thì ghi **"Chưa xác minh"**, không đoán.
3. **Đặt mình vào vị trí người dùng không biết kỹ thuật**: mỗi lần thấy một từ, nút, thông báo, mã lỗi, trạng thái, hãy hỏi *"Một nhân viên văn phòng 40 tuổi, chưa từng dùng phần mềm quản lý dự án, có hiểu không?"*
4. **Viết bằng tiếng Việt đơn giản**, tránh thuật ngữ kỹ thuật trong phần mô tả cho người dùng. Thuật ngữ kỹ thuật chỉ xuất hiện trong mục "Bằng chứng".
5. Không khen chung chung. Mỗi mục phải nêu cụ thể cái gì tốt/chưa tốt và vì sao.

### Giai đoạn 1: Kiểm kê hệ thống
Quét cả 2 repo và lập danh sách đầy đủ:
- Tất cả **module/màn hình** người dùng nhìn thấy (từ router, menu, sidebar, trang, drawer, modal).
- Tất cả **vai trò** (role hệ thống, role trong phòng ban, role trong dự án) và quyền của từng vai trò.
- Tất cả **trạng thái/enum** hiển thị ra giao diện (ví dụ trạng thái dự án, công việc, nhân sự...).
- Tất cả **thông báo, email, cảnh báo, thông báo lỗi** mà người dùng có thể nhận.
- Tất cả **luồng nghiệp vụ chính** (ví dụ tạo dự án → thêm thành viên → kích hoạt → giao việc → báo cáo).
- **Quan hệ giữa các module** (module nào cấp dữ liệu cho module nào).

Ghi vào đầu file `docs/UX_AUDIT.md` mục "Bản đồ hệ thống" gồm: bảng module, bảng vai trò & quyền, bảng trạng thái, sơ đồ luồng nghiệp vụ (dạng văn bản hoặc Mermaid).

### Giai đoạn 2: Đánh giá từng module
Với **mỗi module**, ghi một mục theo đúng mẫu sau (không bỏ trường nào; nếu không áp dụng thì ghi "Không áp dụng"):

```
## Module: <tên module theo cách người dùng gọi>

### 1. Module này để làm gì (nói như với người không biết gì)
- Mục đích trong 1-2 câu:
- Ai dùng, dùng khi nào:
- Nếu không có module này, người dùng gặp khó gì:

### 2. Hiện tại hệ thống làm gì (mô tả thực tế từ code)
- Các màn hình/chức năng chính:
- Luồng thao tác từng bước của người dùng điển hình (đánh số):
- Dữ liệu vào/ra, liên quan module nào khác:
- Bằng chứng (file:dòng):

### 3. Người không biết kỹ thuật dùng sẽ thấy gì
Đi qua luồng ở trên theo từng vai trò (nhân viên / trưởng phòng / quản lý dự án / admin):
- Họ có biết mình đang ở đâu và nên làm gì tiếp không?
- Chỗ nào họ sẽ bối rối, bấm nhầm, bỏ cuộc?
- Có chỗ nào họ cần hỏi dev/IT mới biết cách làm không?

### 4. Chấm điểm (1 = rất tệ, 5 = rất tốt) kèm lý do 1 câu
| Tiêu chí | Điểm | Lý do |
|---|---|---|
| Dễ hiểu mục đích và nhãn chữ (không thuật ngữ) | | |
| Biết bước tiếp theo cần làm | | |
| Thông báo lỗi dễ hiểu, chỉ cách sửa | | |
| Giải thích được vì sao bị chặn/ẩn nút (phân quyền) | | |
| Trạng thái trống / lần đầu dùng có hướng dẫn | | |
| Nhất quán với các module khác (từ ngữ, vị trí nút, màu) | | |
| Ít thao tác, không bắt nhập thừa | | |
| Dùng được trên điện thoại | | |
| Tổng thể | | |

### 5. Danh sách vấn đề
Mỗi vấn đề một dòng bảng:
| Mã | Mức | Vấn đề (nói theo ngôn ngữ người dùng) | Ví dụ cụ thể trên màn hình | Bằng chứng (file:dòng) | Đề xuất hướng sửa (chưa code) |
|---|---|---|---|---|---|
Mã đặt dạng `<TênModule>-01`. Mức: **P0** (người dùng không dùng được / dễ làm sai nghiêm trọng), **P1** (gây khó hiểu thường xuyên), **P2** (nên cải thiện).

### 6. Từ ngữ cần đổi
| Đang hiển thị | Vì sao khó hiểu | Gợi ý đổi thành |
|---|---|---|

### 7. Thứ còn thiếu so với kỳ vọng của người dùng
(Ví dụ: hướng dẫn lần đầu, tìm kiếm, bộ lọc, xác nhận trước khi xóa, hoàn tác, nhắc việc, xem tổng quan...)

### 8. Câu hỏi cần chủ sản phẩm quyết định
(Các điểm nghiệp vụ mơ hồ mà code không trả lời được)
```

Các điểm bắt buộc phải soi trong mọi module:
- **Từ ngữ kỹ thuật lộ ra UI**: tên enum, mã lỗi (`403`, `409`, `Project.InvalidManager`), tên trạng thái tiếng Anh (`Planning`, `OnHold`, `InProgress`), ID, GUID, JSON, thông báo lỗi nguyên văn từ server.
- **Ngôn ngữ không thống nhất**: chỗ Việt chỗ Anh, cùng một khái niệm nhưng mỗi nơi gọi một tên.
- **Nút/chức năng ẩn hoặc xám mà không giải thích vì sao** (đặc biệt do phân quyền).
- **Thông báo lỗi chung chung** ("Có lỗi xảy ra") hoặc không nói cách khắc phục.
- **Hành động nguy hiểm** (xóa, hủy, chuyển trạng thái) thiếu xác nhận, thiếu giải thích hậu quả, hoặc không hoàn tác được.
- **Form**: nhãn mơ hồ, trường bắt buộc không rõ, giá trị mặc định kém, bắt người dùng nhập thứ hệ thống có thể tự suy ra.
- **Trạng thái đặc biệt**: đang tải, danh sách trống, không có quyền, mất mạng, dữ liệu rất nhiều.
- **Thông báo/email**: nội dung có cho biết *chuyện gì xảy ra, liên quan đến tôi thế nào, tôi cần làm gì* không; có gây spam không.
- **Luồng cần "biết trước"**: có bước nào đòi người dùng phải biết trước một quy tắc ẩn (ví dụ phải là Trưởng phòng mới kích hoạt được dự án) mà giao diện không nói ra.
- **Phân quyền**: người dùng có hiểu vai trò của mình và những gì mình được/không được làm không.
- **Tính phụ thuộc giữa module**: làm xong ở module này thì người dùng có được dẫn sang bước kế tiếp ở module khác không.

### Giai đoạn 3: Tổng hợp xuyên suốt
Sau khi xong tất cả module, thêm các mục sau vào cuối file:

1. **Từ điển thuật ngữ thống nhất**: bảng "Từ kỹ thuật / tên cũ → Từ dùng cho người dùng", gồm tất cả trạng thái, vai trò, hành động, thông báo lỗi quan trọng. Mỗi khái niệm chỉ được một tên duy nhất toàn hệ thống.
2. **Vấn đề lặp lại ở nhiều module** (mẫu thiết kế chung cần sửa một lần): ví dụ cách báo lỗi, cách giải thích phân quyền, trạng thái trống, xác nhận hành động nguy hiểm.
3. **Hành trình người dùng theo vai trò**: với mỗi vai trò (Nhân viên mới, Nhân viên, Trưởng phòng, Quản lý dự án, Admin), mô tả từ lúc đăng nhập lần đầu đến khi hoàn thành 3-5 việc quan trọng nhất, chỉ ra chỗ gãy.
4. **Bảng xếp hạng module** theo mức độ cần cải thiện (điểm tổng thể thấp + số vấn đề P0/P1), kèm **thứ tự đề xuất phân tích/sửa**.
5. **Quick wins**: tối đa 15 việc sửa nhanh (chủ yếu đổi chữ, thông báo, nhãn) mang lại cải thiện lớn.
6. **Danh sách câu hỏi cần chủ sản phẩm quyết định** (gộp từ mọi module, nhóm theo chủ đề).
7. **Những gì đang làm tốt** (giữ lại, không nên phá khi cải thiện).

### Cách làm việc
- Làm lần lượt: Giai đoạn 1 → ghi file; sau đó **mỗi lần một module**, ghi nối tiếp vào file ngay khi xong module đó (không đợi đến cuối); cuối cùng Giai đoạn 3.
- Cuối mỗi giai đoạn, dừng lại và báo ngắn: đã xong gì, còn module nào, có chỗ nào không chắc chắn.
- Nếu một module quá lớn, chia nhỏ thành các màn hình con nhưng vẫn giữ đúng mẫu.
- Mở đầu file `docs/UX_AUDIT.md` có mục lục dẫn tới từng module.

### Đầu ra
Duy nhất một file: `docs/UX_AUDIT.md`. Không tạo file khác, không sửa code.