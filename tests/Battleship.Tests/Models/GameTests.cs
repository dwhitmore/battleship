using Battleship.Exceptions;
using Battleship.Models;
using Battleship.Models.Enums;
using Battleship.Services.Randomness;

namespace Battleship.Tests.Models;

[TestFixture]
public class GameTests
{
    private static Game NewGame(int seed = 1, GameOptions? options = null) =>
        new(options ?? new GameOptions(), new SeededRandomProvider(seed));

    [Test]
    public void Miss_returns_miss_and_increments_shot_count()
    {
        var game = NewGame();
        var emptyCell = FindEmptyCell(game);

        var result = game.FireShot(emptyCell);

        Assert.That(result.Outcome, Is.EqualTo(ShotOutcome.Miss));
        Assert.That(result.ShotsFired, Is.EqualTo(1));
        Assert.That(result.IsWon, Is.False);
    }

    [Test]
    public void Hit_returns_hit_when_ship_not_yet_sunk()
    {
        var game = NewGame();
        var ship = game.Ships.First(s => s.Cells.Count > 1);
        var firstCell = ship.Cells.First();

        var result = game.FireShot(firstCell);

        Assert.That(result.Outcome, Is.EqualTo(ShotOutcome.Hit));
        Assert.That(result.SunkShipName, Is.Null);
    }

    [Test]
    public void Sunk_returns_sunk_and_names_ship_on_final_cell()
    {
        var game = NewGame();
        var ship = game.Ships.First();

        ShotResult? final = null;
        foreach (var c in ship.Cells)
            final = game.FireShot(c);

        Assert.That(final, Is.Not.Null);
        Assert.That(final!.Outcome, Is.EqualTo(ShotOutcome.Sunk));
        Assert.That(final.SunkShipName, Is.EqualTo(ship.Name));
    }

    [Test]
    public void Win_is_true_after_all_ships_sunk_and_shot_count_matches_total_cells()
    {
        var game = NewGame();
        var totalCells = game.Ships.Sum(s => s.Cells.Count);

        ShotResult? final = null;
        foreach (var ship in game.Ships)
            foreach (var c in ship.Cells)
                final = game.FireShot(c);

        Assert.That(final, Is.Not.Null);
        Assert.That(final!.IsWon, Is.True);
        Assert.That(final.ShotsFired, Is.EqualTo(totalCells));
        Assert.That(game.ShipsRemaining, Is.EqualTo(0));
    }

    [Test]
    public void OutOfBounds_throws()
    {
        var game = NewGame();
        Assert.Throws<OutOfBoundsException>(() => game.FireShot(new Coordinate(-1, 0)));
        Assert.Throws<OutOfBoundsException>(() => game.FireShot(new Coordinate(0, 10)));
    }

    [Test]
    public void Duplicate_shot_returns_alreadyShot_and_does_not_double_count()
    {
        var game = NewGame();
        var cell = FindEmptyCell(game);

        var first = game.FireShot(cell);
        var second = game.FireShot(cell);

        Assert.That(first.AlreadyShot, Is.False);
        Assert.That(second.AlreadyShot, Is.True);
        Assert.That(second.Outcome, Is.EqualTo(first.Outcome));
        Assert.That(game.ShotsFired, Is.EqualTo(1));
    }

    [Test]
    public void Shot_after_win_is_rejected()
    {
        var game = NewGame();
        foreach (var ship in game.Ships)
            foreach (var c in ship.Cells)
                game.FireShot(c);

        Assert.That(game.IsWon, Is.True);
        Assert.Throws<GameAlreadyWonException>(() => game.FireShot(new Coordinate(0, 0)));
    }

    [Test]
    public void JustWon_is_true_only_on_the_winning_shot()
    {
        var game = NewGame();
        var allCells = game.Ships.SelectMany(s => s.Cells).ToList();

        var justWonCount = 0;
        foreach (var c in allCells)
            if (game.FireShot(c).JustWon)
                justWonCount++;

        Assert.That(justWonCount, Is.EqualTo(1), "JustWon should fire exactly once, on the final shot");
    }

    [Test]
    public void Concurrent_shots_and_snapshots_are_thread_safe()
    {
        var game = NewGame();
        var coords = AllCoords(game.BoardSize);

        // Fire every cell on one thread while continuously snapshotting on another.
        // Enumerating the live shot/ship collections without the lock used to throw.
        Assert.DoesNotThrow(() => Parallel.Invoke(
            () =>
            {
                foreach (var c in coords)
                {
                    try { game.FireShot(c); }
                    catch (GameAlreadyWonException) { /* expected once won */ }
                }
            },
            () =>
            {
                for (var i = 0; i < 2000; i++)
                    _ = game.GetSnapshot();
            }));
    }

    private static List<Coordinate> AllCoords(int size)
    {
        var list = new List<Coordinate>(size * size);
        for (var x = 0; x < size; x++)
            for (var y = 0; y < size; y++)
                list.Add(new Coordinate(x, y));
        return list;
    }

    private static Coordinate FindEmptyCell(Game game)
    {
        var occupied = game.Ships.SelectMany(s => s.Cells).ToHashSet();
        for (var x = 0; x < game.BoardSize; x++)
            for (var y = 0; y < game.BoardSize; y++)
            {
                var c = new Coordinate(x, y);
                if (!occupied.Contains(c)) return c;
            }
        throw new InvalidOperationException("Board is fully occupied?");
    }
}
