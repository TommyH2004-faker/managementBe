using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectBoards;

public sealed record ProjectBoardsQuery(Guid ProjectId) : IRequest<Result<IReadOnlyList<BoardSummary>>>;
