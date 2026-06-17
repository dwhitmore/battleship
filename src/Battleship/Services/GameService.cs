using Battleship.Data;
using Battleship.Exceptions;
using Battleship.Models;
using Battleship.Services.Randomness;

namespace Battleship.Services;

/// <summary>
/// Cooridinates the in-memory game store, RNG, and summary persistence.
/// </summary>
public interface IGameService
{
    Game Create(GameOptions options, int? seed);

    GameSnapshot GetSnapshot(Guid id);

    Task<ShotResult> FireAsync(Guid id, Coordinate target, CancellationToken ct = default);
}

public sealed class GameService : IGameService
{
    private readonly IGameStore _games;

    private readonly IRandomProviderFactory _rngFactory;

    private readonly ISummaryRepository _summaries;

    private readonly TimeProvider _clock;

    public GameService(
        IGameStore games,
        IRandomProviderFactory rngFactory,
        ISummaryRepository summaries,
        TimeProvider clock)
    {
        _games = games;
        _rngFactory = rngFactory;
        _summaries = summaries;
        _clock = clock;
    }

    public Game Create(GameOptions options, int? seed)
    {
        var rng = _rngFactory.Create(seed);

        var game = new Game(options, rng, _clock);
        _games.Add(game);

        return game;
    }

    public GameSnapshot GetSnapshot(Guid id) => GetGame(id).GetSnapshot();

    public async Task<ShotResult> FireAsync(Guid id, Coordinate target, CancellationToken ct = default)
    {
        var game = GetGame(id);
        var result = game.FireShot(target);

        if (result.JustWon)
        {
            var summary = new GameSummary
            {
                Id = game.Id,
                BoardSize = game.BoardSize,
                ShipCount = game.Ships.Count,
                TotalShots = result.ShotsFired,
                NoAdjacency = game.NoAdjacency,
                StartedAt = game.CreatedAt,
                CompletedAt = game.CompletedAt ?? _clock.GetUtcNow(),
            };
            await _summaries.AddAsync(summary, ct);
        }

        return result;
    }

    private Game GetGame(Guid id) => _games.Get(id) ?? throw new GameNotFoundException(id);
}
