using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Auth;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Data;

/// <summary>
/// The single EF Core context. IdentityUserContext adds the users table plus the claims, logins and
/// tokens tables (used later for external logins and 2FA). We don't use Identity's role tables:
/// a user has exactly one role, stored on the user.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider clock)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<World> Worlds => Set<World>();

    public DbSet<Article> Articles => Set<Article>();

    public DbSet<Relationship> Relationships => Set<Relationship>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<RevokedAccessToken> RevokedAccessTokens => Set<RevokedAccessToken>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Shorter names than Identity's AspNetUser* defaults.
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>().ToTable("user_tokens");
    }

    /// <summary>
    /// Fills CreatedAt / UpdatedAt. Values that were set explicitly on new entities are kept,
    /// which lets the seed data have realistic, staggered timestamps.
    /// </summary>
    private void SetTimestamps()
    {
        var now = clock.GetUtcNow();
        foreach (var entry in ChangeTracker.Entries())
        {
            switch (entry.State)
            {
                case EntityState.Added when entry.Entity is IAuditable auditable:
                    if (auditable.CreatedAt == default)
                    {
                        auditable.CreatedAt = now;
                    }

                    if (auditable.UpdatedAt == default)
                    {
                        auditable.UpdatedAt = auditable.CreatedAt;
                    }

                    break;
                case EntityState.Modified when entry.Entity is IAuditable auditable:
                    auditable.UpdatedAt = now;
                    break;
                case EntityState.Added when entry.Entity is AppUser user && user.CreatedAt == default:
                    user.CreatedAt = now;
                    break;
            }
        }
    }
}
