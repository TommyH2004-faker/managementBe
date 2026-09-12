using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

using ProjectDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectDetail;
namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectDetail;

public sealed record ProjectDetailQuery(Guid ProjectId) : IRequest<Result<ProjectDetailResponse>>;
