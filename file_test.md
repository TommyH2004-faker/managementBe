# BẢNG TEST CHỨC NĂNG THEO VAI TRÒ

Ký hiệu: **NV1** = nhân viên là Assignee, **NV2** = nhân viên thứ hai trong dự án, **NV_Ngoai** = nhân viên ngoài dự án, **☐** = ô để tick khi đạt.

## 0. CHUẨN BỊ

| Tài khoản | Vai trò | Dùng để |
|---|---|---|
| Admin | Admin | Toàn quyền, mở lại dự án đã đóng |
| PM | Quản lý dự án (role cao) | Quản trị dự án, duyệt/từ chối |
| NV1 | Employee, thuộc dự án | Tạo task, làm Assignee, thử các thao tác bị khóa |
| NV2 | Employee, thuộc dự án | Nhận việc, test thông báo |
| NV_Ngoai | Employee, **không** thuộc dự án | Phải bị chặn mọi thao tác |

Dùng 2 trình duyệt (hoặc 1 cửa sổ ẩn danh), mở DevTools → Network để xem mã lỗi.

---

## 1. MENU VÀ GIAO DIỆN

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 1.1 | Admin / role cao | Xem Sidebar | Thấy **Nhân viên** (tab Chức vụ nằm trong đó) | | ☐ |
| 1.2 | SUPER_ADMIN | Xem Sidebar | Thấy thêm Quản lý phiên, Vai trò, Quyền, Nhật ký | | ☐ |
| 1.3 | NV1 | Xem Sidebar | **Ẩn** Nhân viên, Quản lý phiên, mục quản trị | | ☐ |
| 1.4 | NV1 | Mở `/settings` | Không có công tắc Email, chỉ có Thông báo đẩy và 3 tùy chọn thật | | ☐ |
| 1.5 | NV1 | Gõ thẳng URL `/users`, `/roles`, `/audit` | | Chuyển trang 403 / API trả `403` | ☐ |

---

## 2. DỰ ÁN: TẠO, THÀNH VIÊN, SỬA

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 2.1 | Admin/PM | Tạo dự án: PM + NV1, NV2, EndDate +30 ngày | Trạng thái `Planning`; có 4 cột Todo/InProgress/Review/Done; **PM tự có trong Thành viên** (vai trò Quản lý dự án); PM, NV1, NV2 nhận `PROJECT_MEMBER_ADDED`, người tạo thì không | | ☐ |
| 2.2 | Admin/PM | Tạo dự án trùng Mã, thiếu tên, EndDate < StartDate | | Báo lỗi validation, không tạo | ☐ |
| 2.3 | NV1 | Tạo dự án | | Ẩn nút / `403` | ☐ |
| 2.4 | PM/Admin | Thêm thành viên | Người được thêm nhận thông báo | | ☐ |
| 2.5 | PM/Admin | Gỡ NV2 khi NV2 đang có task chưa xong | Hộp thoại cảnh báo **số task sẽ bị hủy phân công**; sau xác nhận: task bị gỡ assignee, NV2 nhận `PROJECT_MEMBER_REMOVED`, Reporter/PM nhận `TASK_UNASSIGNED` | | ☐ |
| 2.6 | PM/Admin | Gỡ chính PM | | Không có nút xóa; gọi API → `400 Project.CannotRemoveManager` | ☐ |
| 2.7 | NV1 | Thêm/gỡ thành viên | | Ẩn nút; API → `403 ProjectMember.Add/RemoveForbidden` | ☐ |
| 2.8 | PM/Admin | Gia hạn EndDate thêm 10 ngày | Lưu được; thành viên (trừ người lưu) nhận **đúng 1** `PROJECT_UPDATED` có `cũ → mới` | | ☐ |
| 2.9 | PM/Admin | Đổi Quản lý dự án sang người mới | PM mới tự vào Thành viên; nhóm nhận `PROJECT_UPDATED` | | ☐ |
| 2.10 | PM/Admin | Dời StartDate dự án ra sau StartDate của task chưa xong | | `400 Project.TasksBeforeStartDate` | ☐ |
| 2.11 | PM/Admin | Rút EndDate trước DueDate của task chưa xong | | `400 Project.TasksExceedEndDate` | ☐ |
| 2.12 | NV1 | Sửa/gia hạn dự án | | Ẩn nút; API → `403 Project.UpdateForbidden` | ☐ |

