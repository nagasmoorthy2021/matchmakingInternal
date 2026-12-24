using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MatchMaking.Api;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProfileRecord> Profiles => Set<ProfileRecord>();
    public DbSet<UserAccount> Users => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var profile = modelBuilder.Entity<ProfileRecord>();
        profile.ToTable("profiles");
        profile.HasKey(x => x.Id);
        profile.Property(x => x.Id).ValueGeneratedNever();
        profile.Property(x => x.Name).IsRequired().HasMaxLength(200);
        profile.Property(x => x.Location).IsRequired().HasMaxLength(200);
        profile.Property(x => x.Interests).HasColumnType("text[]").IsRequired();
        profile.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(20);
        profile.Property(x => x.ReviewStatus).HasConversion<string>().HasMaxLength(20);
        profile.Property(x => x.SubmittedAt).HasMaxLength(100);
        profile.Property(x => x.ResumeBlobName).HasMaxLength(500);
        profile.Property(x => x.ResumeFileName).HasMaxLength(255);
        profile.Property(x => x.ResumeContentType).HasMaxLength(200);
        profile.Property(x => x.OwnerId).IsRequired();
        profile.HasIndex(x => x.OwnerId);
        profile.HasIndex(x => x.ReviewStatus);
        profile.HasIndex(x => x.Visibility);

        var user = modelBuilder.Entity<UserAccount>();
        user.ToTable("users");
        user.HasKey(x => x.Id);
        user.Property(x => x.Id).ValueGeneratedNever();
        user.Property(x => x.Name).IsRequired().HasMaxLength(200);
        user.Property(x => x.Email).IsRequired().HasMaxLength(320);
        user.Property(x => x.PasswordHash).IsRequired().HasMaxLength(128);
        user.HasIndex(x => x.Email).IsUnique();
    }
}
