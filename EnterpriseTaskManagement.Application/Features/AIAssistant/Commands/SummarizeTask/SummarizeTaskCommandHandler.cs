using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.SummarizeTask;

public sealed record SummarizeTaskCommand(Guid TaskId) : IRequest<Result<TaskSummaryDto>>;

public sealed class SummarizeTaskCommandHandler : IRequestHandler<SummarizeTaskCommand, Result<TaskSummaryDto>>
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly ITaskCommentRepository _commentRepository;
    private readonly IGeminiChatService _geminiChatService;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ILogger<SummarizeTaskCommandHandler> _logger;

    public SummarizeTaskCommandHandler(
        ITaskItemRepository taskRepository,
        ITaskCommentRepository commentRepository,
        IGeminiChatService geminiChatService,
        IProjectAccessService projectAccessService,
        ILogger<SummarizeTaskCommandHandler> logger)
    {
        _taskRepository = taskRepository;
        _commentRepository = commentRepository;
        _geminiChatService = geminiChatService;
        _projectAccessService = projectAccessService;
        _logger = logger;
    }

    public async Task<Result<TaskSummaryDto>> Handle(
        SummarizeTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null)
        {
            return Result.Failure<TaskSummaryDto>(CommonErrors.NotFound);
        }

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
        {
            return Result.Failure<TaskSummaryDto>(CommonErrors.Forbidden);
        }

        var comments = await _commentRepository.GetByTaskIdAsync(request.TaskId, cancellationToken);
        if (comments.Count == 0)
        {
            return Result.Success(new TaskSummaryDto(
                task.Id,
                0,
                "Chưa có bình luận hay thảo luận nào trên công việc này.",
                DateTime.UtcNow));
        }

        var sb = new StringBuilder();
        foreach (var c in comments.OrderBy(x => x.CreatedAt))
        {
            sb.AppendLine($"[{c.CreatedAt:dd/MM/yyyy HH:mm}] Thành viên: {c.Content}");
        }

        string summary = string.Empty;

        try
        {
            var systemPrompt = @"Bạn là trợ lý AI tóm tắt thảo luận công việc dự án.
Dưới đây là các bình luận trao đổi trong một task. Hãy phân tích và tóm tắt ngắn gọn, cấu trúc bằng Markdown theo các mục:
- 📌 **Chủ đề thảo luận chính**
- 💡 **Các thống nhất hoặc giải pháp quan trọng**
- ⚡ **Hành động tiếp theo (Action items)**
Yêu cầu: Viết bằng tiếng Việt, súc tích, chuyên nghiệp và đúng trọng tâm.";

            var userContent = $"Công việc: {task.Title}\nDanh sách thảo luận:\n{sb}";

            summary = await _geminiChatService.GenerateAnswerAsync(
                systemPrompt,
                contextBlock: string.Empty,
                history: new List<GeminiMessage>(),
                userMessage: userContent,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini call failed for SummarizeTask, falling back to heuristic summary.");
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            var fallback = new StringBuilder();
            fallback.AppendLine("### 📌 Tóm tắt thảo luận công việc");
            fallback.AppendLine($"- Tổng số lượt trao đổi: **{comments.Count}** bình luận.");
            fallback.AppendLine($"- Lần trao đổi gần nhất lúc: **{comments.Max(c => c.CreatedAt):dd/MM/yyyy HH:mm}**.");
            fallback.AppendLine("\n**Nội dung trao đổi mới nhất:**");
            foreach (var latest in comments.OrderByDescending(c => c.CreatedAt).Take(3))
            {
                fallback.AppendLine($"- {latest.Content}");
            }
            summary = fallback.ToString();
        }

        return Result.Success(new TaskSummaryDto(
            task.Id,
            comments.Count,
            summary,
            DateTime.UtcNow));
    }
}
