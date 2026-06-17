using Battleship.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Battleship.Data;

public sealed class BattleshipDbContext : DbContext
{
    public BattleshipDbContext(DbContextOptions<BattleshipDbContext> options) : base(options) { }

    public DbSet<GameSummary> GameSummaries => Set<GameSummary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite can't sort DateTimeOffset natively — store as ticks so ORDER BY works.
        var dtoConverter = new ValueConverter<DateTimeOffset, long>(
            v => v.UtcTicks,
            v => new DateTimeOffset(v, TimeSpan.Zero));

        modelBuilder.Entity<GameSummary>(e =>
        {
            e.ToTable("GameSummaries");
            e.HasKey(x => x.Id);
            e.Property(x => x.BoardSize).IsRequired();
            e.Property(x => x.ShipCount).IsRequired();
            e.Property(x => x.TotalShots).IsRequired();
            e.Property(x => x.NoAdjacency).IsRequired();
            e.Property(x => x.StartedAt).HasConversion(dtoConverter).IsRequired();
            e.Property(x => x.CompletedAt).HasConversion(dtoConverter).IsRequired();
            e.Ignore(x => x.Duration);
        });
    }
}
