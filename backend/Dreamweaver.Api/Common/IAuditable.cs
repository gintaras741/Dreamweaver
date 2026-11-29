namespace Dreamweaver.Api.Common;

/// <summary>Entities with timestamps that AppDbContext fills in on save.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }

    DateTimeOffset UpdatedAt { get; set; }
}
