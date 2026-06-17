using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Battleship;
using Battleship.Contracts;
using Battleship.Data;
using Battleship.Models;
using Battleship.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Battleship.Tests.Integration;

[TestFixture]
public class EndToEndGameTests
{
    private static readonly JsonSerializerOptions Json = AppJson.Options();

    private TestFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new TestFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Full_game_wins_and_persists_summary_with_correct_shot_count()
    {
        var createResp = await _client.PostAsJsonAsync("/games", new CreateGameRequest(
            BoardSize: 6,
            Fleet: new[] { new ShipDefinitionDto("Patrol", 2), new ShipDefinitionDto("Sub", 3) },
            NoAdjacency: false,
            Seed: 1234));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<CreateGameResponse>(Json))!;

        var store = _factory.Services.GetRequiredService<IGameStore>();
        var game = store.Get(created.GameId)!;
        var allShipCells = game.Ships.SelectMany(s => s.Cells).ToList();

        ShotResponse? lastShot = null;
        foreach (var cell in allShipCells)
        {
            var r = await _client.PostAsJsonAsync($"/games/{created.GameId}/shots",
                new FireShotRequest(cell.X, cell.Y));
            r.EnsureSuccessStatusCode();
            lastShot = await r.Content.ReadFromJsonAsync<ShotResponse>(Json);
        }

        Assert.That(lastShot, Is.Not.Null);
        Assert.That(lastShot!.IsWon, Is.True);
        Assert.That(lastShot.ShotsFired, Is.EqualTo(allShipCells.Count));

        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ISummaryRepository>();
        var summary = await repo.GetAsync(created.GameId);

        Assert.That(summary, Is.Not.Null);
        Assert.That(summary!.TotalShots, Is.EqualTo(allShipCells.Count));
        Assert.That(summary.ShipCount, Is.EqualTo(2));
        Assert.That(summary.BoardSize, Is.EqualTo(6));
    }

    [Test]
    public async Task OutOfBounds_shot_returns_400()
    {
        var created = await CreateDefaultGame();
        var resp = await _client.PostAsJsonAsync($"/games/{created.GameId}/shots", new FireShotRequest(99, 99));

        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Unknown_game_returns_404()
    {
        var resp = await _client.PostAsJsonAsync($"/games/{Guid.NewGuid()}/shots", new FireShotRequest(0, 0));

        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Duplicate_shot_is_idempotent()
    {
        var created = await CreateDefaultGame();
        var r1 = await _client.PostAsJsonAsync($"/games/{created.GameId}/shots", new FireShotRequest(0, 0));
        var r2 = await _client.PostAsJsonAsync($"/games/{created.GameId}/shots", new FireShotRequest(0, 0));

        r1.EnsureSuccessStatusCode();
        r2.EnsureSuccessStatusCode();

        var s1 = await r1.Content.ReadFromJsonAsync<ShotResponse>(Json);
        var s2 = await r2.Content.ReadFromJsonAsync<ShotResponse>(Json);

        Assert.That(s1!.AlreadyShot, Is.False);
        Assert.That(s2!.AlreadyShot, Is.True);
        Assert.That(s2.ShotsFired, Is.EqualTo(s1.ShotsFired));
    }

    [Test]
    public async Task GameState_hides_ships_until_won()
    {
        var created = await CreateDefaultGame();

        var resp = await _client.GetAsync($"/games/{created.GameId}");
        resp.EnsureSuccessStatusCode();

        var state = await resp.Content.ReadFromJsonAsync<GameStateResponse>(Json);

        Assert.That(state!.Ships, Is.Null);
        Assert.That(state.IsWon, Is.False);
    }

    [Test]
    public async Task Create_with_board_too_small_returns_400()
    {
        var resp = await _client.PostAsJsonAsync("/games",
            new CreateGameRequest(BoardSize: 1, Fleet: null, NoAdjacency: false, Seed: 1));

        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Create_with_too_dense_fleet_returns_400()
    {
        var resp = await _client.PostAsJsonAsync("/games", new CreateGameRequest(
            BoardSize: 3,
            Fleet: new[] { new ShipDefinitionDto("Carrier", 3), new ShipDefinitionDto("Battleship", 3) },
            NoAdjacency: true,
            Seed: 1));

        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Fire_with_missing_coordinates_returns_400()
    {
        var created = await CreateDefaultGame();
        var resp = await _client.PostAsJsonAsync($"/games/{created.GameId}/shots", new { });

        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GameState_during_play_exposes_shots()
    {
        var created = await CreateDefaultGame();
        await _client.PostAsJsonAsync($"/games/{created.GameId}/shots", new FireShotRequest(0, 0));

        var resp = await _client.GetAsync($"/games/{created.GameId}");
        resp.EnsureSuccessStatusCode();
        var state = await resp.Content.ReadFromJsonAsync<GameStateResponse>(Json);

        Assert.That(state!.Shots, Has.Count.EqualTo(1));
        Assert.That(state.Ships, Is.Null, "ship positions stay hidden mid-game");
    }

    private async Task<CreateGameResponse> CreateDefaultGame()
    {
        var resp = await _client.PostAsJsonAsync("/games",
            new CreateGameRequest(BoardSize: 10, Fleet: null, NoAdjacency: false, Seed: 1));

        resp.EnsureSuccessStatusCode();

        return (await resp.Content.ReadFromJsonAsync<CreateGameResponse>(Json))!;
    }
}

public sealed class TestFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conn.Open();
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<BattleshipDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<BattleshipDbContext>(opt => opt.UseSqlite(_conn));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _conn.Dispose();
    }
}
