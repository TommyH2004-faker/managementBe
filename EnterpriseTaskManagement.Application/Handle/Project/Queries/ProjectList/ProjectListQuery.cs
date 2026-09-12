using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;

public sealed record ProjectListQuery(
    int Page = 1,
    int PageSize = 12,
    string? Search = null,
    string? Status = null,
    Guid? DepartmentId = null,
    Guid? ManagerId = null,
    string SortBy = "createdAt",
    string SortDirection = "desc") : IRequest<Result<ProjectPage>>;
