# VAI TRÒ
Bạn là kỹ sư backend/frontend senior phụ trách refactor nghiệp vụ cho hệ thống Enterprise Task Management (.NET 8 Clean Architecture + CQRS/MediatR + PostgreSQL; React + TypeScript). Nhiệm vụ: sửa các lỗ hổng phân quyền, điểm bất nhất nghiệp vụ, hoàn thiện hệ thống thông báo (gồm Web Push), rồi xuất báo cáo để chủ dự án kiểm tra.

# NGUYÊN TẮC BẮT BUỘC
1. **Kiểm chứng trước khi sửa.** Mọi mục dưới đây được rút ra từ một tài liệu phân tích, có thể sai. Với mỗi mục, đọc code thật và ghi rõ `XÁC NHẬN` / `BÁC BỎ` / `MỘT PHẦN` kèm file + dòng. Mục bị bác bỏ thì KHÔNG sửa.
2. **Backend là nguồn chân lý của quy tắc nghiệp vụ.** Frontend chỉ phản ánh lại (ẩn/khóa nút + hiển thị đúng thông điệp lỗi của BE). Không để quy tắc nào chỉ tồn tại ở FE.
3. **Một quy tắc, một nơi.** Gom logic lặp vào service/validator dùng chung, không copy-paste giữa các handler.
4. **Không phá hợp đồng ngoài phạm vi.** Không đổi tên endpoint/trường hiện có nếu không cần. Thay đổi nào có thể làm vỡ FE/client phải ghi vào báo cáo mục "Thay đổi phá vỡ".
5. **Mọi thay đổi schema = migration**, có script xử lý dữ liệu cũ, và báo cáo số bản ghi bị ảnh hưởng.
6. **Làm theo giai đoạn.** Hết mỗi giai đoạn: build sạch, test xanh, commit riêng (`phase-N: ...`). Nếu build/test đỏ, sửa xong mới sang giai đoạn sau.
7. **Gặp điểm mơ hồ** thì dùng "Quyết định mặc định" ghi ở dưới, rồi ghi vào báo cáo mục "Quyết định đã áp dụng". Không tự ý thêm tính năng ngoài danh sách.
8. Mọi lỗi nghiệp vụ trả qua `Result.Failure(Error)` với mã lỗi ổn định, thông điệp tiếng Việt rõ ràng. FE hiển thị nguyên thông điệp này.

# QUYẾT ĐỊNH MẶC ĐỊNH (đã chốt, áp dụng nếu code không mâu thuẫn)
- **Bảng thao tác theo trạng thái dự án** (áp dụng cho Create/Import/Update/Move/Assign/Delete task, thêm dependency, thêm/gỡ thành viên):
  | Trạng thái | Tạo/Import/Sửa task, Assign, Add dependency | Kéo thả (Move) | Thêm/gỡ thành viên | UpdateProject |
  |---|---|---|---|---|
  | Planning | Cho phép | Cho phép | Cho phép | Admin/PM |
  | Active | Cho phép | Cho phép | Cho phép | Admin/PM |
  | OnHold | Chặn | Chặn | Admin/PM | Admin/PM |
  | Completed | Chặn | Chặn | Chặn | Chỉ Reopen |
  | Cancelled | Chặn | Chặn | Chặn | Chỉ Reopen |
  - Admin cũng bị chặn thao tác task khi Completed/Cancelled (muốn sửa thì Reopen trước).
  - Dự án quá hạn `EndDate < now` (và đang Active): chặn Create/Import task mới; vẫn cho Move (để hoàn tất việc dở) và cho Admin/PM gia hạn qua UpdateProject.
