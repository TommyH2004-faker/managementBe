# HƯỚNG DẪN TEST CHỨC NĂNG HỆ THỐNG THEO ROLE (ADMIN / QUẢN LÝ CAO vs EMPLOYEE)

> Tài liệu đối chiếu trực tiếp từ [IMPLEMENTATION_REPORT.md](file:///d:/EnterpriseTaskManagement/IMPLEMENTATION_REPORT.md) và [SYSTEM_FLOW_AFTER_CHANGES.md](file:///d:/EnterpriseTaskManagement/SYSTEM_FLOW_AFTER_CHANGES.md).  
> Mọi chức năng dưới đây đều ghi rõ: **Bước thao tác theo từng Role** → **Trường hợp THÀNH CÔNG như thế nào** → **Trường hợp SAI / BỊ CHẶN ra sao**.

## Mục lục
- [0. Chuẩn bị nhanh trước khi test](#0-chuẩn-bị-nhanh-trước-khi-test)
- [1. Phân quyền Menu & Giao diện (Admin/Role cao vs Employee)](#1-phân-quyền-menu--giao-diện-adminrole-cao-vs-employee)
- [2. Tạo Dự án mới](#2-tạo-dự-án-mới)
- [3. Quản lý Thành viên dự án (Thêm / Gỡ / Bảo vệ PM)](#3-quản-lý-thành-viên-dự-án-thêm--gỡ--bảo-vệ-pm)
- [4. Sửa thông tin, Gia hạn dự án & Đổi PM](#4-sửa-thông-tin-gia-hạn-dự-án--đổi-pm)
- [5. Chuyển trạng thái Dự án (`Planning`, `Active`, `OnHold`, `Completed`, `Cancelled`, `Reopen`)](#5-chuyển-trạng-thái-dự-án-planning-active-onhold-completed-cancelled-reopen)
- [6. Tạo Công việc (Task) & Giới hạn WIP](#6-tạo-công-việc-task--giới-hạn-wip)
- [7. Import Công việc hàng loạt bằng file CSV](#7-import-công-việc-hàng-loạt-bằng-file-csv)
- [8. Sửa chi tiết Công việc (`TaskDetailModal`)](#8-sửa-chi-tiết-công-việc-taskdetailmodal)
- [9. Phụ thuộc Công việc (Dependency) & Công việc con (Subtask)](#9-phụ-thuộc-công-việc-dependency--công-việc-con-subtask)
- [10. Kéo thả Kanban, Cổng Nghiệm thu (`Review → Done`), Chống tự duyệt & Từ chối (`Reject`)](#10-kéo-thả-kanban-cổng-nghiệm-thu-review--done-chống-tự-duyệt--từ-chối-reject)
- [11. Thông báo In-App, Cài đặt thông báo & Nhắc hạn giờ Việt Nam](#11-thông-báo-in-app-cài-đặt-thông-báo--nhắc-hạn-giờ-việt-nam)
- [12. Web Push (Thông báo đẩy trình duyệt) & Đổi tài khoản / Đăng xuất / Đăng nhập lại](#12-web-push-thông-báo-đẩy-trình-duyệt--đổi-tài-khoản--đăng-xuất--đăng-nhập-lại)
- [13. Bảng Checklist nghiệm thu nhanh theo Role](#13-bảng-checklist-nghiệm-thu-nhanh-theo-role)

---

## 0. Chuẩn bị nhanh trước khi test

### 0.1. Tài khoản cần có
Mở sẵn **2 trình duyệt** (ví dụ Chrome cho **Admin/PM**, Edge hoặc cửa sổ Ẩn danh cho **Employee**) để thao tác và nhìn thông báo realtime ngay lập tức:

| Tên gọi trong tài liệu | Role hệ thống / vai trò dự án | Dùng để test |
|---|---|---|
| **`Admin`** | `SUPER_ADMIN` / `ADMIN` / `ADMINS` | Toàn quyền hệ thống, mở lại (`Reopen`) dự án đã đóng, xem menu quản trị. |
| **`PM`** | Role cao (`MANAGER` / `DEPARTMENT_MANAGER` / `TEAM_LEADER`) và được chọn làm **Quản lý dự án** | Quản trị dự án, thành viên, gia hạn, duyệt/từ chối công việc. |
| **`NV1`** | `EMPLOYEE` — **có trong** dự án | Tạo task, làm Assignee, thử tự duyệt, thử sửa trường bị khóa, thử gỡ thành viên. |
| **`NV2`** | `EMPLOYEE` — **có trong** dự án | Nhận việc từ `PM`/`NV1`, test chuyển chủ Web Push trên cùng trình duyệt với `NV1`. |
| **`NV_Ngoai`** | `EMPLOYEE` — **KHÔNG thuộc** dự án | Test bị chặn hoàn toàn mọi thao tác xem/tạo/sửa/kéo/comment trên dự án không thuộc về mình. |

### 0.2. Lưu ý nhỏ trước khi test Web Push (Mục 12)
Nếu muốn test nổ thông báo đẩy hệ điều hành ở Mục 12, chạy 1 lần trong PowerShell tại `D:\EnterpriseTaskManagement`:
```powershell
npx web-push generate-vapid-keys
dotnet user-secrets set "WebPush:PublicKey" "<PUBLIC_KEY>" --project EnterpriseTaskManagement.API
dotnet user-secrets set "WebPush:PrivateKey" "<PRIVATE_KEY>" --project EnterpriseTaskManagement.API
dotnet user-secrets set "WebPush:Subject" "mailto:admin@congty.local" --project EnterpriseTaskManagement.API
```
*(Nếu chưa nạp VAPID, các Mục 1 → 11 vẫn test bình thường 100%, riêng Mục 12 trang Cài đặt sẽ báo chưa cấu hình VAPID.)*

---

## 1. Phân quyền Menu & Giao diện (Admin/Role cao vs Employee)

### Cách test
1. Đăng nhập lần lượt bằng **`Admin`**, **`PM`** (role cao) và **`NV1`** (`EMPLOYEE`).
2. Quan sát thanh menu bên trái (Sidebar), trang **Nhân viên**, trang **Phòng ban**, và trang **Cài đặt** (`/settings`).

### ✅ Khi THÀNH CÔNG (Đúng thiết kế)
- **Với `Admin` / Role cao (`DIRECTOR`, `DEPARTMENT_MANAGER`, `TEAM_LEADER`, `MANAGER`):**
  - Nhìn thấy đầy đủ mục **Nhân viên** (`/employees`) trên Sidebar.
  - Tab **Chức vụ** nằm ngay trong trang **Nhân viên** (không còn nằm cạnh trang Phòng ban).
  - Riêng `SUPER_ADMIN` / `ADMINS` thấy thêm **Quản lý phiên** (`/sessions`), **Vai trò**, **Quyền**, **Quản lý người dùng**, **Nhật ký kiểm toán**.
- **Với `Employee` (`NV1`):**
  - Mục **Nhân viên** bị **ẩn hoàn toàn** khỏi Sidebar.
  - Không thấy **Quản lý phiên** hay các mục quản trị phân quyền.
  - Vào `/settings` → phần Thông báo **không còn công tắc Email giả**, chỉ hiện công tắc **Thông báo đẩy trình duyệt** và các tùy chọn thông báo thật (Nhắc hạn, Dự án, Nhắc đến).

### ❌ Trường hợp SAI / BỊ CHẶN
- Nếu `NV1` tự gõ thẳng URL trang quản trị (vd `/users`, `/roles`, `/audit`) hoặc gọi API quản trị → bị chuyển trang **403** hoặc Backend trả **`403 Forbidden`**.

---

## 2. Tạo Dự án mới

### Cách test
- **Role cao (`Admin` / `PM` có quyền `PROJECT.CREATE`):** Vào **Dự án** (`/projects`) → bấm **Tạo dự án** → nhập Tên, Mã, Phòng ban, chọn **Quản lý dự án = `PM`**, chọn thêm thành viên **`NV1`**, **`NV2`**, chọn `StartDate = hôm nay`, `EndDate = +30 ngày` → bấm **Lưu**.
- **Role `Employee` (`NV1`):** Vào **Dự án** (`/projects`) kiểm tra quyền tạo dự án.

### ✅ Khi THÀNH CÔNG
- **Admin / Role cao:**
  - Dự án mới xuất hiện với trạng thái mặc định là **`Planning`** (giá trị thật trong hệ thống là `1`).
  - Tự động sinh sẵn 1 bảng Kanban với 4 cột chuẩn: **Cần làm (`Todo`)**, **Đang thực hiện (`InProgress`)**, **Kiểm duyệt (`Review`)**, **Hoàn thành (`Done`)**.
  - Vào tab **Thành viên** thấy **`PM` đã tự động có mặt** với vai trò **Quản lý dự án (`ProjectManager`)** dù lúc tạo bạn không cần tích thêm `PM` ở danh sách thành viên.
  - **`PM`, `NV1`, `NV2`** nhận thông báo chuông *"Bạn đã được thêm vào dự án '...'"* (`PROJECT_MEMBER_ADDED`). Người trực tiếp bấm tạo (`Admin`) **không** tự nhận thông báo này.

### ❌ Trường hợp SAI / BỊ CHẶN
- **`Employee` (`NV1`):** Không thấy nút tạo dự án (nếu không có quyền `PROJECT.CREATE`); nếu cố gọi `POST /api/v1/projects` trực tiếp → Backend chặn **`403 Forbidden`**.
- **Nhập sai dữ liệu:** Trùng Mã dự án, để trống tên, hoặc `EndDate < StartDate` → hệ thống báo lỗi validation và không tạo dự án.

---

## 3. Quản lý Thành viên dự án (Thêm / Gỡ / Bảo vệ PM)

### Cách test
1. **Đăng nhập `NV1` (`Employee`):** Mở dự án vừa tạo → vào tab **Thành viên**.
2. **Đăng nhập `PM` hoặc `Admin`:** Mở tab **Thành viên**:
   - Thử nhìn dòng của **`PM`** (chủ dự án).
   - Giao 1 công việc chưa xong cho **`NV2`**, sau đó bấm nút **Gỡ** trên dòng của **`NV2`**.
   - Bấm **Thêm thành viên** để thêm lại **`NV2`** vào dự án.

### ✅ Khi THÀNH CÔNG
- **Với `Admin` / `PM`:**
  - Thêm thành viên mới thành công → người được thêm nhận ngay thông báo *"Bạn đã được thêm vào dự án '...'"*.
  - Khi bấm **Gỡ `NV2`** (đang có 1 công việc chưa xong): hộp thoại xác nhận hiện **cảnh báo rõ số công việc đang giao cho `NV2` sẽ bị tự động hủy phân công**.
  - Sau khi bấm Xác nhận gỡ:
    - `NV2` biến mất khỏi danh sách thành viên đang hoạt động.
    - Công việc trước đó của `NV2` được tự động gỡ phân công (tránh thành công việc "mồ côi").
    - `NV2` nhận thông báo *"Bạn đã bị gỡ khỏi dự án '...'"* (`PROJECT_MEMBER_REMOVED`).
    - Người giao việc (Reporter) / PM nhận thông báo *"Công việc '...' đã được tự động hủy phân công do thành viên bị gỡ khỏi dự án"* (`TASK_UNASSIGNED`).

### ❌ Trường hợp SAI / BỊ CHẶN
- **`Employee` (`NV1`):**
  - Giao diện **ẩn hoàn toàn** nút Thêm thành viên và nút Gỡ thành viên.
  - Nếu `NV1` cố gọi thẳng API `POST` hoặc `DELETE /api/v1/projects/{id}/members/...` → Backend trả **`403 Forbidden`** (`ProjectMember.AddForbidden` / `ProjectMember.RemoveForbidden`).
- **Cố gỡ Quản lý dự án (`PM`):**
  - Giao diện hiện nhãn **"Quản lý dự án"** và **không có nút xóa** ở dòng `PM`.
  - Nếu `Admin` hoặc `PM` cố gọi thẳng API gỡ `PM` → Backend chặn **`400 Bad Request`** với thông báo *"Không thể gỡ Quản lý dự án khỏi dự án. Vui lòng chuyển giao vai trò Quản lý dự án cho người khác trước"* (`Project.CannotRemoveManager`).
- **Dự án đã `Completed` hoặc `Cancelled`:** Cả `Admin` và `PM` đều không thêm/gỡ thành viên được (`Project.ClosedBlocked`).

---

## 4. Sửa thông tin, Gia hạn dự án & Đổi PM

### Cách test
1. **Đăng nhập `NV1` (`Employee`):** Mở dự án → thử tìm nút Sửa / Cài đặt / Gia hạn dự án.
2. **Đăng nhập `PM` hoặc `Admin`:** Vào tab **Cài đặt dự án** (hoặc nút Chỉnh sửa dự án):
   - **Thử đúng:** Gia hạn `EndDate` thêm 10 ngày → bấm **Lưu**.
   - **Thử sai chiều `StartDate`:** Tạo sẵn 1 task có `StartDate = ngày +2`, rồi thử sửa `Project.StartDate = ngày +5` → Lưu.
   - **Thử sai chiều `EndDate`:** Tạo sẵn 1 task chưa xong có `DueDate = ngày +10`, rồi thử rút ngắn `Project.EndDate = ngày +8` → Lưu.
   - **Đổi PM (Admin/PM):** Sửa trường Quản lý dự án sang người mới (`ManagerId` mới) → Lưu.

### ✅ Khi THÀNH CÔNG
- **Admin / PM gia hạn `EndDate` hợp lệ:** Lưu thành công; toàn bộ thành viên trong dự án (trừ người bấm lưu) nhận **đúng 1 thông báo `PROJECT_UPDATED`** (mức **Ưu tiên Cao**) ghi rõ `Ngày kết thúc: cũ → mới` theo định dạng `dd/MM/yyyy`.
- **Đổi `ManagerId` sang người mới:** Người làm PM mới **tự động được thêm (hoặc khôi phục) vào danh sách Thành viên** với vai trò `ProjectManager`, và toàn nhóm nhận thông báo `PROJECT_UPDATED`.

### ❌ Trường hợp SAI / BỊ CHẶN
- **`Employee` (`NV1`):** Không thấy nút sửa / gia hạn dự án. Gọi thẳng `PUT /api/v1/projects/{id}` → bị chặn **`403 Forbidden`** (`Project.UpdateForbidden`).
- **Dời `StartDate` dự án ra sau ngày bắt đầu của task hiện có:** Bị chặn **`400`** với thông báo *"Không thể dời ngày bắt đầu dự án... vì đang có N công việc chưa hoàn thành có ngày bắt đầu sớm hơn"* (`Project.TasksBeforeStartDate`).
- **Rút ngắn `EndDate` dự án trước hạn chót của task chưa xong:** Bị chặn **`400`** (`Project.TasksExceedEndDate`).

---

## 5. Chuyển trạng thái Dự án (`Planning`, `Active`, `OnHold`, `Completed`, `Cancelled`, `Reopen`)

> **Giá trị thật của trạng thái dự án:** `Planning (1)` → `Active (2)` ↔ `OnHold (3)` → `Completed (4)` hoặc `Cancelled (5)` → `Reopen` về `Active (2)`.

### Cách test theo từng bước
1. **`Planning` → `Active`:** Dùng `PM` (hoặc `Admin`) bấm **Bắt đầu dự án**.
2. **`Active` → `OnHold` (Tạm dừng):** `PM` bấm **Tạm dừng** → mở lại bảng Kanban bằng cả `NV1` và `PM`.
3. **`OnHold` → `Active` (Tiếp tục):** `PM` bấm **Tiếp tục**.
4. **`Active` quá hạn `EndDate`:** Nếu dự án đang `Active` mà `EndDate` đã qua ngày hôm nay → thử tạo task mới, thử kéo task cũ, thử gia hạn dự án.
5. **`Active` → `Completed` khi còn task chưa xong:** Để nguyên ít nhất 1 task chưa ở cột `Done` → `PM` bấm **Hoàn thành dự án**. Sau đó thử gửi hoàn thành bắt buộc (`force = true`) hoặc hoàn thành hết task rồi bấm lại.
6. **`Completed` / `Cancelled` → `Reopen` (Mở lại):** Thử mở lại bằng **`PM`**, sau đó thử mở lại bằng **`Admin`**.

### ✅ Khi THÀNH CÔNG
- **Đổi trạng thái hợp lệ bởi `Admin` / `PM`:** Trạng thái cập nhật ngay, toàn bộ thành viên (trừ người thao tác) nhận thông báo `PROJECT_STATUS_CHANGED` (*"Dự án '...' đã chuyển từ ... sang ..."*).
- **Trên trạng thái `OnHold`:** `PM` và `Admin` **vẫn được** sửa thông tin dự án và thêm/gỡ thành viên.
- **Trên trạng thái `Active` nhưng quá `EndDate`:** `NV1`/`PM` **vẫn kéo thả được các task tồn đọng** sang `Review`/`Done`, và `PM`/`Admin` **vẫn gia hạn được `EndDate`**.
- **Hoàn thành bắt buộc (`force = true`) bởi `Admin`/`PM`:** Dự án chuyển sang `Completed`, đồng thời hệ thống ghi rõ trong **Hoạt động** (`/activities`) và **Nhật ký kiểm toán** (`/audit`) số lượng công việc tồn đọng lúc ép hoàn thành.
- **Mở lại (`Reopen`) bởi `Admin`:** Dự án quay lại trạng thái `Active`, mở khóa toàn bộ thao tác Kanban.

### ❌ Trường hợp SAI / BỊ CHẶN
- **`Employee` (`NV1`) đổi trạng thái:** Không thấy các nút chuyển trạng thái; gọi API bị chặn **`403 Forbidden`** (`Project.StatusChangeForbidden`).
- **Thao tác công việc khi dự án `OnHold`:**
  - Giao diện Kanban hiện **banner chỉ đọc màu vàng/xám**, khóa nút Tạo task, Import, kéo thả, xóa (với **cả `NV1`, `PM`, `Admin`**).
  - Gọi API tạo/sửa/kéo task → bị chặn **`400`** (`Project.OnHoldBlocked`).
- **Tạo mới / Import task khi dự án `Active` đã quá hạn `EndDate`:** Bị chặn **`400`** với thông báo *"Dự án đã quá hạn kết thúc... Vui lòng gia hạn dự án trước"* (`Task.ProjectExpired`).
- **Bấm `Hoàn thành` (`Complete`) khi còn task chưa xong (không bật `force`):** Bị chặn **`400`** nêu rõ số task chưa xong (`Project.IncompleteTasksExist`).
- **Mọi thao tác khi dự án `Completed` hoặc `Cancelled`:** Khóa hoàn toàn cả task, thành viên lẫn chỉnh sửa dự án (`Project.ClosedBlocked`).
- **`PM` bấm mở lại (`Reopen`) dự án đã đóng:** Bị chặn **`403 Forbidden`** — **chỉ duy nhất `Admin`** mới có quyền mở lại dự án (`ProjectErrors.ReopenRequiresAdmin`).

---

## 6. Tạo Công việc (Task) & Giới hạn WIP

### Cách test
1. Mở tab **Kanban** của dự án đang `Active`.
2. **Test theo Role:**
   - Dùng **`PM`** tạo 1 task hợp lệ ở cột **Cần làm (`Todo`)**, gán cho **`NV1`**, đặt `StartDate = hôm nay`, `DueDate = +5 ngày`.
   - Dùng **`NV1`** (thành viên dự án) tạo 1 task ở cột **Todo**, tự gán cho chính mình (`NV1`) hoặc gán cho `NV2`.
   - Dùng **`NV_Ngoai`** (người ngoài dự án) thử mở link Kanban dự án này hoặc gọi API tạo task.
3. **Test WIP Limit:**
   - Chỉnh giới hạn WIP của cột **Todo** (hoặc **InProgress**) thành **`2`**.
   - Khi cột đã có `2/2` công việc, thử tạo thêm công việc thứ 3 hoặc kéo công việc từ cột khác thả vào.

### ✅ Khi THÀNH CÔNG
- Cả **`Admin` / `PM` / `Employee` là thành viên dự án** đều tạo được task hợp lệ ở cột `Todo`, `InProgress`, `Review`.
- Tiêu đề cột Kanban hiển thị số lượng kèm giới hạn WIP dạng **`2/2`**.
- Thông báo gửi chuẩn, **không bị trùng**:
  - Người được giao việc (`NV1`) chỉ nhận **1 thông báo `TASK_ASSIGNED`** (Ưu tiên Cao: *"Bạn đã được phân công vào task '...'"*), **không** nhận thừa `TASK_CREATED`.
  - Thành viên khác trong dự án (`NV2`) nhận `TASK_CREATED` (*"Task '...' đã được tạo trong dự án"*).

### ❌ Trường hợp SAI / BỊ CHẶN
- **Tạo trực tiếp ở cột `Done`:** Giao diện **ẩn nút `+ Thêm công việc`** ở cột `Done`; gọi API tạo thẳng vào cột `Done` bị chặn **`400`** (`Task.CannotCreateDirectlyInDone`).
- **Sai lịch ngày:**
  - `DueDate < StartDate` → chặn `Task.InvalidDateRange`.
  - `DueDate` ở quá khứ → chặn `Task.DueDateInPast`.
  - `StartDate < Project.StartDate` → chặn `Task.StartDateBeforeProject`.
  - `DueDate > Project.EndDate` → chặn `Task.DueDateAfterProject`.
- **Gán người ngoài dự án (`NV_Ngoai`):** Bị chặn **`400`** (`Task.InvalidAssignee`).
- **`NV_Ngoai` tự tạo / sửa / kéo / bình luận task:** Bị chặn **`403 Forbidden`** (`Project.AccessDenied`).
- **Vượt WIP Limit (`2/2`):** Tạo mới hoặc kéo thêm task vào cột đầy đều bị chặn **`400`** hiện đúng thông báo *"Cột '...' đã đạt giới hạn công việc tối đa (WIP Limit: 2)"* (`Task.WipLimitExceeded`). *(Lưu ý: kéo đổi thứ tự lên/xuống trong cùng cột đầy thì vẫn được phép.)*

---

## 7. Import Công việc hàng loạt bằng file CSV

### Cách test
1. Đặt cột **Todo** có `WipLimit = (số task hiện có + 2)` (tức chỉ còn đúng **2 chỗ trống**).
2. Tạo file `test_import.csv` (lưu UTF-8), thay `<email_NV2>` bằng email thật của **`NV2`** và chọn ngày nằm trong thời hạn dự án:
   ```csv
   Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour,AssigneeEmails
   Import Hop Le 1,Mo ta 1,High,2026-11-26,2026-11-30,3,6,<email_NV2>
   Import Hop Le 2,Mo ta 2,Medium,2026-11-26,2026-11-30,2,4,<email_NV2>
   Import Hop Le 1,Trung tieu de trong file,Low,2026-11-26,2026-11-30,1,2,<email_NV2>
   Import Qua Khu,Han chot trong qua khu,Medium,2026-11-01,2026-11-05,1,2,<email_NV2>
   Import Ngoai Du An,Email khong phai thanh vien,Low,2026-11-26,2026-11-30,1,2,khong_ton_tai@test.local
   Import Vuot WIP,Bi chan do WIP da day 2 cho,High,2026-11-26,2026-11-30,2,4,<email_NV2>
   ```
3. Đăng nhập **`NV1`** (hoặc `Admin`/`PM`) → mở Kanban → bấm **Import** → chọn file `test_import.csv`.

### ✅ Khi THÀNH CÔNG
- **Dòng lỗi không làm hỏng các dòng đúng:** Hệ thống import thành công **2 dòng đầu** (`Import Hop Le 1`, `Import Hop Le 2`) và liệt kê chi tiết 4 dòng thất bại.
- **Thông báo gộp chuẩn (không spam):**
  - **`NV2`** chỉ nhận **đúng 1 thông báo gộp** (`TASK_IMPORTED`, Ưu tiên Cao): *"Bạn được giao 2 công việc mới từ import trong dự án '...'"* (thay vì 2 thông báo lẻ).
  - **`PM`** (nếu người bấm import là `NV1`, khác `PM`) nhận **đúng 1 thông báo** tổng hợp: *"Dự án '...' vừa được import thêm 2 công việc mới."*.

### ❌ Trường hợp SAI / BỊ CHẶN
- 4 dòng lỗi trong bảng kết quả import phải hiện đúng lý do + mã lỗi:
  - Dòng 4: trùng tiêu đề trong file (`Task.DuplicateInFile`)
  - Dòng 5: hạn chót trong quá khứ (`Task.DueDateInPast`)
  - Dòng 6: email không phải thành viên dự án (`Task.InvalidAssignee`)
  - Dòng 7: vượt giới hạn WIP cộng dồn của cột Todo (`Task.WipLimitExceeded`)
- **`NV_Ngoai`** gọi import hoặc dự án đang `OnHold`/`Completed`/quá `EndDate` → bị chặn ngay từ đầu trước khi đọc file.

---

## 8. Sửa chi tiết Công việc (`TaskDetailModal`)

### Cách test
Chuẩn bị 1 task do **`PM`** tạo và giao cho **`NV1`** (`PM` là Reporter, `NV1` là Assignee).
1. **Đăng nhập `NV1` (`Employee` — chỉ là Assignee):** Mở chi tiết task đó → thử sửa Tiêu đề, Mô tả, Độ ưu tiên, Ngày bắt đầu, Hạn chót. Sau đó thử bình luận, tick checklist, ghi WorkLog.
2. **Đăng nhập `PM` (hoặc người tạo task — Reporter):** Mở chi tiết task → đổi đồng thời **Độ ưu tiên** (`Medium → High`) và **Hạn chót** (`+3 ngày`) → bấm **Lưu**.
3. **Test task đã quá hạn (`IsOverdue`):** Với 1 task do **`NV1`** tự tạo nhưng đã trễ hạn (`DueDate < hôm nay`), đăng nhập **`NV1`** thử tự đổi `DueDate`; sau đó đăng nhập **`PM`** hoặc **`Admin`** đổi `DueDate`.

### ✅ Khi THÀNH CÔNG
- **Với `NV1` (Assignee):** Vẫn làm việc bình thường với Bình luận, Checklist, Đính kèm tệp, Ghi giờ công (WorkLog), Kéo cột tiến độ.
- **Với `Admin` / `PM` / `Reporter` (khi task chưa quá hạn):** Sửa được cả 5 trường thông tin công việc.
  - Khi sửa nhiều trường trong 1 lần bấm Lưu, `NV1` nhận **đúng 1 thông báo `TASK_UPDATED`** (mức **Ưu tiên Cao** vì có đổi hạn/ưu tiên) hiển thị rõ giá trị **`cũ → mới`** theo giờ Việt Nam (không có `(UTC)`).
- **Gia hạn task đã quá hạn:** Chỉ **`Admin` hoặc `PM`** gia hạn thành công.

### ❌ Trường hợp SAI / BỊ CHẶN
- **`NV1` (Assignee, không phải Reporter/PM/Admin) sửa 5 trường thông tin:**
  - Giao diện **khóa chỉ đọc** cả 5 ô: Tiêu đề, Mô tả, Độ ưu tiên, Ngày bắt đầu, Hạn chót.
  - Nếu cố gọi thẳng API `PUT /api/v1/tasks/{id}` → Backend chặn **`403 Forbidden`** (`Task.FieldUpdateForbidden`) chỉ rõ các trường bị cấm.
- **`NV1` (dù là Reporter) tự gia hạn `DueDate` của task đã quá hạn:** Bị chặn **`403 Forbidden`** với thông báo *"Công việc đã quá hạn. Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gia hạn thời hạn chót"* (`Task.DueDateLocked`).

---

## 9. Phụ thuộc Công việc (Dependency) & Công việc con (Subtask)

### Cách test
Chuẩn bị 2 task cùng dự án: **`Task A`** (giao `NV1`, `DueDate = ngày +5`) và **`Task B`** (giao `NV2`, `StartDate = ngày +6`, `DueDate = ngày +10`).
1. Mở chi tiết **`Task B`** → mục **Phụ thuộc công việc** → chọn phụ thuộc vào **`Task A`** (`Task A` xong trước, `Task B` làm sau).
2. Khi **`Task A`** vẫn đang ở cột `Todo`, đăng nhập **`NV2`** kéo **`Task B`** sang cột **Đang thực hiện (`InProgress`)**.
3. Hoàn thành **`Task A`** sang `Done`, sau đó **`NV2`** kéo **`Task B`** sang **`InProgress`**.
4. Tạo 1 **`Task Con`** thuộc **`Task Cha`** (chọn `ParentTaskId`): thử đặt hạn `Task Con` lớn hơn hạn `Task Cha`, và thử kéo `Task Cha` sang `Done` khi `Task Con` chưa `Done`.

### ✅ Khi THÀNH CÔNG
- Thiết lập phụ thuộc hợp lệ (`A.DueDate ≤ B.StartDate`) thành công → cả **`NV1`** và **`NV2`** (trừ người thao tác) nhận thông báo **`TASK_DEPENDENCY_CHANGED`** (tương tự khi gỡ phụ thuộc).
- Sau khi `Task A` đã ở cột `Done`, `NV2` kéo `Task B` sang `InProgress` → `Review` bình thường.

### ❌ Trường hợp SAI / BỊ CHẶN
- **Tạo phụ thuộc sai ngày (`A.DueDate > B.StartDate`):** Bị chặn **`400`** (`Dependency.InvalidSchedule`).
- **Tạo phụ thuộc vào chính mình hoặc tạo vòng lặp (`A → B` rồi thêm `B → A`):** Bị chặn **`400`** (`Dependency.Self` / `Dependency.Circular`).
- **Kéo `Task B` sang `InProgress`, `Review` hoặc `Done` khi `Task A` chưa `Done`:** Bị chặn **`400`** báo rõ tên công việc tiền nhiệm chưa hoàn thành (`Task.PredecessorIncomplete`).
- **Sửa ngày `Task A` trễ hơn `B.StartDate`, hoặc sửa `B.StartDate` sớm hơn `A.DueDate`:** Bị chặn **`400`** (`Task.DependencyDateConflict`).
- **Subtask sai hạn hoặc chưa xong:**
  - `Task Con` có `DueDate > Task Cha.DueDate` → chặn `Task.SubtaskExceedsParentDueDate`.
  - Rút ngắn `Task Cha.DueDate` sớm hơn `Task Con` → chặn `Task.ParentDueDateBeforeSubtask`.
  - Duyệt `Task Cha` sang `Done` khi `Task Con` chưa `Done` → chặn `Task.SubtasksIncomplete`.

---

## 10. Kéo thả Kanban, Cổng Nghiệm thu (`Review → Done`), Chống tự duyệt & Từ chối (`Reject`)

Đây là nhóm quan trọng nhất để test khác biệt giữa **Employee** và **Admin / PM**.

### Cách test từng tình huống

#### Tình huống 10A — Kéo thẳng sang `Done` không qua `Review`
- Dùng **cả `NV1` lẫn `Admin`** kéo 1 task từ **Cần làm (`Todo`)** hoặc **Đang làm (`InProgress`)** thả thẳng vào cột **Hoàn thành (`Done`)**.
- ❌ **Bị chặn (mọi vai trò kể cả Admin):** Giao diện chặn kéo thả và hiện lỗi *"Công việc phải đi qua bước Kiểm duyệt (Review) trước khi chuyển sang Hoàn thành (Done)"* (`Task.MustPassReviewBeforeDone`).

#### Tình huống 10B — Employee tự tạo → tự giao → tự duyệt
1. Đăng nhập **`NV1`** (`Employee`, không phải PM/Admin).
2. Tự tạo 1 task mới → tự gán chính mình (`NV1`) → kéo sang `InProgress` → kéo sang `Review`.
3. Mở chi tiết task hoặc thử kéo từ `Review` sang `Done`.
- ❌ **Bị chặn:** Giao diện **ẩn nút Phê duyệt**; nếu cố kéo sang `Done` hoặc gọi API `/review/approve` → Backend chặn **`403 Forbidden`** (*"Người thực hiện công việc không được tự phê duyệt hoàn thành công việc của chính mình"* — `Task.SelfApprovalForbidden`).
- ✅ **Khi nhờ `PM` hoặc `Admin` duyệt task đó:** `PM` mở task thấy nút **Phê duyệt** → bấm duyệt (hoặc kéo `Review → Done`) → **Thành công**; `NV1` nhận **đúng 1 thông báo `TASK_APPROVED`** (không trùng `TASK_MOVED`).

#### Tình huống 10C — Admin / PM tự làm và tự duyệt
1. Đăng nhập **`PM`** (hoặc `Admin`) → tự tạo task → tự gán chính mình → kéo sang `InProgress` → `Review` → kéo sang `Done`.
- ✅ **Thành công có truy vết:** Cho phép hoàn thành để tránh tắc quy trình ở dự án nhỏ, nhưng vào mục **Hoạt động** (`/activities`) hoặc lịch sử task sẽ thấy dòng ghi đậm rõ ràng: **`Tự duyệt hoàn thành công việc (Admin/PM) sang cột 'Done'`**.

#### Tình huống 10D — Assignee thường cố duyệt task do người khác giao
1. Task do `PM` tạo giao cho `NV1` đang ở cột `Review`.
2. Đăng nhập **`NV1`** → mở chi tiết task và thử kéo sang `Done`.
- ❌ **Bị chặn:** UI ẩn nút Phê duyệt/Từ chối; cố kéo sang `Done` bị chặn **`403 Forbidden`** (`Task.ReviewApprovalRequired`).

#### Tình huống 10E — Checklist chưa hoàn thành 100%
1. Task đang ở `Review` có 1 checklist gồm 2 mục, mới tích 1/2 mục.
2. **`PM`** bấm Phê duyệt hoặc kéo sang `Done`.
- ❌ **Bị chặn:** Báo lỗi *"Không thể hoàn thành công việc khi danh sách kiểm tra (Checklist) chưa hoàn thành 100%"* (`Task.ChecklistIncomplete`).
- ✅ Tích đủ 2/2 mục → duyệt sang `Done` **Thành công**.

#### Tình huống 10F — Từ chối kiểm duyệt (`Reject`)
1. Task đang ở cột **`Review`**, đăng nhập **`PM`** (hoặc Reporter).
2. Bấm **Yêu cầu chỉnh sửa (Reject)**:
   - Nhập lý do quá ngắn `"sai"` (3 ký tự) → bấm Xác nhận.
   - Nhập lý do rõ ràng `"Cần bổ sung validate ngày kết thúc"` (≥ 5 ký tự) → bấm Xác nhận.
- ❌ **Khi sai:** Nhập < 5 ký tự bị chặn (`Task.RejectReasonTooShort`); gọi từ chối trên task không ở trạng thái `Review` bị chặn (`Task.NotInReviewStatus`); **`NV1`** (Assignee) không thấy nút & bị chặn `403`.
- ✅ **Khi đúng:** Task tự quay về cột **`InProgress`**; **`NV1`** chỉ nhận **đúng 1 thông báo `TASK_REJECTED`** (Ưu tiên Cao) kèm nguyên văn lý do — **không** bị bắn trùng thêm thông báo `TASK_MOVED`.

#### Tình huống 10G — Mở lại task đã `Done`
1. Với task đã nằm ở cột `Done`:
   - **`NV1`** (Assignee, không phải Reporter) kéo task từ `Done` ngược về `InProgress`.
   - **`PM`** (hoặc `Admin` hoặc Reporter) kéo task từ `Done` về `InProgress`.
- ❌ **`NV1` bị chặn:** Trả **`403 Forbidden`** (`Task.ReopenFromDoneForbidden`).
- ✅ **`PM` / `Admin` / Reporter:** Mở lại **thành công**.

---

## 11. Thông báo In-App, Cài đặt thông báo & Nhắc hạn giờ Việt Nam

### Cách test
1. **Test Cài đặt thông báo (`/settings`):**
   - Đăng nhập **`NV1`** → vào `/settings` → tắt cả 3 mục: *Nhắc hạn công việc*, *Thông báo dự án*, *Khi được nhắc đến (`@mention`)* → bấm **Lưu** → nhấn `F5` tải lại trang.
   - Dùng **`PM`** thực hiện 4 việc:
     1. Sửa tên dự án (`PROJECT_UPDATED`).
     2. Bình luận `@NV1` trong 1 task (`TASK_MENTIONED`).
     3. Giao 1 task mới cho `NV1` (`TASK_ASSIGNED`).
     4. Từ chối duyệt 1 task của `NV1` (`TASK_REJECTED`).
2. **Test Nhắc hạn giờ Việt Nam:**
   - Tạo 1 task giao cho `NV1` có hạn chót trong vòng **2–5 giờ tới** (và 1 task đã quá hạn).
   - Bật lại mục *Nhắc hạn công việc* cho `NV1` và đợi tối đa **60 giây**.

### ✅ Khi THÀNH CÔNG
- Sau khi `F5`, trạng thái các công tắc trong `/settings` giữ đúng những gì vừa lưu.
- Với 4 thao tác của `PM` khi `NV1` đã tắt cả 3 cờ:
  - Việc (1) & (2): `NV1` **không nhận** thông báo (tôn trọng cài đặt đã tắt).
  - Việc (3) & (4): `NV1` **vẫn nhận thông báo in-app** vì thuộc 5 nhóm bắt buộc luôn gửi (`TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`).
- Thông báo nhắc hạn (`TASK_DUE_SOON` / `TASK_OVERDUE`) hiển thị giờ theo **giờ Việt Nam (`dd/MM/yyyy HH:mm`)**, **không còn chuỗi `(UTC)`**, và đợi thêm 60 giây nữa **không bị bắn lặp**.
- Khi `PM` trả lời bình luận của `NV1` **có gắn `@NV1`**: `NV1` chỉ nhận **1 thông báo `@mention`**, không bị nhận trùng 2 lần.

---

## 12. Web Push (Thông báo đẩy trình duyệt) & Đổi tài khoản / Đăng xuất / Đăng nhập lại

### Cách test
1. **Bật Push trên 2 trình duyệt:**
   - Đăng nhập **`NV1`** trên **Chrome** → vào `/settings` → bật **Thông báo đẩy trình duyệt** → chọn **Cho phép (Allow)** → bấm **Gửi thử nghiệm**.
   - Đăng nhập **`NV1`** trên **Edge** → bật tương tự.
2. **Đóng hết tab & click Deep Link:**
   - Đóng toàn bộ tab ứng dụng trên **Chrome** (vẫn để Windows/Chrome chạy nền).
   - Dùng tài khoản **`PM`** (trên Edge/tab khác) giao 1 công việc mới cho **`NV1`**.
   - Click vào thông báo góc màn hình Windows.
3. **Test Đăng xuất (`Logout`) & Đổi tài khoản trên cùng 1 trình duyệt Chrome:**
   - Trên Chrome, **`NV1`** bấm **Logout**.
   - Dùng `PM` giao thêm 1 task mới cho **`NV1`**.
   - Bây giờ đăng nhập **`NV2`** (tài khoản đã từng bật Push) trên **chính trình duyệt Chrome đó** (không cần vào `/settings` bật lại).
   - Dùng `PM` giao 1 task cho **`NV1`** và 1 task cho **`NV2`**.
   - Tiếp theo, **`NV2`** bấm **Logout**, rồi **`NV1`** đăng nhập lại trên chính trình duyệt Chrome đó.
4. **Test từ chối quyền trên trình duyệt:**
   - Bấm biểu tượng ổ khóa trên thanh địa chỉ Chrome → đổi **Notifications** thành **Block (Chặn)** → tải lại `/settings`.

### ✅ Khi THÀNH CÔNG
- **Bước 1:** Cả Chrome và Edge đều nổ thông báo thử nghiệm; `/settings` hiển thị đang hoạt động trên **2 thiết bị**.
- **Bước 2 (Đóng hết tab):** Thông báo hệ điều hành vẫn hiện lên đầy đủ tiêu đề + nội dung công việc; khi click vào sẽ mở thẳng đúng trang Kanban + mở chi tiết công việc đó.
- **Bước 3 (Vòng đời Logout → Đổi tài khoản → Login lại):**
  - Ngay sau khi **`NV1` Logout**, giao việc cho `NV1` sẽ **KHÔNG nổ push** trên Chrome nữa (kể cả lúc tắt mạng tạm thời bấm Logout vẫn đăng xuất bình thường, không bị kẹt).
  - Khi **`NV2` đăng nhập cùng Chrome**, hệ thống **tự động đồng bộ ngầm** (không hỏi lại popup xin quyền) và chuyển quyền sở hữu trình duyệt đó sang `NV2` → giao việc cho `NV1` **không nổ**, giao việc cho `NV2` → **chỉ `NV2` nhận push**.
  - Khi `NV2` logout và **`NV1` đăng nhập lại**, hệ thống **tự động bật lại ngầm** cho `NV1` (vì cài đặt bật Push của `NV1` được giữ nguyên khi logout) → `NV1` nhận lại push bình thường.

### ❌ Trường hợp SAI / BỊ CHẶN
- **Gọi lấy VAPID key khi chưa đăng nhập (`GET /api/push/public-key`):** Bị chặn **`401 Unauthorized`**.
- **Tài khoản `NV1` cố gửi lệnh hủy đăng ký (`POST /api/push/unsubscribe`) bằng `Endpoint` đang thuộc `NV2`:** Backend từ chối **`403 Forbidden`** (`Push.UnsubscribeForbidden`), không làm tắt push của `NV2`.
- **Trình duyệt đang chặn quyền thông báo (`Block`):** Trang `/settings` khóa công tắc Push và hiện hướng dẫn mở khóa cài đặt trình duyệt. *(Trên iOS Safari chưa đưa ra màn hình chính, hiện hướng dẫn "Thêm vào Màn hình chính".)*

---

## 13. Bảng Checklist nghiệm thu nhanh theo Role

| Chức năng | Admin / PM (Role cao) | Employee (`NV1` / `NV2`) | Người ngoài dự án (`NV_Ngoai`) | Đạt |
|---|---|---|---|---|
| Menu **Nhân viên** & tab **Chức vụ** | Thấy menu Nhân viên (tab Chức vụ nằm trong đó) | **Bị ẩn** menu Nhân viên | **Bị ẩn** menu Nhân viên | [ ] |
| Tạo dự án | Tạo được; PM tự vào Thành viên | **Bị chặn (403)** | **Bị chặn (403)** | [ ] |
| Thêm / Gỡ thành viên | Làm được; **không gỡ được PM**; cảnh báo số task khi gỡ | **Ẩn nút + chặn 403** | **Chặn 403** | [ ] |
| Sửa / Gia hạn dự án | Làm được (chặn dời ngày làm lỗi task hiện có) | **Ẩn nút + chặn 403** | **Chặn 403** | [ ] |
| Đổi trạng thái dự án | `start/hold/resume/complete/cancel` OK; **chỉ Admin được `reopen`** | **Ẩn nút + chặn 403** | **Chặn 403** | [ ] |
| Dự án `OnHold` / `Completed` | `OnHold`: khóa Kanban, vẫn quản trị dự án; `Completed`: khóa hết | Khóa toàn bộ Kanban (banner chỉ đọc) | Chặn 403 | [ ] |
| Tạo Task / Bulk Import | Làm được (trừ cột `Done`, quá `EndDate`, vượt WIP) | Làm được trong dự án của mình (chặn `Done`/WIP/quá `EndDate`) | **Chặn 403** | [ ] |
| Sửa 5 trường Task (`TaskDetail`) | Sửa được (riêng task quá hạn chỉ Admin/PM đổi `DueDate`) | Nếu chỉ là Assignee: **khóa 5 trường + chặn 403** | **Chặn 403** | [ ] |
| Kéo thẳng `Todo/InProgress → Done` | **Bị chặn** (bắt buộc qua `Review`) | **Bị chặn** (bắt buộc qua `Review`) | **Chặn 403** | [ ] |
| Duyệt `Review → Done` | Duyệt được (nếu tự duyệt ghi `ActivityTrail`) | Chỉ duyệt được nếu là Reporter **≠ Assignee**; tự duyệt **chặn 403** | **Chặn 403** | [ ] |
| Từ chối `Reject` (lý do ≥ 5 ký tự) | Từ chối được, bắn **1** `TASK_REJECTED` (không trùng `TASK_MOVED`) | Chỉ Reporter làm được; Assignee thường **chặn 403** | **Chặn 403** | [ ] |
| Mở lại task từ `Done` | Mở lại được | Assignee thường **chặn 403** (chỉ Reporter/PM/Admin) | **Chặn 403** | [ ] |
| Web Push + Logout / Đổi tài khoản | Bật/tắt, đóng tab nhận push, đổi user chuyển chủ, chặn hủy chéo 403 | Bật/tắt, đóng tab nhận push, đổi user chuyển chủ, chặn hủy chéo 403 | Chỉ thao tác trên thiết bị của chính mình | [ ] |
