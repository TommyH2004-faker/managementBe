using System.Security.Claims;
using System.Threading.Tasks;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public interface IPermissionChecker
{
    Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission);
}
