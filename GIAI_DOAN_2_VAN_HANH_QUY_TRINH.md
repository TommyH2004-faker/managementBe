# TÀI LIỆU VẬN HÀNH VÀ CHUẨN HÓA QUY TRÌNH DOANH NGHIỆP (GIAI ĐOẠN 2)

> **Dự án**: Enterprise Task Management System  
> **Kiến trúc**: .NET 8 Clean Architecture (CQRS + MediatR + EF Core) & React 19 + TypeScript + Vite + CoreUI  
> **Tài liệu**: Tổng kết tính năng, luồng nghiệp vụ và hướng dẫn API Giai đoạn 2  

---

## 1. MỤC TIÊU VÀ PHẠM VI GIAI ĐOẠN 2

Giai đoạn 2 tập trung giải quyết các bài toán vận hành quy mô lớn và đảm bảo kỷ luật quy trình (Process Discipline & Security) trong doanh nghiệp:
1. **Bulk Import (Nhập hàng loạt từ Excel / CSV)**:
   - Cho phép nhập danh sách nhân sự mới tự động sinh tài khoản, kích hoạt và gán vào phòng ban/chức vụ.
   - Cho phép nhập danh sách công việc vào dự án kèm kiểm tra ràng buộc thời gian dự án (`StartDate`, `DueDate`) và tự động gán người thực hiện theo email.
   - Cung cấp API tải template mẫu chuẩn hóa (`Template_NhanVien.csv`, `Template_CongViec_{projectId}.csv`).
2. **Workflow Transition Rules (Kỷ luật luồng công việc Kanban)**:
   - **Chặn chuyển sang `Done` nếu Checklist chưa xong**: Toàn bộ đầu việc con trong checklist phải hoàn thành 100%.
   - **Chặn chuyển sang `Done` nếu Task tiền nhiệm chưa xong**: Toàn bộ dependency kiểu `FinishToStart` chưa ở trạng thái `Done` sẽ chặn hoàn thành task hiện tại.
   - **Review Approval Gateway**: Khi chuyển từ `Review` sang `Done` thông qua kéo thả hoặc API, hệ thống yêu cầu quyền kiểm duyệt (Quản trị viên hệ thống, Quản lý dự án - PM, hoặc Người tạo công việc - Reporter).
   - **API & UI Phê duyệt / Trả về**:
     - *Phê duyệt (Approve)*: Chuyển task sang cột `Done`, ghi nhật ký `TaskApproved`.
     - *Yêu cầu sửa lại (Reject)*: Bắt buộc nhập lý do, chuyển task về cột `InProgress`, ghi nhật ký `TaskRejected` và thông báo cho người thực hiện.
