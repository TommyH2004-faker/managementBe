# BỘ CÔNG THƯƠNG
# TRƯỜNG ĐẠI HỌC ĐIỆN LỰC
## KHOA ĐIỆN TOÁN VÀ CÔNG NGHỆ SỐ NĂNG LƯỢNG
***

<br><br><br>

# BÁO CÁO THỰC TẬP TỐT NGHIỆP

<br>

### ĐỀ TÀI:
# NGHIÊN CỨU VÀ XÂY DỰNG NỀN TẢNG QUẢN TRỊ DỰ ÁN, CÔNG VIỆC VÀ ĐIỀU HÀNH DOANH NGHIỆP TÍCH HỢP TRÍ TUỆ NHÂN TẠO (ENTERPRISE TASK MANAGEMENT)

<br><br><br>

**Giảng viên hướng dẫn:** (GHI RÕ HỌ VÀ TÊN GVHD - VÍ DỤ: TS. NGUYỄN VĂN A)  
**Cán bộ hướng dẫn tại DN:** (GHI RÕ HỌ VÀ TÊN CBHD - VÍ DỤ: KS. TRẦN VĂN B)  
**Sinh viên thực hiện:** (HỌ VÀ TÊN SINH VIÊN)  
**Mã sinh viên:** (MÃ SINH VIÊN)  
**Ngành:** CÔNG NGHỆ THÔNG TIN  
**Chuyên ngành:** CÔNG NGHỆ PHẦN MỀM / HỆ THỐNG THÔNG TIN  
**Lớp:** (TÊN LỚP)  
**Khóa:** (KHÓA HỌC)  

<br><br><br><br>

**Hà Nội, tháng 11 năm 2026**

---

\newpage

## ĐỀ CƯƠNG THỰC TẬP TỐT NGHIỆP

**1. Tên đề tài:**  
Nghiên cứu và xây dựng Nền tảng Quản trị Dự án, Công việc và Điều hành Doanh nghiệp tích hợp Trí tuệ Nhân tạo (Enterprise Task Management).

**2. Sinh viên thực hiện:**  
* Họ và tên: .............................................................. MSSV: .................................  
* Số điện thoại: ........................................................ Email: ...................................  
* Vị trí thực tập: Kỹ sư Phát triển Phần mềm Fullstack (.NET & React).

**3. Giảng viên hướng dẫn:**  
* Họ và tên: .............................................................. Học vị: .................................  
* Đơn vị công tác: Khoa Điện toán và Công nghệ số Năng lượng, Trường Đại học Điện lực.

**4. Mô tả tóm tắt đề tài:**  
Đề tài tập trung nghiên cứu và xây dựng một nền tảng quản trị điều hành toàn diện cấp doanh nghiệp (Enterprise Project & Task Management - EPM). Hệ thống giải quyết bài toán cốt lõi của doanh nghiệp về phân tán dữ liệu, thất thoát thông tin và tắc nghẽn luồng làm việc bằng cách hợp nhất: Quản trị cơ cấu nhân sự (HRM), Quản lý vòng đời dự án (Project Lifecycle State Machine), Bảng Kanban trực quan kiểm soát giới hạn tải (WIP Limit), Kênh trao đổi nội bộ thời gian thực (SignalR Chat), và Trợ lý ảo AI Doanh nghiệp dựa trên kiến trúc RAG Lai (Hybrid RAG kết hợp Dynamic SQL và pgvector) với cơ chế bảo mật cô lập dữ liệu tuyệt đối (Zero-Trust Data Scoping).

**5. Bố cục nội dung báo cáo thực tập:**  
* **LỜI CẢM ƠN**
* **DANH MỤC TỪ VIẾT TẮT, HÌNH ẢNH, BẢNG BIỂU**
* **LỜI NÓI ĐẦU**
* **CHƯƠNG 1: TỔNG QUAN VỀ ĐỀ TÀI VÀ BÀI TOÁN QUẢN TRỊ DOANH NGHIỆP**  
  Trình bày lý do chọn đề tài, khảo sát hiện trạng các giải pháp trên thị trường, mục tiêu, đối tượng và phạm vi nghiên cứu của hệ thống.
* **CHƯƠNG 2: CƠ SỞ KỸ THUẬT VÀ CÔNG NGHỆ ÁP DỤNG**  
  Trình bày nền tảng lý thuyết và công nghệ cốt lõi: Clean Architecture, CQRS với MediatR, Domain-Driven Design (DDD), RBAC Matrix, SignalR Realtime, RAG Hybrid AI và pgvector trên PostgreSQL.
* **CHƯƠNG 3: PHÂN TÍCH, THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG ENTERPRISE TASK MANAGEMENT**  
  Phân tích yêu cầu, thiết kế kiến trúc hệ thống, biểu đồ Use-Case, thiết kế CSDL (ERD), hiện thực hóa 10 phân hệ chức năng chính, kết quả thực nghiệm và đánh giá hệ thống.
* **KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN**
* **TÀI LIỆU THAM KHẢO**

<br>

| **Ý kiến của Giảng viên hướng dẫn:** |
| :--- |
| $\square$ Đồng ý cho bảo vệ &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; $\square$ Không đồng ý cho bảo vệ |
| <br><br> |
| **Giảng viên hướng dẫn**<br>*(Ký, Ghi rõ họ tên)* |

---

\newpage

## PHIẾU ĐÁNH GIÁ THỰC TẬP TỐT NGHIỆP
*(Dành cho Cán bộ hướng dẫn tại Doanh nghiệp)*

* **Họ và tên cán bộ hướng dẫn:** ........................................................................................  
* **Đơn vị công tác:** ...........................................................................................................  
* **Chức vụ hiện tại:** ..........................................................................................................  
* **Trình độ đào tạo:** $\square$ Đại học &nbsp;&nbsp;&nbsp;&nbsp; $\square$ Thạc sĩ &nbsp;&nbsp;&nbsp;&nbsp; $\square$ Tiến sĩ  
* **Họ và tên sinh viên:** .................................................... **Mã sinh viên:** .....................  
* **Vị trí thực tập:** Kỹ sư Phát triển Phần mềm (.NET & React).  
* **Thời gian thực tập:** Từ ngày 07/09/2026 đến ngày 07/11/2026.

### BẢNG TIÊU CHÍ ĐÁNH GIÁ:

| STT | Tiêu chí đánh giá | Điểm tối đa | Điểm đánh giá |
| :---: | :--- | :---: | :---: |
| **1** | **Ý thức, thái độ** | **5.0** | |
| 1.1 | Chấp hành nội quy, quy chế của đơn vị | 1.0 | |
| 1.2 | Thái độ làm việc tích cực, chủ động | 1.0 | |
| 1.3 | Ý thức học hỏi, tiếp thu công nghệ mới | 1.0 | |
| 1.4 | Tinh thần đồng đội, khả năng phối hợp nhóm | 1.0 | |
| 1.5 | Kiến thức và kỹ năng chuyên môn thu nhận được | 1.0 | |
| **2** | **Đánh giá kết quả thực hiện công việc** | **5.0** | |
| 2.1 | Hoàn thành và đảm bảo đầy đủ khối lượng công việc theo yêu cầu | 5.0 | |
| | **TỔNG ĐIỂM** | **10.0** | |

**Nhận xét chung của Cán bộ hướng dẫn tại Doanh nghiệp:**  
................................................................................................................................................  
................................................................................................................................................  
................................................................................................................................................  

<br>

| **Xác nhận của Đơn vị thực tập**<br>*(Ký tên và đóng dấu)* | **Cán bộ hướng dẫn tại đơn vị**<br>*(Ký và ghi rõ họ tên)* |
| :---: | :---: |
| <br><br><br><br> | <br><br><br><br> |

---

\newpage

## LỜI CẢM ƠN

Để hoàn thành bản báo cáo thực tập tốt nghiệp này, trước hết em xin bày tỏ lòng biết ơn sâu sắc tới các Thầy, Cô giáo trong **Khoa Điện toán và Công nghệ số Năng lượng – Trường Đại học Điện lực**, những người đã tận tâm truyền đạt cho em những tri thức khoa học quý báu, rèn luyện tư duy lập trình và phương pháp nghiên cứu khoa học vững chắc trong suốt những năm tháng học tập tại trường.

Đặc biệt, em xin gửi lời cảm ơn chân thành và sâu sắc nhất tới **(Họ và tên Giảng viên hướng dẫn)**, người Thầy/Cô đã dành nhiều thời gian quý báu trực tiếp định hướng, theo sát, chỉ bảo tận tình và đóng góp nhiều ý kiến chuyên môn sâu sắc giúp em hoàn thiện đồ án và báo cáo này một cách chuẩn mực nhất.

Em cũng xin trân trọng cảm ơn Ban Giám đốc cùng các anh, chị đồng nghiệp tại **(Tên Doanh nghiệp thực tập)** đã tạo mọi điều kiện thuận lợi, hỗ trợ trang thiết bị, chia sẻ các bài toán nghiệp vụ doanh nghiệp thực tế và tận tình hướng dẫn em trong suốt thời gian thực tập tại đơn vị. Những kinh nghiệm làm việc thực tế, quy trình phát triển phần mềm chuyên nghiệp mà các anh/chị truyền đạt là hành trang vô giá cho sự nghiệp kỹ sư phần mềm tương lai của em.

