using Battleship.Data;
using Battleship.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Battleship.Tests.Data;

[TestFixture]
public class SummaryRepositoryTests
{
    private SqliteConnection _conn = null!;
    private DbContextOptions<BattleshipDbContext> _opts = null!;

    [SetUp]
    public void SetUp()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();

        _opts = new DbContextOptionsBuilder<BattleshipDbContext>()
            .UseSqlite(_conn)
            .Options;

        using var ctx = new BattleshipDbContext(_opts);
        ctx.Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown() => _conn.Dispose();

    [Test]
    public async Task Persisted_summary_records_shot_count()
    {
        var id = Guid.NewGuid();
        var summary = new GameSummary
        {
            Id = id,
            BoardSize = 10,
            ShipCount = 5,
            TotalShots = 27,
            NoAdjacency = false,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            CompletedAt = DateTimeOffset.UtcNow,
        };

        await using (var ctx = new BattleshipDbContext(_opts))
        {
            var repo = new SummaryRepository(ctx);
            await repo.AddAsync(summary);
        }

        await using (var ctx = new BattleshipDbContext(_opts))
        {
            var repo = new SummaryRepository(ctx);
            var found = await repo.GetAsync(id);

            Assert.That(found, Is.Not.Null);
            Assert.That(found!.TotalShots, Is.EqualTo(27));
            Assert.That(found.ShipCount, Is.EqualTo(5));
            Assert.That(found.BoardSize, Is.EqualTo(10));
        }
    }

    [Test]
    public async Task Leaderboard_orders_by_fewest_shots()
    {
        await using (var ctx = new BattleshipDbContext(_opts))
        {
            var repo = new SummaryRepository(ctx);

            await repo.AddAsync(NewSummary(40));
            await repo.AddAsync(NewSummary(17));
            await repo.AddAsync(NewSummary(25));
        }

        await using (var ctx = new BattleshipDbContext(_opts))
        {
            var repo = new SummaryRepository(ctx);
            var list = await repo.GetLeaderboardAsync();

            Assert.That(list.Select(s => s.TotalShots), Is.EqualTo(new[] { 17, 25, 40 }));
        }
    }

    private static GameSummary NewSummary(int shots) => new()
    {
        Id = Guid.NewGuid(),
        BoardSize = 10,
        ShipCount = 5,
        TotalShots = shots,
        NoAdjacency = false,
        StartedAt = DateTimeOffset.UtcNow.AddMinutes(-1),
        CompletedAt = DateTimeOffset.UtcNow,
    };
}
