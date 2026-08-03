using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public class PermissionChecker : IPermissionChecker
{
    private readonly IUserRepository _userRepository;
    private readonly IMemoryCache _cache;

    public PermissionChecker(IUserRepository userRepository, IMemoryCache cache)
    {
        _userRepository = userRepository;
        _cache = cache;
    }

    public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission)
    {
        if (user == null || !user.Identity?.IsAuthenticated == true)
            return false;

        // Try to resolve user by username claim first
        var username = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
            ?? user.Identity?.Name;

        Domain.Entities.Identity.User? dbUser = null;

        if (!string.IsNullOrWhiteSpace(username))
        {
            dbUser = await _userRepository.GetByUsernameWithRolesAndPermissionsAsync(username.ToLowerInvariant());
        }

        if (dbUser is null)
        {
            var sub = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
            if (Guid.TryParse(sub, out var userId))
                dbUser = await _userRepository.GetByIdAsync(userId);
        }

        if (dbUser is null)
            return false;

        var cacheKey = $"user_permissions_{dbUser.Id}";

        if (!_cache.TryGetValue<HashSet<string>>(cacheKey, out var perms))
        {
            perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ur in dbUser.UserRoles)
            {
                var role = ur.Role;
                foreach (var rp in role.RolePermissions)
                {
                    perms.Add(rp.Permission.Code.ToString());
                }
            }

            _cache.Set(cacheKey, perms, TimeSpan.FromMinutes(5));
        }

        return perms.Contains(permission);
    }
}
