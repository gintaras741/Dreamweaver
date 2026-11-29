using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Users;

namespace Dreamweaver.Api.Features.Worlds;

public enum WorldVisibility
{
    Private,
    Public,
}

public sealed class World : IAuditable
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 100;
    public const int SummaryMaxLength = 300;
    public const int DescriptionMaxLength = 5000;
    public const int GenreMaxLength = 50;
    public const string DefaultAccentColor = "#7A2E2E";

    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public AppUser Owner { get; set; } = null!;

    public string Name { get; set; } = "";

    public string Summary { get; set; } = "";

    public string? Description { get; set; }

    public string? Genre { get; set; }

    public WorldVisibility Visibility { get; set; } = WorldVisibility.Private;

    public string AccentColor { get; set; } = DefaultAccentColor;

    public string? CoverImageUrl { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<Article> Articles { get; set; } = [];

    public List<Relationship> Relationships { get; set; } = [];
}
