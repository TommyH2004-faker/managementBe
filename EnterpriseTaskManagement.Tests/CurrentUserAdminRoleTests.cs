using System.Security.Claims;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.AspNetCore.Http;

namespace EnterpriseTaskManagement.Tests;

public sealed class CurrentUserAdminRoleTests
{
    [Theory]
    [InlineData("SUPER_ADMIN", true)]
    [InlineData("ORG_ADMIN", true)]
    [InlineData("EMPLOYEE", false)]
    [InlineData("ADMINS", false)]
    [InlineData("ADMIN", false)]
    [InlineData("ADMINISTRATOR", false)]
    [InlineData("SYSTEM", false)]
    public void IsAdmin_RecognizesOnlyExplicitAdministrativeRoleCodes(
        string role,
        bool expected)
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Role, role) },
            authenticationType: "test");
        var contextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };

        var currentUser = new CurrentUser(contextAccessor);

        Assert.Equal(expected, currentUser.IsAdmin);
    }

    [Fact]
    public void OrgAdmin_IsRegisteredAsSystemRole()
    {
        Assert.Contains("ORG_ADMIN", Role.SystemRoleCodes);
        Assert.DoesNotContain("ADMINS", Role.SystemRoleCodes);
    }
}
