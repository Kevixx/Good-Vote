using Backend.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Database;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<CandidateProfile> CandidateProfiles { get; set; }
    public DbSet<PoliticalParty> PoliticalParties { get; set; }
    public DbSet<Election> Elections { get; set; }
    public DbSet<CandidateElection> CandidateElections { get; set; }
    public DbSet<NewsItem> NewsItems { get; set; }
    public DbSet<NewsItemPoliticianAttachment> NewsItemPoliticianAttachments { get; set; }
    public DbSet<NewsItemReaction> NewsItemReactions { get; set; }
    public DbSet<CandidatePromise> CandidatePromises { get; set; }
    public DbSet<PromiseStatusUpdate> PromiseStatusUpdates { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Enforce a 1-to-1 relationship: A UserId can only have ONE Candidate Profile
        modelBuilder.Entity<CandidateProfile>()
            .HasIndex(c => c.UserId)
            .IsUnique();

        // Enforce a many-to-many relationship between CandidateProfile and PoliticalParty
        modelBuilder.Entity<PoliticalParty>()
            .HasMany(p => p.Members)
            .WithMany(c => c.Parties);

        // Candidate-to-Election enrollment with contested position
        modelBuilder.Entity<CandidateElection>()
            .HasIndex(ce => new { ce.CandidateProfileId, ce.ElectionId, ce.Position })
            .IsUnique();

        modelBuilder.Entity<CandidateElection>()
            .HasOne(ce => ce.CandidateProfile)
            .WithMany(c => c.ElectionRegistrations)
            .HasForeignKey(ce => ce.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CandidateElection>()
            .HasOne(ce => ce.Election)
            .WithMany(e => e.CandidateRegistrations)
            .HasForeignKey(ce => ce.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        // News & Political Action ledger
        modelBuilder.Entity<NewsItem>()
            .HasIndex(n => new { n.SourceName, n.ExternalSourceId })
            .IsUnique();

        modelBuilder.Entity<NewsItem>()
            .HasOne(n => n.CandidateProfile)
            .WithMany()
            .HasForeignKey(n => n.CandidateProfileId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<NewsItem>()
            .HasOne(n => n.Election)
            .WithMany()
            .HasForeignKey(n => n.ElectionId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<NewsItemPoliticianAttachment>()
            .HasIndex(a => new { a.NewsItemId, a.CandidateProfileId })
            .IsUnique();

        modelBuilder.Entity<NewsItemPoliticianAttachment>()
            .HasOne(a => a.NewsItem)
            .WithMany(n => n.PoliticianAttachments)
            .HasForeignKey(a => a.NewsItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<NewsItemPoliticianAttachment>()
            .HasOne(a => a.CandidateProfile)
            .WithMany()
            .HasForeignKey(a => a.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<NewsItemReaction>()
            .HasIndex(r => new { r.NewsItemId, r.CandidateProfileId })
            .IsUnique();

        modelBuilder.Entity<NewsItemReaction>()
            .HasOne(r => r.NewsItem)
            .WithMany(n => n.Reactions)
            .HasForeignKey(r => r.NewsItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<NewsItemReaction>()
            .HasOne(r => r.CandidateProfile)
            .WithMany()
            .HasForeignKey(r => r.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        // Itemized Candidate Promises & Append-Only Status Audit History
        modelBuilder.Entity<CandidatePromise>()
            .HasOne(p => p.CandidateProfile)
            .WithMany()
            .HasForeignKey(p => p.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CandidatePromise>()
            .HasOne(p => p.Election)
            .WithMany()
            .HasForeignKey(p => p.ElectionId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<PromiseStatusUpdate>()
            .HasOne(u => u.CandidatePromise)
            .WithMany(p => p.StatusHistory)
            .HasForeignKey(u => u.CandidatePromiseId)
            .OnDelete(DeleteBehavior.Cascade);

        // ISO/IEC 27001 Immutable Audit Trail indexes
        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => a.TimestampUtc);

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => a.ActorUserId);
    }
}
