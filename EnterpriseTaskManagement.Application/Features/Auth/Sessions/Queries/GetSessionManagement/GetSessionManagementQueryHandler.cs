using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;

public sealed class GetSessionManagementQueryHandler
    : IRequestHandler<
        GetSessionManagementQuery,
        Result<GetSessionManagementResponse>>
{
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly ICurrentUser _currentUser;

    public GetSessionManagementQueryHandler(
        IUserSessionRepository userSessionRepository,
        ICurrentUser currentUser)
    {
        _userSessionRepository = userSessionRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<GetSessionManagementResponse>> Handle(
        GetSessionManagementQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        // Dùng chung một mốc thời gian để danh sách và thống kê luôn khớp nhau.
        var now = DateTime.UtcNow;

        // Chỉ Quản trị viên hệ thống mới được truy cập màn Quản lý phiên tập trung
        if (!_currentUser.IsAdmin)
        {
            return Result.Failure<GetSessionManagementResponse>(new Error(
                "Session.AdminRequired",
                "Chỉ Quản trị viên hệ thống mới có quyền xem danh sách quản lý phiên đăng nhập.",
                ErrorType.Forbidden));
        }

        Guid? scopedUserId = null;

        var result =
            await _userSessionRepository.GetPagedForManagementAsync(
                request.Username,
                page,
                pageSize,
                cancellationToken,
                scopedUserId);

        // Thống kê trên TOÀN BỘ dữ liệu khớp bộ lọc username (không phân trang).
        var counts =
            await _userSessionRepository.GetStatusCountsForManagementAsync(
                request.Username,
                now,
                cancellationToken,
                scopedUserId);

        var items = result.Items.Select(session =>
            new SessionManagementDto
            {
                Id = session.Id,
                UserId = session.UserId,
                Username = session.User.Username.Value,
                IpAddress = session.IpAddress,
                UserAgent = session.UserAgent,
                CreatedAt = session.CreatedAt,
                LastActivityAt = session.LastActivityAt,
                ExpiredAt = session.ExpiredAt,
                IsRevoked = session.IsRevoked,
                RevokedAt = session.RevokedAt,
                RevokedReason = session.RevokedReason,
                IsActive =
                    !session.IsRevoked &&
                    session.ExpiredAt > now
            }).ToList();

        var response = new GetSessionManagementResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = result.TotalCount,
            TotalPages = (int)Math.Ceiling(
                result.TotalCount / (double)pageSize),
            Summary = new SessionSummaryDto(
                counts.Active,
                counts.Expired,
                counts.Revoked)
        };

        return Result.Success(response);
    }
}