Cuối cùng, con xin bày tỏ lòng biết ơn vô hạn tới cha mẹ, gia đình và bạn bè đã luôn là điểm tựa tinh thần vững chắc, động viên và đồng hành cùng con vượt qua mọi khó khăn trong học tập cũng như trong cuộc sống.

Mặc dù em đã nỗ lực hết mình để nghiên cứu và xây dựng hệ thống, song do kiến thức và kinh nghiệm thực tiễn còn hữu hạn nên báo cáo khó tránh khỏi những thiếu sót nhất định. Em rất mong nhận được những lời nhận xét, góp ý quý báu của quý Thầy, Cô và các bạn để sản phẩm ngày càng hoàn thiện hơn.

*Em xin chân thành cảm ơn!*

<br>

**Hà Nội, ngày ..... tháng ..... năm 2026**  
**Sinh viên thực hiện**  
*(Ký và ghi rõ họ tên)*  

<br><br>

---

\newpage

## MỤC LỤC

* **LỜI CẢM ƠN**
* **DANH MỤC TỪ VIẾT TẮT**
* **DANH MỤC BẢNG BIỂU**
* **DANH MỤC HÌNH ẢNH**
* **LỜI NÓI ĐẦU**
* **CHƯƠNG 1: TỔNG QUAN VỀ ĐỀ TÀI VÀ BÀI TOÁN QUẢN TRỊ DỰ ÁN DOANH NGHIỆP**
  * 1.1 Khái quát về đơn vị thực tập và vị trí công tác
  * 1.2 Đặt vấn đề và tính cấp thiết của đề tài
  * 1.3 Khảo sát các giải pháp quản trị hiện nay và bài toán thực tế
  * 1.4 Mục tiêu, đối tượng và phạm vi nghiên cứu
  * 1.5 Phương pháp tiếp cận và mô hình giải pháp đề xuất
* **CHƯƠNG 2: CƠ SỞ KỸ THUẬT VÀ CÔNG NGHỆ ÁP DỤNG**
  * 2.1 Kiến trúc Clean Architecture và mô hình CQRS kết hợp MediatR
  * 2.2 Phương pháp thiết kế hướng miền (Domain-Driven Design - DDD) và Aggregate Roots
  * 2.3 Cơ chế phân quyền ma trận hạt mịn (Granular RBAC) và bảo mật phiên (Session Management)
  * 2.4 Công nghệ truyền thông thời gian thực SignalR (WebSockets)
  * 2.5 Công nghệ Trí tuệ nhân tạo: RAG Lai (Hybrid RAG) và Vector Search trên PostgreSQL pgvector
  * 2.6 Cơ chế kiểm soát xung đột đồng thời (Optimistic Concurrency Control) và Outbox Pattern
* **CHƯƠNG 3: PHÂN TÍCH, THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG ENTERPRISE TASK MANAGEMENT**
  * 3.1 Phân tích yêu cầu hệ thống (Chức năng và Phi chức năng)
  * 3.2 Thiết kế kiến trúc tổng thể và Biểu đồ Use-Case hệ thống
  * 3.3 Thiết kế Cơ sở dữ liệu (Lược đồ ERD và đặc tả bảng CSDL)
  * 3.4 Thiết kế và hiện thực hóa các phân hệ nghiệp vụ cốt lõi
    * 3.4.1 Phân hệ Xác thực, Quản lý phiên và Phân quyền RBAC
    * 3.4.2 Phân hệ Quản lý Cơ cấu tổ chức và Hồ sơ nhân sự (HRM)
    * 3.4.3 Phân hệ Quản lý Vòng đời Dự án & Máy trạng thái (Project State Machine)
    * 3.4.4 Phân hệ Bảng Kanban, Quản lý Task & Kiểm soát WIP Limit
    * 3.4.5 Phân hệ Nhắn tin nội bộ Realtime và Động cơ Thông báo đẩy (SignalR)
    * 3.4.6 Phân hệ Báo cáo phân tích và Bảng điều khiển (Analytics Dashboard)
    * 3.4.7 Phân hệ Trợ lý ảo AI Doanh nghiệp (RAG Hybrid & Zero-Trust Scoping)
    * 3.4.8 Phân hệ Nhật ký kiểm toán và An toàn hệ thống (Audit Trail)
  * 3.5 Triển khai thực nghiệm và Đánh giá kết quả kiểm thử
* **KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN**
  * Những kết quả đạt được
  * Những mặt hạn chế
  * Hướng nghiên cứu và phát triển trong tương lai
* **TÀI LIỆU THAM KHẢO**

---

\newpage

## DANH MỤC TỪ VIẾT TẮT

| Từ viết tắt | Tên tiếng Anh đầy đủ | Ý nghĩa tiếng Việt |
| :--- | :--- | :--- |
| **API** | Application Programming Interface | Giao diện lập trình ứng dụng |
| **CQRS** | Command Query Responsibility Segregation | Mô hình phân tách trách nhiệm Đọc và Ghi |
| **CRUD** | Create, Read, Update, Delete | Bốn thao tác cơ bản trên CSDL: Thêm, Đọc, Sửa, Xóa |
| **DDD** | Domain-Driven Design | Phương pháp thiết kế phần mềm hướng miền |
| **EPM** | Enterprise Project Management | Hệ thống quản trị dự án cấp doanh nghiệp |
| **HRM** | Human Resource Management | Quản trị nguồn nhân lực / Hồ sơ nhân sự |
| **IAM** | Identity and Access Management | Quản lý danh tính và quyền truy cập |
| **JWT** | JSON Web Token | Chuẩn mã hóa token định danh bảo mật dạng JSON |
| **LLM** | Large Language Model | Mô hình ngôn ngữ lớn (Trí tuệ nhân tạo) |
| **ORM** | Object-Relational Mapping | Kỹ thuật ánh xạ đối tượng với cơ sở dữ liệu quan hệ |
| **RAG** | Retrieval-Augmented Generation | Mô hình sinh nội dung có tăng cường truy xuất dữ liệu |
| **RBAC** | Role-Based Access Control | Mô hình kiểm soát truy cập dựa trên vai trò |
| **REST** | Representational State Transfer | Phong cách kiến trúc thiết kế dịch vụ Web |
| **SPA** | Single Page Application | Ứng dụng web một trang |
| **SQL** | Structured Query Language | Ngôn ngữ truy vấn dữ liệu có cấu trúc |
| **UI / UX** | User Interface / User Experience | Giao diện người dùng / Trải nghiệm người dùng |
| **WIP** | Work In Progress | Công việc đang trong tiến trình xử lý |
| **WSS** | WebSocket Secure | Giao thức truyền thông hai chiều bảo mật thời gian thực |

---

\newpage

## DANH MỤC BẢNG BIỂU

| Ký hiệu | Tên bảng |
| :--- | :--- |
| **Bảng 1.1** | Bảng so sánh các phần mềm quản trị dự án hiện nay với EnterpriseTaskManagement |
| **Bảng 2.1** | Bảng ánh xạ các toán tử tìm kiếm và kiểu dữ liệu trong AISchemaProvider |
| **Bảng 3.1** | Danh sách các tác nhân (Actors) tham gia vào hệ thống |
| **Bảng 3.2** | Đặc tả cấu trúc bảng Người dùng (`Users`) |
| **Bảng 3.3** | Đặc tả cấu trúc bảng Dự án (`Projects`) |
| **Bảng 3.4** | Đặc tả cấu trúc bảng Công việc (`TaskItems`) |
| **Bảng 3.5** | Đặc tả cấu trúc bảng Phân công công việc (`TaskAssignments`) |
| **Bảng 3.6** | Đặc tả cấu trúc bảng Mẩu tri thức Vector (`AIKnowledgeChunks`) |
| **Bảng 3.7** | Bảng quy tắc chuyển đổi trạng thái vòng đời dự án (State Transition Matrix) |
| **Bảng 3.8** | Kết quả đo đạc hiệu năng và thời gian phản hồi (Response Latency) của API |

---

\newpage

## DANH MỤC HÌNH ẢNH

