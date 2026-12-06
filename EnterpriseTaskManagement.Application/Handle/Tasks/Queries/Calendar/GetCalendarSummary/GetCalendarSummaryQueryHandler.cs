using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarSummary;

public sealed record GetCalendarSummaryQuery(
    string? Scope = null,
    Guid? ProjectId = null,
    Guid? AssigneeId = null,
    bool? OnlyMine = null,
    bool IncludeCreatedByMe = false
) : IRequest<Result<CalendarSummaryDto>>;

public sealed class GetCalendarSummaryQueryHandler
    : IRequestHandler<GetCalendarSummaryQuery, Result<CalendarSummaryDto>>
{
    private readonly ICalendarRepository _calendarRepository;
    private readonly ICurrentUser _currentUser;

    public GetCalendarSummaryQueryHandler(
        ICalendarRepository calendarRepository,
        ICurrentUser currentUser)
    {
        _calendarRepository = calendarRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<CalendarSummaryDto>> Handle(
        GetCalendarSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var guardResult = await CalendarScopeGuard.ResolveAndValidateAsync(
            _currentUser,
            _calendarRepository,
            request.Scope,
            request.OnlyMine,
            request.ProjectId,
            request.AssigneeId,
            status: null,
            priority: null,
            request.IncludeCreatedByMe,
            unassignedOnly: false,
            cancellationToken);

        if (guardResult.IsFailure)
            return Result.Failure<CalendarSummaryDto>(guardResult.Error);

        var (currentUserId, options) = guardResult.Value;
        var summary = await _calendarRepository.GetSummaryAsync(currentUserId, options, cancellationToken);
        return Result.Success(summary);
    }
}
