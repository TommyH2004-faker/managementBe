namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record AddMembersRequest(IReadOnlyList<Guid> UserIds);
