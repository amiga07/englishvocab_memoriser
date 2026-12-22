using EnglishVocab.Core;
using Microsoft.EntityFrameworkCore;

namespace EnglishVocab.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Capture> Captures => Set<Capture>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("app_users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.TelegramUserId).HasColumnName("telegram_user_id");
            entity.Property(user => user.FirstName).HasColumnName("first_name").IsRequired();
            entity.Property(user => user.LastName).HasColumnName("last_name");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
            entity.HasIndex(user => user.TelegramUserId).IsUnique();
        });

        modelBuilder.Entity<Capture>(entity =>
        {
            entity.ToTable("captures");
            entity.HasKey(capture => capture.Id);
            entity.Property(capture => capture.Id).HasColumnName("id");
            entity.Property(capture => capture.UserId).HasColumnName("user_id");
            entity.Property(capture => capture.TelegramUpdateId).HasColumnName("telegram_update_id");
            entity.Property(capture => capture.OriginalText).HasColumnName("original_text");
            entity.Property(capture => capture.TelegramFileId).HasColumnName("telegram_file_id");
            entity.Property(capture => capture.Kind).HasColumnName("kind").HasConversion<string>();
            entity.Property(capture => capture.Status).HasColumnName("status").HasConversion<string>();
            entity.Property(capture => capture.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
            entity.HasIndex(capture => capture.TelegramUpdateId).IsUnique();
            entity.HasIndex(capture => new { capture.UserId, capture.CreatedAt });
            entity.HasOne<AppUser>().WithMany().HasForeignKey(capture => capture.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
