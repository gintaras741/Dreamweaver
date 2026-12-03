using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>Registration, login and sessions.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    public const string MeRoute = "GetCurrentUser";

    /// <summary>Register</summary>
    /// <remarks>Creates a Member account and signs in straight away. The refresh token is set as an HttpOnly cookie.</remarks>
    /// <param name="request">Email, password and display name.</param>
    /// <response code="201">Registered and signed in.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="409">An account with this email already exists.</response>
    /// <response code="422">Invalid email, weak password or bad display name.</response>
    /// <response code="429">Too many attempts from this IP. Try again in a minute.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.Policy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, ProblemJson)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await auth.RegisterAsync(request, Client(), cancellationToken), session =>
        {
            RefreshCookie.Write(Response, session.RefreshToken);
            return CreatedAtRoute(MeRoute, null, session.Response);
        });

    /// <summary>Log in</summary>
    /// <remarks>
    /// Returns an access token (send it as `Authorization: Bearer …`) and sets the refresh cookie.
    /// If the account has two-factor authentication enabled, returns `requiresTwoFactor: true` and a
    /// `challengeToken` instead, and no tokens. Finish with POST /api/auth/2fa/verify.
    /// Five wrong passwords lock the account for five minutes.
    /// </remarks>
    /// <param name="request">Email and password.</param>
    /// <response code="200">Signed in, or a 2FA challenge.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="401">Wrong email or password, or the account is locked.</response>
    /// <response code="422">Email or password missing.</response>
    /// <response code="429">Too many attempts from this IP. Try again in a minute.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.Policy)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, ProblemJson)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await auth.LoginAsync(request, Client(), cancellationToken), outcome =>
        {
            if (outcome.Session is not { } session)
            {
                return Ok(new LoginResponse(true, outcome.ChallengeToken, null, null, null));
            }

            RefreshCookie.Write(Response, session.RefreshToken);
            var body = session.Response;
            return Ok(new LoginResponse(false, null, body.AccessToken, body.ExpiresIn, body.User));
        });

    /// <summary>Refresh the access token</summary>
    /// <remarks>
    /// Uses the refresh cookie. The cookie is rotated: the old refresh token stops working and a new one is set.
    /// Presenting an old (already used) refresh token signs out every session that came from the same login.
    /// </remarks>
    /// <response code="200">A new access token; the refresh cookie was replaced.</response>
    /// <response code="401">No cookie, or the refresh token is invalid, expired, revoked or reused.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var result = await auth.RefreshAsync(RefreshCookie.Read(Request), Client(), cancellationToken);
        if (!result.IsSuccess)
        {
            RefreshCookie.Clear(Response);
            return this.ToProblem(result.Error);
        }

        RefreshCookie.Write(Response, result.Value.RefreshToken);
        return Ok(result.Value.Response);
    }

    /// <summary>Log out</summary>
    /// <remarks>
    /// Revokes the refresh token from the cookie and clears the cookie. If an access token is sent as well, it is
    /// revoked too and stops working immediately (instead of at its expiry). Always succeeds.
    /// </remarks>
    /// <response code="204">Logged out.</response>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(RefreshCookie.Read(Request), cancellationToken);
        RefreshCookie.Clear(Response);
        return NoContent();
    }

    /// <summary>Log out everywhere</summary>
    /// <remarks>Revokes every refresh token of the caller (all devices) and the current access token.</remarks>
    /// <response code="204">All sessions revoked.</response>
    /// <response code="401">Not signed in.</response>
    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var result = await auth.LogoutEverywhereAsync(cancellationToken);
        RefreshCookie.Clear(Response);
        return this.ToActionResult(result, NoContent);
    }

    /// <summary>Get the current user</summary>
    /// <response code="200">The signed-in user.</response>
    /// <response code="401">No valid access token.</response>
    [HttpGet("me", Name = MeRoute)]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) =>
        this.ToActionResult(await auth.GetCurrentUserAsync(cancellationToken), Ok);

    private ClientInfo Client()
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        return new ClientInfo(
            userAgent.Length > 512 ? userAgent[..512] : userAgent,
            HttpContext.Connection.RemoteIpAddress?.ToString());
    }
}
