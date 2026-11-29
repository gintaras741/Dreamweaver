using Dreamweaver.Api.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dreamweaver.Api.Features.Worlds;

public sealed class WorldConfiguration : IEntityTypeConfiguration<World>
{
    public void Configure(EntityTypeBuilder<World> builder)
    {
        builder.ToTable("worlds");

        builder.Property(w => w.Name).HasMaxLength(World.NameMaxLength).IsRequired();
        builder.Property(w => w.Summary).HasMaxLength(World.SummaryMaxLength).IsRequired();
        builder.Property(w => w.Description).HasMaxLength(World.DescriptionMaxLength);
        builder.Property(w => w.Genre).HasMaxLength(World.GenreMaxLength);
        builder.Property(w => w.Visibility).HasConversion<string>().HasMaxLength(16);
        builder.Property(w => w.AccentColor).HasMaxLength(7).IsRequired();
        builder.Property(w => w.CoverImageUrl).HasMaxLength(ImageUrls.MaxLength);

        // Deleting a user deletes their worlds (and, through the cascades below them, everything inside).
        builder.HasOne(w => w.Owner)
            .WithMany()
            .HasForeignKey(w => w.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(w => w.OwnerId);
        builder.HasIndex(w => new { w.Visibility, w.UpdatedAt });
    }
}