---

## 3. TRẠNG THÁI DỰ ÁN

Giá trị thật: `Planning(1) → Active(2) ↔ OnHold(3) → Completed(4) / Cancelled(5)`, mở lại → `Active`.

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 3.1 | PM/Admin | `Planning → Active` | Đổi được; thành viên nhận `PROJECT_STATUS_CHANGED` | | ☐ |
| 3.2 | PM/Admin | `Active → OnHold` | Kanban hiện banner chỉ đọc cho **cả PM, Admin, NV1**: khóa tạo, import, kéo thả, xóa; PM/Admin vẫn sửa dự án và quản lý thành viên | API tạo/sửa/kéo → `400 Project.OnHoldBlocked` | ☐ |
| 3.3 | PM | `OnHold → Active` | Mở lại được | | ☐ |
| 3.4 | PM/NV1 | Dự án `Active` nhưng **quá EndDate**: tạo task, import | | `400 Task.ProjectExpired` | ☐ |
| 3.5 | NV1/PM | Cùng trường hợp 3.4: kéo task tồn đọng sang Review/Done | Vẫn kéo được | | ☐ |
| 3.6 | PM/Admin | Cùng trường hợp 3.4: gia hạn EndDate | Gia hạn được | | ☐ |
| 3.7 | PM | Bấm Hoàn thành khi còn task chưa Done (không force) | | `400 Project.IncompleteTasksExist` nêu số task | ☐ |
| 3.8 | PM/Admin | Hoàn thành với `force = true` | Thành công; ghi số task tồn đọng vào Hoạt động và Nhật ký kiểm toán | | ☐ |
| 3.9 | Mọi role | Mọi thao tác khi `Completed`/`Cancelled` | | Khóa hết, `Project.ClosedBlocked` | ☐ |
| 3.10 | **PM** | Mở lại dự án đã đóng | | `403 ReopenRequiresAdmin` | ☐ |
| 3.11 | **Admin** | Mở lại dự án đã đóng | Về `Active`, mở khóa Kanban | | ☐ |
| 3.12 | NV1 | Đổi trạng thái | | Ẩn nút; `403 Project.StatusChangeForbidden` | ☐ |

---

## 4. TẠO TASK VÀ WIP

Đặt `WipLimit = 2` cho cột Todo trước khi test.

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 4.1 | PM | Tạo task ở Todo, gán NV1, hạn +5 ngày | NV1 nhận **1** `TASK_ASSIGNED` (không có thêm `TASK_CREATED`); NV2 nhận `TASK_CREATED` | | ☐ |
| 4.2 | NV1 | Tạo task, tự gán mình hoặc NV2 | Tạo được | | ☐ |
| 4.3 | Mọi role | Tạo trực tiếp ở cột Done | Cột Done ẩn nút `+ Thêm` | API → `400 Task.CannotCreateDirectlyInDone` | ☐ |
| 4.4 | PM/NV1 | DueDate < StartDate | | `Task.InvalidDateRange` | ☐ |
| 4.5 | PM/NV1 | DueDate ở quá khứ | | `Task.DueDateInPast` | ☐ |
| 4.6 | PM/NV1 | StartDate trước StartDate dự án | | `Task.StartDateBeforeProject` | ☐ |
| 4.7 | PM/NV1 | DueDate sau EndDate dự án | | `Task.DueDateAfterProject` | ☐ |
| 4.8 | PM/NV1 | Gán người ngoài dự án | | `400 Task.InvalidAssignee` | ☐ |
| 4.9 | NV_Ngoai | Mở Kanban / tạo / sửa / kéo / comment | | `403 Project.AccessDenied` | ☐ |
| 4.10 | PM/NV1 | Cột Todo đã `2/2`, tạo thêm hoặc kéo vào | Tiêu đề cột hiện `2/2` | `400 Task.WipLimitExceeded`; kéo đổi thứ tự trong cùng cột vẫn được | ☐ |

