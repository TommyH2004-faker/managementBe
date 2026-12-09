using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachmentContentQuery;

public static class AttachmentError
{
    public static readonly Error NotFound = new(
        "Attachment.NotFound",
        "Không tìm thấy tệp đính kèm.",
        ErrorType.NotFound);

    public static readonly Error NotBelongToTask = new(
        "Attachment.NotBelongToTask",
        "Tệp đính kèm không thuộc công việc đã chọn.",
        ErrorType.Validation);

    public static readonly Error CannotOpenFile = new(
        "Attachment.CannotOpenFile",
        "Không thể mở tệp đính kèm.",
        ErrorType.NotFound);
}
