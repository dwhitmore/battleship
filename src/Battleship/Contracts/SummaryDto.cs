namespace Battleship.Contracts;

public sealed record SummaryDto(
    Guid Id,
    int BoardSize,
    int ShipCount,
    int TotalShots,
    bool NoAdjacency,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    double DurationSeconds);
