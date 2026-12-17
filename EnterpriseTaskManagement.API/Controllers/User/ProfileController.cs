
using EnterpriseTaskManagement.Application.Handle.Profile.Queries.GetMyProfile;
using EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyAvatar;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Authorize(Policy = PermissionConstants.User.ViewDetail)]
[Route("api/v1/my-profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProfileController(IMediator mediator)
    {
        _mediator = mediator;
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
    [Authorize(Policy = PermissionConstants.User.ChangeAvatar)]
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
}
