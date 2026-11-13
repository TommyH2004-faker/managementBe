# KẾ HOẠCH RÀ SOÁT, ĐÁNH GIÁ VÀ TỐI ƯU HÓA TRƯỜNG `IsActive` TOÀN HỆ THỐNG

> **Ngày lập báo cáo:** 10/11/2026  
> **Người thực hiện:** Technical Lead / Software Architect  
> **Mục tiêu:** Rà soát toàn bộ 20 thực thể có trường `IsActive`, làm rõ hiệu quả thực tế của `Department.IsActive`, xử lý nhầm lẫn trường `Role.IsActive`, và lên phương án loại bỏ các trường thừa/xung đột logic trong hệ thống.

---

## 1. Đánh giá chi tiết `IsActive` ở Phòng ban (Department)

### 1.1. Hiện trạng triển khai
* **Database & Entity:** Bảng `Departments` có cả 2 cờ: `IsActive` (boolean) và `IsDeleted` (boolean, kế thừa từ `BaseEntity`).
* **Frontend:**
  - Có switch bật/tắt "Hoạt động / Không hoạt động" trong modal tạo/sửa phòng ban.
  - Có badge màu xanh (Hoạt động) / xám (Không hoạt động) trên danh sách.
  - Khi gán nhân viên vào phòng ban, FE có hàm lọc: `departments.filter(d => d.isActive)`.
* **Backend:**
  - `CreateDepartmentCommand` & `UpdateDepartmentCommand` nhận `bool IsActive`.
  - Có 2 method trong Domain: `department.Activate()` và `department.Deactivate()`.
  - `GetAllDepartmentQueriesHandler` hỗ trợ filter: `d.IsActive == request.IsActive.Value`.

### 1.2. Đánh giá: Có thực sự hiệu quả không?
**Câu trả lời: HIỆN TẠI CHƯA CÓ HIỆU QUẢ THỰC SỰ VỀ MẶT NGHIỆP VỤ BẢO VỆ DỮ LIỆU.**
Lý do:
1. **Thiếu ràng buộc ở Backend:**
   - Khi tạo dự án mới (`CreateProjectCommand`), Backend **hoàn toàn không kiểm tra** phòng ban có `IsActive` hay không (trong code có ghi chú: `// Không kiểm tra Department ở đây`).
   - Khi thêm thành viên vào phòng ban (`AddDepartmentMemberCommand`), Backend chỉ kiểm tra `department is null`, **không kiểm tra** `!department.IsActive`.
   - Khi gán Trưởng phòng (`AssignManager`), Backend cũng không kiểm tra `IsActive`.
2. **Xung đột khái niệm giữa `IsActive = false` và `IsDeleted = true`:**
   - Khi xóa mềm phòng ban, `IsDeleted = true`.
   - Vậy khi nào thì phòng ban `IsActive = false`? Nếu một phòng ban tạm dừng hoạt động, nhân viên trong phòng ban đó và các dự án trực thuộc phòng ban đó sẽ ở trạng thái nào? Hệ thống chưa có quy trình xử lý cascade này.

### 1.3. Đề xuất cải thiện cho `Department.IsActive`
Bạn có 2 lựa chọn theo hướng kiến trúc:
* **Phương án A (Khuyến nghị - Chuẩn Enterprise):** **GIỮ LẠI `IsActive` NHƯNG BỔ SUNG NGHIỆP VỤ BACKEND.**
  - Cho phép công ty tạm ngưng một phòng ban (giải thể/tái cơ cấu) mà không làm mất lịch sử các dự án cũ.
  - **Quy tắc bắt buộc:**
    1. Chặn `CreateProjectCommand` nếu phòng ban `!IsActive`.
    2. Chặn `AddDepartmentMemberCommand` và `ChangeDepartmentCommand` nếu phòng ban đích `!IsActive`.
    3. Ẩn phòng ban `!IsActive` khỏi các dropdown chọn phòng ban khi tạo nhân viên/dự án mới.