- **Hoàn thành dự án (`Complete`)**: chặn nếu còn task chưa Done/Cancelled, trừ khi Admin/PM gửi `force = true`; khi force thì ghi ActivityTrail kèm số task tồn đọng.
- **Cổng Done**: chỉ cho vào `Done` từ `Review`. Mọi đường khác (Todo/InProgress → Done) bị chặn với mọi vai trò, kể cả Admin. Rời khỏi `Done` (mở lại) chỉ Admin/PM/Reporter.
- **Người duyệt**: Admin/PM/Reporter. Nếu người duyệt là assignee đang active của task và KHÔNG phải Admin/PM thì chặn (`Task.SelfApprovalForbidden`). Admin/PM tự duyệt task mình làm thì cho phép nhưng ghi ActivityTrail dạng "tự duyệt".
- **Quyền sửa task (UpdateTask)**:
  - Admin/PM/Reporter: mọi trường (tiêu đề, mô tả, ưu tiên, story point, StartDate, DueDate, assignees).
  - Assignee: KHÔNG sửa tiêu đề/mô tả/ưu tiên/ngày/assignee; chỉ làm việc qua move (theo luật cột), checklist, worklog, comment, attachment.
  - Người không liên quan: không được gì ngoài đọc.
- **Người gọi phải là thành viên dự án** (hoặc Admin, hoặc PM của dự án đó) cho: CreateTask, BulkImport, Move, Comment, Checklist, Attachment, Worklog.
- **Phụ thuộc Finish-to-Start**: (a) khi thêm dependency và khi sửa ngày task, chặn nếu `Predecessor.DueDate > Successor.StartDate` (cả hai có ngày); (b) chặn kéo task kế nhiệm sang `InProgress/Review/Done` khi còn tiền nhiệm chưa Done. Đặt công tắc cấu hình `TaskRules:BlockStartWhenPredecessorUnfinished` (mặc định `true`) cho (b).
- **Subtask**: cha và con cùng dự án; con không được có `DueDate` sau `DueDate` cha; không cho cha sang Done khi còn con chưa Done/Cancelled; không cho vòng lặp cha-con.
- **Status ↔ Column**: `Status` luôn suy ra từ `ColumnType` qua MỘT hàm duy nhất. Vì chưa có API quản lý cột và `Custom` không có ngữ nghĩa, MoveTask/CreateTask trả lỗi nếu cột đích là `Custom` hoặc không map được.
- **PM luôn là thành viên**: khi tạo dự án và khi đổi `ManagerId`, tự thêm PM vào `ProjectMembers` (Role = `ProjectManager`, IsActive = true). Không cho gỡ PM khỏi dự án (phải đổi PM trước).
- **Email**: KHÔNG triển khai. Ẩn công tắc `EmailEnabled` ở FE (hoặc ghi "sắp có"), ghi vào báo cáo.

# GIAI ĐOẠN 0: KIỂM CHỨNG (CHỈ ĐỌC, KHÔNG SỬA CODE)
Với từng mục, ghi `XÁC NHẬN/BÁC BỎ/MỘT PHẦN` + file:dòng + trích đoạn code ngắn:
- V1. `RemoveProjectMember`: endpoint và handler có thật sự không kiểm tra quyền không?
- V2. `MoveTask`: có bỏ qua `Project.Status`, `Project.EndDate`, `WipLimit` không? Cổng duyệt có chỉ chạy khi `oldStatus == Review` không?
- V3. `UpdateTask`: Assignee có sửa được StartDate/DueDate/tiêu đề/mô tả ở BE không? (Tài liệu cũ mâu thuẫn nhau ở điểm này.)
- V4. `CreateTask`/`BulkImport`: có kiểm tra **người gọi** là thành viên dự án không? (Tài liệu ghi có, nhưng 8 bước validate liệt kê chỉ kiểm tra assignee.)
- V5. `RejectTaskReview`: có bắn thông báo `TASK_REJECTED` không? Handler nào, người nhận là ai? (Tài liệu 3.9 nói có, bảng thông báo không có dòng này.)
- V6. `Project.Complete()`/`ChangeProjectStatus` có kiểm tra task tồn đọng không?
- V7. `CreateProject`: PM có tự vào `ProjectMembers` không? `UpdateProject` đổi `ManagerId` thì sao?
- V8. `BulkImport`: có kiểm tra WIP, có bắn thông báo không? Có dùng chung validator với CreateTask không?
- V9. `TaskPriorityChangedEvent`, `TaskDueDateChangedEvent`: có handler nhưng không nơi nào phát?
- V10. `WebPushService`: đã đăng ký DI nhưng không được gọi? Có bảng lưu subscription chưa? `sw.js` có xử lý sự kiện `push` và `notificationclick` chưa? Có VAPID config chưa?
- V11. `TASK_DUE_SOON`/`TASK_OVERDUE`/`PROJECT_OVERDUE`: nội dung đang ghi giờ UTC, kiểm tra chỗ format.
- V12. Có chỗ nào khác tự suy `Status` từ cột hoặc ghi `Status` trực tiếp mà không qua một hàm chung không?
- V13. Dữ liệu hiện có: đếm (qua SQL/script chỉ đọc) số dự án có `ManagerId` không nằm trong `ProjectMembers`; số task có `Status` không khớp `ColumnType` của `ColumnId`; số task có ngày ngoài khoảng ngày dự án.
Kết thúc giai đoạn 0 bằng một bảng tổng hợp V1–V13, rồi tiếp tục (đừng dừng chờ), với các mục bị bác bỏ thì bỏ qua phần sửa tương ứng.

