Mình đã kiểm tra đủ 8 file CSV bạn vừa gửi. Lần này đã có dữ liệu thực tế của các bảng, nên chúng ta có thể bắt đầu chuẩn hóa doanh nghiệp thay vì tiếp tục yêu cầu bạn export thêm.

Mình thấy database hiện tại có một số vấn đề cần xử lý:
Bảng	Hiện trạng
Departments	6 phòng ban, trong đó 5 bản ghi có dấu hiệu dữ liệu thử nghiệm
DepartmentMembers	14 bản ghi thành viên
Positions	10 chức vụ, có mã trùng ý nghĩa và dữ liệu thử nghiệm
Roles	4 Role, gồm SUPER_ADMIN, EMPLOYEE, ADMINS và CUSTOM_CHUYEN_VIEN_KIEM_TRA
Permissions	85 quyền
RolePermissions	178 quan hệ phân quyền
UserRoles	14 quan hệ gán Role
Có một điểm quan trọng: bảng Departments hiện không có ParentDepartmentId. Vì vậy cơ cấu phòng ban hiện tại là dạng danh sách phẳng, chưa hỗ trợ cây tổ chức nhiều cấp bằng quan hệ cha-con.

Mình đề xuất giữ nguyên kiến trúc database hiện tại, không thêm bảng hoặc thay đổi schema trong đợt chuẩn hóa dữ liệu này.

Mô hình doanh nghiệp chúng ta đã chọn là công ty công nghệ/phát triển phần mềm quy mô vừa, khoảng 100–150 nhân sự.
1. Cơ cấu phòng ban chính thức
Mình đề xuất 11 phòng ban:
Mã	Tên phòng ban	Chức năng
EXEC	Ban điều hành	Điều hành doanh nghiệp
HR	Hành chính – Nhân sự	Tuyển dụng, nhân sự, hành chính
FINANCE	Tài chính – Kế toán	Tài chính, kế toán
SALES	Kinh doanh	Phát triển khách hàng, hợp đồng
MARKETING	Marketing	Thương hiệu, nội dung, truyền thông
BA	Phân tích nghiệp vụ	Business Analyst
PMO	Quản lý dự án	Điều phối và quản trị dự án
ENGINEERING	Phát triển phần mềm	Backend, Frontend, Mobile
QA	Kiểm thử chất lượng	Manual và Automation Testing
DEVOPS	Hạ tầng và DevOps	CI/CD, Cloud, Server, bảo mật hạ tầng
CUSTOMER_SUCCESS	Chăm sóc khách hàng	Hỗ trợ và duy trì khách hàng
Đây là cơ cấu phù hợp với doanh nghiệp phần mềm. Không nhất thiết công ty nào cũng có đủ 11 phòng, nhưng với hệ thống demo nghiệp vụ thì mô hình này đủ phong phú.
2. Nguyên tắc xử lý dữ liệu cũ
Mình không khuyên xóa sạch 6 phòng ban hiện tại vì DepartmentMembers đang có 14 quan hệ thành viên trỏ đến 5 phòng ban cũ.

Cách xử lý an toàn:
- Tái sử dụng phòng TECH thành ENGINEERING vì tên và mô tả hiện tại đã đúng với phòng phát triển phần mềm.
- Tạo các phòng ban chuẩn còn thiếu.
- Chưa xóa các phòng ban thử nghiệm đang có nhân viên.
- Chưa tự động chuyển nhân viên sang phòng mới khi chưa biết họ là ai và đang làm vị trí nào.
- Các phòng mới để ManagerUserId = NULL, sau này gán trưởng phòng trong giao diện quản trị.
Như vậy, chúng ta không làm mất lịch sử thành viên và không tạo ra các quan hệ giả.
3. SQL tạo và chuẩn hóa 11 phòng ban
Có thể chạy độc lập
 Có thể chạy lại


Đoạn SQL dưới đây:
- Sử dụng lại ID của phòng TECH.
- Các phòng còn lại được tạo bằng UUID mới.
- Không tạo trùng khi chạy lại theo mã phòng ban.
- Không ghi đè trưởng phòng đã có.
- Không xóa dữ liệu cũ.
BEGIN;

