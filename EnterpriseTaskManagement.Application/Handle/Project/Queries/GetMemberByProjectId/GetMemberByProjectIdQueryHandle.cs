using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;

public sealed class GetMemberByProjectIdQueryHandler
    : IRequestHandler<
        GetMemberByProjectIdQuery,
        Result<List<MemberDto>>>
{
    private readonly IProjectRepository _projectRepository;

    public GetMemberByProjectIdQueryHandler(
        IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<List<MemberDto>>> Handle(
        GetMemberByProjectIdQuery request,
        CancellationToken cancellationToken)
    {
        var members =
            await _projectRepository.GetMembersByProjectIdAsync(
                request.ProjectId,
                cancellationToken);

        var result = members
            .Where(m =>
                m.User != null &&
                m.User.EmployeeProfile != null)
            .Select(m => new MemberDto
            {
                Id = m.EmployeeId,

                Name = m.User.EmployeeProfile!.FullName,

                Email = m.User.EmployeeProfile.Email,

                Role = m.User.UserRoles
                    .Where(ur => ur.Role != null)
                    .Select(ur => ur.Role.Code.ToString())
                    .FirstOrDefault() ?? string.Empty,
                Department =
                    m.User.EmployeeProfile.Department != null
                        ? m.User.EmployeeProfile.Department.Name
                        : string.Empty
            })
            .ToList();


        return Result.Success(result);
    }
}