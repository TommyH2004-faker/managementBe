namespace EnterpriseTaskManagement.Application.Common.Settings;

public sealed class TaskRulesOptions
{
    public const string SectionName = "TaskRules";

    /// <summary>
    /// Chặn kéo công việc kế nhiệm sang InProgress/Review/Done khi còn công việc tiền nhiệm chưa Done.
    /// Mặc định = true.
    /// </summary>
    public bool BlockStartWhenPredecessorUnfinished { get; set; } = true;
}