-- 1. Chuẩn hóa phòng TECH hiện tại thành ENGINEERING.
UPDATE public."Departments"
SET
    "Code" = 'ENGINEERING',
    "Name" = 'Phòng Phát triển phần mềm',
    "Description" = 'Phụ trách phân tích kỹ thuật, thiết kế, phát triển và bảo trì các sản phẩm phần mềm của doanh nghiệp.',
    "UpdatedAt" = NOW(),
    "Version" = COALESCE("Version", 0) + 1
WHERE "Code" = 'TECH'
  AND "IsDeleted" = FALSE;

-- 2. Cập nhật các phòng ban đã tồn tại theo mã chuẩn.
WITH desired("Code", "Name", "Description") AS (
    VALUES
    ('EXEC', 'Ban Điều hành',
     'Định hướng chiến lược, quản trị và điều hành hoạt động doanh nghiệp.'),

    ('HR', 'Phòng Hành chính - Nhân sự',
     'Quản lý nhân sự, tuyển dụng, đào tạo, chính sách lao động và hành chính.'),

    ('FINANCE', 'Phòng Tài chính - Kế toán',
     'Quản lý tài chính, kế toán, ngân sách, thanh toán và báo cáo tài chính.'),

    ('SALES', 'Phòng Kinh doanh',
     'Phát triển khách hàng, tư vấn giải pháp, bán hàng và quản lý hợp đồng.'),

    ('MARKETING', 'Phòng Marketing',
     'Quản lý thương hiệu, truyền thông, nội dung, quảng cáo và tiếp thị.'),

    ('BA', 'Phòng Phân tích nghiệp vụ',
     'Thu thập yêu cầu, phân tích nghiệp vụ, mô hình hóa quy trình và đặc tả yêu cầu.'),

    ('PMO', 'Phòng Quản lý dự án',
     'Quản trị danh mục dự án, điều phối nguồn lực, tiến độ và phương pháp quản lý dự án.'),

    ('ENGINEERING', 'Phòng Phát triển phần mềm',
     'Phụ trách phân tích kỹ thuật, thiết kế, phát triển và bảo trì các sản phẩm phần mềm.'),

    ('QA', 'Phòng Kiểm thử chất lượng',
     'Đảm bảo chất lượng sản phẩm, xây dựng kế hoạch kiểm thử và quản lý lỗi.'),

    ('DEVOPS', 'Phòng Hạ tầng và DevOps',
     'Quản lý hạ tầng, máy chủ, mạng, CI/CD, triển khai và vận hành hệ thống.'),

    ('CUSTOMER_SUCCESS', 'Phòng Chăm sóc khách hàng',
     'Hỗ trợ khách hàng, tiếp nhận yêu cầu, xử lý phản hồi và duy trì quan hệ khách hàng.')
)
UPDATE public."Departments" d
SET
    "Name" = x."Name",
    "Description" = x."Description",
    "IsActive" = TRUE,
    "IsDeleted" = FALSE,
    "UpdatedAt" = NOW(),
    "Version" = COALESCE(d."Version", 0) + 1
FROM desired x
WHERE d."Code" = x."Code"
  AND d."IsDeleted" = FALSE;

