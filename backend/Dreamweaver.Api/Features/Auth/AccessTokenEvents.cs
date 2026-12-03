using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Dreamweaver.Api.Features.Auth;

public static class AccessTokenEvents
{
    /// <summary>
    /// Runs after the signature, issuer, audience and lifetime checks passed. Rejects tokens that were
    /// revoked on logout, and 2FA challenge tokens (which must never work as access tokens).
    /// </summary>
    public static async Task RejectRevokedTokensAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        if (principal is null || principal.Claim(TokenService.PurposeClaim) is not null)
        {
            context.Fail("Not an access token.");
            return;
        }

        var jti = principal.Claim(JwtRegisteredClaimNames.Jti);
        if (jti is null)
        {
            context.Fail("Token has no id.");
            return;
        }

        var denylist = context.HttpContext.RequestServices.GetRequiredService<AccessTokenDenylist>();
        if (await denylist.IsRevokedAsync(jti, context.HttpContext.RequestAborted))
        {
            context.Fail("Token has been revoked.");
        }
    }

    /// <summary>429 response for the login rate limit, as problem details.</summary>
    public static async ValueTask WriteTooManyRequestsAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.Headers.RetryAfter = "60";

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests",
                Detail = "Too many sign-in attempts from this address. Try again in a minute.",
            },
        });
    }
}
