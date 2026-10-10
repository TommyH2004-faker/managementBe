using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;
public sealed class SearchEmployeesQueryHandler
    : ChatHandlerBase,
      IRequestHandler<SearchEmployeesQuery, Result<IReadOnlyList<EmployeeSearchItem>>>
{
    public SearchEmployeesQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
        : base(chats, currentUser, unitOfWork)
    {
    }

    public async Task<Result<IReadOnlyList<EmployeeSearchItem>>> Handle(
        SearchEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<IReadOnlyList<EmployeeSearchItem>>();

        var employees = await Chats.SearchEmployeesAsync(
            UserId,
            request.Search,
            request.DepartmentId,
            cancellationToken);

        return Result.Success<IReadOnlyList<EmployeeSearchItem>>(employees);
    }
}
