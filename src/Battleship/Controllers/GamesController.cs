using Battleship.Contracts;
using Battleship.Models;
using Battleship.Services;
using Microsoft.AspNetCore.Mvc;

namespace Battleship.Controllers;

[ApiController]
[Route("games")]
public sealed class GamesController : ControllerBase
{
    private readonly IGameService _gamesService;

    public GamesController(IGameService gamesService)
    {
        _gamesService = gamesService;
    }

    [HttpPost]
    public ActionResult<CreateGameResponse> Create([FromBody] CreateGameRequest? request)
    {
        var fleet = request?.Fleet?.Select(f => f.ToDomain()).ToList();

        var options = new GameOptions(
            BoardSize: request?.BoardSize ?? 10,
            Fleet: fleet is { Count: > 0 } ? fleet : null,
            NoAdjacency: request?.NoAdjacency ?? false);

        var game = _gamesService.Create(options, request?.Seed);

        return Ok(new CreateGameResponse(game.Id, game.BoardSize, game.Ships.Count, game.NoAdjacency));
    }

    [HttpGet("{id:guid}")]
    public ActionResult<GameStateResponse> Get(Guid id)
    {
        var snapshot = _gamesService.GetSnapshot(id);

        return Ok(MapState(snapshot));
    }

    [HttpPost("{id:guid}/shots")]
    public async Task<ActionResult<ShotResponse>> Fire(Guid id, [FromBody] FireShotRequest request, CancellationToken ct)
    {
        var result = await _gamesService.FireAsync(id, new Coordinate(request.X!.Value, request.Y!.Value), ct);

        return Ok(new ShotResponse(
            result.Outcome,
            result.SunkShipName,
            result.ShotsFired,
            result.ShipsRemaining,
            result.IsWon,
            result.AlreadyShot,
            result.SunkShipsSoFar));
    }

    private static GameStateResponse MapState(GameSnapshot snapshot)
    {
        var shots = snapshot.Shots
            .Select(s => new CellStateDto(s.Coordinate.X, s.Coordinate.Y, s.Outcome, s.SunkShipName))
            .ToList();

        IReadOnlyList<ShipPositionDto>? ships = snapshot.Ships?
            .Select(s => new ShipPositionDto(s.Name, s.Cells.Select(c => new[] { c.X, c.Y }).ToList()))
            .ToList();

        return new GameStateResponse(
            snapshot.Id,
            snapshot.BoardSize,
            snapshot.ShipsRemaining,
            snapshot.ShotsFired,
            snapshot.IsWon,
            shots,
            snapshot.SunkShips,
            ships);
    }
}