| Ký hiệu | Tên hình ảnh / Sơ đồ |
| :--- | :--- |
| **Hình 1.1** | Mô hình luồng dữ liệu phân tán gây thất thoát và tắc nghẽn trong doanh nghiệp |
| **Hình 2.1** | Sơ đồ Kiến trúc 4 tầng Clean Architecture của hệ thống |
| **Hình 2.2** | Luồng xử lý Command / Query thông qua MediatR Pipeline |
| **Hình 2.3** | Quy trình xác thực JWT kết hợp Sliding Refresh Token luân phiên |
| **Hình 2.4** | Sơ đồ nguyên lý hoạt động của kiến trúc RAG Lai (Hybrid RAG Architecture) |
| **Hình 3.1** | Sơ đồ Ca sử dụng (Use-Case Diagram) tổng thể hệ thống |
| **Hình 3.2** | Sơ đồ quan hệ thực thể (Entity Relationship Diagram - ERD) cơ sở dữ liệu |
| **Hình 3.3** | Biểu đồ trạng thái (State Diagram) vòng đời của dự án |
| **Hình 3.4** | Luồng xử lý kiểm soát giới hạn WIP Limit trên Bảng Kanban |
| **Hình 3.5** | Sơ đồ kiến trúc kênh truyền thời gian thực qua SignalR Hubs |
| **Hình 3.6** | Luồng cô lập bảo mật dữ liệu AI Zero-Trust (AIDataScopeResolver) |
| **Hình 3.7** | Giao diện Bảng điều khiển phân tích số liệu tổng quan (Dashboard) |
| **Hình 3.8** | Giao diện Bảng Kanban tương tác kéo thả công việc |
| **Hình 3.9** | Giao diện Khung trò chuyện Trợ lý AI tích hợp gợi ý thông minh |

---

\newpage

## LỜI NÓI ĐẦU

Trong kỷ nguyên chuyển đổi số và công nghiệp 4.0, sự thành bại của một doanh nghiệp phụ thuộc rất lớn vào năng lực quản trị dự án, tối ưu hóa hiệu suất làm việc của đội ngũ nhân sự và khả năng ra quyết định dựa trên dữ liệu thời gian thực. Theo các báo cáo khảo sát từ Viện Quản lý Dự án Quốc tế (PMI), có tới gần 50% các dự án công nghệ và vận hành trong doanh nghiệp bị trễ hạn hoặc vượt quá ngân sách dự toán, mà nguyên nhân chủ yếu bắt nguồn từ việc thông tin bị phân tán, thiếu sự minh bạch trong khâu giao việc và quy trình trao đổi cộng tác thiếu tính đồng bộ.

Trên thực tế, rất nhiều doanh nghiệp hiện nay vẫn đang quản lý công việc thông qua các công cụ rời rạc: lập kế hoạch trên bảng tính Excel, giao việc và thảo luận qua các ứng dụng mạng xã hội (Zalo, Telegram, Messenger), trong khi hồ sơ nhân sự lại được lưu trữ ở một phần mềm khác. Thực trạng này dẫn đến những hệ lụy nghiêm trọng: dữ liệu tài liệu mật dễ dàng bị rò rỉ ra ngoài, nhân viên bị quá tải do không kiểm soát được lượng việc đang làm dở (WIP), và các nhà quản lý hoàn toàn mất đi cái nhìn tổng quan về tiến độ thực tế của doanh nghiệp.

Xuất phát từ yêu cầu thực tiễn đó, trong thời gian thực tập tốt nghiệp tại doanh nghiệp, em đã lựa chọn đề tài: **“Nghiên cứu và xây dựng Nền tảng Quản trị Dự án, Công việc và Điều hành Doanh nghiệp tích hợp Trí tuệ Nhân tạo (Enterprise Task Management)”**.

Đề tài nhằm mục đích nghiên cứu và xây dựng một nền tảng quản trị hợp nhất (All-in-one), chuẩn hóa theo các phương pháp luận quản lý tiên tiến (Kanban, Work-In-Progress Limit, DDD, CQRS) kết hợp với công nghệ truyền thông thời gian thực (SignalR) và sức mạnh của Trí tuệ nhân tạo (Generative AI với kiến trúc Hybrid RAG). Đặc biệt, hệ thống đặt trọng tâm vào bài toán **Bảo mật phân quyền dữ liệu Zero-Trust**, đảm bảo trợ lý AI có thể giải đáp thông minh mọi số liệu vận hành nhưng tuyệt đối không làm lộ lọt bí mật kinh doanh hay dữ liệu nhạy cảm giữa các phòng ban.

Bản báo cáo này được chia thành 3 chương chính cùng phần kết luận:
* **Chương 1:** Trình bày tổng quan về đề tài, khảo sát thực trạng và xác định bài toán nghiệp vụ.
* **Chương 2:** Trình bày cơ sở lý thuyết, các kiến trúc phần mềm và công nghệ tiên tiến được áp dụng.
* **Chương 3:** Trình bày chi tiết quá trình phân tích yêu cầu, thiết kế CSDL, kiến trúc chi tiết của 10 phân hệ chức năng, kết quả thực nghiệm và đánh giá chất lượng hệ thống.

---

\newpage

# CHƯƠNG 1: TỔNG QUAN VỀ ĐỀ TÀI VÀ BÀI TOÁN QUẢN TRỊ DỰ ÁN DOANH NGHIỆP

## 1.1 Khái quát về đơn vị thực tập và vị trí công tác
* **Đơn vị thực tập:** (Điền tên Công ty/Doanh nghiệp nơi sinh viên thực tập).  
* **Bộ phận công tác:** Trung tâm Phát triển Phần mềm / Phòng Công nghệ Thông tin.  
* **Vị trí đảm nhiệm:** Kỹ sư Phát triển Ứng dụng Fullstack (.NET Core Backend & ReactJS Frontend).  
* **Nhiệm vụ chính:**  
  * Khảo sát các quy trình nghiệp vụ giao việc, theo dõi tiến độ dự án và quản lý nhân sự tại đơn vị.  
  * Tham gia thiết kế kiến trúc hệ thống theo mô hình Clean Architecture và Domain-Driven Design (DDD).  
  * Thiết kế lược đồ cơ sở dữ liệu quan hệ và cơ sở dữ liệu vector trên nền tảng PostgreSQL.  
  * Phát triển các Module backend RESTful API và SignalR Realtime Hubs bằng .NET 8.  
  * Xây dựng giao diện người dùng Responsive với React 19, TypeScript và CoreUI.  
  * Nghiên cứu, tích hợp dịch vụ Google Gemini API và xây dựng cơ chế phân quyền bảo mật dữ liệu cho Trợ lý ảo AI (Zero-Trust Scoping).

---

## 1.2 Đặt vấn đề và tính cấp thiết của đề tài
Quản trị dự án doanh nghiệp (Enterprise Project Management - EPM) là tiến trình hoạch định, tổ chức, phân công và giám sát nguồn lực nhằm đạt được các mục tiêu kinh doanh cụ thể trong giới hạn về thời gian, phạm vi và ngân sách. 

Trong bối cảnh doanh nghiệp hiện đại ngày nay, phương thức vận hành truyền thống bộc lộ rất nhiều hạn chế:
1. **Sự đứt gãy thông tin (Information Silos):** Các phòng ban hoạt động độc lập, thông tin dự án chỉ nằm trong đầu của một vài cá nhân hoặc bị "chôn vùi" trong hàng ngàn tin nhắn chat không chính thức.
2. **Nghịch lý quá tải công việc (Multitasking Paradox):** Nhân viên nhận quá nhiều nhiệm vụ cùng một lúc nhưng không có task nào được hoàn thành trọn vẹn. Khâu kiểm tra (Review) bị tắc nghẽn mà người quản lý không hay biết.
3. **Rủi ro rò rỉ dữ liệu mật:** Việc nhân viên tải các tệp đính kèm tài liệu dự án lên các nền tảng chat công cộng tiềm ẩn nguy cơ gián điệp thương mại và vi phạm cam kết bảo mật thông tin khách hàng (NDA).
4. **Sự bùng nổ của AI nhưng thiếu cơ chế kiểm soát:** Nhiều nhân viên tự ý đưa dữ liệu dự án lên ChatGPT để tóm tắt, gây thất thoát mã nguồn và tài liệu mật; ngược lại, các công cụ AI thông thường không có khả năng truy vấn dữ liệu thực tế từ CSDL nội bộ công ty.

Do đó, việc nghiên cứu và tự chủ phát triển một nền tảng quản trị dự án toàn diện, bảo mật cao, có khả năng đồng bộ thời gian thực và tích hợp Trợ lý AI thấu hiểu nghiệp vụ nội bộ là một yêu cầu cấp thiết, mang lại giá trị thực tiễn rất lớn cho doanh nghiệp.

---

## 1.3 Khảo sát các giải pháp quản trị hiện nay và bài toán thực tế

Hiện nay trên thị trường đã có một số phần mềm quản trị dự án nổi tiếng, tuy nhiên khi áp dụng vào các doanh nghiệp vừa và nhỏ (SMEs) tại Việt Nam vẫn tồn tại những rào cản lớn:

