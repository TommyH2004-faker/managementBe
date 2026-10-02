using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class ChatUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
           ?? connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