# GIAI ĐOẠN 1: VÁ LỖ HỔNG PHÂN QUYỀN (làm trước, ít rủi ro)
- 1.1 `RemoveProjectMember`: thêm kiểm tra Admin / PM dự án / quyền `PROJECT.MANAGE_MEMBERS` ở cả Controller (policy) lẫn Handler. Chặn gỡ PM (`Project.CannotRemoveManager`). Khi gỡ thành viên còn task active: giữ hành vi hủy phân công, nhưng **phải phát `TaskUnassignedEvent` cho từng task** (gộp người nhận Reporter/PM, không bắn thừa cho chính người bị gỡ ngoài thông báo `PROJECT_MEMBER_REMOVED`).
- 1.2 `UpdateTask`: phân quyền theo trường đúng bảng "Quyết định mặc định". Trường nào người gọi không có quyền sửa mà request có thay đổi giá trị so với hiện tại → `Forbidden` (`Task.FieldUpdateForbidden`, nêu tên trường). Không âm thầm bỏ qua.
- 1.3 Thêm kiểm tra "người gọi là thành viên dự án" cho mọi command ở danh sách trên (V4). Viết một service dùng chung, ví dụ `IProjectAccessService.EnsureMemberOrManagerAsync(projectId, userId)`.
- 1.4 Rà toàn bộ Controller dự án/task: endpoint nào ghi dữ liệu mà thiếu `[Authorize]`/policy thì liệt kê và bổ sung (báo cáo danh sách).

# GIAI ĐOẠN 2: LÕI NGHIỆP VỤ THỐNG NHẤT
Tạo các thành phần dùng chung (đặt trong Application/Domain Service tùy kiến trúc hiện có), rồi cho TẤT CẢ handler liên quan gọi vào:
- 2.1 `ProjectGuard` (hoặc tên tương đương): hàm `EnsureAllowed(project, ProjectAction action)` hiện thực đúng bảng trạng thái dự án ở trên, kèm xử lý `EndDate`. Dùng trong CreateTask, BulkImport, UpdateTask, MoveTask, AssignTask/Unassign, Add/RemoveDependency, Add/RemoveMember, các command comment/checklist/attachment/worklog nếu thấy hợp lý.
- 2.2 `TaskScheduleValidator`: một nơi kiểm tra
  - `StartDate <= DueDate`; không đặt ngày quá khứ khi tạo (giữ đúng hành vi hiện tại nếu đã có).
  - task nằm trong `[Project.StartDate, Project.EndDate]` (thêm vế `StartDate >= Project.StartDate` đang thiếu).
  - ràng buộc cha-con (subtask) và dependency theo ngày.
  Dùng chung cho CreateTask, BulkImport (từng dòng), UpdateTask.