---

## 5. IMPORT CSV

Chuẩn bị: cột Todo còn đúng 2 chỗ trống. File mẫu (lưu UTF-8, thay `<email_NV2>` bằng email thật):

```csv
Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour,AssigneeEmails
Import Hop Le 1,Mo ta 1,High,2026-11-26,2026-11-30,3,6,<email_NV2>
Import Hop Le 2,Mo ta 2,Medium,2026-11-26,2026-11-30,2,4,<email_NV2>
Import Hop Le 1,Trung tieu de trong file,Low,2026-11-26,2026-11-30,1,2,<email_NV2>
Import Qua Khu,Han chot trong qua khu,Medium,2026-11-01,2026-11-05,1,2,<email_NV2>
Import Ngoai Du An,Email khong phai thanh vien,Low,2026-11-26,2026-11-30,1,2,khong_ton_tai@test.local
Import Vuot WIP,Bi chan do WIP da day,High,2026-11-26,2026-11-30,2,4,<email_NV2>
```

| Dòng | Nội dung | Kết quả mong đợi |
|---|---|---|
| 1 | `Import Hop Le 1` | Thành công |
| 2 | `Import Hop Le 2` | Thành công |
| 3 | Trùng tiêu đề với dòng 1 | `Task.DuplicateInFile` |
| 4 | Hạn chót trong quá khứ | `Task.DueDateInPast` |
| 5 | Email không thuộc dự án | `Task.InvalidAssignee` |
| 6 | Vượt WIP (đã đầy 2 chỗ) | `Task.WipLimitExceeded` |

| ID | Kiểm tra | Kết quả đúng | Đạt |
|---|---|---|---|
| 5.1 | Kết quả import | 2 dòng thành công, 4 dòng lỗi có số dòng + mã lỗi; dòng lỗi không làm hỏng dòng đúng | ☐ |
| 5.2 | Thông báo NV2 | **1** `TASK_IMPORTED` gộp ("được giao 2 công việc") | ☐ |
| 5.3 | Thông báo PM (khi người import là NV1) | **1** thông báo tổng hợp | ☐ |
| 5.4 | NV_Ngoai, hoặc dự án `OnHold`/`Completed`/quá hạn | Bị chặn ngay, không đọc file | ☐ |

---

## 6. SỬA CHI TIẾT TASK

Chuẩn bị: task do PM tạo, giao NV1 (PM là Reporter, NV1 là Assignee).

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 6.1 | NV1 | Mở chi tiết | **Khóa chỉ đọc** 5 trường: Tiêu đề, Mô tả, Ưu tiên, Ngày bắt đầu, Hạn chót | API → `403 Task.FieldUpdateForbidden` | ☐ |
| 6.2 | NV1 | Comment, checklist, đính kèm, worklog, kéo cột | Làm bình thường | | ☐ |
| 6.3 | PM/Reporter/Admin | Đổi **Ưu tiên và Hạn chót** cùng lúc, Lưu | Assignee nhận **đúng 1** `TASK_UPDATED` (ưu tiên Cao), hiện `cũ → mới` theo giờ VN, không có "(UTC)" | | ☐ |
| 6.4 | NV1 (là Reporter) | Gia hạn DueDate của task đã quá hạn | | `403 Task.DueDateLocked` | ☐ |
| 6.5 | PM/Admin | Gia hạn DueDate của task đã quá hạn | Gia hạn được | | ☐ |

---

## 7. DEPENDENCY VÀ SUBTASK

Chuẩn bị: Task A (NV1, hạn +5 ngày), Task B (NV2, bắt đầu +6, hạn +10).

