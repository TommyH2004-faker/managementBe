using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace EnterpriseTaskManagement.Application.Abstractions.Authorization;

public interface IPermissionChecker
{
    Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission);

    Task<IReadOnlyCollection<string>> GetContextualPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
}
