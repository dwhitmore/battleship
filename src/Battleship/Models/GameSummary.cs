namespace Battleship.Models;

public sealed class GameSummary
{
    public Guid Id { get; set; }

    public int BoardSize { get; set; }

    public int ShipCount { get; set; }

    public int TotalShots { get; set; }

    public bool NoAdjacency { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset CompletedAt { get; set; }

    public TimeSpan Duration => CompletedAt - StartedAt;
}
