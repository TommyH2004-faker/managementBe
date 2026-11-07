
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class GetConversationQueryHandler
    : ChatHandlerBase,
      IRequestHandler<GetConversationQuery, Result<ConversationDetail>>
{
    public GetConversationQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<ConversationDetail>> Handle(
        GetConversationQuery request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra người dùng hiện tại
        if (UserId == Guid.Empty)
        {
            return InvalidUser<ConversationDetail>();
        }

        // 2. Lấy thông tin hội thoại
        var conversation = await Chats.GetConversationAsync(
            request.ConversationId,
            false,
            cancellationToken);

        if (conversation is null)
        {
            return Result.Failure<ConversationDetail>(
                ChatErrors.ConversationNotFound);
        }

        // 3. Lấy thành viên tương ứng với người đang đăng nhập
        var member = await Chats.GetMemberAsync(
            request.ConversationId,
            UserId,
            false,
            cancellationToken);

        // 4. Kiểm tra thành viên có tồn tại và còn hoạt động không
        if (member is null || !member.IsActive)
        {
            return Result.Failure<ConversationDetail>(
                ChatErrors.NotMember);
        }

        // 5. Cho phép mở hội thoại đã lưu trữ / giải tán (FE hiển thị thanh khôi phục)
        if (conversation.IsArchived && !conversation.IsOwner(UserId))
        {
            return Result.Failure<ConversationDetail>(
                ChatErrors.ConversationNotFound);
        }

        // 6. Trả về thông tin hội thoại
        var detail = await ToDetailAsync(
            conversation,
            UserId,
            cancellationToken);

        return Result.Success(detail with
        {
            IsHidden = member.IsHidden,
            IsArchived = conversation.IsArchived
        });
    }
}

