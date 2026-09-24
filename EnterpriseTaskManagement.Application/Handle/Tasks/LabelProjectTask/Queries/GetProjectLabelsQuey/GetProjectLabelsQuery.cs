using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetProjectLabels;

public sealed record GetProjectLabelsQuery(
    Guid ProjectId
) : IRequest<Result<IReadOnlyList<LabelResponse>>>;