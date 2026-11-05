using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogByIdQuery;

public sealed class GetAuditLogByIdQueryHandler
    : IRequestHandler<GetAuditLogByIdQuery, Result<AuditLogDetailDto>>
{
    private readonly IAuditLogRepository _repository;

    public GetAuditLogByIdQueryHandler(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<AuditLogDetailDto>> Handle(
        GetAuditLogByIdQuery request,
        CancellationToken cancellationToken)
    {
        var detail = await _repository.GetDetailByIdAsync(
            request.Id,
            cancellationToken);

        if (detail is null)
        {
            return Result.Failure<AuditLogDetailDto>(
                new Error(
                    "AuditLog.NotFound",
                    "Không tìm thấy bản ghi Audit Log."));
        }

        var log = detail.Value.Log;

        var dto = new AuditLogDetailDto(
            log.Id,
            log.UserId,
            detail.Value.UserName,
            log.AffectedUserId,
            detail.Value.AffectedUserName,
            log.Module,
            log.EntityType,
            log.EntityId,
            log.Action,
            log.Description,
            log.OldValues,
            log.NewValues,
            log.IpAddress,
            log.UserAgent,
            log.CorrelationId,
            log.CreatedAt);

        return Result.Success(dto);
    }
}