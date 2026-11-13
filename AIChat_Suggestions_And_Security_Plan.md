# KẾ HOẠCH NÂNG CẤP CHATBOT AI: BỘ CÂU HỎI MẪU THÔNG MINH & PHÂN QUYỀN TRUY CẬP DỮ LIỆU

> **Tài liệu phân tích & Kế hoạch triển khai (Plan)**  
> **Dự án:** EnterpriseTaskManagement  
> **Đối tượng:** Trợ lý AI (Chatbot RAG)  
> **Thời gian lập:** 10/11/2026  

---

## MỤC LỤC
1. [Vấn đề 1: Đổi mới bộ câu hỏi gợi ý mẫu (Smart Sample Questions)](#1-vấn-đề-1-đổi-mới-bộ-câu-hỏi-gợi-ý-mẫu)
2. [Vấn đề 2: Phân quyền hạn truy cập dữ liệu của từng Account (Data Scoping & Security)](#2-vấn-đề-2-phân-quyền-hạn-truy-cập-dữ-liệu-của-từng-account)
3. [Lộ trình các bước triển khai chi tiết](#3-lộ-trình-các-bước-triển-khai-chi-tiết)
4. [Đề xuất quyết định & Bước tiếp theo](#4-đề-xuất-quyết-định--bước-tiếp-theo)

---

## 1. VẤN ĐỀ 1: ĐỔI MỚI BỘ CÂU HỎI GỢI Ý MẪU

### 1.1. Hiện trạng các câu hỏi mẫu hiện tại
Hiện tại, trong file cấu hình Frontend ([`Aichat.config.ts`](file:///D:/FeManagement/src/api/Aichat.config.ts)), 5 câu hỏi gợi ý ban đầu gồm:
```typescript
suggestions: [
  'Công việc của tôi gồm những gì?',
  'Tôi có bao nhiêu task quá hạn?',
  'Có bao nhiêu task đang ở trạng thái review?',
  'Tiến độ các dự án của tôi thế nào?',
  'Tìm các task liên quan đến SignalR',
]
```

#### ❌ Điểm hạn chế:
1. **Thiếu tính đa dạng theo vai trò:** Người dùng hệ thống có thể là **Nhân viên**, **Quản lý dự án (Project Manager)** hoặc **Lãnh đạo / Giám đốc**. Mỗi đối tượng có mối quan tâm hoàn toàn khác nhau.
2. **Quá thiên về kỹ thuật:** Câu *"Tìm các task liên quan đến SignalR"* mang tính thử nghiệm của lập trình viên, người dùng doanh nghiệp thực tế (kế toán, nhân sự, kinh doanh, QA) sẽ không hỏi câu này.
3. **Chưa tận dụng tính năng hỏi đáp kiến thức hệ thống:** Chatbot hiện tại đã được nạp tri thức về quy trình và tính năng của EnterpriseTaskManagement, nhưng chưa có câu hỏi mẫu nào hướng dẫn người mới bắt đầu làm quen.

---

### 1.2. Đề xuất bộ câu hỏi mẫu chuẩn doanh nghiệp
Phân bổ câu hỏi mẫu theo **4 nhóm nhu cầu thực tế**:

#### Nhóm 1: Dành cho Nhân viên (Công việc cá nhân hàng ngày)
* 📋 *"Hôm nay tôi có những công việc nào cần ưu tiên xử lý?"*
* ⏳ *"Tôi có task nào đang bị quá hạn hoặc sắp đến hạn không?"*
* 🔄 *"Liệt kê các công việc của tôi đang ở trạng thái In Progress."*

#### Nhóm 2: Dành cho Quản lý dự án / Trưởng nhóm (Tiến độ & Tắc nghẽn)
* 📊 *"Tổng quan tiến độ các dự án tôi đang quản lý hiện ra sao?"*
* ⚠️ *"Những công việc nào trong dự án đang chờ Review hoặc bị nghẽn?"*
* 👥 *"Tình hình phân bổ tải công việc của các thành viên trong dự án thế nào?"*

#### Nhóm 3: Dành cho Ban giám đốc / Trưởng phòng (Thống kê vĩ mô)
* 🏢 *"Phòng ban của tôi hiện đang tham gia bao nhiêu dự án?"*
* 📈 *"Tỷ lệ hoàn thành công việc của các dự án trong tháng này đạt bao nhiêu %?"*
* 📌 *"Có bao nhiêu dự án đang ở trạng thái Hoạt động (Active) và Tạm dừng (OnHold)?"*

#### Nhóm 4: Hướng dẫn nghiệp vụ & Trợ giúp hệ thống (How-To / Onboarding)
* 💡 *"Hệ thống EnterpriseTaskManagement có những phân hệ và tính năng chính nào?"*
* 🛠️ *"Làm thế nào để tạo mới một dự án và thiết lập bảng Kanban?"*
* ❓ *"Vòng đời của một dự án gồm những trạng thái nào và chuyển đổi ra sao?"*

---

### 1.3. Cải tiến giao diện gợi ý trên Frontend
* **Trước đây:** Danh sách 5 nút đơn điệu.
* **Cải tiến:**
  * Hiển thị dạng **Thẻ nhóm (Category Tabs / Chips)** hoặc **Gợi ý nhanh theo ngữ cảnh**.
  * Có biểu tượng icon trực quan (📋 Công việc, 📊 Dự án, 💡 Hướng dẫn).
  * Khi click vào chip, câu hỏi tự động được điền và gửi ngay tới Trợ lý AI.

---

## 2. VẤN ĐỀ 2: PHÂN QUYỀN HẠN TRUY CẬP DỮ LIỆU CỦA TỪNG ACCOUNT

### 2.1. Trả lời câu hỏi: "Có cần phân quyền cho AI khi truy cập dữ liệu không?"

> [!IMPORTANT]
> **CÂU TRẢ LỜI: 100% BẮT BUỘC PHẢI CÓ.**  
> Trong bất kỳ hệ thống doanh nghiệp (Enterprise) nào, việc **Phân quyền truy cập dữ liệu cho AI (Zero-Trust Data Isolation)** là nguyên tắc sống còn vì:
> 1. **Chống rò rỉ dữ liệu nội bộ (Data Leakage):** Nhân viên phòng Nhân sự không được phép xem tài liệu tài chính; Lập trình viên không được phép xem dự án bí mật của Ban Giám đốc; Nhân viên thử việc không thể hỏi AI: *"Dự án X của công ty đang lỗ hay lãi?"*.
> 2. **Nguyên tắc "Chỉ thấy những gì được phép thấy":** Câu trả lời của AI cho Giám đốc sẽ khác câu trả lời cho Nhân viên thường, dù hỏi cùng một câu *"Tiến độ dự án thế nào?"*.
> 3. **Phòng chống tấn công AI (Prompt Injection):** Không bao giờ tin tưởng câu lệnh tự do của người dùng hoặc sự "tự phán đoán" của LLM. Mọi câu truy vấn SQL hay Vector Search phải bị Backend cưỡng chế nhốt trong **Data Scope** của người dùng đang đăng nhập.

---

### 2.2. Đánh giá hiện trạng phân quyền AI trong hệ thống hiện tại

#### Điểm đã làm rất tốt:
1. Hệ thống đã có cơ chế **`AIDataScopeResolver`** và **`AIDataScope`**.
2. **AI không tự sinh câu lệnh SQL tùy tiện:** `AIDynamicSqlGenerator` tự động chèn mệnh đề:
   ```sql
   WHERE t."ProjectId" IN (@scope_project_0, @scope_project_1, ...)
   ```
   Nếu user không thuộc dự án nào, câu lệnh tự động ép `WHERE 1 = 0` $\rightarrow$ không trả ra bất kỳ dữ liệu nào.
3. **Vector Search:** Đã truyền `allowedProjectIds` vào hàm `SearchAsync` để chỉ tìm tài liệu trong các dự án được phép.

#### ⚠️ Những điểm còn hổng cần thắt chặt ngay:

1. **Bug ánh xạ `ManagerId` trong [`AIDataScopeResolver.cs`](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.Infrastructure/AI/DataQuery/AIDataScopeResolver.cs#L71-L75):**
   * Hiện tại code kiểm tra: `x.ManagerId == currentUserId` (với `currentUserId` là `Users.Id`).
   * Tuy nhiên, trong entity `Project`, `ManagerId` có thể lưu `EmployeeProfile.Id`. Nếu nhân viên là Trưởng dự án nhưng so sánh nhầm giữa `UserId` và `EmployeeId`, hệ thống sẽ không lấy được dự án họ quản lý.
   * **Giải pháp:** Cần kiểm tra cả 2: `x.ManagerId == currentUserId || (employeeId.HasValue && x.ManagerId == employeeId.Value)`.

2. **Phân cấp quyền hạn 3 tầng chưa triệt để (Role-Based Hierarchy):**
   * **Cấp 1 - Nhân viên thường (Standard Employee):**
     * Hiện tại: Đang được truy vấn mọi task thuộc các dự án họ tham gia.
     * Cần cải thiện: Khi nhân viên hỏi *"công việc của tôi"*, hệ thống cần tự động lọc thêm điều kiện `AssigneeId = CurrentEmployeeId` để chỉ trả về task của chính họ, tránh hiển thị lộn xộn task của đồng nghiệp.
   * **Cấp 2 - Quản lý dự án / Trưởng phòng (Project / Department Manager):**
     * Được quyền xem toàn bộ task, tiến độ, tình trạng phân công trong các dự án thuộc quyền quản lý hoặc phòng ban của mình.
   * **Cấp 3 - Quản trị viên (Admin / Executive):**
     * Được quyền truy vấn toàn diện: tổng số lượng dự án, thống kê nhân sự toàn công ty, tiến độ toàn bộ phòng ban.

3. **Bảo mật cấp trường (Field-level Data Masking):**
   * Đảm bảo `AISchemaProvider` không bao giờ đưa các trường nhạy cảm vào Schema để AI đọc: `PasswordHash`, `Salt`, `RefreshToken`, `Salary` (Lương), `PersonalId` (CCCD).

---

## 3. LỘ TRÌNH CÁC BƯỚC TRIỂN KHAI CHI TIẾT

```mermaid
flowchart TD
    A["Bước 1: Nâng cấp Bộ câu hỏi gợi ý (Frontend)"] --> B["Bước 2: Chuẩn hóa & Fix bug AIDataScopeResolver (Backend)"]
    B --> C["Bước 3: Tối ưu Dynamic SQL cho lọc task 'của tôi'"]
    C --> D["Bước 4: Kiểm thử phân quyền AI (Admin vs Manager vs Employee)"]
```

### Bước 1: Nâng cấp Bộ câu hỏi gợi ý trên Frontend
* Cập nhật file [`src/api/Aichat.config.ts`](file:///D:/FeManagement/src/api/Aichat.config.ts) với danh mục câu hỏi chuẩn theo 4 nhóm (Cá nhân, Dự án, Báo cáo, Hướng dẫn).
* Cập nhật component [`Chatwelcome.tsx`](file:///D:/FeManagement/src/views/pages/AIChat/components/Chatwelcome.tsx) để hiển thị danh sách gợi ý đẹp mắt, có icon, click là gửi ngay.

### Bước 2: Chuẩn hóa & Thắt chặt phân quyền tại `AIDataScopeResolver`
* Sửa logic kiểm tra Project Manager: kết hợp cả `UserId` và `EmployeeProfileId`.
* Xác định rõ vai trò của người hỏi: `IsAdmin`, `IsDepartmentManager`, `IsProjectManager`, `IsEmployee`.
* Đảm bảo `VectorSearch` tuân thủ nghiêm ngặt danh sách `AllowedProjectIds`.

### Bước 3: Tự động nhận diện ngữ cảnh "Của tôi" (Personal Scope)
* Trong `AIDynamicSqlGenerator`: Nếu câu hỏi là dạng "công việc của tôi" hoặc query filter có chứa `Assignee`, tự động gắn parameter `AssigneeId = scope.EmployeeId` hoặc `UserId` để bảo đảm tính cá nhân hóa dữ liệu.

### Bước 4: Kiểm thử toàn diện các kịch bản phân quyền
* Dùng tài khoản **Admin** hỏi: Xem được số liệu toàn công ty.
* Dùng tài khoản **Trưởng phòng / PM** hỏi: Chỉ xem được dự án và nhân viên trong phạm vi quản lý.
* Dùng tài khoản **Nhân viên thường** hỏi: Chỉ thấy công việc của mình và dự án mình tham gia; khi cố tình hỏi về dự án ngoài quyền hạn $\rightarrow$ AI trả lời lịch sự là không tìm thấy dữ liệu trong phạm vi quyền truy cập.

---

## 4. ĐỀ XUẤT QUYẾT ĐỊNH & BƯỚC TIẾP THEO

Bản kế hoạch trên đảm bảo:
1. **Trải nghiệm người dùng vượt trội:** Câu hỏi mẫu thực tế, ấn tượng, dễ dùng ngay từ lần đầu mở khung chat.
2. **Bảo mật chuẩn doanh nghiệp (Enterprise Security):** Không một tài khoản nào có thể lợi dụng AI để "dò thám" dữ liệu ngoài thẩm quyền.

**👉 Bạn có đồng ý với phương án trên không? Khi bạn xác nhận, tôi sẽ tiến hành triển khai ngay lập tức!**

