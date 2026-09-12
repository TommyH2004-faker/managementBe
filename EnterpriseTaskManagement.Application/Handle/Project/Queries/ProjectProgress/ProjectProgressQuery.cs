using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using ProjectProgressResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectProgress;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectProgress;

public sealed record ProjectProgressQuery(Guid ProjectId) : IRequest<Result<ProjectProgressResponse>>;
