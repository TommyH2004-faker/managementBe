using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogs;

public sealed class GetAuditLogsQueryHandler
    : IRequestHandler<
        GetAuditLogsQuery,
        Result<PagedList<AuditLogListItemDto>>>
{
    private readonly IAuditLogRepository _repository;

    public GetAuditLogsQueryHandler(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PagedList<AuditLogListItemDto>>> Handle(
        GetAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.PageNumber < 1)
        {
            return Result.Failure<PagedList<AuditLogListItemDto>>(
                new Error(
                    "InvalidPageNumber",
                    "PageNumber phải lớn hơn hoặc bằng 1."));
        }

        if (request.PageSize is < 1 or > 100)
        {
            return Result.Failure<PagedList<AuditLogListItemDto>>(
                new Error(
                    "InvalidPageSize",
                    "PageSize phải nằm trong khoảng từ 1 đến 100."));
        }

        if (request.FromDate.HasValue &&
            request.ToDate.HasValue &&
            request.FromDate > request.ToDate)
        {
            return Result.Failure<PagedList<AuditLogListItemDto>>(
                new Error(
                    "InvalidDateRange",
                    "FromDate không được lớn hơn ToDate."));
        }

        var (items, totalCount, userNames) =
            await _repository.GetPagedAsync(
                request.Search,
                request.Module,
                request.Action,
                request.EntityType,
                request.UserId,
                request.FromDate,
                request.ToDate,
                request.PageNumber,
                request.PageSize,
                request.SortBy,
                request.SortDescending,
                cancellationToken);

        var dtos = items.Select(x =>
        {
            string? userName;

            if (x.UserId == Guid.Empty)
            {
                userName = "Hệ thống";
            }
            else if (userNames.TryGetValue(x.UserId, out var name))
            {
                userName = name;
            }
            else
            {
                userName = "Không xác định";
            }

            return new AuditLogListItemDto(
                x.Id,
                x.UserId,
                userName,
                x.AffectedUserId,
                x.Module,
                x.EntityType,
                x.EntityId,
                x.Action,
                x.Description,
                x.IpAddress,
                x.CorrelationId,
                x.CreatedAt);
        }).ToList();

        var result = PagedList<AuditLogListItemDto>.Create(
            dtos,
            request.PageNumber,
            request.PageSize,
            totalCount);

        return Result.Success(result);
    }
}