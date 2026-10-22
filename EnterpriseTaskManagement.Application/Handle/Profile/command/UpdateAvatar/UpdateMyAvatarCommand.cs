using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyAvatar;

public sealed record UpdateMyAvatarCommand(Stream Content, long Length)
    : IRequest<Result<AvatarResponse>>;

public sealed record AvatarResponse(string AvatarUrl);