| ID | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|
| 7.1 | B phụ thuộc A (A.DueDate ≤ B.StartDate) | Thành công; NV1 và NV2 nhận `TASK_DEPENDENCY_CHANGED` | | ☐ |
| 7.2 | B phụ thuộc A nhưng A.DueDate > B.StartDate | | `Dependency.InvalidSchedule` | ☐ |
| 7.3 | Phụ thuộc chính mình, hoặc tạo vòng A→B rồi B→A | | `Dependency.Self` / `Dependency.Circular` | ☐ |
| 7.4 | A còn ở Todo, kéo B sang InProgress / Review / Done | | `400 Task.PredecessorIncomplete` (nêu tên task) | ☐ |
| 7.5 | A xong (Done), kéo B sang InProgress → Review | Kéo bình thường | | ☐ |
| 7.6 | Sửa ngày A trễ hơn B.StartDate, hoặc B.StartDate sớm hơn A.DueDate | | `Task.DependencyDateConflict` | ☐ |
| 7.7 | Task con hạn > hạn Task cha | | `Task.SubtaskExceedsParentDueDate` | ☐ |
| 7.8 | Rút hạn Task cha sớm hơn Task con | | `Task.ParentDueDateBeforeSubtask` | ☐ |
| 7.9 | Duyệt Task cha sang Done khi con chưa Done | | `Task.SubtasksIncomplete` | ☐ |

---

## 8. KÉO THẢ VÀ NGHIỆM THU (NHÓM QUAN TRỌNG NHẤT)

| ID | Role | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|---|
| 8.1 | NV1 **và** Admin | Kéo thẳng Todo/InProgress → Done | | Bị chặn cả hai: `Task.MustPassReviewBeforeDone` | ☐ |
| 8.2 | NV1 | Tự tạo → tự gán → InProgress → Review → thử Done | | Ẩn nút Phê duyệt; `403 Task.SelfApprovalForbidden` | ☐ |
| 8.3 | PM/Admin | Duyệt task ở 8.2 | Thành công; NV1 nhận **đúng 1** `TASK_APPROVED` (không có `TASK_MOVED`) | | ☐ |
| 8.4 | PM/Admin | Tự tạo, tự làm, tự duyệt | Được, nhưng Hoạt động ghi **"Tự duyệt hoàn thành công việc (Admin/PM)"** | | ☐ |
| 8.5 | NV1 (Assignee, task do PM giao, đang Review) | Kéo sang Done | | Ẩn nút; `403 Task.ReviewApprovalRequired` | ☐ |
| 8.6 | PM | Duyệt khi checklist mới xong 1/2 | | `Task.ChecklistIncomplete` | ☐ |
| 8.7 | PM | Duyệt khi checklist 2/2 | Thành công | | ☐ |
| 8.8 | PM/Reporter | Từ chối với lý do 3 ký tự | | `Task.RejectReasonTooShort` | ☐ |
| 8.9 | PM/Reporter | Từ chối với lý do ≥ 5 ký tự | Task về InProgress; NV1 nhận **đúng 1** `TASK_REJECTED` kèm lý do (không có `TASK_MOVED`) | | ☐ |
| 8.10 | PM | Từ chối task **không** ở Review | | `Task.NotInReviewStatus` | ☐ |
| 8.11 | NV1 (Assignee) | Bấm Từ chối | | Ẩn nút / `403` | ☐ |
| 8.12 | NV1 | Kéo task từ Done về InProgress | | `403 Task.ReopenFromDoneForbidden` | ☐ |
| 8.13 | PM / Admin / Reporter | Kéo task từ Done về InProgress | Mở lại được | | ☐ |

---

## 9. THÔNG BÁO VÀ CÀI ĐẶT

