using Dreamweaver.Api.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dreamweaver.Api.Features.Articles;

public sealed class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("articles", table =>
            table.HasCheckConstraint("ck_articles_years", "end_year IS NULL OR start_year IS NULL OR end_year >= start_year"));

        builder.Property(a => a.Title).HasMaxLength(Article.TitleMaxLength).IsRequired();
        builder.Property(a => a.NormalizedTitle).HasMaxLength(Article.TitleMaxLength).IsRequired();
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.Summary).HasMaxLength(Article.SummaryMaxLength);
        builder.Property(a => a.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(a => a.Tags).HasColumnType("text[]");
        builder.Property(a => a.CoverImageUrl).HasMaxLength(ImageUrls.MaxLength);

        builder.HasOne(a => a.World)
            .WithMany(w => w.Articles)
            .HasForeignKey(a => a.WorldId)
            .OnDelete(DeleteBehavior.Cascade);

        // Titles are unique per world, ignoring case.
        builder.HasIndex(a => new { a.WorldId, a.NormalizedTitle }).IsUnique();
        builder.HasIndex(a => new { a.WorldId, a.Type });
        builder.HasIndex(a => a.Tags).HasMethod("gin");
    }
}
