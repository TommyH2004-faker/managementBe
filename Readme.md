# Nghiệp vụ trong Backend 
# 1. Quản lý xác thực và tài khoản
Nghiệp vụ
Người dùng đăng nhập bằng email và mật khẩu.
Hệ thống xác thực thông tin đăng nhập và cấp Access Token cùng Refresh Token.
Người dùng có thể làm mới Access Token khi hết hạn.
Người dùng có thể đăng xuất khỏi hệ thống.
Người dùng lần đầu đăng nhập phải thiết lập mật khẩu.
Người dùng có thể thay đổi mật khẩu sau khi đăng nhập.
Người dùng có thể yêu cầu đặt lại mật khẩu khi quên mật khẩu.
Hệ thống khóa tài khoản tạm thời khi đăng nhập sai quá số lần quy định.
Hệ thống ghi nhận lịch sử đăng nhập và thời gian đăng nhập gần nhất.
# 2. Quản lý phòng ban
Nghiệp vụ
Tạo mới phòng ban.
Cập nhật thông tin phòng ban.
Chỉ định hoặc thay đổi trưởng phòng.
Xem danh sách phòng ban.
Xem chi tiết phòng ban.
Theo dõi số lượng nhân viên của phòng ban.
Theo dõi số lượng dự án thuộc phòng ban.
Khóa hoặc ngừng hoạt động phòng ban.
Không cho phép xóa phòng ban khi vẫn còn nhân viên hoặc dự án đang hoạt động.
# 3. Quản lý người dùng
Nghiệp vụ
Mời nhân viên tham gia hệ thống qua email.
Kích hoạt tài khoản sau khi thiết lập mật khẩu.
Cập nhật thông tin cá nhân.
Thay đổi ảnh đại diện.
Chuyển nhân viên sang phòng ban khác.
Thay đổi chức vụ.
Thay đổi vai trò.
Khóa hoặc mở khóa tài khoản.
Theo dõi trạng thái làm việc của nhân viên.
Không xóa vật lý nhân viên nhằm bảo toàn lịch sử dữ liệu.
# 4. Quản lý dự án
Nghiệp vụ
Tạo dự án mới.
Cập nhật thông tin dự án.
Đóng dự án.
Lưu trữ dự án.
Khôi phục dự án đã lưu trữ.
Xem danh sách dự án.
Xem chi tiết dự án.
Thiết lập thời gian bắt đầu và kết thúc.
Theo dõi tiến độ dự án.
Theo dõi số lượng công việc trong dự án.
Theo dõi số lượng thành viên tham gia dự án.
# 5. Quản lý thành viên dự án
Nghiệp vụ
Thêm thành viên vào dự án.
Loại thành viên khỏi dự án.
Thay đổi vai trò của thành viên trong dự án.
Xem danh sách thành viên.
Kiểm tra quyền truy cập của thành viên đối với dự án.
Theo dõi ngày tham gia dự án.
# 6. Quản lý bảng Kanban
Nghiệp vụ
Tạo bảng Kanban cho dự án.
Cập nhật thông tin bảng.
Tạo các cột trạng thái.
Chỉnh sửa cột.
Thay đổi thứ tự cột.
Thiết lập giới hạn số lượng công việc trong từng cột (WIP Limit).
Theo dõi số lượng công việc theo từng cột.
# 7. Quản lý công việc
Nghiệp vụ
Tạo công việc.
Cập nhật thông tin công việc.
Giao công việc cho nhân viên.
Thay đổi người thực hiện.
Thiết lập độ ưu tiên.
Thiết lập thời hạn hoàn thành.
Thiết lập thời gian dự kiến.
Cập nhật tiến độ thực hiện.
Chuyển trạng thái công việc.
Di chuyển công việc giữa các cột Kanban.
Sao chép công việc.
Lưu trữ công việc.
Khôi phục công việc.
Đánh dấu hoàn thành.
Theo dõi lịch sử thay đổi của công việc.
# 8. Quản lý bình luận
Nghiệp vụ
Thêm bình luận.
Chỉnh sửa bình luận.
Xóa bình luận.
Trả lời bình luận.
Nhắc tên (Mention) thành viên.
Hiển thị lịch sử bình luận theo thời gian.
# 9. Quản lý tệp đính kèm
Nghiệp vụ
Tải tệp lên.
Xem danh sách tệp.
Tải tệp về.
Xem trước tệp.
Xóa tệp.
Kiểm tra kích thước và định dạng tệp trước khi tải lên.
# 10. Quản lý danh sách kiểm tra (Checklist)
Nghiệp vụ
Tạo checklist cho công việc.
Thêm mục kiểm tra.
Chỉnh sửa mục kiểm tra.
Đánh dấu hoàn thành từng mục.
Theo dõi phần trăm hoàn thành checklist.
# 11. Quản lý nhãn (Label)
Nghiệp vụ
Tạo nhãn.
Chỉnh sửa nhãn.
Xóa nhãn.
Gán nhãn cho công việc.
Gỡ nhãn khỏi công việc.
Lọc công việc theo nhãn.
# 12. Quản lý thẻ (Tag)
Nghiệp vụ
Tạo thẻ.
Chỉnh sửa thẻ.
Xóa thẻ.
Gán thẻ cho công việc.
Tìm kiếm công việc theo thẻ.
# 13. Quản lý thông báo
Nghiệp vụ
Tạo thông báo khi phát sinh sự kiện.
Gửi thông báo thời gian thực.
Đánh dấu đã đọc.
Đánh dấu tất cả đã đọc.
Xóa thông báo.
Theo dõi lịch sử thông báo.
# 14. Quản lý nhật ký hoạt động
Nghiệp vụ
Ghi nhận mọi thay đổi của công việc.
Theo dõi người thực hiện thao tác.
Theo dõi thời gian thực hiện.
Hiển thị lịch sử theo trình tự thời gian.
# 15. Quản lý nhật ký kiểm toán (Audit Log)
Nghiệp vụ
Ghi nhận toàn bộ thao tác tạo, sửa, xóa dữ liệu.
Lưu thông tin người thực hiện.
Lưu giá trị trước và sau khi thay đổi.
Ghi nhận thời gian và địa chỉ IP.
Hỗ trợ truy vết khi có sự cố.
# 16. Quản lý Dashboard
Nghiệp vụ
Thống kê số lượng phòng ban.
Thống kê số lượng nhân viên.
Thống kê số lượng dự án.
Thống kê số lượng công việc.
Thống kê công việc theo trạng thái.
Thống kê công việc theo mức ưu tiên.
Thống kê công việc quá hạn.
Hiển thị hoạt động gần đây.
Hiển thị thông báo mới.
# 17. Báo cáo
Nghiệp vụ
Xuất báo cáo tiến độ dự án.
Xuất báo cáo hiệu suất nhân viên.
Xuất báo cáo công việc theo thời gian.
Xuất báo cáo theo phòng ban.
Xuất báo cáo dưới định dạng Excel hoặc PDF.
# 18. Tìm kiếm và lọc
Nghiệp vụ
Tìm kiếm theo tên công việc.
Tìm kiếm theo dự án.
Tìm kiếm theo người thực hiện.
Tìm kiếm theo phòng ban.
Lọc theo trạng thái.
Lọc theo mức ưu tiên.
Lọc theo thời hạn.
Sắp xếp kết quả theo nhiều tiêu chí.
Phân trang kết quả tìm kiếm.
| Module         | Permission                                                            |
| -------------- | --------------------------------------------------------------------- |
| AUTH           | LOGIN, LOGOUT, REFRESH_TOKEN, CHANGE_PASSWORD, RESET_PASSWORD         |
| USER           | VIEW, CREATE, UPDATE, DELETE, LOCK, UNLOCK, CHANGE_ROLE               |
| DEPARTMENT     | VIEW, CREATE, UPDATE, DELETE                                          |
| PROJECT        | VIEW, CREATE, UPDATE, DELETE, ARCHIVE, RESTORE                        |
| PROJECT_MEMBER | VIEW, ADD, REMOVE, CHANGE_ROLE                                        |
| KANBAN         | VIEW, CREATE, UPDATE, DELETE                                          |
| TASK           | VIEW, CREATE, UPDATE, DELETE, ASSIGN, CHANGE_STATUS, ARCHIVE, RESTORE |
| COMMENT        | VIEW, CREATE, UPDATE, DELETE                                          |
| ATTACHMENT     | VIEW, CREATE, DELETE, DOWNLOAD                                        |
| CHECKLIST      | VIEW, CREATE, UPDATE, DELETE                                          |
| LABEL          | VIEW, CREATE, UPDATE, DELETE                                          |
| TAG            | VIEW, CREATE, UPDATE, DELETE                                          |
| NOTIFICATION   | VIEW, CREATE, DELETE, READ                                            |
| AUDIT_LOG      | VIEW                                                                  |
| ACTIVITY_LOG   | VIEW                                                                  |
| DASHBOARD      | VIEW                                                                  |
| REPORT         | VIEW, EXPORT                                                          |
| SEARCH         | USE      
# Đã có 
AUTH
USER
ROLE
PERMISSION
DEPARTMENT
PROJECT
PROJECT_MEMBER                                                             |
# chưa có permission 
KANBAN
TASK
COMMENT
ATTACHMENT
CHECKLIST
LABEL
TAG
NOTIFICATION
AUDIT_LOG
ACTIVITY_LOG
DASHBOARD
REPORT
SEARCH