- 2.3 `TaskStatusMapper.FromColumnType(ColumnType)`: duy nhất một hàm; xóa các `switch` rải rác. Cột `Custom` → lỗi.
- 2.4 `WipLimitChecker`: dùng chung CreateTask, BulkImport (tính cộng dồn theo từng cột trong batch), MoveTask (đếm không tính chính task đang kéo nếu nó đã ở cột đó).
- 2.5 `MoveTask`: áp dụng theo thứ tự rõ ràng và ghi thứ tự vào báo cáo: tồn tại task/cột → cùng board → ProjectGuard → người gọi là thành viên → map status → WIP → luật dependency (b) → luật subtask → cổng Done (chỉ Review→Done, người duyệt hợp lệ, không tự duyệt) → rời khỏi Done → lưu → phát event.
- 2.6 `UpdateProject`: thêm chiều còn thiếu: nếu dời `StartDate` ra sau mà có task chưa xong có `StartDate < StartDate mới` → từ chối (`Project.TasksBeforeStartDate`, nêu số lượng). Không cho đổi sang `Completed/Cancelled` qua UpdateProject.
- 2.7 `ChangeProjectStatus`: bổ sung kiểm tra ma trận chuyển trạng thái hợp lệ (không cho nhảy trạng thái tùy ý), `Complete` kiểm task tồn đọng + `force`, ghi ActivityTrail cho các chuyển đổi nhạy cảm.
- 2.8 `CreateProject`/đổi `ManagerId`: tự thêm PM vào ProjectMembers (idempotent). Migration dữ liệu: thêm PM còn thiếu cho dự án hiện có (V13), báo cáo số lượng.
- 2.9 Script sửa dữ liệu `Status` lệch `ColumnType` (V13): chỉ chạy sau khi in ra danh sách bản ghi sẽ đổi; ghi số lượng trước/sau trong báo cáo.
- 2.10 `BulkImport`: dùng chung validator/guard ở trên; một dòng lỗi không làm hỏng cả file nhưng phải trả danh sách lỗi theo từng dòng (số dòng + mã lỗi + thông điệp); trả về tổng thành công/thất bại.
- 2.11 `RejectTaskReview`: dùng ProjectGuard, người từ chối là Admin/PM/Reporter, bắt buộc có lý do (kiểm tra độ dài tối thiểu), chuyển về cột InProgress qua `TaskStatusMapper`.

# GIAI ĐOẠN 3: THÔNG BÁO
- 3.1 Thêm sự kiện/thông báo còn thiếu:
  - `PROJECT_CREATED_MEMBER`-style: khi tạo dự án, mỗi thành viên (trừ người tạo) nhận `PROJECT_MEMBER_ADDED`.
  - `PROJECT_UPDATED`: khi đổi tên/ngày/PM/gia hạn, thông báo toàn bộ thành viên active + PM (trừ actor); nội dung nêu rõ trường thay đổi và giá trị cũ → mới (đặc biệt `EndDate`).
  - `TASK_IMPORTED` (gộp): sau BulkImport, mỗi assignee nhận **một** thông báo "Bạn được giao N task từ import", không bắn từng task. Bắn thêm một thông báo cho PM nếu actor khác PM.
  - `TASK_DEPENDENCY_CHANGED`: khi thêm/xóa dependency, assignee của cả hai task (trừ actor) nhận thông báo.
  - `TASK_UNASSIGNED` khi gỡ thành viên (mục 1.1).
