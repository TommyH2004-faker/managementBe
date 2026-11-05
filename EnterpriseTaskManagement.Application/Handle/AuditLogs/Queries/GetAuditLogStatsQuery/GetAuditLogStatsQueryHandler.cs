

using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogStatsQuery;
public sealed class GetAuditLogStatsQueryHandler
    : IRequestHandler<GetAuditLogStatsQuery, Result<AuditLogStatsDto>>
{
    private readonly IAuditLogRepository _repository;

    public GetAuditLogStatsQueryHandler(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<AuditLogStatsDto>> Handle(
        GetAuditLogStatsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.FromDate.HasValue &&
            request.ToDate.HasValue &&
            request.FromDate > request.ToDate)
        {
            return Result.Failure<AuditLogStatsDto>(
                new Error(
                    "InvalidDateRange",
                    "FromDate không được lớn hơn ToDate."));
        }

        var total = await _repository.CountAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var modules = await _repository.CountByModuleAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var actions = await _repository.CountByActionAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var dto = new AuditLogStatsDto(
            total,
            modules.ToDictionary(
                x => x.Key.ToString(),
                x => x.Value),
            actions.ToDictionary(
                x => x.Key.ToString(),
                x => x.Value));

        return Result.Success(dto);
    }
}
