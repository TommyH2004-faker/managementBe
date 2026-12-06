using System.Text;
using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarAiSummary;

public sealed record CalendarAiProjectStatDto(
    Guid ProjectId,
    string ProjectName,
    int TotalTasks,
    int NeedActionCount,
    int DoneCount,
    int OverdueCount
);

public sealed record CalendarAiSummaryResponseDto(
    CalendarMetaDto Meta,
    string ScopeLabel,
    string PeriodLabel,
    int TotalScheduledTasks,
    int TodoCount,
    int InProgressCount,
    int ReviewCount,
    int DoneCount,
    int OverdueCount,
    int UnscheduledCount,
    int UnassignedCount,
    double CompletionRatePercent,
    string ExecutiveSummary,
    IReadOnlyList<string> ActionRecommendations,
    IReadOnlyList<CalendarTaskDto> NeedActionTasks,
    IReadOnlyList<CalendarTaskDto> CompletedTasks,
    IReadOnlyList<CalendarAiProjectStatDto> ProjectBreakdown,
    DateTime GeneratedAtUtc
);

public sealed record GetCalendarAiSummaryQuery(
    DateTime StartDate,
    DateTime EndDate,
    string? Scope = null,
    Guid? ProjectId = null,
    Guid? AssigneeId = null,
    bool? OnlyMine = null,
    bool IncludeCreatedByMe = false
) : IRequest<Result<CalendarAiSummaryResponseDto>>;

