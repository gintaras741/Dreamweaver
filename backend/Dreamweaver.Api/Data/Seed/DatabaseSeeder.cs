using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Dreamweaver.Api.Data.Seed;

public sealed class SeedOptions
{
    public const string Section = "Seed";

    /// <summary>Seed demo data at startup when the database has no users.</summary>
    public bool Enabled { get; set; }

    public string? AdminPassword { get; set; }

    public string? MiraPassword { get; set; }

    public string? TomasPassword { get; set; }
}

/// <summary>Creates the demo accounts and worlds. Only runs against an empty database.</summary>
public sealed class DatabaseSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    IOptions<SeedOptions> options,
    TimeProvider clock)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var seed = options.Value;
        await CreateUserAsync(SeedIds.Admin, "admin@dreamweaver.dev", "Admin", UserRole.Admin, seed.AdminPassword, nameof(seed.AdminPassword));
        await CreateUserAsync(SeedIds.Mira, "mira@dreamweaver.dev", "Mira Kalnienė", UserRole.Member, seed.MiraPassword, nameof(seed.MiraPassword));
        await CreateUserAsync(SeedIds.Tomas, "tomas@dreamweaver.dev", "Tomas Rėklaitis", UserRole.Member, seed.TomasPassword, nameof(seed.TomasPassword));

        // Oldest world first, so the timestamps look like a real editing history.
        SeedWorld[] worlds = [SmallWorldsSeed.Saltglass, SmallWorldsSeed.Thornbury, SmallWorldsSeed.HollowStars, SmallWorldsSeed.DrownedArchive, ValderiaSeed.World];
        var time = clock.GetUtcNow().AddDays(-60);

        foreach (var seedWorld in worlds)
        {
            time = time.AddDays(2);
            AddWorld(seedWorld, ref time);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private void AddWorld(SeedWorld seed, ref DateTimeOffset time)
    {
        var world = new World
        {
            Id = seed.Id,
            OwnerId = seed.OwnerId,
            Name = seed.Name,
            Summary = seed.Summary,
            Description = seed.Description,
            Genre = seed.Genre,
            Visibility = seed.Visibility,
            AccentColor = seed.AccentColor,
            CoverImageUrl = $"/images/seed/{seed.Slug}.jpg",
            CreatedAt = time,
            UpdatedAt = time,
        };
        db.Worlds.Add(world);

        var articleIds = new Dictionary<string, Guid>();
        foreach (var a in seed.Articles)
        {
            time = time.AddHours(5);
            var id = a.Id ?? SeedIds.For($"{seed.Slug}/{a.Key}");
            articleIds[a.Key] = id;
            db.Articles.Add(new Article
            {
                Id = id,
                WorldId = seed.Id,
                Title = a.Title,
                NormalizedTitle = Article.NormalizeTitle(a.Title),
                Type = a.Type,
                Summary = a.Summary,
                Content = a.Content,
                StartYear = a.StartYear,
                EndYear = a.EndYear,
                Tags = [.. a.Tags],
                CoverImageUrl = a.HasCover ? $"/images/seed/{seed.Slug}-{a.Key}.jpg" : null,
                CreatedAt = time,
                UpdatedAt = time,
            });
        }

        foreach (var r in seed.Relationships)
        {
            time = time.AddMinutes(20);
            db.Relationships.Add(new Relationship
            {
                Id = SeedIds.For($"{seed.Slug}/{r.Source}/{r.Type}/{r.Target}"),
                WorldId = seed.Id,
                SourceArticleId = articleIds[r.Source],
                TargetArticleId = articleIds[r.Target],
                Type = RelationshipType.Create(r.Type),
                Description = r.Description,
                StartYear = r.StartYear,
                EndYear = r.EndYear,
                CreatedAt = time,
                UpdatedAt = time,
            });
        }

        world.UpdatedAt = time;
    }

    private async Task CreateUserAsync(Guid id, string email, string displayName, UserRole role, string? password, string settingName)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"Seed:{settingName} is not set. Add Seed__{settingName} to your .env file.");
        }

        var user = new AppUser
        {
            Id = id,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            Role = role,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not create seed user {email}: {errors}");
        }
    }
}
