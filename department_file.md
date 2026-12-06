# Kế hoạch Tổng thể (Master Plan): Chuẩn hóa 3 Hạng mục Hệ thống MH EPM

Tài liệu này tổng hợp đầy đủ kết quả rà soát thực trạng và phương án thiết kế chuẩn nhất cho **cả 3 vấn đề** để bạn duyệt một lần trước khi triển khai code:

1. **Vấn đề 1:** Chuẩn hóa luồng **Phòng ban → Quản lý → Dự án → Thành viên bắt buộc**.
2. **Vấn đề 2:** Tinh giản **UI/UX trang Lịch công việc (Calendar)** & chuẩn hóa **100% Icon gọi từ thư viện** (loại bỏ hoàn toàn emoji/ký tự gán cứng).
3. **Vấn đề 3:** Đồng bộ **1 cơ chế Phân trang duy nhất** cho toàn bộ các bảng (Table) và trang danh sách (Page) trong hệ thống.

---

## PHẦN 1: Chuẩn hóa Luồng Phòng ban → Quản lý → Dự án → Thành viên bắt buộc

### 1.1. Lỗ hổng hiện tại trong code
- **Tạo/Sửa Phòng ban bỏ quên Quản lý:** Thực thể [Department.cs](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Domain/Entities/Organization/Department.cs#L37-L76) đã có `ManagerUserId`, nhưng [CreateDepartmentCommand.cs](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Department/command/Create/CreateDepartmentCommand.cs) thiếu tham số này (luôn lưu `null`), còn [UpdateDepartmentCommandHandler.cs](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Application/Handle/Department/command/Update/UpdateDepartmentCommandHandler.cs#L85-L92) có nhận `ManagerId` nhưng quên không gán vào entity. Giao diện [DepartmentModal.tsx](file:///D:/FeManagement/src/views/departments/DepartmentModal.tsx) chưa có ô chọn Trưởng phòng và [DepartmentContent.tsx](file:///D:/FeManagement/src/views/departments/DepartmentContent.tsx) chưa hiển thị Trưởng phòng.
- **Đứt gãy 3 nơi lưu Quản lý:** `Departments.ManagerUserId`, bảng `DepartmentMembers (Role = Head)` và bộ lọc tạo dự án ở [Projects.tsx](file:///D:/FeManagement/src/views/projects/Projects.tsx#L248-L265) (`positionName === 'MANAGER'`) không đồng bộ. Nếu chức danh tiếng Việt là `"Trưởng phòng"` thay vì `"MANAGER"`, ô chọn Quản lý dự án bị rỗng hoàn toàn.
- **Tạo Dự án chưa tự điền Quản lý & chưa khóa cứng Member trên UI:** Chọn Phòng ban trên [ProjectCreateDrawer.tsx](file:///D:/FeManagement/src/views/projects/components/ProjectCreateDrawer.tsx) đang xóa trắng `managerId` thay vì tự điền Trưởng phòng; danh sách Thành viên chưa ghim cố định Quản lý ở trạng thái bắt buộc.

### 1.2. Phương án chuẩn đề xuất

```mermaid
flowchart LR
    D["1. Tạo / Sửa Phòng ban<br/>Chọn Trưởng phòng (ManagerUserId)"] --> S["2. Đồng bộ tự động 2 chiều<br/>Departments.ManagerUserId<br/><=> DepartmentMembers (Head)"]
    S --> P["3. Tạo Dự án chọn Phòng ban<br/>Tự điền sẵn Trưởng phòng làm PM<br/>(Bỏ lọc cứng 'MANAGER')"]
    P --> M["4. Thành viên Dự án BẮT BUỘC<br/>Khóa cứng PM + Trưởng phòng làm Member<br/>+ Tích chọn thêm thành viên tùy ý"]
```

1. **Khi Tạo / Sửa Phòng ban:**
   - Cho phép chọn **Trưởng phòng / Quản lý (`ManagerUserId`)** ngay trong `DepartmentModal.tsx` (có ô tìm kiếm nhanh nhân sự; vẫn cho phép để trống tạm nếu phòng mới lập chưa tuyển người; mặc định bật sẵn `Hoạt động = true`).
   - **Đồng bộ 2 chiều 1 nguồn sự thật ở Backend:** Gán/đổi `ManagerUserId` khi Tạo/Sửa phòng ban sẽ tự động thêm/nâng nhân sự đó thành `Head` trong `DepartmentMembers` (và chuyển `Head` cũ về `Member`). Ngược lại, đổi `Head` trong modal Thành viên phòng ban cũng tự cập nhật `Departments.ManagerUserId`.
   - Trả thêm `ManagerName` trong `DepartmentResponse` để hiển thị cột **Trưởng phòng** ngay trên bảng Phòng ban.
2. **Khi Tạo Dự án cho Phòng ban:**
   - Chọn `Phòng ban` → tự động điền ngay Trưởng phòng (`department.managerUserId`) làm `Quản lý dự án` mặc định; danh sách ứng viên Quản lý lấy nhân sự active của phòng đó (ưu tiên Trưởng/Phó phòng lên đầu, bỏ lọc cứng `'MANAGER'`).
   - **Quản lý bắt buộc là Member dự án:** Trên UI `ProjectCreateDrawer.tsx`, Quản lý dự án (và Trưởng phòng chủ quản) được ghim đầu danh sách với trạng thái **`checked + disabled` ("Bắt buộc - Quản lý")**, bên dưới tích chọn thêm ai tùy ý. Ở Backend `CreateProjectCommandHandler.cs`, tự động thêm cả `Project.ManagerId` và `Department.ManagerUserId` vào `ProjectMembers`.

---

## PHẦN 2: Tinh giản UI/UX Trang Lịch Công việc & Chuẩn hóa 100% Vector Icon

### 2.1. Chẩn đoán vấn đề hiện tại
- **Thẻ công việc trong ô ngày quá tải thông tin:** Nhồi cùng lúc tiêu đề, dự án, chữ `Bắt đầu/Hạn chót`, chuông, chữ viết tắt và 2 badge màu (`Trạng thái` + `Ưu tiên`) khiến lưới 30 ngày chi chít mảng màu.
- **Toolbar bày dàn trải 16 nút/ô lọc trên 2 hàng**, còn cột `CalendarSidePanel` chiếm cứng 25% chiều ngang làm hẹp lưới 7 ngày.
- **Còn ký tự/emoji gán cứng trong chuỗi JSX** (`✨`, `📌`, `⚠️`, `→`, `↔`, `✓`, `×`) thay vì gọi Component Icon chuẩn từ thư viện.

### 2.2. Thiết kế tinh giản & Quy tắc Icon thống nhất
> [!IMPORTANT]
> - **Loại bỏ 100% emoji và ký tự đặc biệt gán cứng** (`✨`, `📌`, `⚠️`, `→`, `↔`, `✓`, `×`, `&laquo;`, `&raquo;`).
> - **100% icon gọi từ thư viện có sẵn trong `package.json`**: dùng thống nhất `@coreui/icons-react` (`<CIcon />`) và `lucide-react` (`<Sparkles />`, `<SlidersHorizontal />`, `<BellRing />`, `<ArrowRight />`, `<Check />`, `<X />`, `<ChevronLeft />`, `<ChevronRight />`).

1. **4 thẻ thống kê đầu trang (`CalendarSummaryBar.tsx`):** Thiết kế phẳng, sạch đồng bộ với `DashboardStatCard` (nền trắng `border-0 shadow-sm`, hộp icon `44x44px` nền nhạt, số đếm rõ, bỏ chữ phụ rườm rà).
2. **Thanh công cụ 1 dòng duy nhất (`CalendarToolbar.tsx`):**
   - Trái: `<` **Tháng/Tuần** `>` + `Hôm nay`.
   - Giữa: Nút chuyển chế độ xem dạng Segmented (`Tuần | Tháng | Lịch biểu | Theo người`).
   - Phải: Chọn nhanh `Dự án` + nút **`Bộ lọc`** (gom *Phạm vi*, *Thành viên*, *Trạng thái*, *Ưu tiên*, *Gồm việc tôi tạo* vào 1 Popover gọn gàng kèm số đếm `Bộ lọc (2)`) + nút **`Tổng hợp AI`** (`<Sparkles />`) + **`Tạo việc`**.
3. **Lưới lịch Full 100% (12/12 cột) & Thẻ công việc tối giản:**
   - Bỏ cột `SidePanel` cố định bên phải (chuyển thành ngăn trượt `COffcanvas` chỉ mở khi bấm thẻ KPI *Chưa xếp lịch* / *Quá hạn*).
   - Mỗi thẻ việc trên ô ngày chỉ giữ **1 dòng thanh mảnh**: viền trái `3px` theo màu trạng thái + chấm tròn nhỏ báo ưu tiên + **Tiêu đề việc** + avatar tròn `20px` góc phải (nút chuông nhắc việc chỉ hiện khi hover cho PM/Admin hoặc trong `TaskPeekModal`).

---

## PHẦN 3: Kiểm toán Toàn hệ thống & Đồng bộ 1 Cơ chế Phân trang Duy nhất

### 3.1. Kết quả kiểm tra toàn bộ 18 Bảng / Trang danh sách hiện tại

Hiện hệ thống đang bị phân mảnh nghiêm trọng: **8 trang/bảng hoàn toàn chưa có phân trang** (trong đó trang `/projects` bị lỗi ẩn mất các dự án từ số 13 trở đi!), và **10 trang còn lại tự viết tới 8 kiểu phân trang khác nhau** (chỗ tiếng Anh `Previous/Next`, chỗ chỉ có nút `Trước/Sau` không có số trang, chỗ không chọn được `pageSize`, chỗ ẩn mất tổng số dòng):

| STT | Trang / Bảng dữ liệu | File Frontend hiện tại | Trạng thái Backend | Thực trạng Phân trang hiện tại | Hành động cần sửa |
|---:|---|---|---|---|---|
| 1 | **Dự án (`/projects` — Grid & List)** | [Projects.tsx](file:///D:/FeManagement/src/views/projects/Projects.tsx#L500-L541) | Đã có `PagedList` (`pageSize=12`) | **LỖI NẶNG:** BE phân trang nhưng FE quên vẽ thanh phân trang → **mất sạch dự án từ thứ 13 trở đi!** | Gắn `<AppPagination />` chuẩn (hỗ trợ cả Grid & List) |
| 2 | **Nhân viên (`/employees` — Bảng chính & Bảng chờ duyệt)** | [Employees.tsx](file:///D:/FeManagement/src/views/employees/Employees.tsx) | Trả mảng phẳng `List<EmployeeResponseDto>` | **Chưa có phân trang** | Thêm endpoint/query phân trang `PagedList` ở BE + gắn `<AppPagination />` |
| 3 | **Chức vụ (`/positionuser` & Tab trong Nhân viên)** | [PositonRoleUser.tsx](file:///D:/FeManagement/src/views/PositionPage/PositonRoleUser.tsx) | Trả mảng phẳng | **Chưa có phân trang** (chỉ có `PositionTableFooter` đếm tổng) | Thêm phân trang `PagedList` ở BE + thay Footer cũ bằng `<AppPagination />` |
| 4 | **Quản lý người dùng (`/users`)** | [UserPage.tsx](file:///D:/FeManagement/src/views/UserDetailPage/UserPage.tsx) | Trả mảng phẳng | **Chưa có phân trang** (chỉ có `UserTableFooter` đếm tổng) | Thêm phân trang `PagedList` ở BE + thay Footer cũ bằng `<AppPagination />` |
| 5 | **Thùng rác (`/recycle-bin` — Tab Dự án & Tab Công việc)** | [RecycleBinPage.tsx](file:///D:/FeManagement/src/views/recycleBin/RecycleBinPage.tsx) | Trả 2 mảng phẳng | **Chưa có phân trang** | Bổ sung phân trang chuẩn + gắn `<AppPagination />` cho từng Tab |
| 6 | **Thành viên dự án (`/projects/:id/members`)** | [ProjectMembers.tsx](file:///D:/FeManagement/src/views/ProjectDetail/tabs/ProjectMembers.tsx) | Trả danh sách thành viên dự án | **Chưa có phân trang** | Gắn `useClientPagination` + `<AppPagination />` |
| 7 | **Thành viên phòng ban (Modal Quản lý TV)** | [DepartmentMembersModal.tsx](file:///D:/FeManagement/src/views/departments/DepartmentMembersModal.tsx) | Trả danh sách thành viên phòng | **Chưa có phân trang** | Gắn `useClientPagination` + `<AppPagination />` |
| 8 | **Tệp tài liệu dự án (`/projects/:id/files`)** | [ProjectFiles.tsx](file:///D:/FeManagement/src/views/ProjectDetail/tabs/ProjectFiles.tsx) | Danh sách tệp theo dự án | **Chưa có phân trang** | Gắn `useClientPagination` + `<AppPagination />` |
| 9 | **Các bảng trong Báo cáo (`/reports` — 4 tab bảng)** | [Reports.tsx](file:///D:/FeManagement/src/views/reports/Reports.tsx) | Dữ liệu tổng hợp báo cáo | **Chưa có phân trang** (bảng dài tràn trang) | Gắn `useClientPagination` + `<AppPagination />` (khi xuất Excel/PDF vẫn xuất đủ 100% dòng) |
| 10 | **Lịch biểu Calendar (`Agenda` khi nhiều ngày/việc)** | [CalendarAgendaView.tsx](file:///D:/FeManagement/src/views/calendar/components/CalendarAgendaView.tsx) | Theo khoảng ngày | **Chưa có phân trang** khi xem cả tháng dài | Gắn `useClientPagination` + `<AppPagination />` gọn dưới danh sách Lịch biểu |
| 11 | **Phòng ban (`/departments`)** | [DepartmentPagination.tsx](file:///D:/FeManagement/src/views/departments/DepartmentPagination.tsx) | Đã có `PagedList` | Kiểu riêng #1 (chữ tiếng Anh `Previous/Next`, thiếu dấu `…`) | Xóa file riêng → dùng chung `<AppPagination />` |
| 12 | **Công việc (`/tasks` & `/projects/:id/tasks`)** | [TaskListPage.tsx](file:///D:/FeManagement/src/views/tasks/TaskListPage.tsx#L627-L653) | Đã có `PagedList` | Kiểu riêng #2 (chỉ có 2 nút `Trước/Sau`, không số trang, không chọn `pageSize`) | Xóa code inline → dùng chung `<AppPagination />` |
| 13 | **Tệp hệ thống (`/files`)** | [FilePagination.tsx](file:///D:/FeManagement/src/views/files/components/FilePagination.tsx) | Đã có `PagedList` | Kiểu riêng #3 (chỉ 2 nút `Trước/Sau`, không chọn `pageSize`) | Xóa file riêng → dùng chung `<AppPagination />` |
| 14 | **Vai trò (`/roles`)** | [RolePagination.tsx](file:///D:/FeManagement/src/views/RolePage/components/RolePagination.tsx) | Đã có `PagedList` | Kiểu riêng #4 (thiếu chọn `pageSize`, thiếu dấu `…`) | Xóa file riêng → dùng chung `<AppPagination />` |
| 15 | **Quyền (`/permissions`)** | [PermissionPage.tsx](file:///D:/FeManagement/src/views/PermissionPage/PermissionPage.tsx#L161-L202) | Đã có `PagedList` | Kiểu riêng #5 (vẽ tất cả số trang không rút gọn `…`, căn giữa lệch chuẩn) | Xóa code inline → dùng chung `<AppPagination />` |
| 16 | **Nhật ký hoạt động (`/activities`)** | [LogPagination.tsx](file:///D:/FeManagement/src/views/activities/common/LogPagination.tsx) | Đã có `PagedList` | Kiểu riêng #6 (dùng ký tự `&lsaquo;`, không chọn `pageSize`) | Xóa file riêng → dùng chung `<AppPagination />` |
| 17 | **Nhật ký kiểm toán (`/audit`)** | [AuditLogsPage.tsx](file:///D:/FeManagement/src/views/audit/AuditLogsPage.tsx) | Đã có `PagedList` | Dùng chung `LogPagination` (thiếu chọn `pageSize`) | Chuyển sang dùng chung `<AppPagination />` |
| 18 | **Thông báo (`/notifications`) & Phiên (`/sessions`)** | [NotificationPagination.tsx](file:///D:/FeManagement/src/views/NotificationPage/components/NotificationPagination.tsx), [SessionPagination.tsx](file:///D:/FeManagement/src/views/pages/SessionManagement/components/SessionPagination.tsx) | Đã có `PagedList` | Kiểu riêng #7 & #8 (`&laquo;`, thiếu chọn `pageSize`) | Xóa 2 file riêng → dùng chung `<AppPagination />` |

---

### 3.2. Thiết kế Cơ chế Phân trang Hợp nhất Duy nhất (`AppPagination` + `PagedList<T>`)

> [!TIP]
> **Đảm bảo tương thích ngược 100% cho các Dropdown chọn dữ liệu:**
> Ở Backend, các endpoint đang phục vụ Dropdown chọn nhanh (như chọn nhân viên vào dự án, chọn chức vụ trong modal...) sẽ **giữ nguyên hành vi trả danh sách chọn khi không truyền `pageNumber`**, đồng thời bổ sung endpoint/nhánh truy vấn phân trang chuẩn trả `PagedList<T>` (`GET /api/v1/employees/paged`, `GET /api/v1/positions/paged`, `GET /api/users/paged`, `GET /api/v1/recycle-bin/paged`) cho các trang Bảng quản trị. Nhờ vậy không một Modal hay bộ lọc nào bị ảnh hưởng!

1. **Chuẩn hóa 1 Component UI duy nhất: `src/components/common/AppPagination.tsx`**
   - **Bố cục trái:** `"Hiển thị {from}–{to} trong tổng số {totalCount} {unitLabel}"` + Dropdown chọn số dòng mỗi trang (`10`, `20`, `50`, `100` — hoặc `12`, `24`, `48` cho trang dạng lưới thẻ như Dự án). Luôn hiển thị thanh chân bảng gọn gàng ngay cả khi `totalPages === 1` để mọi bảng trong hệ thống đồng bộ khung nhìn.
   - **Bố cục phải:** Dãy số trang thông minh tự rút gọn bằng `…` (`1 … 4 [5] 6 … 25`) kèm nút Đầu trang / Trước / Sau / Cuối trang sử dụng **100% Vector Icon từ `lucide-react`** (`ChevronsLeft`, `ChevronLeft`, `ChevronRight`, `ChevronsRight`).
2. **Chuẩn hóa 2 Hook điều khiển thống nhất tại `src/hooks/usePagination.ts`:**
   - `useServerPagination`: chuẩn hóa state `(page, pageSize, setPage, setPageSize, resetToFirstPage)` cho tất cả các trang phân trang từ Server (tự động đưa về trang 1 khi lọc/tìm kiếm, tự lùi trang nếu xóa hết dòng ở trang cuối).
   - `useClientPagination(items, defaultPageSize)`: cắt trang tự động chuẩn xác cho các bảng dữ liệu theo ngữ cảnh con (Thành viên dự án, Thành viên phòng ban, Tệp dự án, Bảng chi tiết trong Báo cáo — đảm bảo xuất Excel/PDF của Báo cáo vẫn lấy trọn bộ `items` gốc 100%).
3. **Dọn dẹp triệt để:** Xóa bỏ toàn bộ **8 file component phân trang rời rạc cũ** sau khi tất cả 18 trang/bảng đã chuyển sang `<AppPagination />`.

---

## PHẦN 4: Lộ trình Triển khai Tuần tự (Khi bạn duyệt)

1. **Giai đoạn 1 — Backend (Phòng ban – Dự án & API Phân trang còn thiếu):**
   - Hoàn thiện gán & đồng bộ 2 chiều Quản lý Phòng ban (`CreateDepartment`, `UpdateDepartment`, `DepartmentMembers`, `GetAllDepartment`).
   - Hoàn thiện ràng buộc Thành viên bắt buộc khi tạo Dự án (`CreateProjectCommandHandler`).
   - Bổ sung truy vấn phân trang `PagedList<T>` cho Nhân viên, Chức vụ, Người dùng và Thùng rác + chạy Unit Test Backend.
2. **Giai đoạn 2 — Hệ thống Phân trang Hợp nhất (`AppPagination`) trên toàn bộ 18 Bảng/Trang:**
   - Xây dựng `AppPagination.tsx` + `usePagination.ts` (100% vector icon chuẩn).
   - Áp dụng đồng bộ lên cả 18 bảng/trang (sửa ngay lỗi mất trang ở `/projects`, thêm phân trang cho `/employees`, `/positionuser`, `/users`, `/recycle-bin`, `ProjectMembers`, `DepartmentMembersModal`, `ProjectFiles`, `Reports`, và thay thế toàn bộ 8 file phân trang cũ).
3. **Giai đoạn 3 — Frontend Phòng ban & Tạo Dự án:**
   - Cập nhật `DepartmentModal`, `DepartmentContent` (chọn & hiển thị Trưởng phòng) và `Projects.tsx` + `ProjectCreateDrawer.tsx` (tự điền Trưởng phòng, khóa bắt buộc Quản lý làm thành viên dự án).
4. **Giai đoạn 4 — Tinh giản UI/UX Calendar & Chuẩn hóa 100% Vector Icon:**
   - Tối giản thẻ việc trên ô lịch, gom gọn Toolbar 1 dòng + Popover lọc, mở rộng lưới lịch full 12 cột + Drawer việc chưa xếp lịch, và xóa sạch mọi emoji/ký tự gán cứng trên toàn bộ các file liên quan.
5. **Giai đoạn 5 — Kiểm thử Toàn diện:**
   - Chạy `dotnet test -c Release`, `npx tsc --noEmit` và `npm run build` xác nhận 0 lỗi trên cả Backend và Frontend.
