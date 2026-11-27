using Game.Domain.Board;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Ports;

namespace Game.Domain.Mechanics;

public class GameState
{
    private readonly List<Entity> _entities;

    public GridMap Map { get; private set; }
    public IReadOnlyList<Entity> Entities => _entities;
    public TurnManager TurnManager { get; }
    public GameConfig Config { get; }

    public GameState(GridMap map, IEnumerable<Entity> entities, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(config);
        config.Validate();

        Map = map;
        _entities = new List<Entity>(entities);
        Config = config;
        TurnManager = new TurnManager(config.TeamAP);
    }

    public Entity? GetAliveEntityAt(GridPosition position)
        => _entities.FirstOrDefault(e => e.IsAlive && e.Position == position);

    public Entity? GetEntityById(string entityId)
        => _entities.FirstOrDefault(e => e.Id == entityId);

    public bool IsPositionOccupied(GridPosition position)
        => GetAliveEntityAt(position) is not null;

    public IEnumerable<Entity> GetAliveEntities(TeamType team)
        => _entities.Where(e => e.IsAlive && e.Team == team);
}
