using DotaStats.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Persistence;

public class DotaStatsDbContext : DbContext
{
    public DotaStatsDbContext(DbContextOptions<DotaStatsDbContext> options) : base(options)
    {
    }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Hero> Heroes => Set<Hero>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();
    public DbSet<PlayerMatchSummary> PlayerMatchSummaries => Set<PlayerMatchSummary>();
    public DbSet<PlayerSyncState> PlayerSyncStates => Set<PlayerSyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("Player");
            entity.HasKey(p => p.AccountId);
            entity.Property(p => p.AccountId).ValueGeneratedNever();
            entity.Property(p => p.SteamId64).HasColumnType("varchar(20)").HasMaxLength(20);
            entity.HasIndex(p => p.SteamId64).IsUnique().HasFilter("[SteamId64] IS NOT NULL");
        });

        modelBuilder.Entity<Hero>(entity =>
        {
            entity.ToTable("Heroes");
            entity.HasKey(h => h.HeroId);
            entity.Property(h => h.HeroId).ValueGeneratedNever();
            entity.Property(h => h.InternalName).IsRequired();
            entity.Property(h => h.LocalizedName).IsRequired();
        });

        modelBuilder.Entity<Match>(entity =>
        {
            entity.ToTable("Matches");
            entity.HasKey(m => m.MatchId);
            entity.Property(m => m.MatchId).ValueGeneratedNever();
            entity.Property(m => m.DataStatus).IsRequired();
        });

        modelBuilder.Entity<MatchPlayer>(entity =>
        {
            entity.ToTable("MatchPlayers");
            entity.HasKey(p => new { p.MatchId, p.PlayerSlot });
            entity.HasOne(p => p.Match).WithMany(m => m.MatchPlayers)
                .HasForeignKey(p => p.MatchId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Player).WithMany(p => p.MatchPlayers)
                .HasForeignKey(p => p.AccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Hero).WithMany(h => h.MatchPlayers)
                .HasForeignKey(p => p.HeroId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PlayerMatchSummary>(entity =>
        {
            entity.ToTable("PlayerMatchSummaries");
            entity.HasKey(summary => summary.AccountId);
            entity.Property(summary => summary.AccountId).ValueGeneratedNever();
            entity.Ignore(summary => summary.TotalMatches);
            entity.HasOne(summary => summary.Player).WithOne(player => player.MatchSummary)
                .HasForeignKey<PlayerMatchSummary>(summary => summary.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayerSyncState>(entity =>
        {
            entity.ToTable("PlayerSyncStates");
            entity.HasKey(s => s.AccountId);
            entity.Property(s => s.AccountId).ValueGeneratedNever();
            entity.Property(s => s.Status).IsRequired();
            entity.HasOne(s => s.Player).WithOne(p => p.SyncState)
                .HasForeignKey<PlayerSyncState>(s => s.AccountId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