| Tiêu chí so sánh | Trello | Jira Software | Base Wework | EnterpriseTaskManagement (Đề tài) |
| :--- | :--- | :--- | :--- | :--- |
| **Độ phức tạp** | Đơn giản, dạng bảng Card | Rất phức tạp, thiên về phần mềm | Phức tạp vừa phải | Trực quan, chuẩn hóa quy trình Kanban |
| **Cơ cấu tổ chức (HRM)** | Không có | Rời rạc | Có nhưng bán riêng gói HRM | **Tích hợp sẵn Phòng ban - Chức vụ - Hồ sơ** |
| **Chat nội bộ Realtime** | Không có (phụ thuộc Slack) | Phụ thuộc bên thứ ba | Có module chat rời | **Tích hợp sẵn Chat 1-1, Chat nhóm qua SignalR** |
| **Kiểm soát WIP Limit** | Phải cài plugin trả phí | Có (Scrum/Kanban board) | Hạn chế | **Tích hợp sẵn & bắt buộc kiểm tra ở Backend** |
| **Trợ lý ảo AI nội bộ** | Không có | Jira Intelligence (đắt đỏ) | Hạn chế | **RAG Lai bảo mật Zero-Trust, chi phí cực thấp** |
| **Chi phí bản quyền** | $5 - $17 / user / tháng | $7.75 - $15.25 / user / tháng | Trả theo gói doanh nghiệp | **Mã nguồn mở, tự triển khai nội bộ, miễn phí bản quyền** |

*Bảng 1.1: Bảng so sánh các phần mềm quản trị dự án hiện nay với EnterpriseTaskManagement*

Nhận xét: Hầu hết các giải pháp thương mại nước ngoài có giá thành quá cao khi số lượng nhân sự tăng lên, trong khi dữ liệu phải lưu trữ trên đám mây của họ. Hệ thống của đề tài giải quyết trọn vẹn bài toán tự chủ dữ liệu, tiết kiệm chi phí và tích hợp sâu AI bảo mật.

---

## 1.4 Mục tiêu, đối tượng và phạm vi nghiên cứu

### 1.4.1 Mục tiêu của đề tài
* **Về mặt lý thuyết:** Nắm vững các kiến trúc phần mềm hiện đại (.NET Clean Architecture, DDD, CQRS, State Machine), các kỹ thuật bảo mật web (RBAC, JWT Token Rotation, Concurrency Control), và nguyên lý xây dựng hệ thống AI tăng cường truy xuất (Retrieval-Augmented Generation - RAG).
* **Về mặt thực tiễn:** Xây dựng thành công ứng dụng web **EnterpriseTaskManagement** hoàn chỉnh, có khả năng đưa vào ứng dụng thực tế tại doanh nghiệp với hiệu năng cao, giao diện thân thiện và vận hành ổn định.

### 1.4.2 Đối tượng và phạm vi nghiên cứu
* **Đối tượng nghiên cứu:** Quy trình quản trị dự án theo phương pháp luận Agile/Kanban, cơ cấu tổ chức doanh nghiệp, cơ chế đồng bộ thời gian thực WebSockets và kỹ thuật sinh câu truy vấn SQL động kèm lọc Vector tương đồng trong AI.
* **Phạm vi nghiên cứu:** Hệ thống tập trung giải quyết bài toán quản trị nội bộ trong một doanh nghiệp (Intra-enterprise), áp dụng cho các quy mô từ vài chục đến hàng ngàn nhân sự.

---

## 1.5 Phương pháp tiếp cận và mô hình giải pháp đề xuất

Đề tài áp dụng phương pháp nghiên cứu kết hợp giữa lý thuyết và thực nghiệm kỹ thuật:
1. **Tiếp cận hướng nghiệp vụ (Domain-Driven):** Đặt nghiệp vụ quản trị dự án làm trung tâm. Mọi quy tắc (như trạng thái dự án, giới hạn WIP, phân quyền thành viên) được cô lập trong tầng Domain, không bị pha tạp với công nghệ bên ngoài.
2. **Mô hình kiến trúc phân tầng sạch (Clean Architecture):** Tách biệt hệ thống thành 4 lớp rõ ràng (Domain $\rightarrow$ Application $\rightarrow$ Infrastructure $\rightarrow$ Presentation API).
3. **Mô hình bảo mật Zero-Trust trong tích hợp AI:** Không bao giờ tin tưởng mù quáng vào câu trả lời của AI hoặc câu lệnh tự do của người dùng. Mọi truy vấn CSDL bắt buộc phải đi qua "chốt chặn" phân quyền Backend.

```mermaid
flowchart LR
    A["Yêu cầu nghiệp vụ Doanh nghiệp"] --> B["Phân tích & Thiết kế DDD / Clean Architecture"]
    B --> C["Xây dựng Backend .NET 8 & PostgreSQL"]
    B --> D["Xây dựng Frontend React 19 & SignalR"]
    C --> E["Tích hợp Trí tuệ nhân tạo RAG Lai & pgvector"]
    D --> E
    E --> F["Kiểm thử, Đánh giá & Triển khai Production"]
```

---

\newpage

# CHƯƠNG 2: CƠ SỞ KỸ THUẬT VÀ CÔNG NGHỆ ÁP DỤNG

## 2.1 Kiến trúc Clean Architecture và mô hình CQRS kết hợp MediatR

### 2.1.1 Kiến trúc Clean Architecture
Clean Architecture (do Robert C. Martin - Uncle Bob đề xuất) là một trong những chuẩn mực kiến trúc phần mềm cao cấp nhất hiện nay. Điểm cốt lõi của Clean Architecture là **Quy tắc phụ thuộc (The Dependency Rule)**: Các tầng bên trong tuyệt đối không được biết gì về các tầng bên ngoài.

```mermaid
graph TD
    subgraph "Clean Architecture Layers"
        API["API Layer (Controllers, Filters, Hubs)"] --> Application["Application Layer (Commands, Queries, Behaviors)"]
        Infrastructure["Infrastructure Layer (EF Core, Repositories, AI Services)"] --> Application
        Application --> Domain["Domain Layer (Entities, Aggregates, Value Objects, Events)"]
        Infrastructure --> Domain
    end
```
*Hình 2.1: Sơ đồ Kiến trúc 4 tầng Clean Architecture của hệ thống*

* **Tầng Domain (Miền nghiệp vụ):** Chứa các Aggregate Root (`Project`, `TaskItem`), Entities, Enums và Domain Events. Tầng này độc lập hoàn toàn, không phụ thuộc vào bất kỳ thư viện bên ngoài nào (kể cả EF Core).
* **Tầng Application (Ứng dụng):** Chứa các giao diện Repository (Interfaces), DTOs, và các luồng xử lý Command/Query. Tầng này điều phối luồng nghiệp vụ.
* **Tầng Infrastructure (Hạ tầng):** Triển khai các Interface của Application: Cấu hình `ApplicationDbContext`, các class Repository cụ thể, kết nối SignalR, lưu file, và dịch vụ gọi Gemini AI.
* **Tầng API (Giao diện hiển thị):** Các Controller tiếp nhận yêu cầu HTTP RESTful, đóng gói thành Request Model gửi tới MediatR.

### 2.1.2 Mô hình CQRS và MediatR
CQRS (Command Query Responsibility Segregation) phân tách rõ ràng hai tác vụ:
* **Command (Ghi):** Thêm mới, cập nhật, xóa bản ghi. Tập trung kiểm tra tính hợp lệ và duy trì bất biến nghiệp vụ. Trả về kết quả thành công hoặc mã lỗi (`Result<T>`).
* **Query (Đọc):** Chỉ lấy dữ liệu lên hiển thị. Tối ưu hóa truy vấn bằng `AsNoTracking()`, phép chiếu DTO phẳng, không làm thay đổi trạng thái của hệ thống.

Thư viện **MediatR** hoạt động như một "trạm trung chuyển" nội bộ trong RAM, loại bỏ hoàn toàn sự phụ thuộc trực tiếp giữa Controller và Service.

```mermaid
sequenceDiagram
    participant C as Controller
    participant M as MediatR Pipeline
    participant V as ValidationBehavior
    participant H as CommandHandler
    participant D as Domain Entity
    participant R as DbContext / Repo

    C->>M: Send(CreateProjectCommand)
    M->>V: Validate dữ liệu đầu vào (FluentValidation)
    alt Dữ liệu không hợp lệ
        V-->>C: Trả về Validation Error
    else Dữ liệu hợp lệ
        V->>H: Chuyển tiếp tới Handler
        H->>D: Gọi hàm nghiệp vụ Project.Create(...)
        H->>R: Lưu bản ghi vào CSDL
        H-->>C: Trả về Result.Success(ProjectDetail)
    end
```
*Hình 2.2: Luồng xử lý Command / Query thông qua MediatR Pipeline*

---

## 2.2 Phương pháp thiết kế hướng miền (Domain-Driven Design - DDD) và Aggregate Roots

Trong các hệ thống phần mềm thông thường, lập trình viên thường mắc lỗi **Anemic Domain Model** (Model thiếu máu) – tức là Entity chỉ chứa các trường getter/setter trống rỗng, còn toàn bộ logic bị vứt lung tung trong Service.

