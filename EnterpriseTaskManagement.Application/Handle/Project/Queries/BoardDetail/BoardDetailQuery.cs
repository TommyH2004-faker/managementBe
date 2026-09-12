using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

using BoardDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.BoardDetail;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardDetail;

public sealed record BoardDetailQuery(
    Guid ProjectId,
    Guid BoardId) : IRequest<Result<BoardDetailResponse>>;
