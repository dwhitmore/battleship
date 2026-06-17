using Battleship.Contracts;
using Battleship.Data;
using Microsoft.AspNetCore.Mvc;

namespace Battleship.Controllers;

[ApiController]
[Route("summaries")]
public sealed class SummariesController : ControllerBase
{
    private readonly ISummaryRepository _summaryRepository;

    public SummariesController(ISummaryRepository summaryRepository)
    {
        _summaryRepository = summaryRepository;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SummaryDto>>> List([FromQuery] int take = 50, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);

        var rows = await _summaryRepository.GetLeaderboardAsync(take, ct);

        var dtos = rows.Select(r => new SummaryDto(
                r.Id, r.BoardSize, r.ShipCount, r.TotalShots, r.NoAdjacency,
                r.StartedAt, r.CompletedAt, r.Duration.TotalSeconds))
            .ToList();

        return Ok(dtos);
    }
}
