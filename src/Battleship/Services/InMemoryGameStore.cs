using System.Collections.Concurrent;
using Battleship.Models;

namespace Battleship.Services;

public interface IGameStore
{
    void Add(Game game);

    Game? Get(Guid id);
}

/// <summary>
/// In memory store for active games
/// </summary>
public sealed class InMemoryGameStore : IGameStore
{
    private readonly ConcurrentDictionary<Guid, Game> _games = new();

    public void Add(Game game)
    {
        if (!_games.TryAdd(game.Id, game))
            throw new InvalidOperationException($"A game with id {game.Id} already exists.");
    }

    public Game? Get(Guid id) => _games.TryGetValue(id, out var g) ? g : null;
}