| ID | Thao tác | Kết quả đúng | Đạt |
|---|---|---|---|
| 9.1 | NV1 tắt cả 3 công tắc trong `/settings`, Lưu, F5 | Trạng thái giữ nguyên | ☐ |
| 9.2 | PM đổi tên dự án, rồi comment `@NV1` | NV1 **không nhận** (đã tắt) | ☐ |
| 9.3 | PM giao task mới cho NV1, rồi từ chối task của NV1 | NV1 **vẫn nhận** (nhóm bắt buộc: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_IMPORTED`) | ☐ |
| 9.4 | Tạo task giao NV1 hạn trong 2–5 giờ, và 1 task đã quá hạn; bật lại Nhắc hạn, đợi ≤ 60 giây | Nhận `TASK_DUE_SOON` / `TASK_OVERDUE`, giờ dạng `dd/MM/yyyy HH:mm`, không có "(UTC)" | ☐ |
| 9.5 | Đợi thêm 60 giây | **Không** bắn lặp | ☐ |
| 9.6 | PM reply bình luận của NV1 có gắn `@NV1` | NV1 chỉ nhận **1** thông báo | ☐ |

---

## 10. WEB PUSH (TÙY CHỌN, LÀM SAU CÙNG)

Điều kiện: đã nạp VAPID (`WebPush:PublicKey`, `PrivateKey`, `Subject`), chạy HTTPS hoặc `localhost`, trình duyệt chưa chặn thông báo.

| ID | Thao tác | Kết quả đúng | Nếu sai/bị chặn | Đạt |
|---|---|---|---|---|
| 10.1 | NV1 bật Thông báo đẩy trên Chrome và Edge, bấm Gửi thử | Cả hai nổ thông báo; `/settings` báo 2 thiết bị | | ☐ |
| 10.2 | Đóng hết tab Chrome (để chạy nền), PM giao việc cho NV1, bấm vào thông báo | Thông báo hệ điều hành hiện; bấm mở đúng task | | ☐ |
| 10.3 | NV1 Logout trên Chrome (Network có `unsubscribe` trước `logout`), PM giao việc | NV1 **không** nhận push trên Chrome đó | | ☐ |
| 10.4 | NV2 đăng nhập cùng Chrome, PM giao việc cho NV1 và NV2 | **Chỉ NV2** nhận push, không hỏi lại xin quyền | | ☐ |
| 10.5 | NV2 Logout, NV1 đăng nhập lại cùng Chrome | NV1 nhận lại push, không bị hỏi xin quyền lần nữa | | ☐ |
| 10.6 | Gọi `GET /api/push/public-key` khi chưa đăng nhập | | `401` | ☐ |
| 10.7 | NV1 gọi `unsubscribe` bằng Endpoint của NV2 | | `403 Push.UnsubscribeForbidden` | ☐ |
| 10.8 | Chrome đặt Notifications = Block, tải lại `/settings` | Công tắc Push bị khóa, hiện hướng dẫn mở khóa | | ☐ |

---

## 11. BẢNG TỔNG NGHIỆM THU THEO VAI TRÒ

| Chức năng | Admin / PM | Employee | NV_Ngoai |
|---|---|---|---|
| Menu Nhân viên | Thấy | Ẩn | Ẩn |
| Tạo dự án | Được (PM tự vào Thành viên) | `403` | `403` |
| Thêm/gỡ thành viên | Được, không gỡ được PM | Ẩn nút, `403` | `403` |
| Sửa/gia hạn dự án | Được | Ẩn nút, `403` | `403` |
| Đổi trạng thái dự án | Được; **chỉ Admin được Reopen** | Ẩn nút, `403` | `403` |
| Dự án `OnHold`/`Completed` | OnHold vẫn quản trị được; Completed khóa hết | Kanban chỉ đọc | `403` |
| Tạo task / Import | Được (trừ cột Done, quá hạn, vượt WIP) | Được trong dự án của mình, cùng giới hạn | `403` |
| Sửa 5 trường task | Được | Assignee: khóa, `403` | `403` |
| Kéo thẳng sang Done | Bị chặn | Bị chặn | `403` |
| Duyệt Review → Done | Được (tự duyệt có ghi vết) | Chỉ khi là Reporter **và không phải Assignee** | `403` |
| Từ chối (lý do ≥ 5 ký tự) | Được | Chỉ Reporter | `403` |
| Mở lại task từ Done | Được | Assignee thường `403` | `403` |

---

## THỨ TỰ NÊN TEST

1. **8.1, 8.2, 2.7** (ba lỗ hổng nghiêm trọng nhất).
2. **Luồng hằng ngày** (2.1, 4.1, 4.2, 8.3, 8.9) để chắc chức năng cũ không bị hỏng.
3. **Quy tắc dự án** (nhóm 3, 4, 5, 6, 7).
4. **Thông báo** (nhóm 9).
5. **Web Push** (nhóm 10), bỏ qua nếu không dùng.

Khi báo lỗi, ghi: `ID | Đạt/Không | Mã lỗi ở tab Network | Ảnh chụp`.