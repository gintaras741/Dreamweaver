using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dreamweaver.Api.Features.Relationships;

public sealed class RelationshipConfiguration : IEntityTypeConfiguration<Relationship>
{
    public void Configure(EntityTypeBuilder<Relationship> builder)
    {
        builder.ToTable("relationships", table =>
        {
            table.HasCheckConstraint("ck_relationships_not_self", "source_article_id <> target_article_id");
            table.HasCheckConstraint("ck_relationships_years", "end_year IS NULL OR start_year IS NULL OR end_year >= start_year");
        });

        builder.Property(r => r.Type)
            .HasConversion(type => type.Value, value => RelationshipType.FromStorage(value))
            .HasMaxLength(RelationshipType.MaxLength)
            .IsRequired();
        builder.Property(r => r.Description).HasMaxLength(Relationship.DescriptionMaxLength);

        builder.HasOne(r => r.World)
            .WithMany(w => w.Relationships)
            .HasForeignKey(r => r.WorldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.SourceArticle)
            .WithMany(a => a.OutgoingRelationships)
            .HasForeignKey(r => r.SourceArticleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.TargetArticle)
            .WithMany(a => a.IncomingRelationships)
            .HasForeignKey(r => r.TargetArticleId)
            .OnDelete(DeleteBehavior.Cascade);

        // The unique index also serves lookups by source article.
        builder.HasIndex(r => new { r.SourceArticleId, r.TargetArticleId, r.Type }).IsUnique();
        builder.HasIndex(r => r.TargetArticleId);
        builder.HasIndex(r => r.WorldId);
    }
}
