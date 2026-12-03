using Dreamweaver.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>Two-factor authentication (TOTP authenticator apps).</summary>
[ApiController]
[Route("api/auth/2fa")]
[Tags("Two-factor authentication")]
[Authorize]
public sealed class TwoFactorController(ITwoFactorService twoFactor) : ControllerBase
{
    /// <summary>Get 2FA status</summary>
    /// <response code="200">Whether 2FA is on and how many recovery codes are left.</response>
    /// <response code="401">Not signed in.</response>
    [HttpGet]
    [ProducesResponseType<TwoFactorStatusDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Status(CancellationToken cancellationToken) =>
        this.ToActionResult(await twoFactor.GetStatusAsync(cancellationToken), Ok);

    /// <summary>Set up an authenticator app</summary>
    /// <remarks>Creates a new secret key. Show `otpauthUri` as a QR code; then confirm with POST /api/auth/2fa/enable.</remarks>
    /// <response code="200">The new key.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="409">2FA is already on.</response>
    [HttpPost("setup")]
    [ProducesResponseType<TwoFactorSetupDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Setup(CancellationToken cancellationToken) =>
        this.ToActionResult(await twoFactor.SetupAsync(cancellationToken), Ok);

    /// <summary>Turn on 2FA</summary>
    /// <remarks>Checks the first code from the app. Returns 10 one-time recovery codes, which are shown only once.</remarks>
    /// <param name="request">A code from the authenticator app.</param>
    /// <response code="200">2FA is on; here are the recovery codes.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="409">2FA is already on.</response>
    /// <response code="422">The code is wrong, or setup wasn't done.</response>
    [HttpPost("enable")]
    [ProducesResponseType<RecoveryCodesDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Enable(TwoFactorCodeRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await twoFactor.EnableAsync(request, cancellationToken), Ok);

    /// <summary>Turn off 2FA</summary>
    /// <param name="request">A current code from the app, or a recovery code.</param>
    /// <response code="204">2FA is off.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="409">2FA is already off.</response>
    /// <response code="422">The code is wrong.</response>
    [HttpPost("disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Disable(TwoFactorCodeRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await twoFactor.DisableAsync(request, cancellationToken), NoContent);

    /// <summary>Finish a 2FA login</summary>
    /// <remarks>
    /// Second login step, no Bearer token needed. Send the `challengeToken` from POST /api/auth/login with either
    /// a `code` from the app or a `recoveryCode`. On success, works like login: tokens in the body, refresh cookie set.
    /// The challenge token is valid for 5 minutes and can be used once. Wrong codes count towards the lockout.
    /// </remarks>
    /// <param name="request">Challenge token and a code.</param>
    /// <response code="200">Signed in.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="401">Wrong code, or the challenge expired or was already used.</response>
    /// <response code="422">Neither or both of code and recoveryCode were sent.</response>
    /// <response code="429">Too many attempts from this IP.</response>
    [HttpPost("verify")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.Policy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, ProblemJson)]
    public async Task<IActionResult> Verify(TwoFactorVerifyRequest request, CancellationToken cancellationToken)
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        var client = new ClientInfo(userAgent.Length > 512 ? userAgent[..512] : userAgent, HttpContext.Connection.RemoteIpAddress?.ToString());

        return this.ToActionResult(await twoFactor.VerifyLoginAsync(request, client, cancellationToken), session =>
        {
            RefreshCookie.Write(Response, session.RefreshToken);
            return Ok(session.Response);
        });
    }
}
