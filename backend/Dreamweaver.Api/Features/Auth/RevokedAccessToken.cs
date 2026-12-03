using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>
/// An access token (by its jti) that must no longer be accepted, e.g. after logout.
/// Kept until the token would have expired anyway, then removed by <see cref="TokenCleanupService"/>.
/// Also used to make 2FA challenge tokens single-use.
/// </summary>
public sealed class RevokedAccessToken
{
    public string Jti { get; set; } = "";

    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class RevokedAccessTokenConfiguration : IEntityTypeConfiguration<RevokedAccessToken>
{
    public void Configure(EntityTypeBuilder<RevokedAccessToken> builder)
    {
        builder.ToTable("revoked_access_tokens");
        builder.HasKey(t => t.Jti);
        builder.Property(t => t.Jti).HasMaxLength(64);
        builder.HasIndex(t => t.ExpiresAt);
    }
}
