using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetCountProject;
public sealed record GetProjectCountQuery
    : IRequest<Result<int>>;