using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.AIAssistant.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIAssistant.Queries.ForecastProjectRisk;

public sealed record ForecastProjectRiskQuery(Guid ProjectId) : IRequest<Result<ProjectRiskForecastDto>>;

public sealed class ForecastProjectRiskQueryHandler : IRequestHandler<ForecastProjectRiskQuery, Result<ProjectRiskForecastDto>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IGeminiChatService _geminiChatService;
    private readonly ILogger<ForecastProjectRiskQueryHandler> _logger;

    public ForecastProjectRiskQueryHandler(
        IProjectRepository projectRepository,
        ITaskItemRepository taskRepository,
        IProjectAccessService projectAccessService,
        IGeminiChatService geminiChatService,
        ILogger<ForecastProjectRiskQueryHandler> logger)
    {
        _projectRepository = projectRepository;
        _taskRepository = taskRepository;
        _projectAccessService = projectAccessService;
        _geminiChatService = geminiChatService;
        _logger = logger;
    }

    public async Task<Result<ProjectRiskForecastDto>> Handle(
        ForecastProjectRiskQuery request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra quyền truy cập dự án (Zero-Trust)
        var canAccess = await _projectAccessService.CanAccessAsync(
            request.ProjectId,
            ProjectAction.View,
            cancellationToken);

        if (!canAccess)
        {
            return Result.Failure<ProjectRiskForecastDto>(CommonErrors.Forbidden);
        }

        var stats = await _projectRepository.GetStatisticsAsync(request.ProjectId, cancellationToken);
        if (stats is null)
        {
            return Result.Failure<ProjectRiskForecastDto>(CommonErrors.NotFound);
        }

        var (overdueTasksList, reviewTasksList) = await _taskRepository.GetRiskBottlenecksAsync(
            request.ProjectId,
            cancellationToken);

        var totalTasks = stats.TotalTasks;
        var completedTasks = stats.CompletedTasks;
        var incompleteTasks = Math.Max(0, totalTasks - completedTasks);
        var progress = totalTasks > 0 ? (double)completedTasks / totalTasks * 100 : 0;

        var now = DateTime.UtcNow;
        var remainingDays = stats.EndDate.HasValue ? (int)Math.Ceiling((stats.EndDate.Value - now).TotalDays) : 30;

        // Tính toán rủi ro dự án
        int riskScore = 20;
        int overdueTasks = overdueTasksList.Count;
        int reviewTasks = reviewTasksList.Count;

        if (stats.EndDate.HasValue)
        {
            if (remainingDays <= 0 && incompleteTasks > 0)
            {
                riskScore = 90;
                overdueTasks = Math.Max(overdueTasks, incompleteTasks);
            }
            else
            {
                var totalDuration = Math.Max(1, (stats.EndDate.Value - stats.StartDate).TotalDays);
                var elapsedDuration = Math.Max(0, (now - stats.StartDate).TotalDays);
                var expectedProgress = Math.Clamp(elapsedDuration / totalDuration, 0, 1) * 100;
                var lag = expectedProgress - progress;

                if (lag > 30) riskScore = 85;
                else if (lag > 15) riskScore = 65;
                else if (lag > 0) riskScore = 40;
                else riskScore = 15;

                if (remainingDays < 7 && progress < 80)
                {
                    riskScore = Math.Min(95, riskScore + 20);
                }

                if (overdueTasks > 0)
                {
                    riskScore = Math.Min(95, riskScore + Math.Min(25, overdueTasks * 5));
                }
            }
        }
        else if (overdueTasks > 0)
        {
            riskScore = Math.Min(95, riskScore + Math.Min(30, overdueTasks * 10));
        }

        string riskLevel = riskScore >= 70 ? "Cao" : (riskScore >= 40 ? "Trung bình" : "Thấp");

        string diagnosis = string.Empty;
        var recommendations = new List<string>();

        try
        {
            var systemPrompt = @"Bạn là chuyên gia quản lý tiến độ và rủi ro dự án doanh nghiệp.
Nhiệm vụ: Phân tích số liệu sức khỏe dự án và đưa ra:
1. Chẩn đoán ngắn gọn (2-3 câu) về tiến độ và nguy cơ trễ hạn (nêu đích danh điểm nghẽn nếu có công việc quá hạn hoặc đang chờ phê duyệt).
2. Danh sách 3 đến 4 giải pháp khuyến nghị hành động cụ thể cho Quản lý dự án (bắt đầu bằng gạch đầu dòng -). Không nhắc tới WorkLog hay liên kết phụ thuộc.
Viết bằng tiếng Việt súc tích, tự nhiên, dễ hiểu với nhân sự mọi phòng ban.";

            var overdueDetails = overdueTasksList.Count > 0
                ? string.Join(", ", overdueTasksList.Select(t => $"'{t.Title}' (Hạn: {t.DueDate:dd/MM/yyyy})"))
                : "Không có";

            var reviewDetails = reviewTasksList.Count > 0
                ? string.Join(", ", reviewTasksList.Select(t => $"'{t.Title}'"))
                : "Không có";

            var userContent = $@"Dự án: {stats.ProjectName}
- Tổng số công việc: {totalTasks} (Đã hoàn thành: {completedTasks}, Còn lại: {incompleteTasks})
- Tiến độ thực tế: {progress:F1}%
- Ngày bắt đầu: {stats.StartDate:dd/MM/yyyy}, Ngày kết thúc: {stats.EndDate?.ToString("dd/MM/yyyy") ?? "Chưa đặt"}
- Thời gian còn lại: {remainingDays} ngày
- Số công việc quá hạn: {overdueTasks} (Chi tiết: {overdueDetails})
- Số công việc đang chờ duyệt (Review): {reviewTasks} (Chi tiết: {reviewDetails})
- Mức độ rủi ro tính toán: {riskLevel} (Chỉ số: {riskScore}/100)";

            var aiResponse = await _geminiChatService.GenerateAnswerAsync(
                systemPrompt,
                contextBlock: string.Empty,
                history: new List<GeminiMessage>(),
                userMessage: userContent,
                cancellationToken: cancellationToken);

            if (!string.IsNullOrWhiteSpace(aiResponse))
            {
                var lines = aiResponse.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var diagLines = new List<string>();
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (trimmed.StartsWith("-") || trimmed.StartsWith("*") || trimmed.StartsWith("•"))
                    {
                        var cleanRec = Regex.Replace(trimmed, @"^[-*•\s]+", "").Trim();
                        if (!string.IsNullOrWhiteSpace(cleanRec)) recommendations.Add(cleanRec);
                    }
                    else if (recommendations.Count == 0 && !trimmed.StartsWith("#"))
                    {
                        diagLines.Add(trimmed);
                    }
                }

                if (diagLines.Count > 0)
                {
                    diagnosis = string.Join(" ", diagLines);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini call failed for ProjectRiskForecast, falling back to heuristics.");
        }

        if (string.IsNullOrWhiteSpace(diagnosis))
        {
            if (riskScore >= 70)
            {
                diagnosis = $"Dự án đang ở mức rủi ro cao ({riskScore}/100). Tiến độ thực tế ({progress:F1}%) bị tụt hậu với {overdueTasks} việc quá hạn và {reviewTasks} việc đang chờ duyệt.";
            }
            else if (riskScore >= 40)
            {
                diagnosis = $"Dự án có mức rủi ro trung bình ({riskScore}/100). Tiến độ hoàn thành đạt {progress:F1}% với {incompleteTasks} công việc còn lại ({overdueTasks} việc quá hạn); cần giám sát chặt chẽ.";
            }
            else
            {
                diagnosis = $"Dự án đang kiểm soát tiến độ tốt với mức rủi ro thấp ({riskScore}/100). Tỷ lệ hoàn thành đạt {progress:F1}%, khối lượng công việc còn lại hoàn toàn khả thi trong thời hạn.";
            }
        }

        if (recommendations.Count == 0)
        {
            if (riskScore >= 70)
            {
                recommendations.Add("Tổ chức họp rà soát ngay khối lượng công việc và ưu tiên các hạng mục trọng tâm.");
                recommendations.Add("Xử lý dứt điểm các công việc đang quá hạn và phê duyệt sớm các công việc đang ở cột Chờ duyệt.");
                recommendations.Add("Xem xét điều chỉnh hoặc gia hạn ngày kết thúc dự án nếu khối lượng không thể rút ngắn.");
            }
            else if (riskScore >= 40)
            {
                recommendations.Add("Theo dõi sát tiến độ hằng ngày đối với các công việc đang thực hiện và đang chờ duyệt.");
                recommendations.Add("Rà soát danh sách các bước kiểm tra (Checklist) còn dở dang để hỗ trợ người thực hiện kịp thời.");
                recommendations.Add("Cân đối lại người phụ trách cho các đầu việc có nguy cơ trễ hạn.");
            }
            else
            {
                recommendations.Add("Tiếp tục duy trì nhịp độ làm việc và nghiệm thu đúng hạn.");
                recommendations.Add("Bắt đầu chuẩn bị kế hoạch kiểm thử và tài liệu bàn giao dự án.");
            }
        }

        var resultDto = new ProjectRiskForecastDto(
            request.ProjectId,
            stats.ProjectName,
            riskLevel,
            riskScore,
            totalTasks,
            completedTasks,
            overdueTasks,
            reviewTasks,
            progress,
            remainingDays,
            diagnosis,
            recommendations);

        return Result.Success(resultDto);
    }
}