using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetReportOverview;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetReportOverviewQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<ReportOverviewDto>>;