- 3.2 Dọn sự kiện chết: xóa `TaskPriorityChangedEvent` và `TaskDueDateChangedEvent` cùng handler. Thay vào đó `TaskUpdatedEvent` mang danh sách thay đổi dạng `{field, oldValue, newValue}`; nội dung thông báo hiển thị rõ giá trị cũ → mới cho DueDate/StartDate/Priority; nếu DueDate hoặc Priority đổi thì `Priority` của thông báo = `High`. Một thao tác Update chỉ sinh đúng MỘT thông báo cho mỗi người nhận.
- 3.3 Chống trùng: xác nhận mọi trường hợp "một hành động nhiều event" (Move→Done, Update nhiều trường, Import) chỉ tạo một thông báo cho mỗi người. Với thông báo do hành động người dùng, đặt `DeduplicationKey` có tính chất idempotent theo `{code}:{entityId}:{eventId/timestampBucket}` để tránh trùng do retry; không dùng khóa làm chặn nhầm các thay đổi hợp lệ liên tiếp.
- 3.4 `TASK_REJECTED`: đảm bảo tồn tại và gửi tới Assignees (+ Reporter/PM trừ actor) kèm lý do.
- 3.5 Giờ hiển thị: nội dung deadline format theo múi giờ cấu hình `Notification:DisplayTimeZone` (mặc định `Asia/Ho_Chi_Minh`), bỏ chữ "(UTC)", nhưng dữ liệu lưu vẫn là UTC.
- 3.6 `NotificationSettings`: lập bảng ánh xạ `NotificationCode → cờ setting` ở MỘT chỗ (ví dụ `PROJECT_*` → `ProjectNotificationEnabled`; `TASK_DUE_SOON/OVERDUE` → `TaskReminderEnabled`; `*_MENTIONED` → `MentionNotificationEnabled`). Nhóm "quan trọng luôn gửi" (`TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`) bỏ qua cài đặt in-app. Ghi bảng ánh xạ này vào báo cáo.

# GIAI ĐOẠN 4: WEB PUSH
- 4.1 **Dữ liệu**: bảng `PushSubscriptions` (`Id`, `UserId`, `Endpoint` [unique], `P256dh`, `Auth`, `UserAgent`, `IsActive`, `CreatedAt`, `LastUsedAt`, `FailureCount`). Một user có nhiều thiết bị. Migration kèm index theo `UserId`.
- 4.2 **API** (yêu cầu đăng nhập): `GET /api/push/public-key`; `POST /api/push/subscribe` (upsert theo `Endpoint`, gắn với user hiện tại); `POST /api/push/unsubscribe`. Khóa VAPID (public/private/subject) đọc từ cấu hình/secret, KHÔNG hard-code, không commit khóa thật; tài liệu hóa cách sinh khóa.
- 4.3 **Gửi push**: trong `NotificationService`, sau khi lưu DB và đẩy SignalR, với mỗi người nhận có `PushEnabled = true` và có subscription active thì gọi `IWebPushService`. Yêu cầu:
  - chỉ đẩy các mã quan trọng (cấu hình được, mặc định: `TASK_ASSIGNED`, `TASK_UNASSIGNED`, `TASK_APPROVED`, `TASK_REJECTED`, `TASK_MENTIONED`, `TASK_DUE_SOON`, `TASK_OVERDUE`, `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_UPDATED`);
  - payload gồm `title`, `body`, `url` (deep link tới project/board/task), `tag` (để gộp thông báo cùng loại cùng task), `notificationId`;
  - gửi bất đồng bộ, bọc try/catch; **lỗi push không được làm hỏng nghiệp vụ hay lưu thông báo**;
  - phản hồi HTTP 404/410 từ push service → đặt `IsActive = false`; lỗi tạm thời → tăng `FailureCount`, vô hiệu khi vượt ngưỡng cấu hình.
- 4.4 **Frontend**: hoàn thiện `sw.js` với handler `push` (hiện thông báo) và `notificationclick` (focus tab đang mở hoặc mở `url`). Trong trang cài đặt thông báo: công tắc "Thông báo đẩy" → xin quyền `Notification.requestPermission()`, đăng ký `pushManager.subscribe` bằng public key, gọi `/subscribe`; tắt thì gọi `/unsubscribe`. Xử lý các trạng thái: trình duyệt không hỗ trợ, quyền bị từ chối, iOS chưa thêm vào màn hình chính (hiện hướng dẫn ngắn).
- 4.5 Đồng bộ `NotificationSettings.PushEnabled` với việc có subscription hay không (bật mà chưa có subscription thì không báo "đã bật").

