using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Users;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>The caller, read from the validated access token. No token (or an invalid one) means guest.</summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(principal.Claim(JwtRegisteredClaimNames.Sub), out var id)
            || !Enum.TryParse<UserRole>(principal.Claim(TokenService.RoleClaim), out var role))
        {
            return;
        }

        Id = id;
        Role = role;
        AccessTokenId = principal.Claim(JwtRegisteredClaimNames.Jti);
        if (long.TryParse(principal.Claim(JwtRegisteredClaimNames.Exp), out var exp))
        {
            AccessTokenExpiresAt = DateTimeOffset.FromUnixTimeSeconds(exp);
        }
    }

    public Guid? Id { get; }

    public UserRole? Role { get; }

    public bool IsAuthenticated => Id is not null;

    public bool IsAdmin => Role == UserRole.Admin;

    public string? AccessTokenId { get; }

    public DateTimeOffset? AccessTokenExpiresAt { get; }
}