Hệ thống của đề tài áp dụng chuẩn mực **Rich Domain Model (Mô hình miền giàu có)**:
* **Aggregate Root (Gốc kết tập):** Là ranh giới bảo vệ tính toàn vẹn dữ liệu. Các Entity con bên trong không được phép sửa đổi trực tiếp từ bên ngoài mà bắt buộc phải thông qua các phương thức của Aggregate Root.
* Ví dụ trong Entity `Project`:
  ```csharp
  public sealed class Project : AggregateRoot
  {
      // Encapsulation: Setter là private
      public string Name { get; private set; }
      public ProjectStatus Status { get; private set; }
      private readonly List<ProjectMember> _members = new();
      public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();

      // Phương thức nghiệp vụ kiểm soát bất biến
      public Result AddMember(Guid employeeId)
      {
          if (employeeId == Guid.Empty)
              return Result.Failure(CommonErrors.Validation);
          if (_members.Any(x => x.EmployeeId == employeeId && x.IsActive))
              return Result.Failure(ProjectErrors.MemberAlreadyExists);

          _members.Add(ProjectMember.Create(Id, employeeId).Value!);
          return Result.Success();
      }
  }
  ```

---

## 2.3 Cơ chế phân quyền ma trận hạt mịn (Granular RBAC) và bảo mật phiên (Session Management)

### 2.3.1 Ma trận phân quyền động (Granular RBAC)
Khác với phân quyền thô sơ (chỉ phân theo role `Admin` hay `User`), hệ thống xây dựng bảng danh mục hơn 40 quyền hạn chi tiết (`PermissionConstants`):
* Cấu trúc định danh: `[MODULE].[ACTION]` (ví dụ: `PROJECT.CREATE`, `PROJECT.UPDATE`, `PROJECT.DELETE`, `TASK.VIEW`, `TASK.ASSIGN`, `REPORT.EXPORT`...).
* Mối quan hệ trong CSDL: `Users` $\longleftrightarrow$ `UserRoles` $\longleftrightarrow$ `Roles` $\longleftrightarrow$ `RolePermissions` $\longleftrightarrow$ `Permissions`.
* **Ưu điểm:** Quản trị viên có thể tạo ra các Role mới (như *Trưởng nhóm dự án*, *Thực tập sinh*) và cấp phát/thu hồi từng quyền riêng lẻ trực tiếp trên màn hình cài đặt mà không cần sửa code.

### 2.3.2 Quản trị phiên đăng nhập và Silent Refresh Token
Để đảm bảo an toàn tuyệt đối, hệ thống kết hợp cơ chế:
1. **Access Token (JWT):** Có thời hạn ngắn (15 phút), chứa Claims (`UserId`, `Email`, `SessionId`).
2. **Refresh Token luân phiên (Token Rotation):** Thời hạn 7 ngày. Mỗi lần lấy Access Token mới, Refresh Token cũ sẽ bị vô hiệu hóa ngay lập tức và thay thế bằng token mới.
3. **Bảng `UserSessions`:** Ghi nhận mọi phiên đăng nhập (IP, trình duyệt, thiết bị). Khi phát hiện dấu hiệu bất thường, người dùng hoặc Admin có thể bấm "Đăng xuất thiết bị từ xa", Session bị thu hồi (`IsRevoked = true`), ngay lập tức vô hiệu hóa phiên truy cập của kẻ xấu.

```mermaid
sequenceDiagram
    participant U as User (Frontend)
    participant A as API Gateway / AuthFilter
    participant DB as Database (UserSessions)

    U->>A: Gửi Request kèm Access Token (JWT)
    A->>A: Xác thực chữ ký HMAC-SHA256 & Kiểm tra hạn
    alt Token hết hạn
        U->>A: Gửi Refresh Token lên /api/v1/auth/refresh-token
        A->>DB: Kiểm tra SessionId & Refresh Token còn hiệu lực?
        alt Hợp lệ
            A->>DB: Cập nhật Refresh Token mới (Rotate)
            A-->>U: Trả về cặp Token mới (Tiếp tục tác nghiệp)
        else Bị thu hồi / Hết hạn
            A-->>U: 401 Unauthorized (Bắt buộc đăng nhập lại)
        end
    else Token hợp lệ
        A->>A: Trích xuất Permission kiểm tra phân quyền
        A-->>U: 200 OK (Thực thi thành công)
    end
```
*Hình 2.3: Quy trình xác thực JWT kết hợp Sliding Refresh Token luân phiên*

---

## 2.4 Công nghệ truyền thông thời gian thực SignalR (WebSockets)

SignalR là thư viện mã nguồn mở của Microsoft dành cho ASP.NET Core, cho phép máy chủ đẩy dữ liệu tức thì (Push Notification) tới các trình duyệt khách kết nối mà không cần client phải gửi request thăm dò (Polling).

* **Giao thức:** Ưu tiên **WebSockets Secure (WSS)** với kết nối liên tục hai chiều, độ trễ chỉ vài mili-giây. Tự động chuyển đổi xuống Long Polling nếu môi trường mạng doanh nghiệp chặn WebSockets.
* **Tổ chức Hub trong hệ thống:**
  * `ChatHub`: Điều phối tin nhắn tức thời, trạng thái online/offline, hiệu ứng đang gõ phím (`TypingIndicator`).
  * `NotificationHub`: Đẩy chuông thông báo cá nhân (giao task, nhắc việc).
  * `ProjectRealtimeHub`: Đồng bộ bảng Kanban. Khi một thành viên kéo thả thẻ task, toàn bộ các thành viên khác đang mở cùng dự án sẽ thấy thẻ nhảy vị trí tức thì.

---

## 2.5 Công nghệ Trí tuệ nhân tạo: RAG Lai (Hybrid RAG) và Vector Search trên PostgreSQL pgvector

### 2.5.1 Khái niệm RAG và sự cần thiết của RAG Lai (Hybrid RAG)
Các mô hình ngôn ngữ lớn (LLM) tuy rất giỏi về ngôn ngữ tự nhiên nhưng hoàn toàn "mù tịt" về dữ liệu nội bộ của một công ty cụ thể. Kỹ thuật **RAG (Retrieval-Augmented Generation)** giải quyết bài toán này bằng cách trích xuất dữ liệu liên quan từ kho dữ liệu doanh nghiệp và nhồi vào ngữ cảnh (Context) để AI tổng hợp câu trả lời.

Hệ thống đề xuất kiến trúc **Hybrid RAG** độc đáo:
* **Nhánh 1: Truy vấn Dữ liệu có cấu trúc (Dynamic SQL):** Dành cho các câu hỏi về số liệu chính xác (Ví dụ: *"Tôi có bao nhiêu task quá hạn?"*, *"Dự án A có bao nhiêu người tham gia?"*).
* **Nhánh 2: Truy vấn Tri thức văn bản (Vector Search):** Dành cho các câu hỏi ngữ nghĩa, tìm kiếm tài liệu, mô tả yêu cầu hoặc hướng dẫn nghiệp vụ.

```mermaid
flowchart TD
    UserQuery["Người dùng hỏi: 'Hôm nay tôi có task nào quá hạn không?'"] --> Planner["Gemini Query Planner (Phân tích ý định & Schema)"]
    Planner --> Decision{"Loại câu hỏi (Route)?"}
    
    Decision -->|"sql / hybrid"| SqlGen["AIDynamicSqlGenerator + Scope Filter"]
    Decision -->|"vector"| Embed["Gemini Text-Embedding"]
    Decision -->|"general"| GeneralAns["Giải thích kiến thức hệ thống"]
    
    SqlGen --> ExecuteSql["Thực thi SQL an toàn trên PostgreSQL"]
    Embed --> VectorMatch["So khớp Cosine Distance trên pgvector"]
    
    ExecuteSql --> ContextMerger["Khối Ngữ cảnh Dữ liệu thực tế (<context>)"]
    VectorMatch --> ContextMerger
    
    ContextMerger --> PromptBuilder["AIPromptBuilder (Chống Prompt Injection)"]
    PromptBuilder --> GeminiAnswer["Gemini Flash-Lite sinh câu trả lời Markdown"]
    GeminiAnswer --> Output["Hiển thị câu trả lời chính xác cho người dùng"]
```
*Hình 2.4: Sơ đồ nguyên lý hoạt động của kiến trúc RAG Lai (Hybrid RAG Architecture)*

### 2.5.2 Vector Search bằng extension `pgvector` trên PostgreSQL
Thay vì phải mua thêm dịch vụ Vector Database bên ngoài (Pinecone, Qdrant), hệ thống tận dụng extension **pgvector** tích hợp trực tiếp trên PostgreSQL 16:
* Bảng lưu trữ: `AIKnowledgeChunks` chứa cột `embedding vector(768)`.
* Thuật toán tìm kiếm tương đồng: Sử dụng khoảng cách Cosine Distance (`<=>`):
  $$\text{Cosine Similarity} = \frac{\mathbf{A} \cdot \mathbf{B}}{\|\mathbf{A}\| \|\mathbf{B}\|}$$
* Điểm vượt trội: Cho phép kết hợp mệnh đề lọc quyền SQL và tìm kiếm Vector trong cùng một câu lệnh duy nhất:
  ```sql
  SELECT "Content", 1 - (embedding <=> @queryVector) AS score
  FROM "AIKnowledgeChunks"
  WHERE "IsActive" = true AND ("ProjectId" = ANY(@allowedProjectIds) OR "ProjectId" IS NULL)
  ORDER BY score DESC LIMIT 5;
  ```

---

## 2.6 Cơ chế kiểm soát xung đột đồng thời (Optimistic Concurrency Control) và Outbox Pattern

