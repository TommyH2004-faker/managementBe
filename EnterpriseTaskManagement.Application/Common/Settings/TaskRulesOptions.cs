namespace EnterpriseTaskManagement.Application.Common.Settings;

public sealed class TaskRulesOptions
{
    public const string SectionName = "TaskRules";

    /// <summary>
    /// Chặn kéo công việc kế nhiệm sang InProgress/Review khi còn công việc tiền nhiệm chưa Done.
    /// Mặc định = false (chỉ chặn khi kéo sang Done).
    /// </summary>
    public bool BlockStartWhenPredecessorUnfinished { get; set; } = false;
}
