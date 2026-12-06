using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Queries.GetRecycleBinItems;

public sealed record GetRecycleBinItemsQuery : IRequest<Result<RecycleBinSummaryDto>>;

public sealed class GetRecycleBinItemsQueryHandler : IRequestHandler<GetRecycleBinItemsQuery, Result<RecycleBinSummaryDto>>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;

    public GetRecycleBinItemsQueryHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<RecycleBinSummaryDto>> Handle(GetRecycleBinItemsQuery request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<RecycleBinSummaryDto>(CommonErrors.Unauthorized);

        var summary = await _recycleBinRepository.GetDeletedItemsAsync(
            currentUserId.Value,
            _currentUser.IsAdmin,
            cancellationToken);

        return Result.Success(summary);
    }
}
