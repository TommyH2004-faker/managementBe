# Công nghệ sử dụng

Tài liệu này mô tả stack hiện có của MH Work theo cấu hình dự án và mã nguồn.

## Kiến trúc mã nguồn

Backend được chia thành các lớp để tách giao tiếp HTTP, nghiệp vụ và tích hợp hạ tầng:

- `EnterpriseTaskManagement.API`: ASP.NET Core API, controllers, xác thực, middleware, SignalR hubs và cấu hình ứng dụng.
- `EnterpriseTaskManagement.Application`: use case/handler, DTO, validation, repository và service abstractions.
- `EnterpriseTaskManagement.Domain`: entity, value object, enum và quy tắc miền nghiệp vụ.
- `EnterpriseTaskManagement.Infrastructure`: EF Core, repository, email, lưu trữ tệp, xác thực và tích hợp dịch vụ ngoài.
- `EnterpriseTaskManagement.Tests`: kiểm thử unit/integration.
- Frontend React được quản lý riêng trong repo `FeManagement`.

## Backend

- **.NET 10 / C#** và **ASP.NET Core Web API** cho REST API và xử lý HTTP.
- **MediatR** tổ chức các request/command/query và handler; **FluentValidation** kiểm tra dữ liệu đầu vào.
- **Entity Framework Core 10** và **Npgsql** truy cập **PostgreSQL 16**.
- **pgvector** lưu và truy vấn vector phục vụ tìm kiếm ngữ nghĩa trong luồng AI.
- **JWT Bearer** cho access token; refresh token được quản lý bằng cookie bảo mật. Phân quyền dùng policy, vai trò và quyền nghiệp vụ.
- **ASP.NET Core SignalR** truyền chat và cập nhật thời gian thực.
- **Serilog** ghi log ra console và file theo ngày; health endpoint `/health` phục vụ kiểm tra trạng thái backend.
- **Swashbuckle / Swagger** cung cấp giao diện tài liệu API trong môi trường Development.

## Frontend

- **React 19**, **TypeScript** và **Vite** xây dựng ứng dụng web.
- **CoreUI** cung cấp thành phần giao diện; **React Router** điều hướng trang.
- **Redux** quản lý state dùng chung; **Axios** gọi REST API và xử lý xác thực/lỗi HTTP.
- **@microsoft/signalr** kết nối hub thời gian thực.

## Dịch vụ tích hợp

- **Google Gemini** cung cấp chatbot và các chức năng trợ lý AI; pgvector hỗ trợ truy xuất dữ liệu liên quan.
- **Cloudinary** lưu ảnh và tệp đính kèm.
- **MailKit / SMTP** gửi email xác thực tài khoản và khôi phục mật khẩu.
- **Web Push** gửi thông báo đẩy tới trình duyệt khi cấu hình được bật.

## Chạy và triển khai

- **Docker** và **Docker Compose** đóng gói backend, PostgreSQL và volume dữ liệu/log.
- **Nginx** làm reverse proxy phía trước API, hỗ trợ HTTPS và WebSocket cho SignalR.
- **GitHub Actions** build/test backend rồi deploy lên VPS Ubuntu qua SSH khi push vào nhánh `main`.
- Thông tin môi trường và khóa dịch vụ được truyền qua `.env` trên máy deploy; không đưa secrets vào mã nguồn.
- Hướng dẫn tạo `.env`, chạy local, cấu hình VPS/Nginx và GitHub Actions: [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md).

## Kiểm thử

- **xUnit** và **Moq** cho kiểm thử.
- **EF Core InMemory** dùng trong các test cần lưu trữ giả lập.
- Một số bài test `LivePostgres`/`PostgreSql` cần PostgreSQL thật và dữ liệu kiểm thử riêng; không chạy trên database production.
