using System.Security.Claims;
using System.Text;
using ClosedXML.Excel;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.ExportReport;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class ReportUpgradeTests
{
    private static ApplicationDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_report_upgrade_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    private static User CreateUser(string username, string email)
    {
        var u = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("hashed-pwd", "PBKDF2-SHA256"),
            "Test",
            "User",
            Gender.Other).Value!;
        u.ActivateAsAdminCreatedAccount();
        return u;
    }

    private static ClaimsPrincipal PrincipalFor(User user)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName, user.Username.Value),
            },
            "TestAuth"));
    }

    [Fact]
    public async Task PermissionChecker_GrantsReportPermissions_ToHeadDeputyAndPm_ButBlocksRegularEmployee()
    {
        await using var db = CreateDb();

        var dept = Department.Create("ENG", "Phòng Kỹ thuật", "", true).Value!;
        db.Departments.Add(dept);

        var headUser = CreateUser("head_user", "head@example.com");
        var deputyUser = CreateUser("deputy_user", "deputy@example.com");
        var pmUser = CreateUser("pm_user", "pm@example.com");
        var regularEmp = CreateUser("emp_user", "emp@example.com");
        db.Users.AddRange(headUser, deputyUser, pmUser, regularEmp);

        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(dept.Id, headUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(dept.Id, deputyUser.Id, DepartmentMemberRole.DeputyHead).Value!,
            DepartmentMember.Create(dept.Id, regularEmp.Id, DepartmentMemberRole.Member).Value!);

        var proj = Project.Create("PRJ1", "Dự án Alpha", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(20), ProjectPriority.High).Value!;
        proj.Start();
        proj.AddMember(regularEmp.Id);
        db.Projects.Add(proj);
        await db.SaveChangesAsync();

        var userRepo = new Mock<IUserRepository>();
        foreach (var u in new[] { headUser, deputyUser, pmUser, regularEmp })
        {
            userRepo.Setup(r => r.GetByUsernameWithRolesAndPermissionsAsync(u.Username.Value, It.IsAny<CancellationToken>()))
                .ReturnsAsync(u);
        }

        var checker = new PermissionChecker(userRepo.Object, db);

        // Head, DeputyHead, PM -> được cấp REPORT.VIEW & REPORT.EXPORT
        foreach (var allowedUser in new[] { headUser, deputyUser, pmUser })
        {
            var principal = PrincipalFor(allowedUser);
            Assert.True(await checker.HasPermissionAsync(principal, "REPORT.VIEW"));
            Assert.True(await checker.HasPermissionAsync(principal, "REPORT.EXPORT"));

            var contextual = await checker.GetContextualPermissionsAsync(allowedUser.Id);
            Assert.Contains("REPORT.VIEW", contextual);
            Assert.Contains("REPORT.EXPORT", contextual);
        }

        // Nhân viên thường (dù là thành viên dự án) -> KHÔNG được cấp REPORT.VIEW / REPORT.EXPORT
        var empPrincipal = PrincipalFor(regularEmp);
        Assert.False(await checker.HasPermissionAsync(empPrincipal, "REPORT.VIEW"));
        Assert.False(await checker.HasPermissionAsync(empPrincipal, "REPORT.EXPORT"));

        var empContextual = await checker.GetContextualPermissionsAsync(regularEmp.Id);
        Assert.DoesNotContain("REPORT.VIEW", empContextual);
        Assert.DoesNotContain("REPORT.EXPORT", empContextual);
    }

    [Fact]
    public async Task ReportRepository_DeputyHeadSeesDepartmentScope_AndPurePmSeesOnlyManagedProjects()
    {
        await using var db = CreateDb();

        var deptEng = Department.Create("ENG", "Phòng Kỹ thuật", "", true).Value!;
        var deptSales = Department.Create("SALES", "Phòng Kinh doanh", "", true).Value!;
        db.Departments.AddRange(deptEng, deptSales);

        var deputyUserId = Guid.NewGuid();
        var pmUserId = Guid.NewGuid();
        var otherPmId = Guid.NewGuid();

        db.DepartmentMembers.Add(DepartmentMember.Create(deptEng.Id, deputyUserId, DepartmentMemberRole.DeputyHead).Value!);

        var engProj = Project.Create("ENG1", "Dự án Kỹ thuật", "", deptEng.Id, pmUserId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(15), ProjectPriority.Medium).Value!;
        engProj.Start();

        var salesProjWherePmIsOnlyMember = Project.Create("SAL1", "Dự án Kinh doanh", "", deptSales.Id, otherPmId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(15), ProjectPriority.Low).Value!;
        salesProjWherePmIsOnlyMember.Start();
        salesProjWherePmIsOnlyMember.AddMember(pmUserId);

        db.Projects.AddRange(engProj, salesProjWherePmIsOnlyMember);
        await db.SaveChangesAsync();

        var projectAccess = new Mock<IProjectAccessService>();
        projectAccess.Setup(a => a.ApplyScope(It.IsAny<IQueryable<Project>>()))
            .Returns((IQueryable<Project> q) => q);

        // 1. Phó phòng Kỹ thuật -> scopeType = "department", thấy dự án phòng ENG, không thấy SALES
        var deputyCurrentUser = new Mock<ICurrentUser>();
        deputyCurrentUser.Setup(u => u.UserId).Returns(deputyUserId);
        deputyCurrentUser.Setup(u => u.IsAdmin).Returns(false);

        var deputyRepo = new ReportRepository(db, projectAccess.Object, deputyCurrentUser.Object);
        var deputyOverview = await deputyRepo.GetReportOverviewAsync(new ReportFilterInput());

        Assert.Equal("department", deputyOverview.ScopeType);
        Assert.True(deputyOverview.CanViewDepartmentSummary);
        Assert.Single(deputyOverview.ProjectProgress);
        Assert.Equal("ENG1", deputyOverview.ProjectProgress[0].ProjectCode);

        // 2. PM thuần -> scopeType = "project", CanViewDepartmentSummary = false, chỉ thấy ENG1 (không lộ SAL1 dù là Member)
        var pmCurrentUser = new Mock<ICurrentUser>();
        pmCurrentUser.Setup(u => u.UserId).Returns(pmUserId);
        pmCurrentUser.Setup(u => u.IsAdmin).Returns(false);

        var pmRepo = new ReportRepository(db, projectAccess.Object, pmCurrentUser.Object);
        var pmOverview = await pmRepo.GetReportOverviewAsync(new ReportFilterInput());

        Assert.Equal("project", pmOverview.ScopeType);
        Assert.False(pmOverview.CanViewDepartmentSummary);
        Assert.Single(pmOverview.ProjectProgress);
        Assert.Equal("ENG1", pmOverview.ProjectProgress[0].ProjectCode);
    }

    [Fact]
    public async Task ExportReportQueryHandler_GeneratesValidXlsxAndEscapedCsv_AndRespectsDepartmentVisibility()
    {
        var sampleOverview = new ReportOverviewDto(
            KpiSummary: new ReportKpiSummaryDto(4, 1, 0, 1, 2, 10, 6, 2, 2, 60),
            TasksOverTime: new TasksOverTimeReportDto(
                new[] { new TasksOverTimePointDto("Tuần 1", "2026-W50", 5, 3, 1) },
                "30 ngày gần nhất",
                "Tasks + Projects",
                new DateTime(2026, 12, 27, 2, 0, 0, DateTimeKind.Utc)),
            ProjectProgress: new[]
            {
                new ProjectProgressReportItemDto(
                    Guid.NewGuid(), "PRJ1", "Dự án \"Alpha\"", Guid.NewGuid(), "Phòng IT", "Nguyễn A",
                    "Active", 10, 6, 2, 2, 60, "Behind", "danger", DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(5))
            },
            EmployeePerformance: new[]
            {
                new EmployeePerformanceReportItemDto(
                    Guid.NewGuid(), Guid.NewGuid(), "NV01", "Trần \"Bình\"", Guid.NewGuid(), "Phòng IT",
                    5, 4, 1, 0, 80, "Tốt", "success")
            },
            DepartmentPerformance: new[]
            {
                new DepartmentPerformanceReportItemDto(
                    Guid.NewGuid(), "IT", "Phòng IT", 5, 2, 10, 6, 2, 2, 60, "warning")
            },
            FilterOptions: new ReportFilterOptionsDto(
                Array.Empty<ReportOptionItemDto>(),
                Array.Empty<ReportProjectOptionDto>(),
                Array.Empty<ReportEmployeeOptionDto>()),
            GeneratedAt: new DateTime(2026, 12, 27, 2, 0, 0, DateTimeKind.Utc),
            ScopeType: "company",
            ScopeLabel: "Toàn công ty",
            CanViewDepartmentSummary: true);

        var repo = new Mock<IReportRepository>();
        repo.Setup(r => r.GetReportOverviewAsync(It.IsAny<ReportFilterInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleOverview);

        var user = new Mock<ICurrentUser>();
        user.Setup(u => u.IsAdmin).Returns(true);

        var handler = new ExportReportQueryHandler(repo.Object, user.Object);

        // 1. Admin -> XLSX hợp lệ có đủ 5 sheet, Việt hóa "Trễ tiến độ" và giờ Việt Nam (09:00)
        var xlsxResult = await handler.Handle(new ExportReportQuery("excel"), CancellationToken.None);
        Assert.True(xlsxResult.IsSuccess);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsxResult.Value!.ContentType);
        Assert.EndsWith(".xlsx", xlsxResult.Value.FileName);
        Assert.Contains("20261227_0900", xlsxResult.Value.FileName);

        using (var ms = new MemoryStream(xlsxResult.Value.Content))
        using (var wb = new XLWorkbook(ms))
        {
            Assert.Equal(5, wb.Worksheets.Count);
            Assert.NotNull(wb.Worksheet("Tong Quan"));
            Assert.NotNull(wb.Worksheet("Tien Do Du An"));
            Assert.NotNull(wb.Worksheet("Hieu Suat Nhan Vien"));
            Assert.NotNull(wb.Worksheet("Tong Hop Phong Ban"));
            Assert.NotNull(wb.Worksheet("Xu Huong Thoi Gian"));

            var statusVal = wb.Worksheet("Tien Do Du An").Cell(4, 10).GetString();
            Assert.Equal("Trễ tiến độ", statusVal);
        }

        // 2. CSV -> escape dấu ngoặc kép theo chuẩn RFC 4180 ("Dự án ""Alpha""")
        var csvResult = await handler.Handle(new ExportReportQuery("csv"), CancellationToken.None);
        Assert.True(csvResult.IsSuccess);
        var csvText = Encoding.UTF8.GetString(csvResult.Value!.Content);
        Assert.Contains("\"Dự án \"\"Alpha\"\"\"", csvText);
        Assert.Contains("Trễ tiến độ", csvText);

        // 3. PM thuần (CanViewDepartmentSummary = false) -> ẩn sheet Tong Hop Phong Ban (chỉ còn 4 sheet)
        var pmOverview = sampleOverview with { ScopeType = "project", ScopeLabel = "Dự án bạn phụ trách", CanViewDepartmentSummary = false };
        repo.Setup(r => r.GetReportOverviewAsync(It.IsAny<ReportFilterInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pmOverview);

        var pmXlsx = await handler.Handle(new ExportReportQuery("excel"), CancellationToken.None);
        Assert.True(pmXlsx.IsSuccess);
        using (var ms2 = new MemoryStream(pmXlsx.Value!.Content))
        using (var wb2 = new XLWorkbook(ms2))
        {
            Assert.Equal(4, wb2.Worksheets.Count);
            Assert.False(wb2.Worksheets.Contains("Tong Hop Phong Ban"));
        }
    }
}
