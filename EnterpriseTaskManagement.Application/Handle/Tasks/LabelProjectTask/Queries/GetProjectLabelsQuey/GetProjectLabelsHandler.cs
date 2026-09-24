using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetProjectLabels;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Queries.GetProjectLabels;
public sealed class GetProjectLabelsHandler
    : IRequestHandler<
        GetProjectLabelsQuery,
        Result<IReadOnlyList<LabelResponse>>>
{
    private readonly ILabelRepository _labelRepository;

    public GetProjectLabelsHandler(
        ILabelRepository labelRepository)
    {
        _labelRepository = labelRepository;
    }

    public async Task<Result<IReadOnlyList<LabelResponse>>> Handle(
        GetProjectLabelsQuery request,
        CancellationToken cancellationToken)
    {
        var labels =
            await _labelRepository.GetByProjectIdAsync(
                request.ProjectId,
                cancellationToken);

        var response = labels
            .Select(x => new LabelResponse(
                x.Id,
                x.ProjectId,
                x.Name,
                x.Color,
                x.Description,
                x.IsActive))
            .ToList();

        return Result.Success<
            IReadOnlyList<LabelResponse>>(response);
    }
}