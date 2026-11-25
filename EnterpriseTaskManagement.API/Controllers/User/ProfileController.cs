
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Profile.Queries.GetMyProfile;
using EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;
using EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyAvatar;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/my-profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;
    private readonly ILoginHistoryRepository _loginHistoryRepository;

    public ProfileController(
        IMediator mediator,
        ICurrentUser currentUser,
        ILoginHistoryRepository loginHistoryRepository)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _loginHistoryRepository = loginHistoryRepository;
    }

    /// <summary>
    /// Lấy thông tin hồ sơ của tài khoản đang đăng nhập.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMyProfile(
        CancellationToken cancellationToken)
    {
        var query = new GetMyProfileQuery();

        var result = await _mediator.Send(
            query,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Cập nhật thông tin hồ sơ của tài khoản đang đăng nhập.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateMyProfileCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(result.Value);
    }
    [HttpPost("avatar")]
[Consumes("multipart/form-data")]
[RequestSizeLimit(6 * 1024 * 1024)]
public async Task<IActionResult> UpdateMyAvatar(
    IFormFile file, // tên phải khớp formData.append('file', ...) ở frontend
    CancellationToken cancellationToken)
{
    if (file is null || file.Length == 0)
    {
        return BadRequest(CommonErrors.Validation);
    }
 
    await using var stream = file.OpenReadStream();
 
    var result = await _mediator.Send(
        new UpdateMyAvatarCommand(stream, file.Length),
        cancellationToken);
 
    if (result.IsFailure)
    {
        return BadRequest(result.Error);
    }
 
    return Ok(result.Value); // { "avatarUrl": "/uploads/avatars/xxx.png" }
}

    /// <summary>
    /// Lấy lịch sử đăng nhập của chính tài khoản đang đăng nhập (hỗ trợ lọc theo khoảng ngày và phân trang).
    /// </summary>
    [HttpGet("login-history")]
    public async Task<IActionResult> GetMyLoginHistory(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
        {
            return Unauthorized(new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status401Unauthorized,
                code = "Auth.Unauthorized",
                message = "Phiên đăng nhập chưa được xác thực hoặc đã hết hạn."
            });
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IEnumerable<Domain.Entities.Identity.LoginHistory> records;
        if (fromDate.HasValue || toDate.HasValue)
        {
            var startUtc = fromDate.HasValue
                ? (fromDate.Value.Kind == DateTimeKind.Utc
                    ? fromDate.Value
                    : fromDate.Value.TimeOfDay == TimeSpan.Zero
                        ? DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc)
                        : fromDate.Value.ToUniversalTime())
                : new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var endUtc = toDate.HasValue
                ? (toDate.Value.Kind == DateTimeKind.Utc
                    ? toDate.Value
                    : toDate.Value.TimeOfDay == TimeSpan.Zero
                        ? DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
                        : toDate.Value.ToUniversalTime())
                : DateTime.UtcNow.AddDays(1);

            records = await _loginHistoryRepository.GetByDateRangeAsync(
                userId,
                startUtc,
                endUtc,
                cancellationToken);
        }
        else
        {
            records = await _loginHistoryRepository.GetByUserIdAsync(userId, cancellationToken);
        }

        var ordered = records
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        var totalCount = ordered.Count;
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                id = x.Id,
                createdAt = x.CreatedAt,
                ipAddress = x.IpAddress,
                userAgent = x.UserAgent,
                isSuccess = x.IsSuccess,
                failureReason = x.FailureReason,
                sessionId = x.SessionId
            })
            .ToList();

        return Ok(new
        {
            items,
            totalCount,
            page,
            pageSize,
            totalPages
        });
    }
}
