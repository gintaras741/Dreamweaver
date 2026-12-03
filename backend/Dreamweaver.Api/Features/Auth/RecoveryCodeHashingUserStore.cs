using System.Security.Cryptography;
using System.Text;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>
/// Identity's default user store keeps 2FA recovery codes in plain text. This store saves only their SHA-256
/// hashes, and hashes the code the user types before comparing, so a database leak doesn't reveal usable codes.
/// </summary>
public sealed class RecoveryCodeHashingUserStore(AppDbContext context, IdentityErrorDescriber? describer = null)
    : UserOnlyStore<AppUser, AppDbContext, Guid>(context, describer)
{
    public override Task ReplaceCodesAsync(AppUser user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken = default) =>
        base.ReplaceCodesAsync(user, recoveryCodes.Select(Hash), cancellationToken);

    public override Task<bool> RedeemCodeAsync(AppUser user, string code, CancellationToken cancellationToken = default) =>
        base.RedeemCodeAsync(user, Hash(code), cancellationToken);

    /// <summary>Case and surrounding spaces don't matter when typing a code.</summary>
    private static string Hash(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim().ToUpperInvariant())));
}