* **Phương án B (Tối giản):** **XÓA BỎ `IsActive`, CHỈ DÙNG `IsDeleted`.**
  - Một phòng ban chỉ có 2 trạng thái: Đang tồn tại hoặc Đã xóa (soft-delete). Đơn giản hóa toàn bộ UI và API.

---

## 2. Vấn đề trường `IsActive` ở Vai trò (Role)

### 2.1. Sự thật trong Code Backend và Database
* **Database PostgreSQL:** Cột `Roles.IsActive` **thực tế ĐÃ ĐƯỢC XÓA BỎ** từ ngày 12/09/2026 trong migration `20260912043114_DeleteActiveRole`.
* **Backend Domain (`Role.cs`):** Hoàn toàn **KHÔNG CÓ** thuộc tính `IsActive`. Bảng `Roles` chỉ có `Code`, `DisplayName`, `Description`, `CreatedAt`, `UpdatedAt`, `IsDeleted`.
* **Frontend Types (`src/types/role.ts`):** Interface `Role` hoàn toàn **KHÔNG CÓ** `isActive`.

### 2.2. Vậy tại sao bạn lại nhìn thấy "Role có trường IsActive"?
**Nguyên nhân đến từ sự nhầm lẫn về Naming (Tên gọi) trên Menu Frontend:**
* Trong file [`D:\FeManagement\src\routes.ts`](file:///D:/FeManagement/src/routes.ts):
  ```typescript
  // Dòng 60:
  {
    path: '/positionuser',
    name: 'Vai trò người dùng',  // <-- ĐÂY LÀ NGUYÊN NHÂN HIỂU LẦM!
    element: PositionRoleUser,  // <-- Thực chất là trang Quản lý Chức vụ (Position)
  },
  // Dòng 65:
  {
    path: '/roles',
    name: 'Vai trò',
    element: RoleUser,          // <-- Đây mới là trang Quản lý Role thực sự
  }
  ```
* Trang `/positionuser` có tiêu đề menu là **"Vai trò người dùng"**, nhưng bên trong lại đang quản lý entity **`Position` (Chức vụ)**!
* Và entity `Position` thì đang có trường `isActive` (với switch "Hoạt động / Tạm dừng" và thống kê "Chức vụ hoạt động / ngưng hoạt động").
* Do đó, khi bạn nhìn vào menu **"Vai trò người dùng"** và thấy có cột/nút **"Hoạt động"**, bạn tưởng rằng **Role** đang có trường `isActive`!

### 2.3. Đề xuất xử lý cho Role & Position
1. **Frontend:** Đổi tên menu `/positionuser` từ "Vai trò người dùng" thành **"Chức vụ" (Positions)** (hoặc tích hợp hẳn thành một tab bên trong trang Quản lý Phòng ban để giao diện gọn gàng).
2. Trang Quản lý Vai trò (`/roles`) hiện tại **đã chuẩn**, không có và không nên có trường `isActive`. Một Role trong hệ thống chỉ có tồn tại và phân quyền, không ai dùng cờ "Role tạm dừng".

---

## 3. Rà soát toàn bộ các Class / Entity khác có `IsActive`

Hiện tại trong PostgreSQL có **20 bảng** đang chứa cột `IsActive`. Chúng ta phân loại thành 4 nhóm rõ ràng:

### NHÓM 1: Bảng Quan hệ / Thành viên (Membership Junction) $\rightarrow$ CỰC KỲ QUAN TRỌNG (BẮT BUỘC GIỮ NGUYÊN)

| Tên bảng / Entity | Ý nghĩa nghiệp vụ | Ảnh hưởng nếu xóa `IsActive` | Kết luận |
| :--- | :--- | :--- | :---: |
| **`ProjectMember`** | Quản lý thành viên trong dự án. Khi nhân viên rời dự án, set `IsActive = false` và lưu `LeftDate`. | **RẤT NGUY HIỂM:** `ProjectAccessService` dùng `IsActive` để cấp quyền vào Kanban! Nếu xóa `IsActive`, ta buộc phải `DELETE` cứng dòng này $\rightarrow$ **Mất sạch lịch sử tham gia dự án của nhân sự.** | **GIỮ NGUYÊN** |
| **`DepartmentMember`** | Quản lý thành viên phòng ban. Khi nhân viên chuyển phòng ban, bản ghi cũ set `IsActive = false`. | `PermissionChecker` dùng `IsActive` để xác định Trưởng/Phó phòng hiện tại. Mất trường này sẽ không phân biệt được ai đang ở phòng ban nào. | **GIỮ NGUYÊN** |
| **`ConversationMember`** | Quản lý thành viên nhóm chat. Khi user rời nhóm hoặc bị kick, set `IsActive = false`. | Tin nhắn cũ của user trong nhóm vẫn xem được, nhưng user không còn nhận thông báo hay chat được nữa. | **GIỮ NGUYÊN** |
| **`TaskAssignment`** | Phân công công việc. Khi gỡ người làm khỏi task (unassign), set `IsActive = false`. | Giữ lại lịch sử ai đã từng tham gia thực hiện task đó. | **GIỮ NGUYÊN** |
| **`TaskWatcher`** | Người theo dõi task. Khi bỏ theo dõi, set `IsActive = false`. | Lưu vết người theo dõi. | **GIỮ NGUYÊN** |
| **`TaskDependency`** | Ràng buộc giữa các task (task A phụ thuộc task B). | Hủy ràng buộc nhưng vẫn lưu vết. | **GIỮ NGUYÊN** |

---

### NHÓM 2: Phiên làm việc & Danh tính (Security & Session) $\rightarrow$ BẮT BUỘC GIỮ NGUYÊN

| Tên bảng / Entity | Ý nghĩa nghiệp vụ | Kết luận |
| :--- | :--- | :---: |
| **`UserSession`** | Kiểm tra phiên đăng nhập: `IsActive => !IsRevoked && ExpiredAt > DateTime.UtcNow`. Bắt buộc cho tính năng đăng xuất từ xa và quản lý đa thiết bị. | **GIỮ NGUYÊN** |
| **`RefreshToken`** | Kiểm tra token làm mới còn hiệu lực hay đã bị revoke / hết hạn. | **GIỮ NGUYÊN** |
| **`EmployeeProfile`** | Tình trạng nhân viên: Đang làm việc tại công ty (`true`) hay Đã nghỉ việc (`false`). Dùng để lọc không giao việc, không gửi email cho người đã nghỉ việc. | **GIỮ NGUYÊN** |

---

### NHÓM 3: Xung đột & Dư thừa nghiêm trọng $\rightarrow$ CẦN XÓA BỎ / TỐI ƯU HÓA NGAY

| Tên bảng / Entity | Phân tích xung đột & Bất cập | Đề xuất giải pháp |
| :--- | :--- | :--- |
| **`Projects`** | **XUNG ĐỘT NGHIỆM TRỌNG:**<br>- `Project` đã có enum **`Status`**: `Planning(1)`, `Active(2)`, `OnHold(3)`, `Completed(4)`, `Cancelled(5)`, `Archived(6)`.<br>- Lại có thêm **`IsDeleted`** (xóa mềm).<br>- VÀ LẠI CÓ THÊM **`IsActive`** (boolean)!<br>$\rightarrow$ Khi dự án bị `Cancelled` hoặc `OnHold`, `IsActive` lúc thì `false`, lúc thì `true`! Gây loạn logic hiển thị ở FE và BE. | **XÓA BỎ `Project.IsActive`!**<br>Chỉ dùng `Project.Status` làm nguồn sự thật duy nhất (Single Source of Truth) kết hợp `Project.IsDeleted` cho xóa mềm. |
| **`KanbanBoards` & `KanbanColumns`** | **DƯ THỪA:** Cả Board và Column đều có cả `IsActive` VÀ `IsDeleted`. Khi xóa board/cột, code vừa gọi `IsDeleted = true`, vừa gọi `IsActive = false`. Hệ thống không có nhu cầu "tạm ẩn board/cột" mà chỉ có tạo và xóa. | **XÓA BỎ `IsActive`** ở Board và Column, chuẩn hóa dùng duy nhất `IsDeleted`. |
| **`Labels` & `Tags`** | **DƯ THỪA:** Nhãn và thẻ công việc có cả `IsActive` và `IsDeleted`. Khiến FE phải viết code lòng vòng: `labels.filter(l => l.isActive !== false && !l.isDeleted)`. | **XÓA BỎ `IsActive`**, chỉ giữ `IsDeleted`. |
| **`Positions` (Chức vụ)** | Có `IsActive`: Có giá trị thực tế khi công ty không còn tuyển chức vụ này nữa nhưng nhân viên cũ vẫn giữ. Tuy nhiên: FE đang gọi nhầm là "Vai trò người dùng". | **GIỮ `Position.IsActive`**, nhưng sửa lại tên menu FE thành "Chức vụ" và bổ sung rule chặn gán chức vụ inactive cho nhân viên mới. |
| **`Departments` (Phòng ban)** | Đang có cả `IsActive` và `IsDeleted` nhưng `IsActive` chưa có logic chặn ở Backend. | Theo dõi theo Mục 1 (Áp dụng Phương án A để chặn nghiệp vụ khi inactive). |

---

## 4. Kế hoạch Hành động Cụ thể (Implementation Plan)

Nếu bạn đồng ý với định hướng kiến trúc trên, các bước thực hiện sẽ như sau:

### Giai đoạn 1: Sửa tên menu và dọn dẹp Role trên Frontend
- [ ] Trong `routes.ts`: Đổi tên `path: '/positionuser'` từ "Vai trò người dùng" thành **"Chức vụ" (Positions)**.
- [ ] Kiểm tra và loại bỏ triệt để mọi tàn dư của `role.isActive` (nếu còn trong các helper/constants).

### Giai đoạn 2: Xóa bỏ `IsActive` dư thừa ở `Projects`, `KanbanBoards`, `KanbanColumns`, `Labels`, `Tags`
- [ ] **Backend Domain:**
  - Xóa thuộc tính `IsActive` và các method `Activate()`, `Deactivate()` trong `Project.cs`.
  - Chuẩn hóa: Toàn bộ kiểm tra trạng thái dự án chuyển sang dùng `project.Status == ProjectStatus.Active`.
  - Xóa `IsActive` trong `KanbanBoard.cs`, `KanbanColumn.cs`, `Label.cs`, `Tag.cs`.
- [ ] **Database Migration:**
  - Tạo migration EF Core: `DropRedundantIsActiveColumns` để xóa các cột `IsActive` ở các bảng trên.
- [ ] **Frontend:**
  - Cập nhật các type và bỏ các filter thừa `l.isActive !== false` trong `KanbanBoard.tsx`, `TaskListPage.tsx`, `LabelSection.tsx`.

### Giai đoạn 3: Chuẩn hóa nghiệp vụ `Department.IsActive`
- [ ] **Backend Validation:**
  - Trong `CreateProjectCommandHandler`: Thêm kiểm tra phòng ban phải `IsActive == true`.
  - Trong `AddDepartmentMemberCommandHandler`: Thêm kiểm tra phòng ban phải `IsActive == true`.
  - Trong `ChangeDepartmentCommandHandler`: Thêm kiểm tra phòng ban đích phải `IsActive == true`.
- [ ] **Frontend:**
  - Đảm bảo dropdown chọn phòng ban ở modal tạo dự án và tạo nhân viên chỉ hiển thị các phòng ban đang `IsActive == true`.

---

> [!NOTE]
> Bạn hãy xem kỹ bản kế hoạch trên. Khi bạn thấy phương án hợp lý, hãy báo để tôi bắt đầu triển khai từng giai đoạn!

