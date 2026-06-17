using Battleship.Exceptions;
using Battleship.Models;
using Battleship.Models.Enums;
using Battleship.Services.Randomness;

namespace Battleship.Helpers;

/// <summary>
/// Randomly places the fleet on the square board.
/// Strategy is to pick a random orientation and origin for each ship, and keep retrying
/// until the cells don't collide with anything already placed.
/// Note: The <see cref="IRandomProvider"/> makes placement deterministic when seeded to enable testing.
/// </summary>
public static class ShipPlacementHelper
{
    // Safety check - How many random positions to try for a single ship before
    // declaring the fleet too dense for the board.
    private const int MaxAttemptsPerShip = 500;

    public static IReadOnlyList<Ship> Place(GameOptions options, IRandomProvider rng)
    {
        var size = options.BoardSize;
        var fleet = options.EffectiveFleet;

        if (fleet.Count == 0)
            throw new InvalidGameOptionsException("Fleet must contain at least one ship.");

        if (fleet.Any(def => def.Length < 1))
            throw new InvalidGameOptionsException("Every ship must be at least one cell long.");

        var longestShipLength = fleet.Max(def => def.Length);
        if (size < longestShipLength)
            throw new InvalidGameOptionsException($"Board size {size} is too small for the fleet; the longest ship is {longestShipLength} cells.");

        // Cells unavailable to future ships
        // Default: Cells already occupied
        // No Adjacency: Also includes the ring around each placed ship, so ships can't touch
        var blockedCells = new HashSet<Coordinate>();

        var ships = new List<Ship>();

        foreach (var ship in fleet)
        {
            var cells = TryPlace(ship.Length, size, blockedCells, rng)
                ?? throw new InvalidGameOptionsException($"Unable to place ship '{ship.Name}' after {MaxAttemptsPerShip} attempts. Fleet may be too dense for the board.");

            ships.Add(new Ship(ship.Name, cells));

            Block(blockedCells, cells, size, options.NoAdjacency);
        }

        return ships;
    }

    /// <summary>
    /// Repeatedly picks a random orientation and in-bounds origin until it finds a
    /// run of <paramref name="length"/> cells clear of <paramref name="blocked"/>.
    /// Returns the cells, or null if no free spot turned up within the attempt budget.
    /// </summary>
    private static IReadOnlyList<Coordinate>? TryPlace(int length, int size, HashSet<Coordinate> blocked, IRandomProvider rng)
    {
        for (var attempt = 0; attempt < MaxAttemptsPerShip; attempt++)
        {
            var orientation = rng.Next(2) == 0 ? Orientation.Horizontal : Orientation.Vertical;
            var horizontal = orientation == Orientation.Horizontal;

            // The ship spans `length` cells along its axis and 1 across it, so the
            // origin must leave room for the whole ship to stay on the board.
            var x = rng.Next(size - (horizontal ? length : 1) + 1);
            var y = rng.Next(size - (horizontal ? 1 : length) + 1);

            var cells = BuildCells(x, y, length, orientation);
            if (!cells.Any(blocked.Contains))
                return cells;
        }

        return null;
    }

    /// <summary>
    /// Marks a placed ship's cells as taken, plus the surrounding ring when no-adjacency is on.
    /// </summary>
    private static void Block(HashSet<Coordinate> blocked, IReadOnlyList<Coordinate> cells, int size, bool noAdjacency)
    {
        foreach (var c in cells)
        {
            blocked.Add(c);

            if (noAdjacency)
            {
                foreach (var neighbor in Neighborhood(c, size))
                    blocked.Add(neighbor);
            }
        }
    }

    /// <summary>
    /// Builds the ship's cells from its origin, stepping along the chosen orientation.
    /// </summary>
    private static List<Coordinate> BuildCells(int x, int y, int length, Orientation orientation)
    {
        var cells = new List<Coordinate>(length);
        for (var i = 0; i < length; i++)
        {
            cells.Add(orientation == Orientation.Horizontal
                ? new Coordinate(x + i, y)
                : new Coordinate(x, y + i));
        }
        return cells;
    }

    /// <summary>
    /// The in-bounds cells of the 3x3 block centered on <paramref name="c"/>.
    /// </summary>
    private static IEnumerable<Coordinate> Neighborhood(Coordinate c, int size)
    {
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
        {
            var nx = c.X + dx;
            var ny = c.Y + dy;
            if (nx >= 0 && nx < size && ny >= 0 && ny < size)
                yield return new Coordinate(nx, ny);
        }
    }
}