-- 3. Chỉ INSERT những phòng ban chưa tồn tại.
WITH desired("Code", "Name", "Description") AS (
    VALUES
    ('EXEC', 'Ban Điều hành',
     'Định hướng chiến lược, quản trị và điều hành hoạt động doanh nghiệp.'),
    ('HR', 'Phòng Hành chính - Nhân sự',
     'Quản lý nhân sự, tuyển dụng, đào tạo, chính sách lao động và hành chính.'),
    ('FINANCE', 'Phòng Tài chính - Kế toán',
     'Quản lý tài chính, kế toán, ngân sách, thanh toán và báo cáo tài chính.'),
    ('SALES', 'Phòng Kinh doanh',
     'Phát triển khách hàng, tư vấn giải pháp, bán hàng và quản lý hợp đồng.'),
    ('MARKETING', 'Phòng Marketing',
     'Quản lý thương hiệu, truyền thông, nội dung, quảng cáo và tiếp thị.'),
    ('BA', 'Phòng Phân tích nghiệp vụ',
     'Thu thập yêu cầu, phân tích nghiệp vụ, mô hình hóa quy trình và đặc tả yêu cầu.'),
    ('PMO', 'Phòng Quản lý dự án',
     'Quản trị danh mục dự án, điều phối nguồn lực, tiến độ và phương pháp quản lý dự án.'),
    ('ENGINEERING', 'Phòng Phát triển phần mềm',
     'Phụ trách phân tích kỹ thuật, thiết kế, phát triển và bảo trì các sản phẩm phần mềm.'),
    ('QA', 'Phòng Kiểm thử chất lượng',
     'Đảm bảo chất lượng sản phẩm, xây dựng kế hoạch kiểm thử và quản lý lỗi.'),
    ('DEVOPS', 'Phòng Hạ tầng và DevOps',
     'Quản lý hạ tầng, máy chủ, mạng, CI/CD, triển khai và vận hành hệ thống.'),
    ('CUSTOMER_SUCCESS', 'Phòng Chăm sóc khách hàng',
     'Hỗ trợ khách hàng, tiếp nhận yêu cầu, xử lý phản hồi và duy trì quan hệ khách hàng.')
)
INSERT INTO public."Departments"
(
    "Id", "Code", "Name", "Description",
    "ManagerUserId", "IsActive",
    "CreatedAt", "IsDeleted", "Version"
)
SELECT
    gen_random_uuid(),
    x."Code",
    x."Name",
    x."Description",
    NULL,
    TRUE,
    NOW(),
    FALSE,
    0
FROM desired x
WHERE NOT EXISTS (
    SELECT 1
    FROM public."Departments" d
    WHERE d."Code" = x."Code"
      AND d."IsDeleted" = FALSE
);

COMMIT;


Lưu ý: câu lệnh trên không xử lý các phòng ban thử nghiệm cũ. Chúng ta sẽ xử lý chúng sau khi đối chiếu nhân viên, tránh làm mất liên kết.
4. Kiểm tra kết quả
Chạy sau khi transaction hoàn thành:
SELECT
    "Id",
    "Code",
    "Name",
    "Description",
    "ManagerUserId",
    "IsActive",
    "IsDeleted"
FROM public."Departments"
WHERE "IsDeleted" = FALSE
ORDER BY "Code";


Kết quả mong muốn là có đủ 11 mã phòng ban chính thức.
5. Chuẩn hóa danh mục chức vụ
Bảng Positions của bạn là danh mục chức vụ dùng chung. Không nên tạo chức vụ riêng cho từng phòng ban nếu chức vụ đó có thể dùng ở nhiều bộ phận.

Ví dụ:
- DEPARTMENT_MANAGER: Trưởng phòng.
- DEPUTY_MANAGER: Phó phòng.
- PROJECT_MANAGER: Quản lý dự án.
- TECH_LEAD: Trưởng nhóm kỹ thuật.
- SENIOR_DEVELOPER: Lập trình viên cao cấp.
Chức vụ khác với Role hệ thống. Một người có chức vụ TECH_LEAD vẫn có thể sử dụng System Role EMPLOYEE, nhưng có thêm quyền quản lý nhóm trong phạm vi được cấp.

Đây là SQL bổ sung danh mục chức vụ. Nó không xóa các chức vụ cũ đang có thể được nhân viên sử dụng.
BEGIN;

