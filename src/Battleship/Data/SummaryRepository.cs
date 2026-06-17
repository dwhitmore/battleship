using Battleship.Models;
using Microsoft.EntityFrameworkCore;

namespace Battleship.Data;

public interface ISummaryRepository
{
    Task AddAsync(GameSummary summary, CancellationToken ct = default);

    Task<IReadOnlyList<GameSummary>> GetLeaderboardAsync(int take = 50, CancellationToken ct = default);

    Task<GameSummary?> GetAsync(Guid id, CancellationToken ct = default);
}

public sealed class SummaryRepository : ISummaryRepository
{
    private readonly BattleshipDbContext _db;

    public SummaryRepository(BattleshipDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(GameSummary summary, CancellationToken ct = default)
    {
        _db.GameSummaries.Add(summary);

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<GameSummary>> GetLeaderboardAsync(int take = 50, CancellationToken ct = default)
    {
        return await _db.GameSummaries
            .OrderBy(s => s.TotalShots)
            .ThenBy(s => s.CompletedAt)
            .Take(take)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<GameSummary?> GetAsync(Guid id, CancellationToken ct = default) =>
        _db.GameSummaries.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
}
