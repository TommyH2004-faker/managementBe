using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateAvatar;
public class UpdateUserAvatarCommand : IRequest<Result>
    {
        public Guid UserId { get; set; }
        public byte[] AvatarData { get; set; } = default!;
        public string MimeType { get; set; } = default!; // image/png, image/jpeg
    }