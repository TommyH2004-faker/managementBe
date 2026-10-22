using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetCountProject;
public sealed class GetProjectCountQueryHandler
    : IRequestHandler<GetProjectCountQuery, Result<int>>
{
    private readonly IProjectRepository _projectRepository;

    public GetProjectCountQueryHandler(
        IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<int>> Handle(
        GetProjectCountQuery request,
        CancellationToken cancellationToken)
    {
        var count = await _projectRepository.CountAsync(
            cancellationToken);

        return Result<int>.Success(count);
    }
}