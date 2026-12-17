Đọc docs/AUDIT_PHAN_QUYEN.md. Chỉ sửa 4 lỗi mục "Nghiêm trọng".
Với mỗi lỗi: xác minh lại trong code, viết test tái hiện (phải fail),
sửa, rồi chạy test (phải pass). Lỗi không tái hiện được thì báo lại,
không sửa.

Quy tắc:
- Chỉ SUPER_ADMIN được gán/gỡ SUPER_ADMIN, hoặc sửa, khóa, xóa
  tài khoản SUPER_ADMIN (kể cả qua Employee delete/update).
- Không ai được khóa hoặc gỡ SUPER_ADMIN cuối cùng.
- Đổi role người khác cần ROLE.ASSIGN_TO_USER. Hiện ORG_ADMIN không
  có quyền này, nên chỉ SUPER_ADMIN đổi được role hệ thống.
- Đổi role, status hoặc email thì thu hồi mọi phiên của user đó.
- Người khác không đổi được email của user nếu email mới chưa xác minh.
- GET /employees và employee search phải lọc theo phạm vi người gọi.
  Danh bạ chọn người chat chỉ trả thông tin tối thiểu.
Không sửa database, không đụng phần khác. Giữ Clean Architecture.
Cuối cùng liệt kê file đã sửa và kết quả test.