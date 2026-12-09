using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.DraftProjectTask;

public sealed record DraftProjectTaskCommand(
    Guid ProjectId,
    Guid? BoardId,
    string Prompt,
    AIDraftTaskCurrentStateDto? CurrentDraft = null) : IRequest<Result<AIDraftTaskResponseDto>>;

public sealed class DraftProjectTaskCommandHandler
    : IRequestHandler<DraftProjectTaskCommand, Result<AIDraftTaskResponseDto>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly ILabelRepository _labelRepository;
    private readonly IGeminiChatService _geminiChatService;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<DraftProjectTaskCommandHandler> _logger;

    public DraftProjectTaskCommandHandler(
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IKanbanBoardRepository boardRepository,
        IKanbanColumnRepository columnRepository,
        ILabelRepository labelRepository,
        IGeminiChatService geminiChatService,
        ICurrentUser currentUser,
        ILogger<DraftProjectTaskCommandHandler> logger)
    {
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _labelRepository = labelRepository;
        _geminiChatService = geminiChatService;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<AIDraftTaskResponseDto>> Handle(
        DraftProjectTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
        {
            return Result.Failure<AIDraftTaskResponseDto>(CommonErrors.Unauthorized);
        }

        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return Result.Failure<AIDraftTaskResponseDto>(new Error(
                "AIDraftTask.EmptyPrompt",
                "Vui lòng nhập mô tả công việc bạn muốn tạo.",
                ErrorType.Validation));
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
        {
            return Result.Failure<AIDraftTaskResponseDto>(ProjectErrors.ProjectNotFound);
        }

        var isAdminOrManager = _currentUser.IsAdmin ||
                               await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken);

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.CreateOrImportTask, isAdminOrManager);
        if (guardResult.IsFailure)
        {
            return Result.Failure<AIDraftTaskResponseDto>(guardResult.Error);
        }

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(project.Id, currentUserId, cancellationToken);
        if (memberCheck.IsFailure)
        {
            return Result.Failure<AIDraftTaskResponseDto>(memberCheck.Error);
        }

        var boards = await _boardRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var activeBoard = request.BoardId.HasValue
            ? boards.FirstOrDefault(b => b.Id == request.BoardId.Value) ?? boards.FirstOrDefault()
            : boards.FirstOrDefault();

        var allColumns = activeBoard is not null
            ? await _columnRepository.GetByBoardIdAsync(activeBoard.Id, cancellationToken)
            : Array.Empty<Domain.Entities.Kanban.KanbanColumn>();

        // Khi dự án ở Planning chỉ cho phép cột Todo; khi Active loại bỏ cột Done
        var allowedColumns = allColumns
            .OrderBy(c => c.OrderIndex)
            .Where(c => project.Status == ProjectStatus.Planning
                ? c.ColumnType == ColumnType.Todo
                : c.ColumnType != ColumnType.Done)
            .ToList();

        if (allowedColumns.Count == 0 && allColumns.Count > 0)
        {
            allowedColumns.Add(allColumns.OrderBy(c => c.OrderIndex).First());
        }

        var defaultColumnId = allowedColumns.FirstOrDefault()?.Id;

        var rawMembers = await _projectRepository.GetMembersByProjectIdAsync(project.Id, cancellationToken);
        var memberOptions = rawMembers
            .Where(m => m.IsActive && m.EmployeeId != Guid.Empty)
            .Select(m => new
            {
                Id = m.EmployeeId,
                Name = m.User?.EmployeeProfile?.FullName ?? m.User?.FullName ?? "Thành viên"
            })
            .GroupBy(m => m.Id)
            .Select(g => g.First())
            .ToList();

        var labels = await _labelRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var labelOptions = labels
            .Where(l => !l.IsDeleted)
            .Select(l => new { l.Id, l.Name })
            .ToList();

        var today = DateTime.UtcNow.Date;
        var minDate = project.StartDate.Date > today ? project.StartDate.Date : today;
        var maxDate = project.EndDate?.Date;

        AIDraftTaskResponseDto? parsedDraft = null;

        try
        {
            var contextObj = new
            {
                today = today.ToString("yyyy-MM-dd"),
                minAllowedDate = minDate.ToString("yyyy-MM-dd"),
                maxAllowedDate = maxDate?.ToString("yyyy-MM-dd"),
                projectName = project.Name,
                projectStatus = project.Status.ToString(),
                allowedColumns = allowedColumns.Select(c => new { id = c.Id, name = c.Name, type = c.ColumnType.ToString() }),
                members = memberOptions.Select(m => new { id = m.Id, name = m.Name }),
                labels = labelOptions.Select(l => new { id = l.Id, name = l.Name }),
                currentDraft = request.CurrentDraft
            };

            var systemPrompt = @"Bạn là Trợ lý AI tạo công việc nhanh trong hệ thống EnterpriseTaskManagement.
Nhiệm vụ: Dựa vào yêu cầu tiếng Việt của người dùng (và bản nháp hiện tại nếu có), hãy trích xuất thông tin công việc chuẩn xác và trả về DUY NHẤT một chuỗi JSON hợp lệ (không bọc thêm văn bản ngoài JSON) theo đúng cấu trúc:
{
  ""reply"": ""Câu phản hồi ngắn gọn, thân thiện xác nhận thông tin đã chuẩn bị hoặc cập nhật"",
  ""title"": ""Tiêu đề công việc ngắn gọn, rõ hành động"",
  ""description"": ""Mô tả chi tiết mục tiêu và kết quả cần đạt"",
  ""taskType"": 1,
  ""priority"": 2,
  ""columnId"": ""guid-cột-phù-hợp"",
  ""startDate"": ""yyyy-MM-dd hoặc null"",
  ""dueDate"": ""yyyy-MM-dd hoặc null"",
  ""assigneeIds"": [""guid-thành-viên""],
  ""labelIds"": [""guid-nhãn""],
  ""checklistItems"": [""Bước 1..."", ""Bước 2..."", ""Bước 3...""]
}
Quy tắc:
- taskType: 1 = Công việc thường (Task), 2 = Vấn đề / Lỗi cần xử lý (Bug), 3 = Đề xuất / Tính năng mới (Feature).
- priority: 1 = Thấp, 2 = Trung bình, 3 = Cao.
- Chỉ chọn columnId nằm trong allowedColumns, assigneeIds nằm trong members (khớp theo tên người dùng nhắc tới), labelIds nằm trong labels.
- Nếu có currentDraft, hãy giữ nguyên các trường cũ mà người dùng không yêu cầu sửa và chỉ cập nhật những gì người dùng vừa nhắn thêm.
- Ngày startDate và dueDate phải nằm trong khoảng [minAllowedDate, maxAllowedDate] (nếu người dùng không nhắc đến hạn chót thì để null hoặc giữ nguyên từ currentDraft).
- checklistItems gồm 3 đến 5 bước thực hiện cụ thể bằng tiếng Việt.";

            var aiRaw = await _geminiChatService.GenerateAnswerAsync(
                systemPrompt,
                contextBlock: JsonSerializer.Serialize(contextObj),
                history: new List<GeminiMessage>(),
                userMessage: request.Prompt.Trim(),
                cancellationToken: cancellationToken);

            parsedDraft = TryParseAiDraft(
                aiRaw,
                allowedColumns.Select(c => c.Id).ToHashSet(),
                defaultColumnId,
                memberOptions.Select(m => (m.Id, m.Name)).ToList(),
                labelOptions.Select(l => (l.Id, l.Name)).ToList(),
                minDate,
                maxDate,
                request.Prompt,
                request.CurrentDraft);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini call failed in DraftProjectTaskCommandHandler; using smart heuristic fallback.");
        }

        parsedDraft ??= BuildHeuristicDraft(
            request.Prompt.Trim(),
            request.CurrentDraft,
            defaultColumnId,
            memberOptions.Select(m => (m.Id, m.Name)).ToList(),
            labelOptions.Select(l => (l.Id, l.Name)).ToList(),
            minDate,
            maxDate);

        return Result.Success(parsedDraft);
    }

    private static AIDraftTaskResponseDto? TryParseAiDraft(
        string? raw,
        HashSet<Guid> validColumnIds,
        Guid? defaultColumnId,
        List<(Guid Id, string Name)> members,
        List<(Guid Id, string Name)> labels,
        DateTime minDate,
        DateTime? maxDate,
        string prompt,
        AIDraftTaskCurrentStateDto? currentDraft)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var cleaned = raw.Trim();
        var fenceMatch = Regex.Match(cleaned, @"\{[\s\S]*\}");
        if (!fenceMatch.Success)
            return null;

        using var doc = JsonDocument.Parse(fenceMatch.Value);
        var root = doc.RootElement;

        string GetStr(string prop, string fallback = "") =>
            root.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String
                ? (el.GetString()?.Trim() ?? fallback)
                : fallback;

        int GetInt(string prop, int fallback) =>
            root.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var v)
                ? v
                : fallback;

        var title = GetStr("title", currentDraft?.Title ?? string.Empty);
        if (string.IsNullOrWhiteSpace(title))
            return null;

        var reply = GetStr("reply", "Mình đã chuẩn bị thông tin công việc theo mô tả của bạn. Bạn có thể kiểm tra lại các trường bên dưới và bấm Tạo công việc ngay.");
        var description = GetStr("description", currentDraft?.Description ?? string.Empty);
        var taskType = Math.Clamp(GetInt("taskType", currentDraft?.TaskType ?? 1), 1, 3);
        var priority = Math.Clamp(GetInt("priority", currentDraft?.Priority ?? 2), 1, 3);

        Guid? colId = null;
        var colStr = GetStr("columnId");
        if (Guid.TryParse(colStr, out var parsedCol) && validColumnIds.Contains(parsedCol))
        {
            colId = parsedCol;
        }
        else if (currentDraft?.ColumnId is Guid curCol && validColumnIds.Contains(curCol))
        {
            colId = curCol;
        }
        else
        {
            colId = defaultColumnId;
        }

        var validMemberSet = members.Select(m => m.Id).ToHashSet();
        var assigneeIds = new List<Guid>();
        if (root.TryGetProperty("assigneeIds", out var assigneesEl) && assigneesEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in assigneesEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String &&
                    Guid.TryParse(item.GetString(), out var mid) &&
                    validMemberSet.Contains(mid))
                {
                    assigneeIds.Add(mid);
                }
            }
        }

        if (assigneeIds.Count == 0)
        {
            assigneeIds.AddRange(MatchMembersByName(prompt, members));
        }

        var validLabelSet = labels.Select(l => l.Id).ToHashSet();
        var labelIds = new List<Guid>();
        if (root.TryGetProperty("labelIds", out var labelsEl) && labelsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in labelsEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String &&
                    Guid.TryParse(item.GetString(), out var lid) &&
                    validLabelSet.Contains(lid))
                {
                    labelIds.Add(lid);
                }
            }
        }

        var checklist = new List<string>();
        if (root.TryGetProperty("checklistItems", out var clEl) && clEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in clEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var text = item.GetString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                        checklist.Add(text);
                }
            }
        }

        var startDate = ClampDateString(GetStr("startDate", currentDraft?.StartDate ?? string.Empty), minDate, maxDate);
        var dueDate = ClampDateString(GetStr("dueDate", currentDraft?.DueDate ?? string.Empty), minDate, maxDate);
        if (startDate is not null && dueDate is not null && string.CompareOrdinal(dueDate, startDate) < 0)
        {
            dueDate = startDate;
        }

        return new AIDraftTaskResponseDto(
            Reply: reply,
            Title: title,
            Description: description,
            TaskType: taskType,
            Priority: priority,
            ColumnId: colId,
            StartDate: startDate,
            DueDate: dueDate,
            AssigneeIds: assigneeIds.Distinct().ToList(),
            LabelIds: labelIds.Distinct().ToList(),
            ChecklistItems: checklist);
    }

    private static AIDraftTaskResponseDto BuildHeuristicDraft(
        string prompt,
        AIDraftTaskCurrentStateDto? currentDraft,
        Guid? defaultColumnId,
        List<(Guid Id, string Name)> members,
        List<(Guid Id, string Name)> labels,
        DateTime minDate,
        DateTime? maxDate)
    {
        var lower = prompt.ToLowerInvariant();

        var priority = currentDraft?.Priority ?? 2;
        if (lower.Contains("ưu tiên cao") || lower.Contains("khẩn") || lower.Contains("gấp") || lower.Contains("critical") || lower.Contains("high"))
            priority = 3;
        else if (lower.Contains("ưu tiên thấp") || lower.Contains("low"))
            priority = 1;

        var taskType = currentDraft?.TaskType ?? 1;
        if (lower.Contains("bug") || lower.Contains("sửa lỗi") || lower.Contains("fix lỗi") || lower.Contains("lỗi "))
            taskType = 2;
        else if (lower.Contains("story") || lower.Contains("tính năng"))
            taskType = 3;

        var matchedMembers = MatchMembersByName(prompt, members);
        if (matchedMembers.Count == 0 && currentDraft?.AssigneeIds is { Count: > 0 })
        {
            matchedMembers.AddRange(currentDraft.AssigneeIds);
        }

        var matchedLabels = labels
            .Where(l => !string.IsNullOrWhiteSpace(l.Name) && lower.Contains(l.Name.ToLowerInvariant()))
            .Select(l => l.Id)
            .ToList();
        if (matchedLabels.Count == 0 && currentDraft?.LabelIds is { Count: > 0 })
        {
            matchedLabels.AddRange(currentDraft.LabelIds);
        }

        var cleanTitle = currentDraft?.Title;
        var titleExplicitMatch = Regex.Match(prompt, @"(?:đổi\s+tiêu\s+đề|tiêu\s+đề\s+là|tên\s+việc\s+là)\s*[:,-]?\s*(.+)$", RegexOptions.IgnoreCase);
        if (titleExplicitMatch.Success)
        {
            cleanTitle = titleExplicitMatch.Groups[1].Value.Trim();
        }
        else if (string.IsNullOrWhiteSpace(cleanTitle))
        {
            cleanTitle = Regex.Replace(prompt, @"^(tạo\s+task|tạo\s+công\s+việc|thêm\s+việc|cần\s+làm)\s*[:,-]?\s*", "", RegexOptions.IgnoreCase).Trim();
            if (cleanTitle.Length > 90)
                cleanTitle = cleanTitle[..90].TrimEnd() + "...";
            if (cleanTitle.Length > 0)
                cleanTitle = char.ToUpper(cleanTitle[0]) + cleanTitle[1..];
        }

        // Trích xuất hạn hoàn thành tương đối bằng tiếng Việt cho chế độ dự phòng
        var inferredDue = currentDraft?.DueDate;
        if (lower.Contains("hôm nay"))
            inferredDue = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
        else if (lower.Contains("ngày mai"))
            inferredDue = DateTime.UtcNow.Date.AddDays(1).ToString("yyyy-MM-dd");
        else if (lower.Contains("tuần sau") || lower.Contains("7 ngày"))
            inferredDue = DateTime.UtcNow.Date.AddDays(7).ToString("yyyy-MM-dd");
        else
        {
            var daysMatch = Regex.Match(lower, @"(\d{1,2})\s*ngày\s*(?:nữa|tới)");
            if (daysMatch.Success && int.TryParse(daysMatch.Groups[1].Value, out var addDays))
            {
                inferredDue = DateTime.UtcNow.Date.AddDays(addDays).ToString("yyyy-MM-dd");
            }
        }

        var description = !string.IsNullOrWhiteSpace(currentDraft?.Description)
            ? $"{currentDraft.Description}\nCập nhật theo yêu cầu: {prompt}"
            : $"Thực hiện yêu cầu công việc: {prompt}";

        var checklist = currentDraft?.ChecklistItems?.ToList() ?? new List<string>
        {
            $"Làm rõ yêu cầu chi tiết cho: {cleanTitle}",
            "Thực hiện xử lý và triển khai nội dung chính",
            "Kiểm tra kết quả và tự nghiệm thu trước khi gửi duyệt"
        };

        return new AIDraftTaskResponseDto(
            Reply: "Mình đã trích xuất thông tin công việc từ mô tả của bạn. Bạn có thể bấm Áp dụng & Tạo ngay hoặc điều chỉnh trực tiếp bên dưới.",
            Title: string.IsNullOrWhiteSpace(cleanTitle) ? "Công việc mới" : cleanTitle,
            Description: description,
            TaskType: taskType,
            Priority: priority,
            ColumnId: currentDraft?.ColumnId ?? defaultColumnId,
            StartDate: ClampDateString(currentDraft?.StartDate, minDate, maxDate),
            DueDate: ClampDateString(inferredDue, minDate, maxDate),
            AssigneeIds: matchedMembers.Distinct().ToList(),
            LabelIds: matchedLabels.Distinct().ToList(),
            ChecklistItems: checklist);
    }

    private static List<Guid> MatchMembersByName(string prompt, List<(Guid Id, string Name)> members)
    {
        var lowerPrompt = prompt.ToLowerInvariant();
        var result = new List<Guid>();
        foreach (var member in members)
        {
            if (string.IsNullOrWhiteSpace(member.Name)) continue;
            var fullLower = member.Name.Trim().ToLowerInvariant();
            if (lowerPrompt.Contains(fullLower))
            {
                result.Add(member.Id);
                continue;
            }

            var lastName = fullLower.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
            if (!string.IsNullOrWhiteSpace(lastName) && lastName.Length >= 2 &&
                Regex.IsMatch(lowerPrompt, $@"\b{Regex.Escape(lastName)}\b"))
            {
                result.Add(member.Id);
            }
        }
        return result;
    }

    private static string? ClampDateString(string? dateStr, DateTime minDate, DateTime? maxDate)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return null;

        if (!DateTime.TryParseExact(dateStr.Trim()[..Math.Min(10, dateStr.Trim().Length)], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return null;

        var d = parsed.Date;
        if (d < minDate) d = minDate;
        if (maxDate.HasValue && d > maxDate.Value) d = maxDate.Value;
        if (maxDate.HasValue && maxDate.Value < minDate) return null;
        return d.ToString("yyyy-MM-dd");
    }
}