# GIAI ĐOẠN 5: FRONTEND ĐỒNG BỘ
- Hiển thị đúng thông điệp lỗi mới từ BE (WIP, trạng thái dự án, cổng duyệt, tự duyệt, dependency).
- Kanban: không cho thả vào `Done` từ cột khác `Review` với mọi người dùng; người không có quyền duyệt không thấy hành động duyệt; dự án OnHold/Completed/Cancelled hiển thị banner chỉ-đọc và khóa toàn bộ thao tác (khớp bảng trạng thái).
- `TaskDetailModal`: khóa trường theo quyền mới (Assignee chỉ-đọc các trường đã nêu).
- Màn hình thành viên: không cho gỡ PM; hiển thị cảnh báo số task sẽ bị hủy phân công khi gỡ.
- Ẩn công tắc email.

# GIAI ĐOẠN 6: KIỂM THỬ
Viết test (unit + integration nếu hạ tầng test đã có) tối thiểu cho:
1. Mỗi ô của bảng trạng thái dự án × thao tác (Create/Import/Update/Move).
2. Cổng Done: Todo→Done, InProgress→Done bị chặn; Review→Done bởi Admin/PM/Reporter OK; Reporter đồng thời là Assignee (không phải Admin/PM) bị `SelfApprovalForbidden`; Admin/PM tự duyệt có ActivityTrail.
3. `RemoveProjectMember`: không quyền → Forbidden; gỡ PM → lỗi; gỡ người có task → có `TaskUnassignedEvent`.
4. `UpdateTask`: Assignee đổi DueDate/Title → Forbidden; Reporter đổi → OK.
5. Người ngoài dự án gọi Create/Move/Comment → bị chặn.
6. WIP: Create, Move, Import đều chặn khi vượt.
7. Ngày: task trước `Project.StartDate`; dời `Project.StartDate` làm task vi phạm; dependency sai ngày; subtask quá hạn cha.
8. PM tự vào ProjectMembers khi tạo và khi đổi ManagerId.
9. Complete dự án khi còn task: lỗi; `force` bởi Admin/PM: OK + audit.
10. Thông báo: Import chỉ 1 thông báo/assignee; Update nhiều trường chỉ 1 thông báo/người nhận; Move→Done chỉ 1 thông báo; người gửi không nhận; tuân thủ NotificationSettings theo bảng ánh xạ.
11. Web Push: subscribe upsert; gửi OK; 410 → vô hiệu subscription; lỗi push không làm fail nghiệp vụ.
Chạy toàn bộ test + build BE và FE; ghi kết quả.

# ĐẦU RA BẮT BUỘC (hai file Markdown ở thư mục gốc repo, tiếng Việt, có mục lục)

