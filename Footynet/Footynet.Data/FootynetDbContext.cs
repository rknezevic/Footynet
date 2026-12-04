using Microsoft.EntityFrameworkCore;
using Footynet.Models;
using Footynet.Data.Seed;

namespace Footynet.Data;

public class FootynetDbContext : DbContext
{
    public FootynetDbContext(DbContextOptions<FootynetDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Club> Clubs { get; set; }
    public DbSet<JobAd> JobAds { get; set; }
    public DbSet<JobApplication> JobApplications { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<County> Counties { get; set; }
    public DbSet<League> Leagues { get; set; }
    public DbSet<PlayerCareerEntry> PlayerCareerEntries { get; set; }
    public DbSet<UserPhoto> UserPhotos { get; set; }
    public DbSet<PlayerPosition> PlayerPositions { get; set; }
    public DbSet<Report> Reports { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<ClubDocument> ClubDocuments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasDiscriminator<string>("UserType")
            .HasValue<Player>("Player")
            .HasValue<Club>("Club")
            .HasValue<Admin>("Admin");

        modelBuilder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.Receiver)
            .WithMany()
            .HasForeignKey(m => m.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<JobApplication>()
            .HasIndex(ja => new { ja.PlayerId, ja.JobAdId })
            .IsUnique();

        modelBuilder.Entity<Player>(e =>
        {
            e.Property(p => p.CountyName).HasColumnName("County");
        });
        modelBuilder.Entity<Club>(e =>
        {
            e.Property(c => c.CountyName).HasColumnName("County");
        });
        modelBuilder.Entity<Player>().Property(p => p.HnsProfileUrl).HasMaxLength(HnsSemafor.MaxUrlLength);
        modelBuilder.Entity<Player>().Property(p => p.Nationality).HasMaxLength(2);

        modelBuilder.Entity<ClubDocument>(e =>
        {
            e.Property(d => d.FileName).HasMaxLength(ClubDocumentRules.MaxFileNameLength);
            e.Property(d => d.ContentType).HasMaxLength(32);
            e.HasOne<Club>().WithMany(c => c.Documents).HasForeignKey(d => d.ClubId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(d => d.ClubId);
        });

        modelBuilder.Entity<League>()
            .HasOne(l => l.County)
            .WithMany(c => c.Leagues)
            .HasForeignKey(l => l.CountyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PlayerCareerEntry>(e =>
        {
            e.Property(c => c.ClubName).HasMaxLength(100);
            e.HasOne(c => c.Player)
                .WithMany(p => p.CareerEntries)
                .HasForeignKey(c => c.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Club>().Property(c => c.Phone).HasMaxLength(30);
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.EmailConfirmationTokenHash).HasMaxLength(64);
            e.HasIndex(u => u.EmailConfirmationTokenHash);
            e.Property(u => u.PasswordResetTokenHash).HasMaxLength(64);
            e.HasIndex(u => u.PasswordResetTokenHash);
            e.Property(u => u.PreferredLanguage).HasMaxLength(5);
        });

        modelBuilder.Entity<PlayerPosition>(e =>
        {
            e.HasKey(p => new { p.PlayerId, p.Position });
            e.HasOne(p => p.Player)
                .WithMany(p => p.Positions)
                .HasForeignKey(p => p.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserPhoto>(e =>
        {
            e.HasKey(p => p.UserId);
            e.Property(p => p.ContentType).HasMaxLength(32);
            e.HasOne<User>().WithOne().HasForeignKey<UserPhoto>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Report>(e =>
        {
            e.Property(r => r.Details).HasMaxLength(1000);
            // Reports stay when a user is deactivated; users are never deleted while reports point at them
            e.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.ReportedUser).WithMany().HasForeignKey(r => r.ReportedUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => new { r.Status, r.CreatedAt });
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.Property(t => t.TokenHash).HasMaxLength(64);
            e.Property(t => t.ReplacedByHash).HasMaxLength(64);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<County>().HasData(LookupSeed.Counties);
        modelBuilder.Entity<League>().HasData(LookupSeed.Leagues);

        modelBuilder.Entity<User>().HasQueryFilter(u => u.IsActive);
        modelBuilder.Entity<JobAd>().HasQueryFilter(j => j.Club.IsActive);
    }
}