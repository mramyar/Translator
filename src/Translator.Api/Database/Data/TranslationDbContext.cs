using Microsoft.EntityFrameworkCore;
using Translator.Api.Entities;

namespace Translator.Api.Data;

public class TranslationDbContext : DbContext
{
    public TranslationDbContext(DbContextOptions<TranslationDbContext> options) : base(options)
    {
    }

    public DbSet<TranslationRecord> Translations => Set<TranslationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TranslationRecord>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.OriginalText)
                .IsRequired()
                .HasMaxLength(5000);

            entity.Property(x => x.TranslatedText)
                .IsRequired()
                .HasMaxLength(10000);

            entity.Property(x => x.SourceLanguage)
                .IsRequired()
                .HasMaxLength(10);

            entity.Property(x => x.TargetLanguage)
                .IsRequired()
                .HasMaxLength(10);

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.CreatedAtUtc);
        });
    }
}