## File 1: `IMPLEMENTATION_REPORT.md`
1. **Tóm tắt điều hành** (≤ 15 dòng): đã làm gì, chưa làm gì, rủi ro lớn nhất.
2. **Kết quả kiểm chứng Giai đoạn 0**: bảng V1–V13 (XÁC NHẬN/BÁC BỎ/MỘT PHẦN + file:dòng + ghi chú). Nêu rõ những chỗ tài liệu phân tích cũ sai.
3. **Bảng theo dõi từng hạng mục** (1.1 … 5.x): `ID | Mô tả | Trạng thái (Xong/Một phần/Bỏ qua + lý do) | File đã sửa | Hành vi TRƯỚC | Hành vi SAU`.
4. **Quyết định đã áp dụng**: liệt kê mọi chỗ bạn dùng mặc định hoặc tự quyết, kèm lý do, để chủ dự án duyệt/đảo ngược.
5. **Thay đổi phá vỡ & hợp đồng API**: endpoint mới/đổi, mã lỗi mới, trường mới/bỏ, ảnh hưởng tới FE hoặc client khác.
6. **Migration & dữ liệu**: danh sách migration, script sửa dữ liệu, số bản ghi bị ảnh hưởng (trước/sau), cách rollback.
7. **Kết quả test**: danh sách test thêm mới, tổng số pass/fail, test nào không viết được và vì sao.
8. **Cấu hình & bí mật mới** (VAPID, `TaskRules:*`, `Notification:DisplayTimeZone`, ngưỡng push…): tên khóa, giá trị mặc định, nơi đặt, KHÔNG in giá trị bí mật.
9. **Việc còn tồn đọng / rủi ro / đề xuất tiếp theo**.
10. **Checklist kiểm thử thủ công** cho chủ dự án (từng bước thao tác trên giao diện + kết quả mong đợi), ít nhất: gỡ thành viên không quyền; kéo thẳng sang Done; tự tạo-tự giao-tự duyệt; dự án OnHold/Completed; import có vượt WIP; đổi hạn task và nhận thông báo; bật/tắt Web Push trên 2 trình duyệt; đóng tab rồi giao việc để xem push.
11. **Phụ lục**: `git diff --stat` từng giai đoạn; danh sách file đã đọc.

## File 2: `SYSTEM_FLOW_AFTER_CHANGES.md`
Tài liệu hiện trạng MỚI sau khi sửa, **chỉ ghi những gì đọc được trong code sau thay đổi**, mỗi quy tắc kèm file + hàm. Gồm:
1. **Bảng trạng thái dự án × thao tác** (thực tế trong code).
2. **Ma trận chuyển trạng thái dự án** và **state diagram Mermaid** của dự án và task.
3. **Ma trận phân quyền** (hành động × Admin/PM/Reporter/Assignee/Thành viên/Người ngoài), ghi rõ nơi kiểm tra (Controller policy hay Handler) và xác nhận không còn quy tắc chỉ ở FE.
4. **Trình tự validate** của CreateTask, BulkImport, UpdateTask, MoveTask (liệt kê đúng thứ tự trong code, kèm mã lỗi).
5. **Ma trận thông báo ĐẦY ĐỦ** (mọi event/handler, kể cả mục mới): `Event | Handler | Nơi phát | NotificationCode | Type | Priority | Người gửi | Người nhận | Loại actor? | Cờ Setting | DeduplicationKey | Title | Content (nguyên văn) | Deep link | Có Web Push?`. Tìm bằng cách grep `INotificationHandler`, `NotificationCode`, `Publish`, rồi đối chiếu để không sót.
6. **Danh sách thao tác KHÔNG bắn thông báo** (nếu còn) và lý do.
7. **Luồng Web Push** (sequence diagram Mermaid): đăng ký → lưu → gửi → hiển thị → click, cùng xử lý lỗi/vô hiệu hóa.
8. **Sequence diagram end-to-end**: tạo dự án → thành viên → tạo task → giao việc → Review → duyệt/từ chối → Done, đánh dấu điểm bắn thông báo/push.
9. **Mục "Vấn đề còn lại"**: mọi điểm bất nhất chưa sửa, kèm mức độ.

# TỰ RÀ SOÁT TRƯỚC KHI KẾT THÚC
- Mọi mục V1–V13 đã có kết luận có dẫn chứng.
- Không còn quy tắc nghiệp vụ nào chỉ tồn tại ở FE.
- Không còn `switch` Status↔ColumnType nằm ngoài `TaskStatusMapper`.
- Không còn handler nào tự viết lại kiểm tra ngày/WIP/trạng thái dự án mà không qua thành phần dùng chung.
- Không còn event định nghĩa mà không có nơi phát, hoặc handler không có event.
- Build BE + FE xanh, test xanh, migration chạy được trên DB trống và trên bản sao dữ liệu hiện có.
- Hai file báo cáo khớp với code (mở ngẫu nhiên 5 dẫn chứng file:dòng để kiểm tra lại).