3. **Bảo mật tệp đính kèm & Dung lượng dự án (File Security & Quota)**:
   - **Blacklist & Whitelist định dạng file**: Chặn tuyệt đối các file thực thi và script nguy hiểm (`.exe`, `.bat`, `.cmd`, `.sh`, `.php`, `.js`, `.vbs`, `.msi`, `.dll`, `.ps1`, `.jar`), chỉ cho phép các định dạng tài liệu, hình ảnh và nén an toàn (`.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.txt`, `.csv`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.bmp`, `.zip`, `.rar`, `.7z`).
   - **Giới hạn kích thước tệp**: Tối đa 25MB cho mỗi tệp tải lên.
   - **Hạn mức lưu trữ theo dự án (Project Storage Quota)**: Tối đa 500MB tổng dung lượng tài liệu cho mỗi dự án. Khi vượt quá quota, hệ thống từ chối tải thêm và hướng dẫn dọn dẹp bộ nhớ.

---

## 2. LUỒNG NGHIỆP VỤ & SƠ ĐỒ TUẦN TỰ (MERMAID)

### 2.1. Quy trình kiểm soát chuyển trạng thái công việc (Workflow Transition Rules)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Dev
    actor PM as PM / Reporter / Admin
    participant FE as Frontend (Kanban / Modal)
    participant BE as MoveTaskCommandHandler
    participant DB as SQL Server Database

    User->>FE: Kéo thả công việc sang cột "Done"
    FE->>BE: PUT /api/v1/tasks/{id}/move
    BE->>DB: Kiểm tra Checklist của Task
    alt Còn checklist item chưa hoàn thành
        BE-->>FE: HTTP 400 - "Không thể hoàn thành: còn checklist chưa xong"
        FE-->>User: Toast thông báo lỗi & trả card về vị trí cũ
    else Checklist đã xong 100%
        BE->>DB: Kiểm tra Predecessor Dependencies (FinishToStart)
        alt Còn task phụ thuộc chưa hoàn thành
            BE-->>FE: HTTP 400 - "Không thể hoàn thành: task tiền nhiệm chưa Done"
            FE-->>User: Toast thông báo lỗi & trả card về vị trí cũ
        else Task tiền nhiệm đã Done
            alt Chuyển từ Review sang Done và User KHÔNG PHẢI PM/Reporter/Admin
                BE-->>FE: HTTP 400 - "Công việc đang chờ duyệt. Chỉ PM/Reporter mới được duyệt sang Done."
                FE-->>User: Báo lỗi phân quyền kiểm duyệt
            else Đủ điều kiện phê duyệt
                BE->>DB: Cập nhật ColumnId, Status = Done, CompletedDate = UtcNow
                BE-->>FE: HTTP 200 - Cập nhật thành công
                FE-->>User: Chuyển task sang Done & đồng bộ Realtime
            end
        end
    end
```

### 2.2. Luồng Review Approval Gateway chuyên biệt (Approve / Reject)

```mermaid
sequenceDiagram
    autonumber
    actor PM as Quản lý dự án (PM) / Reporter
    participant FE as TaskDetailModal
    participant BE as TaskController (Approve / Reject)
    participant DB as Database

    Note over FE: Task đang ở cột Review (Chờ duyệt)<br/>Banner Review Gateway hiển thị nút "Phê duyệt" & "Yêu cầu sửa lại"

    alt Phê duyệt nghiệm thu (Approve)
        PM->>FE: Bấm "Phê duyệt Hoàn thành"
        FE->>BE: POST /api/v1/tasks/{id}/review/approve
        BE->>DB: Xác thực quyền (PM, Reporter, Admin)
        BE->>DB: Chuyển cột sang Done, ghi ActivityType.TaskApproved
        BE-->>FE: HTTP 200 - "Phê duyệt thành công"
        FE-->>PM: Toast thành công & Refresh chi tiết task
    else Yêu cầu sửa đổi (Reject)
        PM->>FE: Bấm "Yêu cầu sửa lại", nhập lý do từ chối
        FE->>BE: POST /api/v1/tasks/{id}/review/reject (Body: { reason })
        BE->>DB: Xác thực quyền (PM, Reporter, Admin)
        BE->>DB: Chuyển cột sang InProgress, ghi Comment + ActivityType.TaskRejected
        BE-->>FE: HTTP 200 - "Đã yêu cầu chỉnh sửa"
        FE-->>PM: Toast thành công & chuyển cột về InProgress
    end
```

### 2.3. Quy trình Bulk Import nhân viên & công việc

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên / PM
    participant FE as ImportModal (Excel/CSV)
    participant BE as BulkImportHandler
    participant DB as SQL Database

    Admin->>FE: Bấm "Tải file mẫu"
    FE->>BE: GET /api/v1/.../import/template
    BE-->>FE: Trả về file .csv mẫu UTF-8 kèm BOM
    Admin->>FE: Chọn file dữ liệu (.csv / .xlsx) và bấm "Bắt đầu nhập"
    FE->>BE: POST /api/v1/.../import (FormData multipart)
    
    loop Duyệt từng dòng dữ liệu
        BE->>BE: Validate định dạng, trường bắt buộc, ràng buộc thời gian
        alt Dữ liệu hợp lệ
            BE->>DB: Thêm bản ghi mới (User, Profile, Task...)
            BE->>BE: Tăng successCount
        else Dữ liệu lỗi
            BE->>BE: Ghi nhận lỗi (RowNumber, Identifier, Lý do)
            BE->>BE: Tăng failedCount
        end
    end
    BE-->>FE: Trả về BulkImportResultDto (totalRows, successCount, failedCount, errors)
    alt Không có lỗi
        FE-->>Admin: Báo xanh: "Đã thêm thành công N bản ghi"
    else Có dòng lỗi
        FE-->>Admin: Hiển thị bảng chi tiết các dòng lỗi để hiệu chỉnh
    end
```

---

## 3. DANH SÁCH API ENDPOINTS MỚI CỦA GIAI ĐOẠN 2

| Method | Endpoint | Quyền hạn | Mô tả chức năng |
|---|---|---|---|
| `GET` | `/api/v1/employees/import/template` | Admin, HR | Tải xuống file CSV mẫu để nhập danh sách nhân viên |
| `POST` | `/api/v1/employees/import` | Admin, HR | Tải lên file CSV nhập hàng loạt nhân sự và tự động kích hoạt tài khoản |
| `GET` | `/api/v1/projects/{projectId}/tasks/import/template` | PM, Admin | Tải xuống file CSV mẫu nhập công việc theo dự án |
| `POST` | `/api/v1/projects/{projectId}/tasks/import` | PM, Admin | Tải lên file CSV nhập hàng loạt công việc kèm validate ngày dự án |
| `POST` | `/api/v1/tasks/{taskId}/review/approve` | PM, Reporter, Admin | Nghiệm thu và phê duyệt công việc từ Review sang Done |
| `POST` | `/api/v1/tasks/{taskId}/review/reject` | PM, Reporter, Admin | Từ chối nghiệm thu, bắt buộc lý do, chuyển về InProgress |

---

## 4. CHI TIẾT CÁC CƠ CHẾ AN TOÀN VÀ BẢO MẬT ĐÃ ĐƯỢC BỔ SUNG

### 4.1. File Security Whitelist & Storage Quota trong `CreateAttachmentHandler.cs`
- **Tập tin bị chặn (Blacklist)**: `.exe`, `.bat`, `.cmd`, `.sh`, `.php`, `.js`, `.vbs`, `.msi`, `.dll`, `.ps1`, `.jar`. Bất kỳ yêu cầu tải lên nào chứa đuôi mở rộng này đều bị từ chối ngay lập tức với lỗi `400 Bad Request`.
- **Tập tin hợp lệ (Whitelist)**: `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.txt`, `.csv`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.bmp`, `.zip`, `.rar`, `.7z`.
- **Kích thước tối đa**: 25 MB cho mỗi tập tin.
- **Project Storage Quota**: 500 MB (524,288,000 bytes) cho toàn bộ dự án. Khi tải lên tệp mới, hệ thống tính tổng dung lượng hiện tại bằng `_attachmentRepository.GetTotalStorageByProjectIdAsync(projectId)`. Nếu vượt quá quota, trả về lỗi: `"Dung lượng lưu trữ của dự án đã vượt quá giới hạn 500MB"`.

### 4.2. Workflow Rules trong `MoveTaskCommandHandler.cs`
- **Rule 1 (Checklist)**: Khi cột đích là `Done`, truy vấn `_checklistRepository.GetByTaskIdAsync(taskId)`. Nếu có bất kỳ item nào `IsCompleted == false`, trả về lỗi: `"Không thể chuyển sang Hoàn thành: Công việc này còn checklist chưa hoàn thành."`.
- **Rule 2 (Dependencies)**: Khi cột đích là `Done`, truy vấn `_dependencyRepository.GetByTaskIdAsync(taskId)`. Nếu tồn tại `dep.Type == TaskDependencyType.FinishToStart` mà task tiền nhiệm `predecessor.Status != TaskStatus.Done`, trả về lỗi: `"Không thể chuyển sang Hoàn thành: Còn công việc phụ thuộc chưa hoàn thành: {predecessor.Title}"`.
- **Rule 3 (Review Authorization)**: Nếu cột nguồn là `Review` và cột đích là `Done`, kiểm tra người thực hiện:
  - Phải là `Admin`, hoặc
  - `PM` (Project Manager) của dự án, hoặc
  - `Reporter` (Người tạo ra công việc).
  - Nếu không thỏa mãn, trả về lỗi: `"Công việc đang trong trạng thái Chờ duyệt (Review). Chỉ Quản lý dự án hoặc Người tạo công việc mới có quyền phê duyệt chuyển sang Hoàn thành."`.

---

## 5. CÁC THÀNH PHẦN FRONTEND MỚI VÀ ĐÃ CẬP NHẬT

1. **`ImportEmployeeModal.tsx`** (`src/views/employees/ImportEmployeeModal.tsx`):
   - Nút tải file mẫu trực tiếp `Template_NhanVien.csv`.
   - Khu vực chọn file với hiển thị dung lượng file.
   - Thống kê kết quả: Tổng dòng, Thành công, Lỗi.
   - Bảng hiển thị chi tiết các dòng bị lỗi để người dùng sửa lại file Excel.
   - Nút gọi mở modal tại thanh tiêu đề trang Quản lý Nhân sự `Employees.tsx`.
2. **`ImportTaskModal.tsx`** (`src/views/kanban/components/ImportTaskModal.tsx`):
   - Nút tải file mẫu công việc chuẩn dự án `Template_CongViec_{projectId}.csv`.
   - Xử lý nhập nhiều công việc cùng lúc, tự phân giải người thực hiện theo email và kiểm tra khoảng ngày bắt đầu / kết thúc so với dự án.
   - Nút gọi mở modal tại thanh công cụ Kanban `KanbanHeader.tsx` và `KanbanBoard.tsx`.
3. **`TaskDetailModal.tsx`** (`src/views/TaskDetail/components/TaskDetailModal.tsx`):
   - **Review Approval Gateway Banner**: Banner màu vàng nổi bật khi công việc ở trạng thái Review / Chờ duyệt.
   - **Nút Phê duyệt**: Duyệt nhanh công việc sang Hoàn thành.
   - **Nút Yêu cầu sửa lại**: Mở modal nhập lý do từ chối nghiệm thu, sau đó trả công việc về trạng thái Đang thực hiện kèm ghi log comment.
4. **`useKanban.ts`**:
   - Bổ sung cơ chế tự động rollback và reload board khi kéo thả vi phạm quy trình (ví dụ checklist chưa xong hoặc không đủ quyền duyệt Review), đảm bảo giao diện luôn khớp 100% với backend.

---

## 6. KẾT QUẢ KIỂM THỬ XÂY DỰNG (BUILD VERIFICATION)

- **Backend**:
  - `EnterpriseTaskManagement.API`: Build succeeded (0 errors).
  - Toàn bộ handlers, repositories và controllers mới tuân thủ nghiêm ngặt Clean Architecture.
- **Frontend**:
  - `FeManagement`: Build succeeded (0 errors, `✓ built in 31.18s`).
  - Toàn bộ modal, types và icons hoạt động chính xác không có lỗi TypeScript hay ESLint.
