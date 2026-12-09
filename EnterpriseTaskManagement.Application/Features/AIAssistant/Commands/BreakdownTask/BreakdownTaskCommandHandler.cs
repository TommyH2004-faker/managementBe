using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.BreakdownTask;

public sealed record BreakdownTaskCommand(
    Guid TaskId,
    bool AutoApply = false,
    IReadOnlyList<string>? Items = null) : IRequest<Result<TaskBreakdownDto>>;

public sealed class BreakdownTaskCommandHandler : IRequestHandler<BreakdownTaskCommand, Result<TaskBreakdownDto>>
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IChecklistItemRepository _checklistItemRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGeminiChatService _geminiChatService;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ILogger<BreakdownTaskCommandHandler> _logger;
    private readonly IActivityTrail? _activityTrail;

    public BreakdownTaskCommandHandler(
        ITaskItemRepository taskRepository,
        IChecklistRepository checklistRepository,
        IChecklistItemRepository checklistItemRepository,
        IUnitOfWork unitOfWork,
        IGeminiChatService geminiChatService,
        IProjectAccessService projectAccessService,
        ILogger<BreakdownTaskCommandHandler> logger,
        IActivityTrail? activityTrail = null)
    {
        _taskRepository = taskRepository;
        _checklistRepository = checklistRepository;
        _checklistItemRepository = checklistItemRepository;
        _unitOfWork = unitOfWork;
        _geminiChatService = geminiChatService;
        _projectAccessService = projectAccessService;
        _logger = logger;
        _activityTrail = activityTrail;
    }

    public async Task<Result<TaskBreakdownDto>> Handle(
        BreakdownTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
        {
            return Result.Failure<TaskBreakdownDto>(CommonErrors.NotFound);
        }

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
        {
            return Result.Failure<TaskBreakdownDto>(CommonErrors.Forbidden);
        }

        // B4: Không cho phép AI phân rã hoặc thêm Checklist/CheckItem khi Task đã Done (không tự động Reopen Task)
        if (task.Status == TaskStatusEnum.Done)
        {
            return Result.Failure<TaskBreakdownDto>(ChecklistTaskGuard.LockedWhenDoneError);
        }

        var items = new List<string>();

        if (request.AutoApply && request.Items is { Count: > 0 })
        {
            foreach (var rawItem in request.Items)
            {
                var trimmed = rawItem?.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    items.Add(trimmed);
                }
            }
        }
        else
        {
            try
            {
                var systemPrompt = @"Bạn là trợ lý AI chuyên nghiệp về quản lý công việc cho mọi phòng ban doanh nghiệp.
Nhiệm vụ: Phân tích tiêu đề và mô tả công việc, sau đó phân rã thành từ 3 đến 6 đầu việc con (checklist) cụ thể, có thể thực hiện được, viết bằng tiếng Việt.
Yêu cầu bắt buộc:
- Mỗi đầu việc là 1 dòng, bắt đầu bằng dấu gạch ngang (-) hoặc số thứ tự.
- Ngắn gọn, súc tích, rõ nghĩa hành động.
- Không thêm lời mở đầu hay kết thúc.";

                var userContent = $"Tiêu đề công việc: {task.Title}\nMô tả: {task.Description ?? "Không có mô tả chi tiết."}";

                var aiResponse = await _geminiChatService.GenerateAnswerAsync(
                    systemPrompt,
                    contextBlock: string.Empty,
                    history: new List<GeminiMessage>(),
                    userMessage: userContent,
                    cancellationToken: cancellationToken);

                if (!string.IsNullOrWhiteSpace(aiResponse) &&
                    !aiResponse.StartsWith("Đã xảy ra lỗi khi trao đổi với dịch vụ AI", StringComparison.OrdinalIgnoreCase) &&
                    !aiResponse.StartsWith("Hệ thống gặp sự cố khi xử lý", StringComparison.OrdinalIgnoreCase) &&
                    !aiResponse.StartsWith("Không nhận được phản hồi từ mô hình AI", StringComparison.OrdinalIgnoreCase) &&
                    !aiResponse.StartsWith("Trợ lý AI đã ghi nhận câu hỏi", StringComparison.OrdinalIgnoreCase))
                {
                    var lines = aiResponse.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        var clean = Regex.Replace(line.Trim(), @"^[-*•\d+.\s]+", "").Trim();
                        if (!string.IsNullOrWhiteSpace(clean) && clean.Length > 2)
                        {
                            items.Add(clean);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini call failed for BreakdownTask, falling back to heuristic checklist.");
            }

            if (items.Count == 0)
            {
                // Heuristic fallback
                var baseTitle = task.Title.Trim();
                items.Add($"Nghiên cứu & làm rõ yêu cầu cho: {baseTitle}");
                items.Add($"Chuẩn bị phương án & thông tin cần thiết cho: {baseTitle}");
                items.Add("Triển khai thực hiện các nội dung chính");
                items.Add("Kiểm tra, rà soát và xử lý điểm còn thiếu");
                items.Add("Hoàn thiện kết quả và bàn giao nghiệm thu");
            }
        }

        Guid? targetChecklistId = null;

        if (request.AutoApply && items.Count > 0)
        {
            var existingChecklists = await _checklistRepository.GetByTaskIdAsync(task.Id, cancellationToken);
            Checklist? targetChecklist = existingChecklists.FirstOrDefault(c => !c.IsDeleted);

            if (targetChecklist is null)
            {
                var createResult = Checklist.Create(task.Id, "Checklist đề xuất bởi AI");
                if (createResult.IsSuccess)
                {
                    targetChecklist = createResult.Value;
                    await _checklistRepository.AddAsync(targetChecklist, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
            }

            if (targetChecklist is not null)
            {
                targetChecklistId = targetChecklist.Id;
                int orderIndex = 0;
                foreach (var itemText in items)
                {
                    var itemResult = ChecklistItem.Create(targetChecklist.Id, itemText, orderIndex++);
                    if (itemResult.IsSuccess)
                    {
                        await _checklistItemRepository.AddAsync(itemResult.Value, cancellationToken);
                    }
                }

                if (_activityTrail is not null)
                {
                    await _activityTrail.RecordAsync(
                        ActivityType.ChecklistChanged,
                        task.Id,
                        $"Trợ lý AI đã thêm {items.Count} mục vào checklist '{targetChecklist.Title}'",
                        cancellationToken: cancellationToken);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _checklistRepository.RecalculateTaskProgressAsync(task.Id, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        var resultDto = new TaskBreakdownDto(
            task.Id,
            targetChecklistId,
            items,
            request.AutoApply);

        return Result.Success(resultDto);
    }
}
