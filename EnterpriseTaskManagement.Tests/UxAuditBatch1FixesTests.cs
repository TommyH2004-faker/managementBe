using System.IO.Compression;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;
using EnterpriseTaskManagement.Application.Features.Auth.ResetPassword;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Events.User;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class UxAuditBatch1FixesTests
{
    private static ApplicationDbContext CreateDbContext(Mock<IMediator>? mediatorMock = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_ux_batch1_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            (mediatorMock ?? new Mock<IMediator>()).Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    [Fact]
    public async Task ForgotPassword_IssuesTokenWithoutOverwritingPassword_AndResetPasswordWorksOnce()
    {
        ForgotPasswordUserDomainEvent? publishedEvent = null;
        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Callback<INotification, CancellationToken>((n, _) =>
            {
                if (n is ForgotPasswordUserDomainEvent e)
                    publishedEvent = e;
            })
            .Returns(Task.CompletedTask);

        await using var db = CreateDbContext(mediatorMock);
        var config = new ConfigurationBuilder().Build();
        var passwordHasher = new PasswordHasher();
        var tokenFactory = new TokenFactory(config);
        var userRepo = new UserRepository(db, new Mock<ILogger<UserRepository>>().Object);
        var resetTokenRepo = new PasswordResetTokenRepository(db);
        var sessionRepo = new UserSessionRepository(db);
        var unitOfWork = new UnitOfWork(db);
        var auditMock = new Mock<IAuditTrail>();

        const string originalPassword = "OldPassword@123";
        const string newPassword = "NewPassword@456";
        var originalHash = passwordHasher.Hash(originalPassword);
        var user = User.Register(
            Username.Create("ux.user").Value!,
            Email.Create("ux.user@epm.local").Value!,
            PasswordCredential.Create(originalHash, "PBKDF2-SHA256"),
            "Nguyen",
            "An",
            Gender.Male).Value!;
        user.Status = UserStatus.Active;
        user.IsEmailVerified = true;

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var forgotHandler = new ForgotPasswordCommandHandler(
            userRepo,
            resetTokenRepo,
            tokenFactory,
            unitOfWork,
            auditMock.Object);

        var forgotResult = await forgotHandler.Handle(
            new ForgotPasswordCommand("ux.user@epm.local"),
            CancellationToken.None);

        Assert.True(forgotResult.IsSuccess);

        // Mật khẩu cũ VẪN phải hợp lệ (không bị ghi đè trước khi bấm link email)
        Assert.Equal(originalHash, user.PasswordHash.Hash);
        Assert.True(passwordHasher.Verify(originalPassword, user.PasswordHash.Hash));

        // Domain event phải được phát qua MediatR và mang token đặt lại mật khẩu
        Assert.NotNull(publishedEvent);
        Assert.False(string.IsNullOrWhiteSpace(publishedEvent!.ResetToken));

        var savedToken = await db.PasswordResetTokens.SingleAsync(t => t.UserId == user.Id);
        Assert.True(savedToken.IsAvailable);
        Assert.True(tokenFactory.Verify(publishedEvent.ResetToken, savedToken.TokenHash));

        // Đặt lại mật khẩu mới bằng token vừa nhận
        var resetHandler = new ResetPasswordCommandHandler(
            userRepo,
            resetTokenRepo,
            tokenFactory,
            passwordHasher,
            unitOfWork,
            auditMock.Object,
            sessionRepo);

        var badTokenRes = await resetHandler.Handle(
            new ResetPasswordCommand("ux.user@epm.local", "wrong-token", newPassword),
            CancellationToken.None);
        Assert.True(badTokenRes.IsFailure);

        var resetRes = await resetHandler.Handle(
            new ResetPasswordCommand("ux.user@epm.local", publishedEvent.ResetToken, newPassword),
            CancellationToken.None);
        Assert.True(resetRes.IsSuccess);
        Assert.True(passwordHasher.Verify(newPassword, user.PasswordHash.Hash));
        Assert.False(user.PasswordHash.MustChangePassword);

        // Token chỉ dùng được một lần
        var reuseRes = await resetHandler.Handle(
            new ResetPasswordCommand("ux.user@epm.local", publishedEvent.ResetToken, "AnotherPass@789"),
            CancellationToken.None);
        Assert.True(reuseRes.IsFailure);
    }

    [Fact]
    public async Task AttachmentHandlers_EnforceProjectMembershipAndDeleteOwnership()
    {
        var projectId = Guid.NewGuid();
        var uploaderId = Guid.NewGuid();
        var otherMemberId = Guid.NewGuid();
        var pmId = Guid.NewGuid();

        var project = Project.Create(
            "ATT",
            "Attachment Security",
            "",
            Guid.NewGuid(),
            pmId,
            DateTime.UtcNow.Date,
            DateTime.UtcNow.Date.AddDays(10),
            ProjectPriority.Medium).Value!;
        project.Start();

        var task = TaskItem.Create(
            project.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Secure Task",
            "",
            TaskType.Task,
            TaskPriority.Medium,
            pmId,
            null,
            null).Value!;

        var attachment = TaskAttachment.Create(
            task.Id,
            "stored/doc.pdf",
            "doc.pdf",
            "https://cdn/doc.pdf",
            "application/pdf",
            1024,
            uploaderId).Value!;

        var attRepo = new Mock<ITaskAttachmentRepository>();
        attRepo.Setup(r => r.GetByIdAsync(attachment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(attachment);
        attRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { attachment });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(task.ProjectId, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.OpenReadAsync(attachment.FileName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream(new byte[] { 1, 2, 3 }));

        // 1. Outsider bị chặn xem danh sách và tải nội dung
        var deniedAccess = new Mock<IProjectAccessService>();
        deniedAccess.Setup(a => a.CanAccessAsync(task.ProjectId, ProjectAction.View, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var getListDenied = await new GetTaskAttachmentsHandler(attRepo.Object, taskRepo.Object, deniedAccess.Object)
            .Handle(new GetTaskAttachmentsQuery(task.Id), CancellationToken.None);
        Assert.True(getListDenied.IsFailure);

        var getContentDenied = await new GetAttachmentContentHandler(
            attRepo.Object, taskRepo.Object, deniedAccess.Object, storage.Object, new Mock<ILogger<GetAttachmentContentHandler>>().Object)
            .Handle(new GetAttachmentContentQuery(task.Id, attachment.Id), CancellationToken.None);
        Assert.True(getContentDenied.IsFailure);

        // 2. Thành viên khác không phải người tải lên và không phải PM -> không được xóa tệp của uploader
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(otherMemberId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        var memberAccess = new Mock<IProjectAccessService>();
        memberAccess.Setup(a => a.EnsureMemberOrManagerAsync(task.ProjectId, otherMemberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        memberAccess.Setup(a => a.IsProjectManagerAsync(task.ProjectId, otherMemberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var deleteByOtherMember = await new DeleteAttachmentHandler(
            attRepo.Object,
            storage.Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<ILogger<DeleteAttachmentHandler>>().Object,
            taskRepo.Object,
            currentUser.Object,
            projectRepo.Object,
            memberAccess.Object)
            .Handle(new DeleteAttachmentCommand(attachment.Id), CancellationToken.None);
        Assert.True(deleteByOtherMember.IsFailure);
        Assert.Equal("Attachment.DeleteForbidden", deleteByOtherMember.Error.Code);

        // 3. Chính người tải lên được phép xóa
        currentUser.SetupGet(u => u.UserId).Returns(uploaderId);
        memberAccess.Setup(a => a.EnsureMemberOrManagerAsync(task.ProjectId, uploaderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        memberAccess.Setup(a => a.IsProjectManagerAsync(task.ProjectId, uploaderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var deleteByUploader = await new DeleteAttachmentHandler(
            attRepo.Object,
            storage.Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<ILogger<DeleteAttachmentHandler>>().Object,
            taskRepo.Object,
            currentUser.Object,
            projectRepo.Object,
            memberAccess.Object)
            .Handle(new DeleteAttachmentCommand(attachment.Id), CancellationToken.None);
        Assert.True(deleteByUploader.IsSuccess);
    }

    [Fact]
    public async Task TabularImportReader_ReadsXlsxWorkbook_AndRejectsLegacyXls()
    {
        // Tạo tệp .xlsx tối thiểu hợp lệ trong bộ nhớ
        using var xlsxStream = new MemoryStream();
        using (var archive = new ZipArchive(xlsxStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var relsEntry = archive.CreateEntry("_rels/.rels");
            await using (var sw = new StreamWriter(relsEntry.Open(), Encoding.UTF8))
            {
                await sw.WriteAsync("""
                    <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                    <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                      <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                    </Relationships>
                    """);
            }

            var wbEntry = archive.CreateEntry("xl/workbook.xml");
            await using (var sw = new StreamWriter(wbEntry.Open(), Encoding.UTF8))
            {
                await sw.WriteAsync("""
                    <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                    <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                              xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                      <sheets>
                        <sheet name="Tasks" sheetId="1" r:id="rId1"/>
                      </sheets>
                    </workbook>
                    """);
            }

            var wbRels = archive.CreateEntry("xl/_rels/workbook.xml.rels");
            await using (var sw = new StreamWriter(wbRels.Open(), Encoding.UTF8))
            {
                await sw.WriteAsync("""
                    <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                    <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                      <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                    </Relationships>
                    """);
            }

            var ssEntry = archive.CreateEntry("xl/sharedStrings.xml");
            await using (var sw = new StreamWriter(ssEntry.Open(), Encoding.UTF8))
            {
                await sw.WriteAsync("""
                    <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                    <sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="4" uniqueCount="4">
                      <si><t>Title</t></si>
                      <si><t>Priority</t></si>
                      <si><t>Thiết kế API</t></si>
                      <si><t>High</t></si>
                    </sst>
                    """);
            }

            var sheetEntry = archive.CreateEntry("xl/worksheets/sheet1.xml");
            await using (var sw = new StreamWriter(sheetEntry.Open(), Encoding.UTF8))
            {
                await sw.WriteAsync("""
                    <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                    <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                      <sheetData>
                        <row r="1">
                          <c r="A1" t="s"><v>0</v></c>
                          <c r="C1" t="s"><v>1</v></c>
                        </row>
                        <row r="2">
                          <c r="A2" t="s"><v>2</v></c>
                          <c r="C2" t="s"><v>3</v></c>
                          <c r="F2"><v>5</v></c>
                        </row>
                      </sheetData>
                    </worksheet>
                    """);
            }
        }

        xlsxStream.Position = 0;
        var xlsxResult = await TabularImportReader.ReadRowsAsync(xlsxStream, "tasks.xlsx");
        Assert.True(xlsxResult.IsSuccess);
        Assert.Equal(2, xlsxResult.Rows.Count);
        Assert.Equal("Title", xlsxResult.Rows[0][0]);
        Assert.Equal(string.Empty, xlsxResult.Rows[0][1]);
        Assert.Equal("Priority", xlsxResult.Rows[0][2]);
        Assert.Equal("Thiết kế API", xlsxResult.Rows[1][0]);
        Assert.Equal("High", xlsxResult.Rows[1][2]);
        Assert.Equal("5", xlsxResult.Rows[1][5]);

        // Từ chối định dạng .xls cũ
        using var legacyXlsStream = new MemoryStream(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
        var xlsResult = await TabularImportReader.ReadRowsAsync(legacyXlsStream, "old.xls");
        Assert.False(xlsResult.IsSuccess);
        Assert.Equal("BulkImport.UnsupportedLegacyXls", xlsResult.ErrorCode);
    }
}
