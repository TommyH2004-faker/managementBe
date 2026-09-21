public class KanbanBoardTaskResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public int Priority { get; set; }
    public Guid ColumnId { get; set; }
    public Guid BoardId { get; set; }
    public Guid ProjectId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Position { get; set; }

    public List<Guid> Assignees { get; set; } = new();
    public List<string> Labels { get; set; } = new();
    public int CommentCount { get; set; }
    public int AttachmentCount { get; set; }
}