dotnet ef migrations add UpdateCartItemFlashSale --startup-project ../EnterpriseTaskManagement.API
dotnet ef database update --startup-project../EnterpriseTaskManagement.API

dotnet ef migrations add fixPermisison --startup-project ../EnterpriseTaskManagement.API
Identity
│
├── User
├── Role
├── Permission
├── UserRole
├── RolePermission
├── RefreshToken
├── LoginHistory
├── PasswordResetToken
└── EmailInvitation

Organization
│
├── Department
├── Position
└── EmployeeProfile

ProjectManagement
│
├── Project
├── ProjectMember
├── ProjectAttachment
└── ProjectMilestone

Kanban
│
├── KanbanBoard
└── KanbanColumn

TaskManagement
│
├── TaskItem
├── TaskAssignment
├── TaskComment
├── TaskDependency
├── Checklist
├── ChecklistItem
├── Label
├── TaskLabel
├── Tag
├── TaskTag
├── TaskAttachment
├── TaskHistory
└── TaskActivity
WorkLog 
TaskWatcher

Communication
│
├── Conversation
├── ConversationMember
├── Message
├── MessageAttachment
└── MessageRead

Notification
│
├── Notification
└── NotificationRecipient

FileManagement
│
└── FileObject

Audit
│
├── ActivityLog
└── AuditLog

