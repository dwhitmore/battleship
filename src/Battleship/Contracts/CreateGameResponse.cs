namespace Battleship.Contracts;

public sealed record CreateGameResponse(Guid GameId, int BoardSize, int ShipCount, bool NoAdjacency);