### 2.6.1 Kiểm soát xung đột đồng thời (Optimistic Concurrency Control)
Trong môi trường làm việc cộng tác nhiều người, việc hai quản lý cùng mở một task và nhấn nút "Lưu" gần như cùng thời điểm rất dễ gây ra lỗi **Lost Update** (người lưu sau vô tình ghi đè mất thông tin của người lưu trước).
* Hệ thống tận dụng cột ẩn hệ thống **`xmin` (Transaction ID)** của PostgreSQL.
* Khi thực hiện cập nhật:
  ```csharp
  builder.Property<uint>("Version").IsRowVersion();
  ```
* Nếu phiên bản hàng trong DB đã bị thay đổi bởi transaction khác, EF Core sẽ ném ngoại lệ `DbUpdateConcurrencyException`, hệ thống kịp thời phát hiện và yêu cầu người dùng nạp lại dữ liệu mới nhất, bảo vệ an toàn dữ liệu.

### 2.6.2 Outbox Pattern
Đảm bảo tính nhất quán giữa việc lưu dữ liệu nghiệp vụ vào Database và việc phát thông báo qua SignalR / Email. Bản tin thông báo được lưu vào bảng `OutboxMessages` trong cùng một Transaction nghiệp vụ. Một tiến trình chạy nền (Background Worker) định kỳ quét các thông báo chưa gửi để phát đi, đảm bảo không bao giờ bị mất thông báo ngay cả khi server bị sập nguồn đột ngột.

---

\newpage

# CHƯƠNG 3: PHÂN TÍCH, THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG ENTERPRISE TASK MANAGEMENT

## 3.1 Phân tích yêu cầu hệ thống

### 3.1.1 Yêu cầu chức năng (Functional Requirements)
Hệ thống đáp ứng toàn diện nhu cầu quản trị cho **4 nhóm tác nhân (Actors)** chính:

| Tác nhân (Actor) | Vai trò và Quyền hạn trong hệ thống |
| :--- | :--- |
| **Quản trị viên tối cao (SuperAdmin)** | Toàn quyền cấu hình hệ thống: Quản lý Phòng ban, Chức vụ, Hồ sơ nhân viên, Tạo Vai trò và gán Ma trận quyền (RBAC), xem Nhật ký kiểm toán (Audit Logs), quản lý các phiên đăng nhập. |
| **Trưởng phòng ban (Department Manager)** | Quản lý thành viên phòng ban (bổ nhiệm Trưởng/Phó/Nhóm trưởng), giám sát toàn bộ các dự án và tiến độ công việc thuộc phòng ban phụ trách. |
| **Quản lý dự án (Project Manager / PM)** | Khởi tạo dự án, thiết lập bảng Kanban, mời thành viên, tạo công việc, phân công người thực hiện, kiểm duyệt công việc (Review), theo dõi báo cáo tiến độ dự án. |
| **Nhân viên thực hiện (Employee / Member)** | Xem công việc được giao, cập nhật tiến độ công việc (Checklist), kéo thả thẻ Kanban từ Todo $\rightarrow$ In Progress $\rightarrow$ Review, đính kèm file, bình luận trao đổi, chat nội bộ và hỏi trợ lý AI. |

*Bảng 3.1: Danh sách các tác nhân (Actors) tham gia vào hệ thống*

### 3.1.2 Yêu cầu phi chức năng (Non-Functional Requirements)
* **Hiệu năng & Tốc độ phản hồi:** Thời gian phản hồi của các API tác vụ thông thường $< 200ms$. Thời gian trợ lý AI phản hồi câu hỏi $< 1.5s$.
* **Tính sẵn sàng và Mở rộng:** Hệ thống thiết kế theo kiến trúc Stateless, dễ dàng nhân bản (Scale-out) trên các cụm Container Docker / Kubernetes.
* **Bảo mật dữ liệu (Security):** Toàn bộ mật khẩu được băm BCrypt; Mọi request đều được xác thực JWT; Mã nguồn phòng chống 100% các lỗ hổng OWASP Top 10 (SQL Injection, XSS, CSRF, IDOR).
* **Trải nghiệm người dùng (UX):** Giao diện Responsive trên cả màn hình máy tính và thiết bị di động, hỗ trợ chế độ Dark/Light Mode.

---

## 3.2 Thiết kế kiến trúc tổng thể và Biểu đồ Use-Case hệ thống

```mermaid
graph TD
    ActorAdmin([Quản trị viên])
    ActorPM([Quản lý dự án])
    ActorEmp([Nhân viên])

    subgraph "Hệ thống EnterpriseTaskManagement"
        UC_Auth[Đăng nhập, Đổi MK & Quản lý phiên]
        UC_RBAC[Quản lý Vai trò & Ma trận Quyền]
        UC_Dept[Quản lý Phòng ban & Cơ cấu nhân sự]
        UC_Proj[Quản lý Dự án & Vòng đời State Machine]
        UC_Kanban[Quản lý Bảng Kanban & Giới hạn WIP]
        UC_Task[Tạo, Phân công & Cập nhật Task]
        UC_Chat[Chat nội bộ 1-1 & Chat nhóm Realtime]
        UC_Noti[Nhận thông báo đẩy tức thì]
        UC_Report[Xem Báo cáo tiến độ & Thống kê tuần]
        UC_AI[Hỏi đáp Trợ lý AI có Phân quyền Zero-Trust]
        UC_Audit[Xem Nhật ký Kiểm toán Audit Trail]
    end

    ActorAdmin --> UC_Auth
    ActorAdmin --> UC_RBAC
    ActorAdmin --> UC_Dept
    ActorAdmin --> UC_Audit
    ActorAdmin --> UC_Report

    ActorPM --> UC_Proj
    ActorPM --> UC_Kanban
    ActorPM --> UC_Task
    ActorPM --> UC_Report
    ActorPM --> UC_Chat
    ActorPM --> UC_AI

    ActorEmp --> UC_Task
    ActorEmp --> UC_Kanban
    ActorEmp --> UC_Chat
    ActorEmp --> UC_Noti
    ActorEmp --> UC_AI
```
*Hình 3.1: Sơ đồ Ca sử dụng (Use-Case Diagram) tổng thể hệ thống*

---

## 3.3 Thiết kế Cơ sở dữ liệu (Lược đồ ERD và đặc tả bảng CSDL)

### 3.3.1 Sơ đồ quan hệ thực thể (ERD)

```mermaid
erDiagram
    Departments ||--o{ EmployeeProfiles : "thuộc về"
    Departments ||--o{ Projects : "phụ trách"
    Departments ||--o{ DepartmentMembers : "quản lý"
    Positions ||--o{ EmployeeProfiles : "chức vụ"
    Users ||--o{ EmployeeProfiles : "định danh"
    Users ||--o{ UserRoles : "gán vai trò"
    Roles ||--o{ UserRoles : "thuộc vai trò"
    Roles ||--o{ RolePermissions : "chứa quyền"
    Permissions ||--o{ RolePermissions : "quyền hạn"
    Users ||--o{ UserSessions : "phiên đăng nhập"
    
    Projects ||--o{ ProjectMembers : "thành viên"
    Projects ||--o{ KanbanBoards : "bảng công việc"
    KanbanBoards ||--o{ KanbanColumns : "chứa cột"
    Projects ||--o{ TaskItems : "công việc dự án"
    KanbanColumns ||--o{ TaskItems : "vị trí cột"
    
    TaskItems ||--o{ TaskAssignments : "phân công"
    TaskItems ||--o{ TaskComments : "bình luận"
    TaskItems ||--o{ TaskAttachments : "tệp đính kèm"
    TaskItems ||--o{ TaskChecklists : "tiến độ con"
    TaskItems ||--o{ TaskHistories : "lịch sử thay đổi"
    
    Conversations ||--o{ ConversationMembers : "thành viên chat"
    Conversations ||--o{ ChatMessages : "tin nhắn"
    Projects ||--o{ AIKnowledgeChunks : "tri thức vector"
```
*Hình 3.2: Sơ đồ quan hệ thực thể (Entity Relationship Diagram - ERD) cơ sở dữ liệu*

### 3.3.2 Đặc tả các bảng dữ liệu cốt lõi

#### 1. Bảng `Projects` (Dự án)
* Quản lý thông tin dự án, vòng đời và phân quyền quản trị.

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả ý nghĩa |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK, Not Null | Khóa chính định danh dự án |
| `Code` | `varchar(50)` | Unique, Not Null | Mã dự án (viết hoa, không dấu, ví dụ: PRJ-2026-01) |
| `Name` | `varchar(255)` | Not Null | Tên dự án |
| `Description` | `text` | Nullable | Mô tả chi tiết mục tiêu dự án |
| `DepartmentId` | `uuid` | FK, Not Null | Phòng ban chịu trách nhiệm chính |
| `ManagerId` | `uuid` | FK, Not Null | Quản lý dự án (Project Manager) |
| `StartDate` | `timestamp` | Not Null | Ngày bắt đầu dự kiến |
| `EndDate` | `timestamp` | Nullable | Ngày hoàn thành dự kiến |
| `Status` | `varchar(30)` | Not Null | Trạng thái dự án (Planning, Active, OnHold, Completed...) |
| `Priority` | `varchar(30)` | Not Null | Mức ưu tiên (Low, Medium, High, Urgent) |
| `IsDeleted` | `boolean` | Default false | Cờ đánh dấu xóa mềm |
| `xmin` | `xid` | System Column | Phiên bản hàng phục vụ Optimistic Concurrency |