WITH desired("Code", "Name", "Description") AS (
    VALUES
    ('CEO', 'Tổng Giám đốc',
     'Người đứng đầu doanh nghiệp, chịu trách nhiệm điều hành và chiến lược tổng thể.'),

    ('COO', 'Giám đốc vận hành',
     'Phụ trách hoạt động vận hành và phối hợp các bộ phận.'),

    ('CTO', 'Giám đốc công nghệ',
     'Phụ trách chiến lược công nghệ và định hướng kỹ thuật.'),

    ('CFO', 'Giám đốc tài chính',
     'Phụ trách tài chính, ngân sách và quản trị tài chính.'),

    ('DEPARTMENT_MANAGER', 'Trưởng phòng',
     'Chịu trách nhiệm quản lý hoạt động và nhân sự trong phòng ban.'),

    ('DEPUTY_MANAGER', 'Phó phòng',
     'Hỗ trợ trưởng phòng và điều hành các hoạt động được phân công.'),

    ('HR_SPECIALIST', 'Chuyên viên nhân sự',
     'Thực hiện nghiệp vụ tuyển dụng, nhân sự và hành chính.'),

    ('ACCOUNTANT', 'Kế toán viên',
     'Thực hiện nghiệp vụ kế toán và tài chính.'),

    ('SALES_EXECUTIVE', 'Chuyên viên kinh doanh',
     'Tìm kiếm, tư vấn và phát triển khách hàng.'),

    ('MARKETING_SPECIALIST', 'Chuyên viên Marketing',
     'Triển khai các hoạt động marketing và truyền thông.'),

    ('BUSINESS_ANALYST', 'Chuyên viên phân tích nghiệp vụ',
     'Phân tích yêu cầu và mô hình hóa nghiệp vụ.'),

    ('PMO_MANAGER', 'Trưởng phòng quản lý dự án',
     'Quản lý hoạt động quản trị dự án và điều phối nguồn lực.'),

    ('PROJECT_MANAGER', 'Quản lý dự án',
     'Chịu trách nhiệm lập kế hoạch, tiến độ và kết quả dự án.'),

    ('SCRUM_MASTER', 'Scrum Master',
     'Hỗ trợ nhóm thực hiện Scrum và loại bỏ trở ngại trong quá trình phát triển.'),

    ('ENGINEERING_MANAGER', 'Trưởng phòng phát triển phần mềm',
     'Quản lý đội ngũ kỹ thuật và hoạt động phát triển phần mềm.'),

    ('TECH_LEAD', 'Trưởng nhóm kỹ thuật',
     'Định hướng kỹ thuật và hỗ trợ thành viên nhóm phát triển.'),

    ('SENIOR_DEVELOPER', 'Lập trình viên cao cấp',
     'Phát triển phần mềm và hỗ trợ kỹ thuật cho các thành viên khác.'),

    ('MIDDLE_DEVELOPER', 'Lập trình viên chính',
     'Phát triển và bảo trì phần mềm với kinh nghiệm chuyên môn trung cấp.'),

    ('JUNIOR_DEVELOPER', 'Lập trình viên tập sự',
     'Tham gia phát triển phần mềm dưới sự hướng dẫn của thành viên cấp cao.'),

    ('QA_MANAGER', 'Trưởng phòng kiểm thử',
     'Quản lý chất lượng và hoạt động kiểm thử phần mềm.'),

    ('QA_ENGINEER', 'Kỹ sư kiểm thử',
     'Thực hiện kiểm thử chức năng và phi chức năng.'),

    ('DEVOPS_ENGINEER', 'Kỹ sư DevOps',
     'Quản lý CI/CD, hạ tầng và triển khai hệ thống.'),

    ('CUSTOMER_SUCCESS_SPECIALIST', 'Chuyên viên chăm sóc khách hàng',
     'Hỗ trợ khách hàng và duy trì quan hệ sau bán hàng.'),

    ('CUSTOMER_SUPPORT', 'Nhân viên hỗ trợ khách hàng',
     'Tiếp nhận và xử lý yêu cầu hỗ trợ khách hàng.'),

    ('INTERN', 'Thực tập sinh',
     'Nhân sự thực tập và được hướng dẫn trong quá trình làm việc.')
)

-- Cập nhật nếu chức vụ đã tồn tại.
UPDATE public."Positions" p
SET
    "Name" = x."Name",
    "Description" = x."Description",
    "IsActive" = TRUE,
    "IsDeleted" = FALSE,
    "UpdatedAt" = NOW(),
    "Version" = COALESCE(p."Version", 0) + 1
