Kế hoạch triển khai Audit Logs và Activity Logs
Mục tiêu là hoàn thiện cả Backend và Frontend cho dự án EnterpriseTaskManagement theo kiến trúc hiện tại: .NET/C#, EF Core, PostgreSQL, CQRS/MediatR và React/TypeScript/CoreUI.

Chúng ta sẽ triển khai theo từng giai đoạn, kiểm tra dữ liệu và code hiện có trước khi sửa, không viết lại những phần đã hoàn thành.
1. Chốt chức năng của hai page

Page 1 — Audit Logs

Nhật ký kiểm toán
- Tra cứu lịch sử thay đổi dữ liệu.
- Hiển thị người thực hiện, thời gian, hành động, module và đối tượng.
- Xem chi tiết OldValues, NewValues, IP, User-Agent và CorrelationId.
- Lọc, tìm kiếm, phân trang và thống kê.




Page 2 — Activity Logs

Nhật ký hoạt động
- Theo dõi hoạt động của nhân viên theo dòng thời gian.
- Hiển thị ai đã làm gì, ở phân hệ nào và lúc nào.
- Lọc theo nhân viên, loại hoạt động, module và thời gian.
- Tổng hợp hoạt động từ các nguồn dữ liệu thực sự có trong hệ thống.



Nguyên tắc quan trọng: Audit Logs tập trung vào bằng chứng kiểm toán; Activity Logs tập trung vào lịch sử hoạt động dễ đọc. Hai page có thể sử dụng chung một số thông tin nhưng không mặc định dùng chung một bảng dữ liệu.
2. Kế hoạch thực hiện theo giai đoạn
1

Giai đoạn 1 — Rà soát code và database
Ưu tiên cao nhất
Kiểm tra các file hiện có, xác định phần đã hoàn thành và phần còn thiếu.
- Entity: AuditLog.cs, ActivityLog.cs, LoginHistory.cs.
- Cấu hình EF Core, DbSet, repository, UnitOfWork, DI.
- Migration và cấu trúc thật của ba bảng PostgreSQL.
- Cơ chế AuditLogger, ApplicationDbContext.SaveChangesAsync() và ghi domain events.
- API/controller và frontend hiện tại nếu đã có.
Xử lý lỗi đang gặp: EF Core ghi AffectedUserId nhưng bảng AuditLogs không có cột này. Phải đối chiếu model, mapping và migration rồi mới quyết định sửa schema hay mapping.



2

Giai đoạn 2 — Hoàn thiện ghi log Backend
- AuditLog: ghi nhận thay đổi quan trọng, người thực hiện, đối tượng, dữ liệu trước/sau, IP và thông tin truy vết.
- ActivityLog: ghi nhận các hoạt động nghiệp vụ để hiển thị trên giao diện.
- LoginHistory: hoàn thiện lịch sử đăng nhập thành công/thất bại và các trường liên quan đã thiết kế.
- Tích hợp ghi log tại các luồng phù hợp: xác thực, quản lý tài khoản, phòng ban, phân quyền, dự án và công việc.
- Tránh ghi trùng, ghi thiếu hoặc làm hỏng nghiệp vụ chính do cơ chế ghi log không được xử lý đúng.



3

Giai đoạn 3 — Xây dựng API truy vấn bằng CQRS/MediatR

Các API chính:
Endpoint	Mục đích
GET /api/v1/audit-logs	Danh sách, lọc, tìm kiếm, phân trang
GET /api/v1/audit-logs/{id}	Chi tiết audit
GET /api/v1/audit-logs/statistics	Thống kê audit
GET /api/v1/activity-logs	Dòng thời gian hoạt động
GET /api/v1/activity-logs/{id}	Chi tiết hoạt động nếu cần

Mỗi Query cần DTO, Handler, validation khi phù hợp, truy vấn EF Core có phân trang phía server và kiểm tra quyền truy cập. LoginHistory được hoàn thiện luồng ghi và truy vấn phù hợp với nhu cầu quản trị; chưa cần tạo page thứ ba nếu phạm vi giao diện chỉ gồm hai page.



4

Giai đoạn 4 — Xây dựng Frontend React/TypeScript/CoreUI

Page AuditLogsPage
- Bảng danh sách, tìm kiếm, bộ lọc, phân trang.
- Bộ lọc thời gian, người thực hiện, module, action và loại đối tượng.
- Trang hoặc modal chi tiết hiển thị OldValues và NewValues.
- Thống kê tổng quan nếu API thống kê được triển khai.
Page ActivityLogsPage
- Timeline hoặc bảng hoạt động.
- Hiển thị avatar, tên nhân viên, hành động, mô tả và thời gian.
- Lọc theo nhân viên, module, loại hoạt động và thời gian.
- Phân trang, trạng thái loading, empty và error.
Phân chia service, hooks, types, components và pages theo cấu trúc frontend hiện tại; sử dụng dữ liệu thật từ API thay vì mock data.



5

Giai đoạn 5 — Kiểm thử và nghiệm thu
- Kiểm tra migration và schema PostgreSQL.
- Thử tạo/cập nhật dữ liệu để xác minh log được ghi chính xác.
- Đối chiếu dữ liệu log với nghiệp vụ thật.
- Test API lọc, phân trang, sắp xếp, quyền truy cập và dữ liệu rỗng.
- Kiểm thử hai page với API thật, xử lý lỗi và kiểm tra hiệu năng truy vấn.



3. Danh sách đầu ra cần hoàn thành
Hạng mục	Kết quả mong muốn
Database	Entity, mapping và schema đồng bộ
AuditLog	Ghi và truy vấn được nhật ký kiểm toán
ActivityLog	Ghi và truy vấn được hoạt động nhân viên
LoginHistory	Ghi nhận và truy vấn được lịch sử đăng nhập
Backend API	Query, DTO, Handler, Controller, phân trang và phân quyền
Frontend	AuditLogsPage và ActivityLogsPage dùng dữ liệu thật
Kiểm thử	Không còn lỗi lệch schema, xác minh luồng ghi và đọc log

4. Thứ tự triển khai chính thức
Tôi đề xuất chốt thứ tự làm như sau:
1. Rà soát các file đang có và sửa lỗi schema AuditLogs.
2. Hoàn thiện cơ chế ghi AuditLog, ActivityLog, LoginHistory.
3. Viết các API truy vấn theo CQRS/MediatR.
4. Hoàn thiện frontend AuditLogsPage.
5. Hoàn thiện frontend ActivityLogsPage.
6. Kiểm thử toàn bộ Backend, PostgreSQL và Frontend.
Chưa viết code ngay ở giai đoạn này. Trước tiên cần đối chiếu code hiện tại để lập danh sách file cụ thể cần giữ nguyên, cần sửa, cần tạo mới. Việc này giúp tránh viết trùng các thành phần đã có và không phá vỡ kiến trúc hiện tại.

Kế hoạch này cũng có thể được chuyển thành sơ đồ luồng Backend → PostgreSQL → API → hai page Frontend để dễ theo dõi khi triển khai.