public sealed class GetCalendarAiSummaryQueryHandler
    : IRequestHandler<GetCalendarAiSummaryQuery, Result<CalendarAiSummaryResponseDto>>
{
    private readonly ICalendarRepository _calendarRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IGeminiChatService _geminiChatService;
    private readonly ILogger<GetCalendarAiSummaryQueryHandler> _logger;

    public GetCalendarAiSummaryQueryHandler(
        ICalendarRepository calendarRepository,
        ICurrentUser currentUser,
        IGeminiChatService geminiChatService,
        ILogger<GetCalendarAiSummaryQueryHandler> logger)
    {
        _calendarRepository = calendarRepository;
        _currentUser = currentUser;
        _geminiChatService = geminiChatService;
        _logger = logger;
    }

    public async Task<Result<CalendarAiSummaryResponseDto>> Handle(
        GetCalendarAiSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var guardResult = await CalendarScopeGuard.ResolveAndValidateAsync(
            _currentUser,
            _calendarRepository,
            request.Scope,
            request.OnlyMine,
            request.ProjectId,
            request.AssigneeId,
            status: null,
            priority: null,
            request.IncludeCreatedByMe,
            unassignedOnly: false,
            cancellationToken);

        if (guardResult.IsFailure)
            return Result.Failure<CalendarAiSummaryResponseDto>(guardResult.Error);

        var (currentUserId, options) = guardResult.Value;

        var meta = await _calendarRepository.GetMetaAsync(currentUserId, options.IsAdmin, cancellationToken);

        // Truy vấn 100% dữ liệu thật từ DB theo đúng phạm vi quyền (ApplyScope + Scope)
        var scheduledTasks = await _calendarRepository.GetCalendarTasksAsync(
            request.StartDate,
            request.EndDate,
            options.ProjectId,
            onlyMine: options.Scope == "mine",
            currentUserId,
            cancellationToken,
            options.IncludeCreatedByMe,
            options);

        var unscheduledAll = await _calendarRepository.GetUnscheduledTasksAsync(
            options.ProjectId,
            onlyMine: options.Scope == "mine",
            currentUserId,
            cancellationToken,
            options.IncludeCreatedByMe,
            options);

        var unscheduledOpen = unscheduledAll
            .Where(t => t.Status != DomainTaskStatus.Done)
            .ToList();

        // Số liệu Ground-Truth chính xác tuyệt đối 100% từ DB
        int totalScheduled = scheduledTasks.Count;
        int todoCount = scheduledTasks.Count(t => t.Status == DomainTaskStatus.Todo);
        int inProgressCount = scheduledTasks.Count(t => t.Status == DomainTaskStatus.InProgress);
        int reviewCount = scheduledTasks.Count(t => t.Status == DomainTaskStatus.Review);
        int doneCount = scheduledTasks.Count(t => t.Status == DomainTaskStatus.Done);
        int overdueCount = scheduledTasks.Count(t => t.IsOverdue && t.Status != DomainTaskStatus.Done);
        int unscheduledCount = unscheduledOpen.Count;
        int unassignedCount = scheduledTasks
            .Concat(unscheduledOpen)
            .DistinctBy(t => t.Id)
            .Count(t => t.Status != DomainTaskStatus.Done && t.Assignees.Count == 0);

        double completionRate = totalScheduled > 0
            ? Math.Round((double)doneCount / totalScheduled * 100.0, 1)
            : 0.0;

        // Danh sách công việc cần làm (ưu tiên Quá hạn -> Chờ duyệt -> Đang làm -> Cần làm)
        var needActionTasks = scheduledTasks
            .Where(t => t.Status != DomainTaskStatus.Done)
            .OrderByDescending(t => t.IsOverdue)
            .ThenByDescending(t => t.Status == DomainTaskStatus.Review)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate ?? t.StartDate ?? DateTime.MaxValue)
            .Take(12)
            .ToList();

        // Danh sách công việc đã hoàn thành trong kỳ
        var completedTasks = scheduledTasks
            .Where(t => t.Status == DomainTaskStatus.Done)
            .OrderByDescending(t => t.DueDate ?? t.StartDate ?? t.CreatedAt)
            .Take(12)
            .ToList();

        // Thống kê chính xác theo từng dự án
        var projectBreakdown = scheduledTasks
            .GroupBy(t => new { t.ProjectId, t.ProjectName })
            .Select(g => new CalendarAiProjectStatDto(
                ProjectId: g.Key.ProjectId,
                ProjectName: g.Key.ProjectName,
                TotalTasks: g.Count(),
                NeedActionCount: g.Count(x => x.Status != DomainTaskStatus.Done),
                DoneCount: g.Count(x => x.Status == DomainTaskStatus.Done),
                OverdueCount: g.Count(x => x.IsOverdue && x.Status != DomainTaskStatus.Done)))
            .OrderByDescending(p => p.OverdueCount)
            .ThenByDescending(p => p.NeedActionCount)
            .ToList();

        var scopeLabel = options.IsAdmin
            ? (options.Scope == "mine" ? "Quản trị viên • Việc giao cho tôi" : "Quản trị viên • Toàn hệ thống")
            : (options.Scope == "project" ? "Nhân viên • Các dự án tham gia" : "Nhân viên • Việc của tôi");

        var periodLabel = $"{request.StartDate:dd/MM/yyyy} – {request.EndDate:dd/MM/yyyy}";

        string executiveSummary = string.Empty;
        var recommendations = new List<string>();

        if (totalScheduled > 0 || unscheduledCount > 0)
        {
            try
            {
                var systemPrompt = @"Bạn là Trợ lý AI Điều phối Lịch công việc của hệ thống quản lý dự án doanh nghiệp (MH EPM).
QUY TẮC BẮT BUỘC (ZERO HALLUCINATION):
1. CHỈ ĐƯỢC PHÉP sử dụng chính xác 100% các con số, tên công việc, tên dự án và tên người thực hiện có trong khối DỮ LIỆU HỆ THỐNG bên dưới. TUYỆT ĐỐI KHÔNG tự suy diễn hoặc bịa thêm bất kỳ con số hay tên công việc nào không có trong dữ liệu.
2. Trình bày bằng tiếng Việt rõ ràng, chuyên nghiệp, gồm:
   - Đoạn mở đầu (2–3 câu) nhận định tổng quan tiến độ kỳ hiện tại: bao nhiêu việc đã xong, bao nhiêu việc đang cần làm, điểm nghẽn quá hạn/chờ duyệt (nếu có).
   - Tiếp theo là 3 đến 4 dòng khuyến nghị hành động cụ thể phù hợp với vai trò người xem (bắt đầu mỗi dòng bằng dấu gạch ngang '- ').";

                var sb = new StringBuilder();
                sb.AppendLine($"Vai trò & Phạm vi: {scopeLabel}");
                sb.AppendLine($"Kỳ lịch đang xem: {periodLabel}");
                sb.AppendLine($"Tổng số việc có lịch trong kỳ: {totalScheduled} (Hoàn thành: {doneCount} [{completionRate:F1}%], Cần làm/Mở: {totalScheduled - doneCount} gồm Todo={todoCount}, Đang làm={inProgressCount}, Chờ duyệt={reviewCount})");
                sb.AppendLine($"Số việc đang quá hạn: {overdueCount}");
                sb.AppendLine($"Số việc chưa xếp ngày (Unscheduled): {unscheduledCount}");
                sb.AppendLine($"Số việc mở chưa có người nhận: {unassignedCount}");

                if (needActionTasks.Count > 0)
                {
                    sb.AppendLine("\nCác công việc trọng tâm CẦN LÀM (trích xuất trực tiếp từ DB):");
                    foreach (var t in needActionTasks.Take(6))
                    {
                        var assigneeNames = t.Assignees.Count > 0
                            ? string.Join(", ", t.Assignees.Select(a => a.Name))
                            : "Chưa giao";
                        var dueStr = t.DueDate.HasValue ? t.DueDate.Value.ToString("dd/MM/yyyy") : "Chưa đặt hạn";
                        sb.AppendLine($"* '{t.Title}' | Dự án: {t.ProjectName} | Trạng thái: {t.Status} | Ưu tiên: {t.Priority} | Hạn: {dueStr} | Quá hạn: {(t.IsOverdue ? "Có" : "Không")} | Người nhận: {assigneeNames}");
                    }
                }

                if (completedTasks.Count > 0)
                {
                    sb.AppendLine("\nCác công việc ĐÃ HOÀN THÀNH (trích xuất trực tiếp từ DB):");
                    foreach (var t in completedTasks.Take(5))
                    {
                        sb.AppendLine($"* '{t.Title}' | Dự án: {t.ProjectName}");
                    }
                }

                var aiText = await _geminiChatService.GenerateAnswerAsync(
                    systemPrompt,
                    contextBlock: string.Empty,
                    history: new List<GeminiMessage>(),
                    userMessage: sb.ToString(),
                    cancellationToken: cancellationToken);

                if (!string.IsNullOrWhiteSpace(aiText))
                {
                    var lines = aiText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    var introLines = new List<string>();

                    foreach (var rawLine in lines)
                    {
                        var trimmed = rawLine.Trim();
                        if (trimmed.StartsWith("-") || trimmed.StartsWith("•"))
                        {
                            var rec = Regex.Replace(trimmed, @"^[-•\s]+", "").Trim();
                            if (!string.IsNullOrWhiteSpace(rec))
                                recommendations.Add(rec);
                        }
                        else if (recommendations.Count == 0 && !trimmed.StartsWith("#") && !trimmed.StartsWith("* '"))
                        {
                            introLines.Add(trimmed.Replace("**", ""));
                        }
                    }

                    if (introLines.Count > 0)
                    {
                        executiveSummary = string.Join(" ", introLines);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini unavailable for GetCalendarAiSummaryQuery, using 100% exact DB summary.");
            }
        }

        // Báo cáo chuẩn xác 100% từ dữ liệu hệ thống khi kỳ trống hoặc khi fallback LLM
        if (string.IsNullOrWhiteSpace(executiveSummary))
        {
            if (totalScheduled == 0 && unscheduledCount == 0)
            {
                executiveSummary = $"Trong khoảng thời gian {periodLabel} ({scopeLabel}), hệ thống ghi nhận chưa có công việc nào phát sinh hoặc khớp bộ lọc hiện tại.";
            }
            else
            {
                int openCount = totalScheduled - doneCount;
                executiveSummary =
                    $"Trong kỳ {periodLabel} ({scopeLabel}), hệ thống ghi nhận chính xác {totalScheduled} công việc có lịch: đã hoàn thành {doneCount}/{totalScheduled} việc ({completionRate:F1}%) và còn {openCount} việc cần xử lý (Cần làm: {todoCount}, Đang làm: {inProgressCount}, Chờ duyệt: {reviewCount}). " +
                    (overdueCount > 0
                        ? $"Hiện có {overdueCount} công việc đang quá hạn cần ưu tiên tháo gỡ ngay."
                        : "Hiện không có công việc nào bị quá hạn trong kỳ.") +
                    (unscheduledCount > 0 ? $" Ngoài ra còn {unscheduledCount} việc chưa được xếp ngày thực hiện." : string.Empty);
            }
        }

        if (recommendations.Count == 0)
        {
            if (overdueCount > 0)
            {
                var topOverdue = needActionTasks.FirstOrDefault(t => t.IsOverdue);
                recommendations.Add(topOverdue is not null
                    ? $"Ưu tiên xử lý hoặc gửi nhắc việc ngay cho đầu việc quá hạn '{topOverdue.Title}' (Dự án '{topOverdue.ProjectName}')."
                    : $"Rà soát và đôn đốc ngay {overdueCount} công việc đang quá hạn trên lịch.");
            }

            if (reviewCount > 0)
            {
                recommendations.Add($"Kiểm tra và nghiệm thu {reviewCount} công việc đang ở trạng thái Chờ duyệt (Review) để tránh dồn ứ cuối kỳ.");
            }

            if (options.IsAdmin && unassignedCount > 0)
            {
                recommendations.Add($"Phân công nhân sự thực hiện cho {unassignedCount} công việc đang mở nhưng chưa có người nhận.");
            }

            if (unscheduledCount > 0)
            {
                recommendations.Add($"Bổ sung Ngày bắt đầu và Hạn hoàn thành cho {unscheduledCount} công việc đang nằm ở danh sách Chưa xếp lịch.");
            }

            if (recommendations.Count == 0)
            {
                recommendations.Add(totalScheduled > 0
                    ? "Tiến độ lịch công việc đang ổn định; tiếp tục bám sát các đầu việc Đang làm để hoàn thành đúng hạn."
                    : "Có thể tạo mới công việc trực tiếp trên các ô ngày của lịch để bắt đầu lập kế hoạch.");
            }
        }

        return Result.Success(new CalendarAiSummaryResponseDto(
            Meta: meta,
            ScopeLabel: scopeLabel,
            PeriodLabel: periodLabel,
            TotalScheduledTasks: totalScheduled,
            TodoCount: todoCount,
            InProgressCount: inProgressCount,
            ReviewCount: reviewCount,
            DoneCount: doneCount,
            OverdueCount: overdueCount,
            UnscheduledCount: unscheduledCount,
            UnassignedCount: unassignedCount,
            CompletionRatePercent: completionRate,
            ExecutiveSummary: executiveSummary,
            ActionRecommendations: recommendations,
            NeedActionTasks: needActionTasks,
            CompletedTasks: completedTasks,
            ProjectBreakdown: projectBreakdown,
            GeneratedAtUtc: DateTime.UtcNow));
    }
}
