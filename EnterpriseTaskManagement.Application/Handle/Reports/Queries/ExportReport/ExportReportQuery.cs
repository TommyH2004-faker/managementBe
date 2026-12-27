using System.Text;
using ClosedXML.Excel;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.ExportReport;

[AuthorizePermission(PermissionConstants.Report.Export)]
public sealed record ExportReportQuery(
    string Format = "excel",
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<ReportExportFileDto>>;

public sealed class ExportReportQueryHandler
    : IRequestHandler<ExportReportQuery, Result<ReportExportFileDto>>
{
    private readonly IReportRepository _reportRepository;
    private readonly ICurrentUser? _currentUser;

    public ExportReportQueryHandler(
        IReportRepository reportRepository,
        ICurrentUser? currentUser = null)
    {
        _reportRepository = reportRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<ReportExportFileDto>> Handle(
        ExportReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var overview = await _reportRepository.GetReportOverviewAsync(filter, cancellationToken);
        var generatedVn = overview.GeneratedAt.Add(VietnamTime.Offset);
        var timestamp = generatedVn.ToString("yyyyMMdd_HHmm");
        var exporterLabel = BuildExporterLabel(overview);
        var filterSummary = BuildFilterSummary(filter, overview);

        var format = (request.Format ?? "excel").Trim().ToLowerInvariant();
        if (format == "csv")
        {
            var csv = BuildCsv(overview, generatedVn, exporterLabel, filterSummary);
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
            return Result.Success(new ReportExportFileDto(
                bytes,
                "text/csv; charset=utf-8",
                $"BaoCao_TongHop_{timestamp}.csv"));
        }

        // Mặc định: Excel chuẩn OpenXML (.xlsx) với 4-5 sheet định dạng sạch, mở không báo cảnh báo
        var xlsxBytes = BuildWorkbookXlsx(overview, generatedVn, exporterLabel, filterSummary);
        return Result.Success(new ReportExportFileDto(
            xlsxBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"BaoCao_TongHop_{timestamp}.xlsx"));
    }

    private string BuildExporterLabel(ReportOverviewDto overview)
    {
        var userId = _currentUser?.UserId;
        var empId = _currentUser?.EmployeeId;

        if ((userId.HasValue && userId.Value != Guid.Empty) ||
            (empId.HasValue && empId.Value != Guid.Empty))
        {
            var matched = overview.FilterOptions.Employees.FirstOrDefault(e =>
                (userId.HasValue && e.UserId == userId.Value) ||
                (empId.HasValue && e.Id == empId.Value));

            if (matched is not null && !string.IsNullOrWhiteSpace(matched.FullName))
            {
                return string.IsNullOrWhiteSpace(matched.EmployeeCode)
                    ? matched.FullName
                    : $"{matched.FullName} ({matched.EmployeeCode})";
            }
        }

        if (_currentUser?.IsAdmin == true)
            return "Quản trị viên hệ thống";

        return "Hệ thống MH Work";
    }

    private static string BuildFilterSummary(ReportFilterInput filter, ReportOverviewDto overview)
    {
        var parts = new List<string>();
        if (filter.FromDate.HasValue || filter.ToDate.HasValue)
        {
            var fromStr = filter.FromDate?.ToString("dd/MM/yyyy") ?? "...";
            var toStr = filter.ToDate?.ToString("dd/MM/yyyy") ?? "...";
            parts.Add($"Thời gian: {fromStr} - {toStr}");
        }
        else
        {
            parts.Add("Thời gian: Tất cả");
        }

        if (filter.DepartmentId.HasValue && filter.DepartmentId.Value != Guid.Empty)
        {
            var deptName = overview.FilterOptions.Departments
                .FirstOrDefault(d => d.Id == filter.DepartmentId.Value)?.Name
                ?? filter.DepartmentId.Value.ToString();
            parts.Add($"Phòng ban: {deptName}");
        }

        if (filter.ProjectId.HasValue && filter.ProjectId.Value != Guid.Empty)
        {
            var projName = overview.FilterOptions.Projects
                .FirstOrDefault(p => p.Id == filter.ProjectId.Value)?.Name
                ?? filter.ProjectId.Value.ToString();
            parts.Add($"Dự án: {projName}");
        }

        if (filter.EmployeeId.HasValue && filter.EmployeeId.Value != Guid.Empty)
        {
            var empName = overview.FilterOptions.Employees
                .FirstOrDefault(e => e.Id == filter.EmployeeId.Value || e.UserId == filter.EmployeeId.Value)?.FullName
                ?? filter.EmployeeId.Value.ToString();
            parts.Add($"Nhân viên: {empName}");
        }

        return string.Join(" | ", parts);
    }

    private static string FormatHealthStatus(string? status)
    {
        return (status ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "on track" or "ontrack" => "Đúng tiến độ",
            "at risk" or "atrisk" => "Nguy cơ trễ",
            "behind" => "Trễ tiến độ",
            "completed" => "Đã hoàn thành",
            "cancelled" => "Đã hủy",
            "onhold" or "on hold" => "Tạm dừng",
            "planning" => "Đang lên kế hoạch",
            _ => string.IsNullOrWhiteSpace(status) ? "Chưa xác định" : status
        };
    }

    private static string CsvEscape(string? value)
    {
        var text = value ?? string.Empty;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }

    private static string BuildCsv(
        ReportOverviewDto overview,
        DateTime generatedVn,
        string exporterLabel,
        string filterSummary)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvEscape("BÁO CÁO TỔNG HỢP QUẢN LÝ CÔNG VIỆC — MH WORK"));
        sb.AppendLine($"{CsvEscape("Thời điểm xuất (UTC+7)")},{CsvEscape(generatedVn.ToString("dd/MM/yyyy HH:mm"))}");
        sb.AppendLine($"{CsvEscape("Người xuất")},{CsvEscape(exporterLabel)}");
        sb.AppendLine($"{CsvEscape("Phạm vi dữ liệu")},{CsvEscape(overview.ScopeLabel)}");
        sb.AppendLine($"{CsvEscape("Bộ lọc áp dụng")},{CsvEscape(filterSummary)}");
        sb.AppendLine($"Tổng dự án,{overview.KpiSummary.TotalProjects},Đúng tiến độ,{overview.KpiSummary.OnTrackProjects},Nguy cơ trễ,{overview.KpiSummary.AtRiskProjects},Trễ tiến độ,{overview.KpiSummary.BehindProjects}");
        sb.AppendLine($"Tổng công việc,{overview.KpiSummary.TotalTasks},Hoàn thành,{overview.KpiSummary.CompletedTasks},Đang thực hiện,{overview.KpiSummary.InProgressTasks},Quá hạn,{overview.KpiSummary.OverdueTasks},Tỷ lệ hoàn thành,{overview.KpiSummary.OverallCompletionRate}%");
        sb.AppendLine();

        sb.AppendLine(CsvEscape("1. TIẾN ĐỘ DỰ ÁN"));
        sb.AppendLine("Mã dự án,Tên dự án,Phòng ban,Quản lý,Hoàn thành,Tổng công việc,Đang thực hiện,Quá hạn,Tiến độ (%),Tình trạng");
        foreach (var p in overview.ProjectProgress)
        {
            sb.AppendLine(
                $"{CsvEscape(p.ProjectCode)},{CsvEscape(p.ProjectName)},{CsvEscape(p.DepartmentName)},{CsvEscape(p.ManagerName)}," +
                $"{p.CompletedTasks},{p.TotalTasks},{p.InProgressTasks},{p.OverdueTasks},{p.Progress}%,{CsvEscape(FormatHealthStatus(p.HealthStatus))}");
        }
        sb.AppendLine();

        sb.AppendLine(CsvEscape("2. HIỆU SUẤT NHÂN VIÊN"));
        sb.AppendLine("Mã NV,Họ và tên,Phòng ban,Được giao,Hoàn thành,Đang thực hiện,Quá hạn,Tỷ lệ hoàn thành (%),Đánh giá");
        foreach (var e in overview.EmployeePerformance)
        {
            sb.AppendLine(
                $"{CsvEscape(e.EmployeeCode)},{CsvEscape(e.FullName)},{CsvEscape(e.DepartmentName)}," +
                $"{e.TotalAssignedTasks},{e.CompletedTasks},{e.InProgressTasks},{e.OverdueTasks},{e.CompletionRate}%,{CsvEscape(e.Evaluation)}");
        }

        if (overview.CanViewDepartmentSummary)
        {
            sb.AppendLine();
            sb.AppendLine(CsvEscape("3. TỔNG HỢP PHÒNG BAN"));
            sb.AppendLine("Mã PB,Tên phòng ban,Nhân sự hoạt động,Số dự án,Tổng công việc,Hoàn thành,Quá hạn,Tỷ lệ hoàn thành (%)");
            foreach (var d in overview.DepartmentPerformance)
            {
                sb.AppendLine(
                    $"{CsvEscape(d.DepartmentCode)},{CsvEscape(d.DepartmentName)},{d.ActiveEmployeesCount},{d.TotalProjects}," +
                    $"{d.TotalTasks},{d.CompletedTasks},{d.OverdueTasks},{d.CompletionRate}%");
            }
        }

        sb.AppendLine();
        sb.AppendLine(CsvEscape("4. XU HƯỚNG CÔNG VIỆC THEO THỜI GIAN"));
        sb.AppendLine("Kỳ báo cáo,Tạo mới,Hoàn thành,Quá hạn");
        foreach (var pt in overview.TasksOverTime.Points)
        {
            sb.AppendLine($"{CsvEscape(pt.Label)},{pt.CreatedCount},{pt.CompletedCount},{pt.OverdueCount}");
        }

        return sb.ToString();
    }

    private static byte[] BuildWorkbookXlsx(
        ReportOverviewDto overview,
        DateTime generatedVn,
        string exporterLabel,
        string filterSummary)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Title = "Báo cáo tổng hợp MH Work";
        workbook.Properties.Author = exporterLabel;

        var headerBg = XLColor.FromHtml("#1D4ED8");
        var subHeaderBg = XLColor.FromHtml("#EFF6FF");
        var totalRowBg = XLColor.FromHtml("#F1F5F9");
        var borderColor = XLColor.FromHtml("#CBD5E1");

        // ============================================================
        // SHEET 1: TỔNG QUAN
        // ============================================================
        var wsOverview = workbook.Worksheets.Add("Tong Quan");
        wsOverview.Cell(1, 1).Value = "BÁO CÁO TỔNG HỢP CÔNG VIỆC — MH WORK";
        wsOverview.Range(1, 1, 1, 4).Merge();
        wsOverview.Cell(1, 1).Style.Font.Bold = true;
        wsOverview.Cell(1, 1).Style.Font.FontSize = 15;
        wsOverview.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");

        var metaRows = new (string Label, string Value)[]
        {
            ("Thời điểm xuất (giờ Việt Nam)", generatedVn.ToString("dd/MM/yyyy HH:mm")),
            ("Người xuất báo cáo", exporterLabel),
            ("Phạm vi dữ liệu", overview.ScopeLabel),
            ("Bộ lọc áp dụng", filterSummary),
            ("Khoảng xu hướng", overview.TasksOverTime.RangeLabel),
        };

        for (var i = 0; i < metaRows.Length; i++)
        {
            var r = 3 + i;
            wsOverview.Cell(r, 1).Value = metaRows[i].Label;
            wsOverview.Cell(r, 1).Style.Font.Bold = true;
            wsOverview.Cell(r, 1).Style.Fill.BackgroundColor = subHeaderBg;
            wsOverview.Cell(r, 2).Value = metaRows[i].Value;
            wsOverview.Range(r, 2, r, 4).Merge();
        }
        StyleGrid(wsOverview.Range(3, 1, 3 + metaRows.Length - 1, 4), borderColor);

        var kpiStartRow = 10;
        wsOverview.Cell(kpiStartRow, 1).Value = "CHỈ SỐ KPI TỔNG QUAN";
        wsOverview.Range(kpiStartRow, 1, kpiStartRow, 3).Merge();
        StyleHeaderRow(wsOverview.Range(kpiStartRow, 1, kpiStartRow, 3), headerBg);

        wsOverview.Cell(kpiStartRow + 1, 1).Value = "Chỉ số";
        wsOverview.Cell(kpiStartRow + 1, 2).Value = "Giá trị";
        wsOverview.Cell(kpiStartRow + 1, 3).Value = "Ghi chú";
        StyleSubHeaderRow(wsOverview.Range(kpiStartRow + 1, 1, kpiStartRow + 1, 3), totalRowBg);

        var kpi = overview.KpiSummary;
        var kpiRows = new (string Label, object Val, string Note)[]
        {
            ("Tổng số dự án", kpi.TotalProjects, $"Đúng tiến độ: {kpi.OnTrackProjects} | Nguy cơ trễ: {kpi.AtRiskProjects} | Trễ tiến độ: {kpi.BehindProjects}"),
            ("Dự án đúng tiến độ", kpi.OnTrackProjects, "Đang chạy ổn định"),
            ("Dự án có nguy cơ trễ", kpi.AtRiskProjects, "Có công việc quá hạn cần theo dõi"),
            ("Dự án đang trễ tiến độ", kpi.BehindProjects, "Tỷ lệ quá hạn cao hoặc vượt hạn kết thúc"),
            ("Tổng số công việc", kpi.TotalTasks, "Không tính công việc đã xóa/lưu trữ"),
            ("Công việc đã hoàn thành", kpi.CompletedTasks, $"Tỷ lệ hoàn thành chung: {kpi.OverallCompletionRate}%"),
            ("Công việc đang thực hiện / chờ duyệt", kpi.InProgressTasks, "Đang xử lý trên bảng Kanban"),
            ("Công việc quá hạn", kpi.OverdueTasks, "Tính theo ngày Việt Nam (UTC+7)"),
            ("Tỷ lệ hoàn thành chung (%)", kpi.OverallCompletionRate, "Hoàn thành / Tổng công việc"),
        };

        for (var i = 0; i < kpiRows.Length; i++)
        {
            var r = kpiStartRow + 2 + i;
            wsOverview.Cell(r, 1).Value = kpiRows[i].Label;
            wsOverview.Cell(r, 2).Value = XLCellValue.FromObject(kpiRows[i].Val);
            wsOverview.Cell(r, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            wsOverview.Cell(r, 2).Style.Font.Bold = true;
            wsOverview.Cell(r, 3).Value = kpiRows[i].Note;
        }
        StyleGrid(wsOverview.Range(kpiStartRow + 1, 1, kpiStartRow + 1 + kpiRows.Length, 3), borderColor);
        SetColumnWidths(wsOverview, new[] { 34d, 18d, 56d, 18d });

        // ============================================================
        // SHEET 2: TIẾN ĐỘ DỰ ÁN
        // ============================================================
        var wsProjects = workbook.Worksheets.Add("Tien Do Du An");
        WriteSheetTitle(wsProjects, "BÁO CÁO TIẾN ĐỘ DỰ ÁN", $"Phạm vi: {overview.ScopeLabel} · Xuất lúc {generatedVn:dd/MM/yyyy HH:mm} (UTC+7)", 10);

        var projHeaders = new[]
        {
            "Mã dự án", "Tên dự án", "Phòng ban", "Quản lý dự án",
            "Hoàn thành", "Tổng công việc", "Đang thực hiện", "Quá hạn",
            "Tiến độ (%)", "Tình trạng"
        };
        WriteHeaders(wsProjects, 3, projHeaders, headerBg);

        var row = 4;
        foreach (var p in overview.ProjectProgress)
        {
            wsProjects.Cell(row, 1).Value = p.ProjectCode;
            wsProjects.Cell(row, 2).Value = p.ProjectName;
            wsProjects.Cell(row, 3).Value = p.DepartmentName;
            wsProjects.Cell(row, 4).Value = p.ManagerName;
            wsProjects.Cell(row, 5).Value = p.CompletedTasks;
            wsProjects.Cell(row, 6).Value = p.TotalTasks;
            wsProjects.Cell(row, 7).Value = p.InProgressTasks;
            wsProjects.Cell(row, 8).Value = p.OverdueTasks;
            wsProjects.Cell(row, 9).Value = p.Progress;
            wsProjects.Cell(row, 9).Style.NumberFormat.Format = "0\"%\"";

            var statusText = FormatHealthStatus(p.HealthStatus);
            var statusCell = wsProjects.Cell(row, 10);
            statusCell.Value = statusText;
            statusCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            statusCell.Style.Font.Bold = true;
            ApplyStatusStyle(statusCell, p.StatusColor);

            wsProjects.Range(row, 5, row, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;
        }

        var avgProgress = overview.ProjectProgress.Count > 0
            ? (int)Math.Round(overview.ProjectProgress.Average(p => p.Progress))
            : 0;
        wsProjects.Cell(row, 1).Value = "TỔNG CỘNG";
        wsProjects.Range(row, 1, row, 4).Merge();
        wsProjects.Cell(row, 5).Value = overview.ProjectProgress.Sum(p => p.CompletedTasks);
        wsProjects.Cell(row, 6).Value = overview.ProjectProgress.Sum(p => p.TotalTasks);
        wsProjects.Cell(row, 7).Value = overview.ProjectProgress.Sum(p => p.InProgressTasks);
        wsProjects.Cell(row, 8).Value = overview.ProjectProgress.Sum(p => p.OverdueTasks);
        wsProjects.Cell(row, 9).Value = avgProgress;
        wsProjects.Cell(row, 9).Style.NumberFormat.Format = "0\"%\"";
        wsProjects.Cell(row, 10).Value = $"{overview.ProjectProgress.Count} dự án";
        StyleTotalRow(wsProjects.Range(row, 1, row, 10), totalRowBg);
        wsProjects.Range(row, 5, row, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        StyleGrid(wsProjects.Range(3, 1, row, 10), borderColor);
        if (overview.ProjectProgress.Count > 0)
            wsProjects.Range(3, 1, row - 1, 10).SetAutoFilter();
        wsProjects.SheetView.FreezeRows(3);
        SetColumnWidths(wsProjects, new[] { 14d, 32d, 22d, 22d, 13d, 15d, 15d, 11d, 13d, 18d });

        // ============================================================
        // SHEET 3: HIỆU SUẤT NHÂN VIÊN
        // ============================================================
        var wsEmployees = workbook.Worksheets.Add("Hieu Suat Nhan Vien");
        WriteSheetTitle(wsEmployees, "BÁO CÁO HIỆU SUẤT NHÂN VIÊN", $"Phạm vi: {overview.ScopeLabel} · Xuất lúc {generatedVn:dd/MM/yyyy HH:mm} (UTC+7)", 9);

        var empHeaders = new[]
        {
            "Mã NV", "Họ và tên", "Phòng ban", "Tổng việc được giao",
            "Đã hoàn thành", "Đang thực hiện", "Quá hạn", "Tỷ lệ hoàn thành (%)", "Đánh giá"
        };
        WriteHeaders(wsEmployees, 3, empHeaders, headerBg);

        row = 4;
        foreach (var e in overview.EmployeePerformance)
        {
            wsEmployees.Cell(row, 1).Value = e.EmployeeCode;
            wsEmployees.Cell(row, 2).Value = e.FullName;
            wsEmployees.Cell(row, 3).Value = e.DepartmentName;
            wsEmployees.Cell(row, 4).Value = e.TotalAssignedTasks;
            wsEmployees.Cell(row, 5).Value = e.CompletedTasks;
            wsEmployees.Cell(row, 6).Value = e.InProgressTasks;
            wsEmployees.Cell(row, 7).Value = e.OverdueTasks;
            wsEmployees.Cell(row, 8).Value = e.CompletionRate;
            wsEmployees.Cell(row, 8).Style.NumberFormat.Format = "0\"%\"";

            var evalCell = wsEmployees.Cell(row, 9);
            evalCell.Value = e.Evaluation;
            evalCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ApplyStatusStyle(evalCell, e.BadgeColor);

            wsEmployees.Range(row, 4, row, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;
        }

        var sumAssigned = overview.EmployeePerformance.Sum(e => e.TotalAssignedTasks);
        var sumEmpDone = overview.EmployeePerformance.Sum(e => e.CompletedTasks);
        var empAvgRate = sumAssigned > 0 ? (int)Math.Round(sumEmpDone * 100.0 / sumAssigned) : 0;

        wsEmployees.Cell(row, 1).Value = "TỔNG CỘNG";
        wsEmployees.Range(row, 1, row, 3).Merge();
        wsEmployees.Cell(row, 4).Value = sumAssigned;
        wsEmployees.Cell(row, 5).Value = sumEmpDone;
        wsEmployees.Cell(row, 6).Value = overview.EmployeePerformance.Sum(e => e.InProgressTasks);
        wsEmployees.Cell(row, 7).Value = overview.EmployeePerformance.Sum(e => e.OverdueTasks);
        wsEmployees.Cell(row, 8).Value = empAvgRate;
        wsEmployees.Cell(row, 8).Style.NumberFormat.Format = "0\"%\"";
        wsEmployees.Cell(row, 9).Value = $"{overview.EmployeePerformance.Count} nhân sự";
        StyleTotalRow(wsEmployees.Range(row, 1, row, 9), totalRowBg);
        wsEmployees.Range(row, 4, row, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        StyleGrid(wsEmployees.Range(3, 1, row, 9), borderColor);
        if (overview.EmployeePerformance.Count > 0)
            wsEmployees.Range(3, 1, row - 1, 9).SetAutoFilter();
        wsEmployees.SheetView.FreezeRows(3);
        SetColumnWidths(wsEmployees, new[] { 12d, 26d, 22d, 18d, 15d, 15d, 11d, 19d, 24d });

        // ============================================================
        // SHEET 4: TỔNG HỢP PHÒNG BAN (chỉ xuất khi có quyền xem cấp phòng ban)
        // ============================================================
        if (overview.CanViewDepartmentSummary)
        {
            var wsDepts = workbook.Worksheets.Add("Tong Hop Phong Ban");
            WriteSheetTitle(wsDepts, "BÁO CÁO TỔNG HỢP THEO PHÒNG BAN", $"Phạm vi: {overview.ScopeLabel} · Xuất lúc {generatedVn:dd/MM/yyyy HH:mm} (UTC+7)", 8);

            var deptHeaders = new[]
            {
                "Mã PB", "Tên phòng ban", "Nhân sự hoạt động", "Số dự án",
                "Tổng công việc", "Hoàn thành", "Quá hạn", "Tỷ lệ hoàn thành (%)"
            };
            WriteHeaders(wsDepts, 3, deptHeaders, headerBg);

            row = 4;
            foreach (var d in overview.DepartmentPerformance)
            {
                wsDepts.Cell(row, 1).Value = d.DepartmentCode;
                wsDepts.Cell(row, 2).Value = d.DepartmentName;
                wsDepts.Cell(row, 3).Value = d.ActiveEmployeesCount;
                wsDepts.Cell(row, 4).Value = d.TotalProjects;
                wsDepts.Cell(row, 5).Value = d.TotalTasks;
                wsDepts.Cell(row, 6).Value = d.CompletedTasks;
                wsDepts.Cell(row, 7).Value = d.OverdueTasks;
                wsDepts.Cell(row, 8).Value = d.CompletionRate;
                wsDepts.Cell(row, 8).Style.NumberFormat.Format = "0\"%\"";

                wsDepts.Range(row, 3, row, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                row++;
            }

            var sumDeptTasks = overview.DepartmentPerformance.Sum(d => d.TotalTasks);
            var sumDeptDone = overview.DepartmentPerformance.Sum(d => d.CompletedTasks);
            var deptRate = sumDeptTasks > 0 ? (int)Math.Round(sumDeptDone * 100.0 / sumDeptTasks) : 0;

            wsDepts.Cell(row, 1).Value = "TỔNG CỘNG";
            wsDepts.Range(row, 1, row, 2).Merge();
            wsDepts.Cell(row, 3).Value = overview.DepartmentPerformance.Sum(d => d.ActiveEmployeesCount);
            wsDepts.Cell(row, 4).Value = overview.DepartmentPerformance.Sum(d => d.TotalProjects);
            wsDepts.Cell(row, 5).Value = sumDeptTasks;
            wsDepts.Cell(row, 6).Value = sumDeptDone;
            wsDepts.Cell(row, 7).Value = overview.DepartmentPerformance.Sum(d => d.OverdueTasks);
            wsDepts.Cell(row, 8).Value = deptRate;
            wsDepts.Cell(row, 8).Style.NumberFormat.Format = "0\"%\"";
            StyleTotalRow(wsDepts.Range(row, 1, row, 8), totalRowBg);
            wsDepts.Range(row, 3, row, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            StyleGrid(wsDepts.Range(3, 1, row, 8), borderColor);
            if (overview.DepartmentPerformance.Count > 0)
                wsDepts.Range(3, 1, row - 1, 8).SetAutoFilter();
            wsDepts.SheetView.FreezeRows(3);
            SetColumnWidths(wsDepts, new[] { 14d, 28d, 18d, 12d, 16d, 14d, 12d, 20d });
        }

        // ============================================================
        // SHEET 5: XU HƯỚNG THEO THỜI GIAN
        // ============================================================
        var wsTrend = workbook.Worksheets.Add("Xu Huong Thoi Gian");
        WriteSheetTitle(wsTrend, "XU HƯỚNG CÔNG VIỆC THEO THỜI GIAN", $"{overview.TasksOverTime.RangeLabel} · Xuất lúc {generatedVn:dd/MM/yyyy HH:mm} (UTC+7)", 4);

        var trendHeaders = new[] { "Kỳ báo cáo", "Công việc tạo mới", "Công việc hoàn thành", "Công việc quá hạn" };
        WriteHeaders(wsTrend, 3, trendHeaders, headerBg);

        row = 4;
        foreach (var pt in overview.TasksOverTime.Points)
        {
            wsTrend.Cell(row, 1).Value = pt.Label;
            wsTrend.Cell(row, 2).Value = pt.CreatedCount;
            wsTrend.Cell(row, 3).Value = pt.CompletedCount;
            wsTrend.Cell(row, 4).Value = pt.OverdueCount;
            wsTrend.Range(row, 2, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;
        }

        wsTrend.Cell(row, 1).Value = "TỔNG CỘNG";
        wsTrend.Cell(row, 2).Value = overview.TasksOverTime.Points.Sum(p => p.CreatedCount);
        wsTrend.Cell(row, 3).Value = overview.TasksOverTime.Points.Sum(p => p.CompletedCount);
        wsTrend.Cell(row, 4).Value = overview.TasksOverTime.Points.Sum(p => p.OverdueCount);
        StyleTotalRow(wsTrend.Range(row, 1, row, 4), totalRowBg);
        wsTrend.Range(row, 2, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        StyleGrid(wsTrend.Range(3, 1, row, 4), borderColor);
        wsTrend.SheetView.FreezeRows(3);
        SetColumnWidths(wsTrend, new[] { 24d, 20d, 22d, 20d });

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static void WriteSheetTitle(IXLWorksheet ws, string title, string subtitle, int colCount)
    {
        ws.Cell(1, 1).Value = title;
        ws.Range(1, 1, 1, colCount).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");

        ws.Cell(2, 1).Value = subtitle;
        ws.Range(2, 1, 2, colCount).Merge();
        ws.Cell(2, 1).Style.Font.Italic = true;
        ws.Cell(2, 1).Style.Font.FontSize = 10;
        ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#64748B");
    }

    private static void WriteHeaders(IXLWorksheet ws, int rowIndex, string[] headers, XLColor bg)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(rowIndex, i + 1).Value = headers[i];
        }
        StyleHeaderRow(ws.Range(rowIndex, 1, rowIndex, headers.Length), bg);
    }

    private static void StyleHeaderRow(IXLRange range, XLColor bg)
    {
        range.Style.Font.Bold = true;
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Fill.BackgroundColor = bg;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        range.Style.Alignment.WrapText = true;
    }

    private static void StyleSubHeaderRow(IXLRange range, XLColor bg)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = bg;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void StyleTotalRow(IXLRange range, XLColor bg)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = bg;
    }

    private static void StyleGrid(IXLRange range, XLColor borderColor)
    {
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.OutsideBorderColor = borderColor;
        range.Style.Border.InsideBorderColor = borderColor;
    }

    private static void ApplyStatusStyle(IXLCell cell, string? color)
    {
        switch ((color ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "success":
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCFCE7");
                cell.Style.Font.FontColor = XLColor.FromHtml("#166534");
                break;
            case "warning":
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");
                cell.Style.Font.FontColor = XLColor.FromHtml("#92400E");
                break;
            case "danger":
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEE2E2");
                cell.Style.Font.FontColor = XLColor.FromHtml("#991B1B");
                break;
            case "info":
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");
                cell.Style.Font.FontColor = XLColor.FromHtml("#075985");
                break;
            default:
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
                cell.Style.Font.FontColor = XLColor.FromHtml("#475569");
                break;
        }
    }

    private static void SetColumnWidths(IXLWorksheet ws, double[] widths)
    {
        for (var i = 0; i < widths.Length; i++)
        {
            ws.Column(i + 1).Width = widths[i];
        }
    }
}