Outbox
│
└── OutboxMessage

dotnet ef migrations add fixLoginDesign --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixDbNew --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixQuanHe --startup-project ../EnterpriseTaskManagement.API
dotnet ef database update --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add InitialCreate --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixKanbanNew --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add FixPermission --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixForeiginKey --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add AddUsernameInUser --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixConversation --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add AddPasswordCredentialColumns --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add RemoveRowVersion --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixConfigTask --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixBase --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixBackgroundService --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixBackgroundService2 --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixTaskComment --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixActivityfeature --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add fixAuditLog --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations remove --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add AddOutbox --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add fixDb --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add FixProjectMemberUserRelationship --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add addConversationDb --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add FixConversation --startup-project ../EnterpriseTaskManagement.API 
 dotnet ef database drop --startup-project ../EnterpriseTaskManagement.API
dotnet ef database update --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations add AddChatReferenceToNotification --startup-project ../EnterpriseTaskManagement.API  
dotnet ef migrations list --startup-project ../EnterpriseTaskManagement.API   
dotnet ef migrations remove --startup-project ../EnterpriseTaskManagement.API 
dotnet ef migrations remove --startup-project ../EnterpriseTaskManagement.API  
dotnet ef migrations add NotificationRecipientUseUserId --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add FixProjectMemberUserRelationship --startup-project ../EnterpriseTaskManagement.API  
 dotnet ef migrations add RestartProject --startup-project ../EnterpriseTaskManagement.API 
  dotnet ef migrations add fixproject --startup-project ../EnterpriseTaskManagement.API 
  dotnet ef migrations add fixcheckListnew --startup-project ../EnterpriseTaskManagement.API 
    dotnet ef migrations add fixproject22 --startup-project ../EnterpriseTaskManagement.API 
  dotnet ef migrations add fixPermission --startup-project ../EnterpriseTaskManagement.API 
  dotnet ef migrations add fixCheckList --startup-project ../EnterpriseTaskManagement.API 
 dotnet ef migrations add DeleteLevelPosition --startup-project ../EnterpriseTaskManagement.API 
 dotnet ef migrations add userConfigNew --startup-project ../EnterpriseTaskManagement.API
dotnet ef migrations add DeleteActiveRole --startup-project ../EnterpriseTaskManagement.API 
 Commands
├── CreateDepartment
├── UpdateDepartment
├── AssignDepartmentManager
├── ActivateDepartment
├── DeactivateDepartment
└── DeleteDepartment

Queries
├── GetDepartmentById
└── GetDepartments



Quy ước:
- 🔴 Phải có: nên triển khai theo yêu cầu nghiệp vụ hoặc bảo mật đã xác định.
- 🟡 Nên có: tùy thuộc mức độ quan trọng và trải nghiệm người dùng.
- ⚪ Không cần mặc định: không nên tạo log cho mọi thao tác; chỉ bổ sung khi có yêu cầu cụ thể.
#	Nghiệp vụ	                     Notification	       ActivityLog	            AuditLog
1	Xác thực & Tài khoản	             🟡	              🟡	                       🔴
2	Quản lý Phòng ban	                 🟡	              🟡	                      🔴
3	Quản lý Người dùng	              🟡	🟡	🔴
4	Quản lý Dự án	                   🟡	🔴	🟡
5	Thành viên Dự án	              🔴	🔴	🟡
6	Kanban Board	                  🟡	🟡	⚪
7	Quản lý Công việc	               🔴	🔴	🟡
8	Bình luận	                      🟡	🟡	⚪
9	Tệp đính kèm	                 🟡	🟡	🟡
10	Checklist	                   🟡	🟡	⚪
11	Label	                        🟡	🟡	⚪
12	Tag	                          🟡	🟡	⚪
13	Thông báo	                      🔴	⚪	🟡
14	Nhật ký hoạt động	              ⚪	⚪	⚪
15	Audit Log	                    ⚪	⚪	⚪
16	Dashboard	                   ⚪	⚪	⚪
17	Báo cáo	                     🟡	🟡	🟡
18	Tìm kiếm & Lọc	               ⚪	⚪	⚪