FROM desired x
WHERE p."Code" = x."Code"
  AND p."IsDeleted" = FALSE;

-- Thêm chức vụ còn thiếu.
WITH desired("Code", "Name", "Description") AS (
    VALUES
    ('CEO', 'Tổng Giám đốc', 'Điều hành và chịu trách nhiệm chiến lược doanh nghiệp.'),
    ('COO', 'Giám đốc vận hành', 'Quản lý hoạt động vận hành doanh nghiệp.'),
    ('CTO', 'Giám đốc công nghệ', 'Quản lý chiến lược công nghệ.'),
    ('CFO', 'Giám đốc tài chính', 'Quản lý tài chính doanh nghiệp.'),
    ('DEPARTMENT_MANAGER', 'Trưởng phòng', 'Quản lý hoạt động phòng ban.'),
    ('DEPUTY_MANAGER', 'Phó phòng', 'Hỗ trợ trưởng phòng.'),
    ('HR_SPECIALIST', 'Chuyên viên nhân sự', 'Thực hiện nghiệp vụ nhân sự.'),
    ('ACCOUNTANT', 'Kế toán viên', 'Thực hiện nghiệp vụ kế toán.'),
    ('SALES_EXECUTIVE', 'Chuyên viên kinh doanh', 'Phát triển khách hàng.'),
    ('MARKETING_SPECIALIST', 'Chuyên viên Marketing', 'Triển khai marketing.'),
    ('BUSINESS_ANALYST', 'Chuyên viên phân tích nghiệp vụ', 'Phân tích yêu cầu.'),
    ('PMO_MANAGER', 'Trưởng phòng quản lý dự án', 'Quản trị dự án doanh nghiệp.'),
    ('PROJECT_MANAGER', 'Quản lý dự án', 'Quản lý dự án được phân công.'),
    ('SCRUM_MASTER', 'Scrum Master', 'Hỗ trợ quy trình Scrum.'),
    ('ENGINEERING_MANAGER', 'Trưởng phòng phát triển phần mềm', 'Quản lý kỹ thuật.'),
    ('TECH_LEAD', 'Trưởng nhóm kỹ thuật', 'Định hướng kỹ thuật cho nhóm.'),
    ('SENIOR_DEVELOPER', 'Lập trình viên cao cấp', 'Phát triển và hướng dẫn kỹ thuật.'),
    ('MIDDLE_DEVELOPER', 'Lập trình viên chính', 'Phát triển phần mềm.'),
    ('JUNIOR_DEVELOPER', 'Lập trình viên tập sự', 'Phát triển phần mềm có hướng dẫn.'),
    ('QA_MANAGER', 'Trưởng phòng kiểm thử', 'Quản lý chất lượng phần mềm.'),
    ('QA_ENGINEER', 'Kỹ sư kiểm thử', 'Kiểm thử phần mềm.'),
    ('DEVOPS_ENGINEER', 'Kỹ sư DevOps', 'Vận hành và triển khai hệ thống.'),
    ('CUSTOMER_SUCCESS_SPECIALIST', 'Chuyên viên chăm sóc khách hàng', 'Duy trì quan hệ khách hàng.'),
    ('CUSTOMER_SUPPORT', 'Nhân viên hỗ trợ khách hàng', 'Hỗ trợ khách hàng.'),
    ('INTERN', 'Thực tập sinh', 'Nhân sự thực tập.')
)
INSERT INTO public."Positions"
(
    "Id", "Code", "Name", "Description",
    "IsActive", "CreatedAt", "IsDeleted", "Version"
)
SELECT
    gen_random_uuid(),
    x."Code",
    x."Name",
    x."Description",
    TRUE,
    NOW(),
    FALSE,
    0
FROM desired x
WHERE NOT EXISTS (
    SELECT 1
    FROM public."Positions" p
    WHERE p."Code" = x."Code"
      AND p."IsDeleted" = FALSE
);

COMMIT;


Kiểm tra:
SELECT
    "Code",
    "Name",
    "Description",
    "IsActive",
    "IsDeleted"
