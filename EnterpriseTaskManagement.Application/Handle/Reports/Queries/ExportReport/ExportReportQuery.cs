using System.Net;
using System.Text;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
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

    public ExportReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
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
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmm");

        var format = (request.Format ?? "excel").Trim().ToLowerInvariant();
        if (format == "csv")
        {
            var csv = BuildCsv(overview);
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
            return Result.Success(new ReportExportFileDto(
                bytes,
                "text/csv; charset=utf-8",
                $"BaoCao_TongHop_{timestamp}.csv"));
        }

        // Default: SpreadsheetML (.xls) with multiple sheets (Tổng quan, Tiến độ dự án, Hiệu suất nhân viên, Phòng ban, Theo thời gian)
        var xml = BuildSpreadsheetXml(overview);
        var xmlBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(xml)).ToArray();
        return Result.Success(new ReportExportFileDto(
            xmlBytes,
            "application/vnd.ms-excel; charset=utf-8",
            $"BaoCao_TongHop_{timestamp}.xls"));
    }

    private static string EscapeXml(string? value)
        => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string BuildCsv(ReportOverviewDto overview)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BAO CAO TONG HOP QUAN LY CONG VIEC DOANH NGHIEP");
        sb.AppendLine($"Thoi diem xuat,{overview.GeneratedAt:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Tong du an,{overview.KpiSummary.TotalProjects},On track,{overview.KpiSummary.OnTrackProjects},At risk,{overview.KpiSummary.AtRiskProjects},Behind,{overview.KpiSummary.BehindProjects}");
        sb.AppendLine($"Tong cong viec,{overview.KpiSummary.TotalTasks},Hoan thanh,{overview.KpiSummary.CompletedTasks},Dang lam,{overview.KpiSummary.InProgressTasks},Qua han,{overview.KpiSummary.OverdueTasks}");
        sb.AppendLine();

        sb.AppendLine("1. TIEN DO DU AN");
        sb.AppendLine("Ma du an,Ten du an,Phong ban,Quan ly,Hoan thanh,Tong cong viec,Qua han,Tien do (%),Trang thai");
        foreach (var p in overview.ProjectProgress)
        {
            sb.AppendLine($"\"{p.ProjectCode}\",\"{p.ProjectName}\",\"{p.DepartmentName}\",\"{p.ManagerName}\",{p.CompletedTasks},{p.TotalTasks},{p.OverdueTasks},{p.Progress}%,\"{p.HealthStatus}\"");
        }
        sb.AppendLine();

        sb.AppendLine("2. HIEU SUAT NHAN VIEN");
        sb.AppendLine("Ma NV,Ho ten,Phong ban,Duoc giao,Hoan thanh,Dang lam,Qua han,Ty le hoan thanh (%),Danh gia");
        foreach (var e in overview.EmployeePerformance)
        {
            sb.AppendLine($"\"{e.EmployeeCode}\",\"{e.FullName}\",\"{e.DepartmentName}\",{e.TotalAssignedTasks},{e.CompletedTasks},{e.InProgressTasks},{e.OverdueTasks},{e.CompletionRate}%,\"{e.Evaluation}\"");
        }
        sb.AppendLine();

        sb.AppendLine("3. BAO CAO THEO PHONG BAN");
        sb.AppendLine("Ma PB,Ten phong ban,Nhan sự,So du an,Tong cong viec,Hoan thanh,Qua han,Ty le hoan thanh (%)");
        foreach (var d in overview.DepartmentPerformance)
        {
            sb.AppendLine($"\"{d.DepartmentCode}\",\"{d.DepartmentName}\",{d.ActiveEmployeesCount},{d.TotalProjects},{d.TotalTasks},{d.CompletedTasks},{d.OverdueTasks},{d.CompletionRate}%");
        }

        return sb.ToString();
    }

    private static string BuildSpreadsheetXml(ReportOverviewDto overview)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
        sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
        sb.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
        sb.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
        sb.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        sb.AppendLine(" <Styles>");
        sb.AppendLine("  <Style ss:ID=\"Default\" ss:Name=\"Normal\"><Font ss:FontName=\"Arial\" ss:Size=\"11\"/></Style>");
        sb.AppendLine("  <Style ss:ID=\"Header\"><Font ss:FontName=\"Arial\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#2563EB\" ss:Pattern=\"Solid\"/></Style>");
        sb.AppendLine("  <Style ss:ID=\"Title\"><Font ss:FontName=\"Arial\" ss:Size=\"14\" ss:Bold=\"1\" ss:Color=\"#1E293B\"/></Style>");
        sb.AppendLine(" </Styles>");

        // Sheet 1: Tiến độ dự án
        sb.AppendLine(" <Worksheet ss:Name=\"Tien Do Du An\">");
        sb.AppendLine("  <Table>");
        sb.AppendLine("   <Row><Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">BÁO CÁO TIẾN ĐỘ DỰ ÁN</Data></Cell></Row>");
        sb.AppendLine("   <Row>");
        foreach (var col in new[] { "Mã dự án", "Tên dự án", "Phòng ban", "Quản lý", "Hoàn thành", "Tổng công việc", "Đang thực hiện", "Quá hạn", "Tiến độ (%)", "Tình trạng" })
        {
            sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(col)}</Data></Cell>");
        }
        sb.AppendLine("   </Row>");
        foreach (var p in overview.ProjectProgress)
        {
            sb.AppendLine("   <Row>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(p.ProjectCode)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(p.ProjectName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(p.DepartmentName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(p.ManagerName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{p.CompletedTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{p.TotalTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{p.InProgressTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{p.OverdueTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{p.Progress}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(p.HealthStatus)}</Data></Cell>");
            sb.AppendLine("   </Row>");
        }
        sb.AppendLine("  </Table>");
        sb.AppendLine(" </Worksheet>");

        // Sheet 2: Hiệu suất nhân viên
        sb.AppendLine(" <Worksheet ss:Name=\"Hieu Suat Nhan Vien\">");
        sb.AppendLine("  <Table>");
        sb.AppendLine("   <Row><Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">BÁO CÁO HIỆU SUẤT NHÂN VIÊN</Data></Cell></Row>");
        sb.AppendLine("   <Row>");
        foreach (var col in new[] { "Mã NV", "Họ và tên", "Phòng ban", "Tổng việc được giao", "Đã hoàn thành", "Đang thực hiện", "Quá hạn", "Tỷ lệ hoàn thành (%)", "Đánh giá" })
        {
            sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(col)}</Data></Cell>");
        }
        sb.AppendLine("   </Row>");
        foreach (var e in overview.EmployeePerformance)
        {
            sb.AppendLine("   <Row>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(e.EmployeeCode)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(e.FullName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(e.DepartmentName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{e.TotalAssignedTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{e.CompletedTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{e.InProgressTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{e.OverdueTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{e.CompletionRate}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(e.Evaluation)}</Data></Cell>");
            sb.AppendLine("   </Row>");
        }
        sb.AppendLine("  </Table>");
        sb.AppendLine(" </Worksheet>");

        // Sheet 3: Theo phòng ban
        sb.AppendLine(" <Worksheet ss:Name=\"Theo Phong Ban\">");
        sb.AppendLine("  <Table>");
        sb.AppendLine("   <Row><Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">BÁO CÁO THEO PHÒNG BAN</Data></Cell></Row>");
        sb.AppendLine("   <Row>");
        foreach (var col in new[] { "Mã phòng ban", "Tên phòng ban", "Nhân sự hoạt động", "Số dự án", "Tổng công việc", "Hoàn thành", "Quá hạn", "Tỷ lệ hoàn thành (%)" })
        {
            sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(col)}</Data></Cell>");
        }
        sb.AppendLine("   </Row>");
        foreach (var d in overview.DepartmentPerformance)
        {
            sb.AppendLine("   <Row>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(d.DepartmentCode)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(d.DepartmentName)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.ActiveEmployeesCount}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.TotalProjects}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.TotalTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.CompletedTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.OverdueTasks}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{d.CompletionRate}</Data></Cell>");
            sb.AppendLine("   </Row>");
        }
        sb.AppendLine("  </Table>");
        sb.AppendLine(" </Worksheet>");

        // Sheet 4: Công việc theo thời gian
        sb.AppendLine(" <Worksheet ss:Name=\"Theo Thoi Gian\">");
        sb.AppendLine("  <Table>");
        sb.AppendLine("   <Row><Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">CÔNG VIỆC THEO THỜI GIAN</Data></Cell></Row>");
        sb.AppendLine("   <Row>");
        foreach (var col in new[] { "Kỳ", "Công việc tạo mới", "Công việc hoàn thành", "Công việc quá hạn" })
        {
            sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(col)}</Data></Cell>");
        }
        sb.AppendLine("   </Row>");
        foreach (var pt in overview.TasksOverTime.Points)
        {
            sb.AppendLine("   <Row>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"String\">{EscapeXml(pt.Label)}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{pt.CreatedCount}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{pt.CompletedCount}</Data></Cell>");
            sb.AppendLine($"    <Cell><Data ss:Type=\"Number\">{pt.OverdueCount}</Data></Cell>");
            sb.AppendLine("   </Row>");
        }
        sb.AppendLine("  </Table>");
        sb.AppendLine(" </Worksheet>");

        sb.AppendLine("</Workbook>");
        return sb.ToString();
    }
}

