// Infrastructure/Persistence/ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using EnterpriseTaskManagement.Infrastructure.Outbox;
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


namespace EnterpriseTaskManagement.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    // private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<ApplicationDbContext> _logger;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        // IDomainEventDispatcher eventDispatcher,
        ILogger<ApplicationDbContext> logger)
        : base(options)
    {
        // _eventDispatcher = eventDispatcher;
        _logger = logger;
    }
    //  projectmanagement
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProjectAttachment> ProjectAttachments => Set<ProjectAttachment>();

    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();

    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();
    public DbSet<MessageMention> MessageMentions => Set<MessageMention>();
    public DbSet<MessageDraft> MessageDrafts => Set<MessageDraft>();
    public DbSet<MessageRead> MessageReads => Set<MessageRead>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<EmailInvitation> EmailInvitations => Set<EmailInvitation>();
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
    public DbSet<Department> Departments => Set<Department>();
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

    public DbSet<TaskWatcher> TaskWatchers => Set<TaskWatcher>();
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
          // Ignore System.Threading.Tasks.Task sau
          // Ignore System.Threading.Tasks.Task sau
        modelBuilder.Ignore<System.Threading.Tasks.Task>();
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(AuditableEntity).IsAssignableFrom(entity.ClrType))
            {
                modelBuilder.Entity(entity.ClrType)
                    .Property(nameof(AuditableEntity.RowVersion))
                    .IsRowVersion();
            }
        }
    }
    /// <summary>
    /// Override SaveChangesAsync để lưu Outbox + Event
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        using var transaction = await Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Bước 1: Lấy tất cả aggregate roots có domain events
            var aggregateRoots = ChangeTracker
                .Entries<BaseEntity>()
                .Where(x => x.Entity.DomainEvents.Any())
                .ToList();

            var domainEvents = aggregateRoots
                .SelectMany(x => x.Entity.DomainEvents)
                .ToList();

            // Bước 2: Lưu Outbox Messages vào database
            var outboxMessages = new List<OutboxMessage>();
            foreach (var entry in aggregateRoots)
            {
                foreach (var domainEvent in entry.Entity.DomainEvents)
                {
                    var eventData = JsonSerializer.Serialize(domainEvent);
                    var outboxMessage = new OutboxMessage(
                        entry.Entity.Id,
                        domainEvent,
                        eventData);

                    outboxMessages.Add(outboxMessage);
                    OutboxMessages.Add(outboxMessage);
                }
            }

            // Bước 3: Lưu tất cả vào database (trong cùng 1 transaction)
            var result = await base.SaveChangesAsync(cancellationToken);

            // Bước 4: Commit transaction
            await transaction.CommitAsync(cancellationToken);

            // Bước 5: Clear domain events sau khi lưu thành công
            foreach (var aggregateRoot in aggregateRoots)
            {
                aggregateRoot.Entity.ClearDomainEvents();
            }

            _logger.LogInformation(
                "Saved {AggregateCount} aggregates with {EventCount} domain events",
                aggregateRoots.Count,
                domainEvents.Count);

            return result;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(
                ex,
                "Error saving changes. Transaction rolled back.");
            throw;
        }
    }
}