FROM public."Positions"
ORDER BY "Code";


6. Còn Role và Permission: chưa nên INSERT hàng loạt
Mình đã đối chiếu dữ liệu và thấy:
Role	Số Permission đang có
SUPER_ADMIN	85
ADMINS	71
EMPLOYEE	22
CUSTOM_CHUYEN_VIEN_KIEM_TRA	0
Có hai điều cần phân biệt:

Role cấp hệ thống đề xuất:
Role Code	Ý nghĩa
SUPER_ADMIN	Quản trị viên cao nhất
ORG_ADMIN	Quản trị doanh nghiệp
EMPLOYEE	Nhân viên
Còn DEPARTMENT_MANAGER, PROJECT_MANAGER, TEAM_LEAD nên được xử lý theo phạm vi quản lý phòng ban hoặc dự án, không tự động cấp quyền quản trị toàn hệ thống.

Permission: Hiện có 85 quyền, trong đó một số bản ghi có dấu hiệu lỗi dữ liệu:
- SSS.SSS
- AUTH.CHANGE_PASSWORD nhưng Module là AUTHFS.
- AUTH.RESET_PASSWORD nhưng Module là AUTHGD.
- TASK.CREATE nhưng Action là CREATE TASK.
Mình chưa sửa các quyền này vì cần đối chiếu với Permission Code mà Backend đang sử dụng trong Authorization Policy và các Handler. Nếu sửa trực tiếp database mà không sửa code tương ứng, có thể làm hỏng phân quyền.
7. Kiểm tra toàn bộ dữ liệu sau khi chạy SQL
-- Kiểm tra phòng ban
SELECT
    COUNT(*) FILTER (WHERE "IsDeleted" = FALSE) AS total_departments,
    COUNT(*) FILTER (
        WHERE "IsActive" = TRUE AND "IsDeleted" = FALSE
    ) AS active_departments
FROM public."Departments";

-- Kiểm tra chức vụ
SELECT
    COUNT(*) FILTER (WHERE "IsDeleted" = FALSE) AS total_positions,
    COUNT(*) FILTER (
        WHERE "IsActive" = TRUE AND "IsDeleted" = FALSE
    ) AS active_positions
FROM public."Positions";

-- Kiểm tra mã phòng ban trùng
SELECT "Code", COUNT(*)
FROM public."Departments"
WHERE "IsDeleted" = FALSE
GROUP BY "Code"
HAVING COUNT(*) > 1;

-- Kiểm tra mã chức vụ trùng
SELECT "Code", COUNT(*)
FROM public."Positions"
WHERE "IsDeleted" = FALSE
GROUP BY "Code"
HAVING COUNT(*) > 1;


Thứ tự triển khai mình đề xuất
1
Chuẩn hóa Departments

2
Chuẩn hóa Positions

3
Chuẩn hóa Roles và Permissions

4
Gán trưởng phòng và nhân viên

5
Tạo dự án và kiểm thử phân quyền


8. Sau khi bạn chạy xong
Mình cần bạn gửi thêm hai thứ:
1. Kết quả truy vấn Departments và Positions sau khi chạy SQL.
2. CSV bảng Users với các cột Id, Email, FullName, Status, PositionId (nếu có).
Sau đó chúng ta sẽ xử lý tiếp:
- Phân bổ nhân viên vào đúng phòng ban.
- Chọn người làm trưởng phòng từ tài khoản thực tế.
- Gán chức vụ đúng chuyên môn.
- Thiết kế ma trận Role – Permission theo đúng nghiệp vụ.
- Dọn các phòng ban và chức vụ thử nghiệm cũ mà không làm mất dữ liệu tham chiếu.
Quan trọng: Hai đoạn SQL trên mới chuẩn hóa danh mục phòng ban và chức vụ, chưa hoàn tất toàn bộ dữ liệu doanh nghiệp. Mình muốn làm từng bước có kiểm soát để khi hoàn thành, bạn có một công ty mẫu thực sự nhất quán chứ không chỉ có 11 cái tên phòng ban đẹp mắt.