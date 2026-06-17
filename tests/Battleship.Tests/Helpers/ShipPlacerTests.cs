using Battleship.Exceptions;
using Battleship.Helpers;
using Battleship.Models;
using Battleship.Services.Randomness;

namespace Battleship.Tests.Helpers;

[TestFixture]
public class ShipPlacerTests
{
    [Test]
    public void Places_all_ships_in_bounds_and_non_overlapping()
    {
        var rng = new SeededRandomProvider(seed: 42);
        var options = new GameOptions();

        var ships = ShipPlacementHelper.Place(options, rng);

        Assert.That(ships, Has.Count.EqualTo(ShipDefinition.Standard.Count));

        var allCells = ships.SelectMany(s => s.Cells).ToList();
        Assert.That(allCells.Distinct().Count(), Is.EqualTo(allCells.Count), "No overlap");
        Assert.That(allCells.All(c => c.X is >= 0 and < 10 && c.Y is >= 0 and < 10), "All in bounds");
    }

    [Test]
    public void Same_seed_yields_same_placement()
    {
        var rngA = new SeededRandomProvider(seed: 7);
        var rngB = new SeededRandomProvider(seed: 7);

        var a = ShipPlacementHelper.Place(new GameOptions(), rngA);
        var b = ShipPlacementHelper.Place(new GameOptions(), rngB);

        for (var i = 0; i < a.Count; i++)
            Assert.That(b[i].Cells, Is.EquivalentTo(a[i].Cells), $"Ship {i} cells differ");
    }

    [Test]
    public void Different_seeds_yield_different_placements()
    {
        var a = ShipPlacementHelper.Place(new GameOptions(), new SeededRandomProvider(seed: 1));
        var b = ShipPlacementHelper.Place(new GameOptions(), new SeededRandomProvider(seed: 2));

        bool anyDifferent = false;
        for (var i = 0; i < a.Count; i++)
            if (!a[i].Cells.SetEquals(b[i].Cells)) { anyDifferent = true; break; }

        Assert.That(anyDifferent, Is.True);
    }

    [Test]
    public void Ships_are_straight_lines_when_placed()
    {
        var ships = ShipPlacementHelper.Place(new GameOptions(), new SeededRandomProvider(seed: 99));
        foreach (var ship in ships)
        {
            var cells = ship.Cells.ToList();
            var sameX = cells.All(c => c.X == cells[0].X);
            var sameY = cells.All(c => c.Y == cells[0].Y);
            Assert.That(sameX || sameY, Is.True, $"Ship '{ship.Name}' is not straight: {string.Join(",", cells)}");
        }
    }

    [Test]
    public void NoAdjacency_disallows_ships_touching_each_other()
    {
        var options = new GameOptions(NoAdjacency: true);
        var ships = ShipPlacementHelper.Place(options, new SeededRandomProvider(seed: 12345));

        for (var i = 0; i < ships.Count; i++)
        for (var j = i + 1; j < ships.Count; j++)
        {
            foreach (var a in ships[i].Cells)
            foreach (var b in ships[j].Cells)
            {
                var dx = Math.Abs(a.X - b.X);
                var dy = Math.Abs(a.Y - b.Y);
                Assert.That(dx > 1 || dy > 1, Is.True,
                    $"Ships '{ships[i].Name}' and '{ships[j].Name}' touch at {a} and {b}");
            }
        }
    }

    [Test]
    public void Throws_when_ship_is_longer_than_board()
    {
        var options = new GameOptions(
            BoardSize: 4,
            Fleet: new[] { new ShipDefinition("Carrier", 5) });
        Assert.Throws<InvalidGameOptionsException>(() => ShipPlacementHelper.Place(options, new SeededRandomProvider(1)));
    }

    [Test]
    public void Throws_when_board_too_small()
    {
        var options = new GameOptions(BoardSize: 1);
        Assert.Throws<InvalidGameOptionsException>(() => ShipPlacementHelper.Place(options, new SeededRandomProvider(1)));
    }

    [Test]
    public void Allows_board_exactly_the_size_of_the_longest_ship()
    {
        // Boundary: size == longest ship is valid (a length-3 ship on a 3x3 board).
        var options = new GameOptions(
            BoardSize: 3,
            Fleet: new[] { new ShipDefinition("Cruiser", 3) });

        var ships = ShipPlacementHelper.Place(options, new SeededRandomProvider(1));

        Assert.That(ships, Has.Count.EqualTo(1));
        Assert.That(ships[0].Cells, Has.Count.EqualTo(3));
    }

    [Test]
    public void Throws_when_fleet_too_dense_for_board()
    {
        // Each length-2 ship fits a 2x2 board (so the size check passes), but with
        // no-adjacency the first ship blocks every remaining cell, leaving nowhere
        // for the second
        var options = new GameOptions(
            BoardSize: 2,
            Fleet: new[] { new ShipDefinition("A", 2), new ShipDefinition("B", 2) },
            NoAdjacency: true);

        Assert.Throws<InvalidGameOptionsException>(() => ShipPlacementHelper.Place(options, new SeededRandomProvider(1)));
    }

    [Test]
    public void Throws_when_fleet_is_empty()
    {
        var options = new GameOptions(Fleet: Array.Empty<ShipDefinition>());

        Assert.Throws<InvalidGameOptionsException>(() => ShipPlacementHelper.Place(options, new SeededRandomProvider(1)));
    }

    [Test]
    public void Places_single_cell_ship()
    {
        var options = new GameOptions(
            BoardSize: 5,
            Fleet: new[] { new ShipDefinition("Buoy", 1) });

        var ships = ShipPlacementHelper.Place(options, new SeededRandomProvider(3));

        Assert.That(ships, Has.Count.EqualTo(1));
        Assert.That(ships[0].Cells, Has.Count.EqualTo(1));

        var cell = ships[0].Cells.Single();
        Assert.That(cell.X is >= 0 and < 5 && cell.Y is >= 0 and < 5, Is.True);
    }
}