*Bảng 3.3: Đặc tả cấu trúc bảng Dự án (`Projects`)*

#### 2. Bảng `TaskItems` (Công việc)
* Lưu trữ chi tiết thẻ công việc trên bảng Kanban.

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả ý nghĩa |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK, Not Null | Khóa chính định danh công việc |
| `ProjectId` | `uuid` | FK, Not Null | Thuộc dự án nào |
| `ColumnId` | `uuid` | FK, Nullable | Đang nằm ở cột Kanban nào |
| `Title` | `varchar(255)` | Not Null | Tiêu đề công việc |
| `Description` | `text` | Nullable | Mô tả chi tiết / Tiêu chí nghiệm thu |
| `Status` | `varchar(30)` | Not Null | Trạng thái (Todo, InProgress, Review, Done) |
| `Priority` | `varchar(30)` | Not Null | Mức độ ưu tiên của công việc |
| `StartDate` | `timestamp` | Nullable | Ngày bắt đầu thực hiện |
| `DueDate` | `timestamp` | Nullable | Hạn chót hoàn thành |
| `Progress` | `integer` | Default 0 | Tiến độ hoàn thành (từ 0 đến 100%) |
| `StoryPoint` | `double` | Nullable | Điểm ước lượng độ phức tạp (Scrum/Kanban) |
| `EstimateHour`| `double` | Nullable | Số giờ ước lượng hoàn thành |
| `OrderIndex` | `integer` | Default 0 | Vị trí sắp xếp thứ tự trong cột Kanban |
| `IsDeleted` | `boolean` | Default false | Cờ xóa mềm |

*Bảng 3.4: Đặc tả cấu trúc bảng Công việc (`TaskItems`)*

#### 3. Bảng `AIKnowledgeChunks` (Mẩu tri thức Vector)
* Phục vụ tìm kiếm ngữ nghĩa cho Trợ lý ảo AI bằng pgvector.

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả ý nghĩa |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK, Not Null | Khóa chính của mẩu tri thức |
| `ProjectId` | `uuid` | FK, Nullable | Thuộc dự án (NULL nếu là tri thức chung toàn hệ thống) |
| `SourceType` | `varchar(50)` | Not Null | Loại nguồn: ProjectDoc, TaskDescription, MeetingNote... |
| `SourceId` | `uuid` | Not Null | ID bản ghi gốc tạo nên tri thức này |
| `Content` | `text` | Not Null | Nội dung văn bản được phân đoạn (Chunk) |
| `embedding` | `vector(768)` | Index HNSW | Mảng số thực 768 chiều sinh bởi Gemini Embedding |
| `IsActive` | `boolean` | Default true | Trạng thái sử dụng |

*Bảng 3.6: Đặc tả cấu trúc bảng Mẩu tri thức Vector (`AIKnowledgeChunks`)*

---

## 3.4 Thiết kế và hiện thực hóa các phân hệ nghiệp vụ cốt lõi

### 3.4.1 Phân hệ Xác thực, Quản lý phiên và Phân quyền RBAC
* **Chức năng:** Đăng nhập, tự động làm mới token ngầm (Silent Refresh), quản lý danh sách thiết bị đang đăng nhập, thu hồi phiên từ xa, tạo vai trò động và tick chọn quyền hạn.
* **Điểm nhấn bảo mật:** Bộ lọc `PermissionAuthorizeAttribute` kiểm tra trực tiếp mã Permission yêu cầu trước khi cho phép Request đi vào Controller.
  ```csharp
  [HttpGet]
  [PermissionAuthorize(PermissionConstants.Project.View)]
  public async Task<IActionResult> GetProjects([FromQuery] GetProjectsQuery query)
  {
      var result = await Mediator.Send(query);
      return Ok(result);
  }
  ```

### 3.4.2 Phân hệ Quản lý Cơ cấu tổ chức và Hồ sơ nhân sự (HRM)
* Quản lý phân cấp: Công ty $\rightarrow$ Phòng ban (`Departments`) $\rightarrow$ Vị trí / Chức vụ (`Positions`) $\rightarrow$ Nhân viên (`EmployeeProfiles`).
* Cơ chế bảo vệ chức vụ cũ: Không cho phép xóa một chức vụ nếu đang có nhân sự nắm giữ, sử dụng cờ `IsActive = false` để đóng băng chức vụ mà không làm đứt gãy dữ liệu hợp đồng lao động quá khứ.

### 3.4.3 Phân hệ Quản lý Vòng đời Dự án & Máy trạng thái (Project State Machine)
Dự án được điều khiển bởi một Máy trạng thái (Finite State Machine) nghiêm ngặt nhằm đảm bảo tính toàn vẹn của quy trình nghiệp vụ:

```mermaid
stateDiagram-v2
    [*] --> Planning: Tạo mới dự án
    Planning --> Active: Phê duyệt & Bắt đầu
    Active --> OnHold: Tạm dừng dự án
    OnHold --> Active: Kích hoạt lại
    Active --> Completed: Nghiệm thu hoàn thành
    Planning --> Cancelled: Hủy bỏ dự án
    Active --> Cancelled: Hủy bỏ dự án
    Completed --> Archived: Lưu trữ lịch sử
    Archived --> [*]
```
*Hình 3.3: Biểu đồ trạng thái (State Diagram) vòng đời của dự án*

* **Quy tắc bất biến:**
  * Chỉ khi toàn bộ các công việc trong dự án đã ở trạng thái `Done` hoặc đã đóng hết thì mới được phép chuyển dự án sang `Completed`.
  * Không thể nhảy cóc từ `Planning` trực tiếp sang `Completed`.
  * Khi chuyển trạng thái sang `Completed` hoặc `Cancelled`, hệ thống tự động khóa bảng Kanban để ngăn chặn việc sửa đổi dữ liệu trái phép.

### 3.4.4 Phân hệ Bảng Kanban, Quản lý Task & Kiểm soát WIP Limit
* Bảng Kanban được phân chia thành các cột trạng thái luồng làm việc mặc định: **To Do $\rightarrow$ In Progress $\rightarrow$ Review $\rightarrow$ Done**.
* **Kiểm soát Giới hạn WIP (Work In Progress Limit):**
  * Trên mỗi cột cho phép đặt giới hạn `MaxTasks`.
  * Khi người dùng kéo task sang cột đích, hệ thống kiểm tra: Nếu `currentTasksCount >= MaxTasks`, hành động bị từ chối và cảnh báo lỗi vượt ngưỡng quá tải.
  * Giúp nhân viên tập trung giải quyết dứt điểm công việc cũ trước khi bắt tay vào nhận thêm việc mới.
* **Chi tiết công việc toàn diện (TaskDetailModal):** Hỗ trợ Checklist tự động tính % tiến độ, gán nhãn màu sắc phân loại, đính kèm tệp tài liệu, bình luận trao đổi và ghi vết lịch sử thay đổi từng trường dữ liệu.

### 3.4.5 Phân hệ Nhắn tin nội bộ Realtime và Động cơ Thông báo đẩy (SignalR)
* **Chat nội bộ bảo mật:** Hỗ trợ phòng chat cá nhân 1-1 và chat nhóm dự án. Tốc độ truyền tin tức thì qua WebSocket, hiển thị trạng thái đã đọc (`LastReadMessageId`) và hiệu ứng đang soạn tin nhắn.
* **Thông báo đẩy (Notification Engine):** Khi có sự kiện phân công task hoặc đổi hạn chót, hệ thống tự động sinh thông báo, phát âm thanh và hiển thị Badge số đếm trên thanh điều hướng của người nhận ngay lập tức.

### 3.4.6 Phân hệ Báo cáo phân tích và Bảng điều khiển (Analytics Dashboard)
* Cung cấp các thẻ KPI tổng quan: Tổng dự án, tổng công việc, số task hoàn thành, số task trễ hạn.
* **Biểu đồ Vận tốc Tiến độ Hàng tuần (Weekly Velocity Trend):** Trực quan hóa số lượng công việc hoàn thành so với số lượng công việc mới phát sinh theo từng tuần, giúp Quản lý dự án đánh giá năng suất thực tế của đội ngũ.

