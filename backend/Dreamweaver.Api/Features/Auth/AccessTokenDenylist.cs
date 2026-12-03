using Dreamweaver.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>
/// Access tokens revoked before they expire (logout). Stored in the database and fronted by
/// an in-memory cache, so most requests don't hit the database.
/// </summary>
public sealed class AccessTokenDenylist(AppDbContext db, IMemoryCache cache, TimeProvider clock)
{
    private static readonly TimeSpan NotRevokedCacheTime = TimeSpan.FromMinutes(1);

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey(jti), out bool revoked))
        {
            return revoked;
        }

        revoked = await db.RevokedAccessTokens.AnyAsync(t => t.Jti == jti, cancellationToken);

        // A revocation always updates this cache too, so briefly caching "not revoked" is safe.
        cache.Set(CacheKey(jti), revoked, revoked ? TimeSpan.FromHours(1) : NotRevokedCacheTime);
        return revoked;
    }

    /// <summary>Revokes the token. Returns false if it was already revoked (used to make tokens single-use).</summary>
    public async Task<bool> TryRevokeAsync(string jti, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var added = false;
        if (expiresAt > clock.GetUtcNow() && !await db.RevokedAccessTokens.AnyAsync(t => t.Jti == jti, cancellationToken))
        {
            db.RevokedAccessTokens.Add(new RevokedAccessToken { Jti = jti, ExpiresAt = expiresAt });
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                added = true;
            }
            catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
            {
                // Someone else revoked it at the same moment.
            }
        }

        cache.Set(CacheKey(jti), true, expiresAt);
        return added;
    }

    private static string CacheKey(string jti) => "revoked-jti:" + jti;
}
