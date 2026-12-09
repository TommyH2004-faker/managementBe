using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

/// <summary>
/// Mã lỗi riêng của module Chat. API có thể map Type -> HTTP status
/// (Validation=400, NotFound=404, Forbidden=403, Conflict=409).
/// LƯU Ý: các giá trị ErrorType dùng ở đây là Validation, NotFound, Forbidden, Conflict.
/// Nếu enum ErrorType của bạn đặt tên khác thì đổi lại cho khớp (chỉ cần sửa trong file này).
/// </summary>
public static class ChatErrors
{
    // ---- Validation ----
    public static readonly Error InvalidUser =
        new("Chat.InvalidUser", "Thông tin người dùng không hợp lệ.", ErrorType.Validation);

    public static readonly Error CannotChatWithSelf =
        new("Chat.CannotChatWithSelf", "Không thể tạo cuộc trò chuyện với chính mình.", ErrorType.Validation);

    public static readonly Error InvalidName =
        new("Chat.InvalidName", "Tên cuộc hội thoại không hợp lệ.", ErrorType.Validation);

    public static readonly Error DescriptionTooLong =
        new("Chat.DescriptionTooLong", "Mô tả cuộc trò chuyện vượt quá độ dài cho phép.", ErrorType.Validation);

    public static readonly Error InvalidMembers =
        new("Chat.InvalidMembers", "Danh sách thành viên không hợp lệ.", ErrorType.Validation);

    public static readonly Error InvalidScope =
        new("Chat.InvalidScope", "Phạm vi dự án hoặc phòng ban không khớp với loại cuộc hội thoại.", ErrorType.Validation);

    public static readonly Error InvalidRole =
        new("Chat.InvalidRole", "Vai trò không hợp lệ cho thao tác này.", ErrorType.Validation);

    public static readonly Error TooManyMembers =
        new("Chat.TooManyMembers", "Vượt quá số thành viên tối đa của cuộc hội thoại.", ErrorType.Validation);

    public static readonly Error NotApplicableToDirect =
        new("Chat.NotApplicableToDirect", "Thao tác không áp dụng cho chat 1-1.", ErrorType.Validation);

    public static readonly Error InvalidMessage =
        new("Chat.InvalidMessage", "Nội dung tin nhắn không hợp lệ.", ErrorType.Validation);

    public static readonly Error MessageTooLong =
        new("Chat.MessageTooLong", "Tin nhắn vượt quá độ dài cho phép.", ErrorType.Validation);

    public static readonly Error ReplyTargetInvalid =
        new("Chat.ReplyTargetInvalid", "Tin nhắn được trả lời không tồn tại hoặc không thuộc cuộc hội thoại này.", ErrorType.Validation);

    public static readonly Error UsersNotFound =
        new("Chat.UsersNotFound", "Có người dùng không tồn tại hoặc không còn hoạt động.", ErrorType.Validation);

    // ---- Forbidden ----
    public static readonly Error NotMember =
        new("Chat.NotMember", "Bạn không phải thành viên của cuộc hội thoại này.", ErrorType.Forbidden);

    public static readonly Error NotManager =
        new("Chat.NotManager", "Chỉ Người tạo hoặc Quản trị viên được thực hiện thao tác này.", ErrorType.Forbidden);

    public static readonly Error OnlyOwner =
        new("Chat.OnlyOwner", "Chỉ Người tạo được thực hiện thao tác này.", ErrorType.Forbidden);

    public static readonly Error InsufficientRole =
        new("Chat.InsufficientRole", "Bạn không đủ quyền với thành viên này.", ErrorType.Forbidden);

    public static readonly Error CannotModifyOwner =
        new("Chat.CannotModifyOwner", "Không thể xóa hoặc đổi vai trò của Người tạo (hãy chuyển quyền Người tạo).", ErrorType.Forbidden);

    public static readonly Error MessageNotOwned =
        new("Chat.MessageNotOwned", "Bạn không có quyền sửa/xóa tin nhắn này.", ErrorType.Forbidden);

    public static readonly Error NotAllowed =
        new("Chat.NotAllowed", "Bạn không có quyền thực hiện thao tác này.", ErrorType.Forbidden);

    // ---- NotFound ----
    public static readonly Error ConversationNotFound =
        new("Chat.ConversationNotFound", "Không tìm thấy cuộc hội thoại.", ErrorType.NotFound);

    public static readonly Error MessageNotFound =
        new("Chat.MessageNotFound", "Không tìm thấy tin nhắn.", ErrorType.NotFound);

    public static readonly Error MemberNotFound =
        new("Chat.MemberNotFound", "Không tìm thấy thành viên.", ErrorType.NotFound);

    // ---- Conflict ----
    public static readonly Error AlreadyMember =
        new("Chat.AlreadyMember", "Người dùng đã là thành viên.", ErrorType.Conflict);

    public static readonly Error ConversationArchived =
        new("Chat.ConversationArchived", "Cuộc hội thoại đã được lưu trữ.", ErrorType.Conflict);

    public static readonly Error MessageDeleted =
        new("Chat.MessageDeleted", "Tin nhắn đã bị xóa.", ErrorType.Conflict);

    public static readonly Error MessageNotEditable =
        new("Chat.MessageNotEditable", "Chỉ tin nhắn văn bản mới được sửa.", ErrorType.Conflict);

    public static readonly Error AttachmentNotFound = new("Chat.AttachmentNotFound", "Tệp đính kèm không tồn tại.", ErrorType.NotFound);
public static readonly Error AttachmentAlreadyUsed = new("Chat.AttachmentAlreadyUsed", "Tệp đã được dùng cho tin nhắn khác.", ErrorType.Conflict);
public static readonly Error FileTooLarge = new("Chat.FileTooLarge", "Tệp vượt quá dung lượng cho phép.", ErrorType.Validation);
public static readonly Error FileTypeNotAllowed = new("Chat.FileTypeNotAllowed", "Loại tệp không được phép.", ErrorType.Validation);
public static readonly Error MentionInvalid = new("Chat.MentionInvalid", "Người được tag không thuộc hội thoại.", ErrorType.Validation);
public static readonly Error MessageNotReactable = new("Chat.MessageNotReactable", "Không thể thả cảm xúc cho tin này.", ErrorType.Validation);
public static readonly Error NotConversationMember =new("Chat.NotConversationMember","Người dùng không phải thành viên của cuộc trò chuyện.");
}