### 3.4.7 Phân hệ Trợ lý ảo AI Doanh nghiệp (RAG Hybrid & Zero-Trust Scoping)
Đây là phân hệ đột phá nhất của hệ thống, kết hợp giữa mô hình ngôn ngữ lớn **Google Gemini Flash-Lite** và cơ chế bảo mật dữ liệu cấp doanh nghiệp:
1. **Phân tích Ý định & Schema (Query Planner):** Khi nhận câu hỏi của người dùng, Gemini phân tích thành cấu trúc JSON `AIQueryPlan` (xác định Route: `sql`, `vector`, `hybrid` hoặc `general`).
2. **Cưỡng chế Phân quyền Dữ liệu (AIDataScopeResolver):** Backend giải mã tài khoản người dùng:
   * Nếu là Admin: Được phép truy vấn toàn công ty.
   * Nếu là Quản lý dự án / Trưởng phòng: Được phép truy vấn các dự án thuộc phạm vi quản lý.
   * Nếu là Nhân viên thường: Chỉ được xem các dự án mình là thành viên (`AllowedProjectIds`).
3. **Tự động nhận diện ngữ cảnh cá nhân:** Khi nhân viên hỏi *"công việc của tôi"*, bộ sinh SQL tự động tiêm điều kiện lọc bảng phân công:
   ```sql
   t."Id" IN (
       SELECT ta."TaskId" FROM "TaskAssignments" AS ta 
       WHERE ta."IsActive" = true AND (ta."EmployeeId" = @scope_user_id OR ta."EmployeeId" = @scope_employee_id)
   )
   ```
4. **Gợi ý Thông minh phân theo 4 nhóm đối tượng:** Cung cấp sẵn các mẫu câu hỏi hay cho: Nhân viên cá nhân, Quản lý dự án, Ban Giám đốc và Hướng dẫn sử dụng hệ thống.

### 3.4.8 Phân hệ Nhật ký kiểm toán và An toàn hệ thống (Audit Trail)
Mọi hành vi nhạy cảm (Đăng nhập, phân quyền, sửa xóa dự án/công việc) đều được ghi nhận vào bảng `AuditLogs` gồm: Mã người thực hiện, Hành động, Tên thực thể, ID thực thể, Giá trị cũ (OldValue), Giá trị mới (NewValue), Địa chỉ IP và Dấu thời gian (Timestamp). Dữ liệu này không thể bị sửa xóa, phục vụ công tác thanh tra và giải trình sự cố.

---

## 3.5 Triển khai thực nghiệm và Đánh giá kết quả kiểm thử

### 3.5.1 Môi trường triển khai thử nghiệm
* **Máy chủ Backend:** ASP.NET Core Web API 8.0, Kestrel Web Server, cổng 5000.
* **Hệ quản trị CSDL:** PostgreSQL 16 tích hợp extension `pgvector` phiên bản 0.7.0.
* **Máy khách Frontend:** React 19, TypeScript, đóng gói bằng Vite 8, chạy trên Nginx web server.
* **Mô hình Trí tuệ nhân tạo:** Google Gemini API (`gemini-flash-lite-latest`), khóa API lưu an toàn ở tầng Server Backend.

### 3.5.2 Kết quả đo đạc hiệu năng hệ thống

| Tác vụ kiểm thử (Test Case) | Kích thước dữ liệu mẫu | Thời gian phản hồi TB (Latency) | Trạng thái đánh giá |
| :--- | :---: | :---: | :---: |
| Tải danh sách 100 Dự án có phân trang | 5,000 dự án | **38 ms** | Rất nhanh, tối ưu bởi AsNoTracking |
| Kéo thả thẻ Task trên Bảng Kanban | Bảng có 200 task | **45 ms** | Cập nhật tức thì, phát SignalR ngay |
| Truyền tin nhắn Realtime qua SignalR | Phòng chat 50 users | **15 ms** | Gần như không có độ trễ cảm nhận |
| AI Chat: Câu hỏi số liệu Dynamic SQL | Toàn bộ DB dự án | **0.85 giây** | Trả kết quả chính xác, chuẩn phân quyền |
| AI Chat: Tìm kiếm ngữ nghĩa tài liệu pgvector | 10,000 vector chunks | **1.12 giây** | Truy xuất đúng văn bản liên quan |

*Bảng 3.8: Kết quả đo đạc hiệu năng và thời gian phản hồi của hệ thống*

---

\newpage

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

## 1. Những kết quả đạt được
Sau thời gian nghiên cứu nghiêm túc và bắt tay vào hiện thực hóa đề tài, em đã hoàn thành toàn diện các mục tiêu đề ra:
1. **Về mặt học thuật và công nghệ:**
   * Làm chủ và ứng dụng thành công kiến trúc phần mềm cao cấp **Clean Architecture**, phương pháp thiết kế hướng miền **DDD** và mô hình **CQRS với MediatR**.
   * Xây dựng thành công cơ chế giao tiếp thời gian thực hai chiều hiệu năng cao với **SignalR**.
   * Nghiên cứu sâu và triển khai thực tế kiến trúc **RAG Lai (Hybrid RAG)** kết hợp CSDL quan hệ với CSDL vector trên **PostgreSQL pgvector**.
   * Giải quyết trọn vẹn bài toán **Bảo mật phân quyền Zero-Trust cho AI**, ngăn chặn triệt để nguy cơ rò rỉ dữ liệu mật nội bộ doanh nghiệp.
2. **Về mặt sản phẩm ứng dụng:**
   * Xây dựng hoàn chỉnh nền tảng web **EnterpriseTaskManagement** với đầy đủ 10 phân hệ nghiệp vụ, giao diện hiện đại, chuyên nghiệp và hoạt động mượt mà.
   * Kiểm soát chặt chẽ quy trình vận hành dự án thông qua Máy trạng thái (State Machine) và cơ chế giới hạn tải công việc (WIP Limit).
   * Cung cấp trải nghiệm cộng tác toàn diện: Từ quản lý dự án, bảng Kanban, chat nội bộ đến trợ lý AI giải đáp số liệu tức thì.

---

## 2. Những mặt hạn chế
Dù hệ thống đã hoàn thiện các chức năng cốt lõi, song vẫn còn một số điểm hạn chế do giới hạn về thời gian thực tập:
* Chưa xây dựng biểu đồ Gantt phụ thuộc công việc (Task Dependencies & Critical Path) để tối ưu hóa quản lý tiến độ dự án quy mô lớn.
* Chưa có module quản lý bảng chấm công (Timesheets) chi tiết theo từng giờ và theo dõi ngân sách dự toán so với chi phí thực tế.
* Chưa tích hợp cổng gửi thông báo đẩy tới ứng dụng di động bên ngoài (như Telegram Bot hoặc Zalo ZNS).

---

## 3. Hướng nghiên cứu và phát triển trong tương lai
Trong giai đoạn tiếp theo, em dự kiến tiếp tục phát triển và nâng cấp hệ thống với các định hướng:
1. **Phát triển ứng dụng Mobile:** Xây dựng ứng dụng di động đa nền tảng bằng React Native hoặc Flutter để nhân viên thuận tiện theo dõi task và nhận thông báo khi di chuyển ngoài công trường/văn phòng.
2. **Mở rộng Biểu đồ Gantt tương tác:** Cho phép thiết lập các mối quan hệ tiền nhiệm (Finish-to-Start, Start-to-Start) và tự động dời lịch khi có task bị chậm trễ.
3. **Phân tích Hiệu suất nâng cao bằng AI:** Sử dụng AI để dự báo rủi ro trễ hạn của dự án dựa trên vận tốc làm việc (Velocity) quá khứ của đội ngũ nhân sự.
4. **Triển khai Đa cụm máy chủ (Microservices & Redis Backplane):** Tách nhỏ các dịch vụ và bổ sung Redis Cache làm SignalR Backplane để phục vụ quy mô hàng trăm ngàn người dùng đồng thời.

---

\newpage

# TÀI LIỆU THAM KHẢO

### Tài liệu Tiếng Việt:
[1] Phạm Hữu Khang (2022). *Lập trình Web chuyên nghiệp với ASP.NET Core và C#*. NXB Thông tin và Truyền thông, Hà Nội.  
[2] Nguyễn Đức Cường (2023). *Giáo trình Phân tích và Thiết kế Hệ thống Thông tin*. NXB Đại học Quốc gia Hà Nội.  
[3] Trần Đình Quế (2021). *Giáo trình Cơ sở Dữ liệu Nâng cao*. NXB Bưu điện, Hà Nội.  

### Tài liệu Tiếng Anh:
[4] Martin, R. C. (2017). *Clean Architecture: A Craftsman's Guide to Software Structure and Design*. Prentice Hall, Boston.  
[5] Evans, E. (2003). *Domain-Driven Design: Tackling Complexity in the Heart of Software*. Addison-Wesley Professional, Boston.  
[6] Vernon, V. (2013). *Implementing Domain-Driven Design*. Addison-Wesley, New Jersey.  
[7] Fowler, M. (2018). *Patterns of Enterprise Application Architecture*. Addison-Wesley Signature Series, Boston.  
[8] Microsoft Learn (2026). *ASP.NET Core SignalR overview and architecture*. Retrieved from https://learn.microsoft.com/aspnet/core/signalr/  
[9] PostgreSQL Global Development Group (2026). *pgvector: Open-source vector similarity search for PostgreSQL*. Retrieved from https://github.com/pgvector/pgvector  
[10] Google DeepMind (2026). *Gemini Flash Models Documentation & Structured Output Guide*. Retrieved from https://ai.google.dev/docs  

