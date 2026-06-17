using Battleship.Exceptions;
using Battleship.Helpers;
using Battleship.Models.Enums;
using Battleship.Services.Randomness;

namespace Battleship.Models;

public sealed class Game
{
    private readonly object _lock = new();

    private readonly Dictionary<Coordinate, ShotRecord> _shots = new();

    private readonly TimeProvider _clock;

    private int _sunkCount;

    public Guid Id { get; }

    public int BoardSize { get; }

    public bool NoAdjacency { get; }

    public IReadOnlyList<Ship> Ships { get; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset? CompletedAt { get; private set; }

    // NOTE: The following properties internal as they are not thread-safe and
    // only exist to simplify unit tests

    internal int ShotsFired => _shots.Count;

    internal int ShipsRemaining => Ships.Count - _sunkCount;

    internal bool IsWon => _sunkCount == Ships.Count;

    public Game(GameOptions options, IRandomProvider rng, TimeProvider? clock = null)
        : this(Guid.NewGuid(), options, rng, clock) { }

    internal Game(Guid id, GameOptions options, IRandomProvider rng, TimeProvider? clock = null)
    {
        Id = id;
        BoardSize = options.BoardSize;
        NoAdjacency = options.NoAdjacency;
        Ships = ShipPlacementHelper.Place(options, rng);
        _clock = clock ?? TimeProvider.System;
        CreatedAt = _clock.GetUtcNow();
    }

    public ShotResult FireShot(Coordinate c)
    {
        lock (_lock)
        {
            if (c.X < 0 || c.X >= BoardSize || c.Y < 0 || c.Y >= BoardSize)
                throw new OutOfBoundsException(c, BoardSize);

            if (IsWon)
                throw new GameAlreadyWonException(Id);

            if (_shots.TryGetValue(c, out var prior))
            {
                return new ShotResult(
                    prior.Outcome,
                    prior.SunkShipName,
                    _shots.Count,
                    ShipsRemaining,
                    IsWon: false,
                    AlreadyShot: true,
                    JustWon: false,
                    SunkShipsSoFar: SunkShipNames());
            }

            string? sunkName = null;
            var outcome = ShotOutcome.Miss;

            foreach (var ship in Ships)
            {
                if (ship.RegisterHit(c))
                {
                    outcome = ship.IsSunk ? ShotOutcome.Sunk : ShotOutcome.Hit;
                    if (ship.IsSunk)
                    {
                        sunkName = ship.Name;
                        _sunkCount++;
                    }
                    break;
                }
            }

            _shots[c] = new ShotRecord(c, outcome, sunkName);

            var won = IsWon;
            if (won)
                CompletedAt = _clock.GetUtcNow();

            return new ShotResult(
                outcome,
                sunkName,
                _shots.Count,
                ShipsRemaining,
                IsWon: won,
                AlreadyShot: false,
                JustWon: won,
                SunkShipsSoFar: SunkShipNames());
        }
    }

    /// <summary>
    /// Returns an immutable snapshot of public game state. Taken under the game
    /// lock so callers never enumerate the live shot/ship collections.
    /// Ship positions are included only once the game is won.
    /// </summary>
    public GameSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            var shots = _shots.Values.ToList();
            var won = IsWon;

            IReadOnlyList<ShipPlacement>? ships = won
                ? Ships.Select(s => new ShipPlacement(s.Name, s.Cells.ToList())).ToList()
                : null;

            return new GameSnapshot(
                Id,
                BoardSize,
                ShipsRemaining,
                _shots.Count,
                won,
                shots,
                SunkShipNames(),
                ships);
        }
    }

    private IReadOnlyList<string> SunkShipNames() =>
        Ships.Where(s => s.IsSunk).Select(s => s.Name).ToList();
}
