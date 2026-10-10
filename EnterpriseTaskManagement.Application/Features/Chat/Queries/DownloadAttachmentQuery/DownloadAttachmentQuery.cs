using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat.Queries.DownloadAttachmentQuery;
public sealed record DownloadAttachmentQuery(Guid AttachmentId) : IRequest<Result<AttachmentFile>>;
public sealed record AttachmentFile(Stream Content, string ContentType, string FileName);