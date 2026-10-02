

using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;
public static class AttachmentError
{
    public static readonly Error NotFound = new(
        "Attachment.NotFound",
        "Attachment not found.");
    public static readonly Error NotBelongToTask = new(
        "Attachment.NotBelongToTask",
        "Attachment does not belong to the specified task.");
    public static readonly Error CannotOpenFile = new(
        "Attachment.CannotOpenFile",
        "Cannot open the attachment file.");
}