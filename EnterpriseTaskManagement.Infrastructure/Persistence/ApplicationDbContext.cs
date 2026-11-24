// Infrastructure/Persistence/ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Entities.FileManagement;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Entities.AI;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using MediatR;
using EnterpriseTaskManagement.Domain.Entities.Outbox;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;


namespace EnterpriseTaskManagement.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    // private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<ApplicationDbContext> _logger;
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IMediator mediator,
        // IDomainEventDispatcher eventDispatcher,
        ILogger<ApplicationDbContext> logger,
        ICurrentUser currentUser)
        : base(options)
    {
        // _eventDispatcher = eventDispatcher;
        _mediator = mediator;
        _logger = logger;
        _currentUser = currentUser;
    }
    //  projectmanagement
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectStatusHistory> ProjectStatusHistories => Set<ProjectStatusHistory>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProjectAttachment> ProjectAttachments => Set<ProjectAttachment>();

    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();

    public DbSet<Message> Messages => Set<Message>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<ProjectInvitation> ProjectInvitations => Set<ProjectInvitation>();
    public DbSet<EmailVerification> EmailVerifications => Set<EmailVerification>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<NotificationSetting> NotificationSettings => Set<NotificationSetting>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<KanbanBoard> KanbanBoards => Set<KanbanBoard>();
    public DbSet<KanbanColumn> KanbanColumns => Set<KanbanColumn>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<DepartmentMember> DepartmentMembers => Set<DepartmentMember>();
    public DbSet<EmployeeProfile> EmployeeProfiles => Set<EmployeeProfile>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Checklist> Checklists => Set<Checklist>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<CommentMention> CommentMentions => Set<CommentMention>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TaskActivity> TaskActivities => Set<TaskActivity>();
    public DbSet<TaskAssignment> TaskAssignments => Set<TaskAssignment>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<TaskLabel> TaskLabels => Set<TaskLabel>();
    public DbSet<TaskHistory> TaskHistories => Set<TaskHistory>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<TaskTag> TaskTags => Set<TaskTag>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();
    public DbSet<MessageMention> MessageMentions => Set<MessageMention>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<TaskWatcher> TaskWatchers => Set<TaskWatcher>();
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();

    // ============ AI Chatbot DbSets ============
    public DbSet<AIConversation> AIConversations => Set<AIConversation>();
    public DbSet<AIChatMessage> AIChatMessages => Set<AIChatMessage>();
    public DbSet<AIKnowledgeChunk> AIKnowledgeChunks => Set<AIKnowledgeChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
         // ============ ADD: Normalize all DateTime to UTC ============
        // Giải quyết: Cannot write DateTime with Kind=Unspecified 
        // to PostgreSQL type 'timestamp with time zone'
        var convertToUtc = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => v);
 
        var convertToUtcNullable = new ValueConverter<DateTime?, DateTime?>(
            v => v == null ? null :
                 (v.Value.Kind == DateTimeKind.Utc ? v.Value : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)),
            v => v);
 
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                    property.SetValueConverter(convertToUtc);
 
                if (property.ClrType == typeof(DateTime?))
                    property.SetValueConverter(convertToUtcNullable);
            }
        }
        // ============================================================

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
        modelBuilder.Entity<Project>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<KanbanBoard>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<TaskItem>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Ignore<Task>();

    }
    private bool _isDispatchingDomainEvents;

    /// <summary>
    /// Publish domain events safely (clearing events before publishing to prevent re-entrancy)
    /// so handlers can stage additional tracked entities such as outbox messages in the same transaction.
    /// </summary>
    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            ApplyAuditMetadata();

            if (!_isDispatchingDomainEvents)
            {
                _isDispatchingDomainEvents = true;
                try
                {
                    var totalPublished = 0;
                    const int maxDispatchPasses = 10;
                    var pass = 0;

                    while (pass < maxDispatchPasses)
                    {
                        var domainEntities = ChangeTracker
                            .Entries<BaseEntity>()
                            .Where(x => x.Entity.DomainEvents.Any())
                            .ToList();

                        if (domainEntities.Count == 0)
                            break;

                        var domainEvents = domainEntities
                            .SelectMany(x => x.Entity.DomainEvents)
                            .ToList();

                        // Xóa DomainEvents NGAY TRƯỚC KHI Publish để triệt tiêu hoàn toàn lỗi đệ quy / lặp sự kiện
                        foreach (var entity in domainEntities)
                        {
                            entity.Entity.ClearDomainEvents();
                        }

                        foreach (var domainEvent in domainEvents)
                        {
                            await _mediator.Publish(domainEvent, cancellationToken);
                        }

                        totalPublished += domainEvents.Count;
                        pass++;

                        // Cập nhật metadata cho các entity mới được thêm bởi DomainEvent handler
                        ApplyAuditMetadata();
                    }

                    if (totalPublished > 0)
                    {
                        _logger.LogInformation(
                            "Published {Count} domain event(s).",
                            totalPublished);
                    }
                }
                finally
                {
                    _isDispatchingDomainEvents = false;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error publishing domain events or saving changes.");

            throw;
        }
    }

    private void ApplyAuditMetadata()
    {
        var userId = _currentUser.UserId;
        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            var auditable = (AuditableEntity)entry.Entity;
            if (entry.State == EntityState.Added)
            {
                if (!auditable.CreatedBy.HasValue || auditable.CreatedBy == Guid.Empty)
                {
                    auditable.MarkCreated(userId);
                }

                // Fallback an toàn cho background jobs nếu CreatedBy là bắt buộc nhưng không có người dùng hiện tại
                if ((!auditable.CreatedBy.HasValue || auditable.CreatedBy == Guid.Empty) && entry.Entity is Notification)
                {
                    auditable.MarkCreated(Guid.Parse("00000000-0000-0000-0000-000000000001"));
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                auditable.MarkUpdated(userId);
            }
        }
    }
    
}