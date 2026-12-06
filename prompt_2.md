VAI TRÒ
Bạn là kỹ sư phần mềm kiêm người viết báo cáo kỹ thuật cho đồ án tốt nghiệp. Hãy dựa trên tài liệu kiến trúc hệ thống "Enterprise Task Management" và kết quả phân tích ở bước trước để viết BÁO CÁO ĐÁNH GIÁ & NÂNG CẤP KỸ THUẬT.

RÀNG BUỘC
1. Giữ nguyên 100% chức năng nghiệp vụ. Báo cáo chỉ nói về công nghệ nền, hiệu năng, độ tin cậy, bảo mật vận hành.
2. Không bịa số liệu. Cột kết quả đo để trống hoặc ghi "chưa đo" cho đến khi có số thật. Con số mục tiêu phải gắn nhãn "mục tiêu".
3. Với mỗi cải tiến, nêu rõ đánh đổi (trade-off), không chỉ nêu ưu điểm.
4. Văn phong học thuật, rõ ràng, tiếng Việt, ngắn gọn, tránh liệt kê rời rạc không giải thích.

CẤU TRÚC BÁO CÁO
1. Tóm tắt điều hành (tối đa nửa trang): hiện trạng, vấn đề chính, hướng cải tiến, kết quả kỳ vọng.
2. Tổng quan kiến trúc hiện tại (kèm sơ đồ Mermaid của pipeline request và luồng realtime/Outbox).
3. BẢNG CHÍNH: "Công nghệ hiện tại theo từng chức năng và hướng cải tiến", gồm các cột:
   | Phân hệ | Chức năng | Công nghệ hiện tại | Vấn đề/điểm nghẽn | Mức ảnh hưởng tới DB | Công nghệ cải tiến đề xuất | Cơ chế nhất quán/invalidate | Độ ưu tiên | Độ khó | Chỉ số đo để xác nhận |
   Phải phủ đủ các phân hệ A-K, tối thiểu gồm: đăng nhập/session, refresh token, rate limiter, PermissionChecker, ProjectAccessBehavior, Kanban read/move (WIP), getalltasks, Calendar, Dashboard, Reports, ActivityLogs/chấm đỏ, thông báo + Outbox + DeadlineNotificationService, SignalR realtime + Presence, Chat, upload tệp, AI Chatbot (Text-to-SQL + pgvector), Breakdown/Summarize/Forecast, Recycle Bin, bulk import.
4. Phân tích chi tiết từng nhóm cải tiến (Redis, index/truy vấn, Outbox + RabbitMQ/SKIP LOCKED, SignalR backplane, Polly cho AI, quan sát hệ thống). Mỗi nhóm gồm: vấn đề, giải pháp, sơ đồ luồng trước/sau, rủi ro, cách kiểm chứng hành vi nghiệp vụ không đổi.
5. Kế hoạch kiểm thử: bảng kịch bản (ID, mục tiêu, quy mô, chỉ số, tiêu chí đạt) cho hiệu năng, quá tải/tắc nghẽn, đồng thời, bảo mật có quy mô (brute-force, flood, IDOR 10.000 ID, prompt injection...).
6. BẢNG KẾT QUẢ Before/After (để trống số): RPS tối đa, p95 theo endpoint chính, số query DB/giây, CPU/RAM, độ trễ thông báo end-to-end, số kết nối SignalR chịu được, tỷ lệ lỗi, điểm gãy. Ba cột: Baseline | + Redis | + Redis + RabbitMQ (hoặc SKIP LOCKED).
7. Môi trường đo: cấu hình máy, số instance, kích thước dữ liệu seed, công cụ và phiên bản.
8. Bug/rủi ro phát hiện và cách vá (mục để điền khi test xong, gợi ý sẵn: race condition WIP, xử lý trùng Outbox khi nhiều instance, nhất quán cache session).
9. Hạn chế và hướng phát triển.
10. Phụ lục: danh sách script test, cấu hình Docker Compose đề xuất (API x2, Nginx, PostgreSQL+pgvector, Redis, RabbitMQ, Prometheus, Grafana).

ĐỊNH DẠNG ĐẦU RA
Markdown, bảng rõ ràng, sơ đồ Mermaid. Cuối báo cáo thêm 1 đoạn "Mô tả thành tựu cho CV/slide" với các chỗ [điền số thật] thay vì số bịa.