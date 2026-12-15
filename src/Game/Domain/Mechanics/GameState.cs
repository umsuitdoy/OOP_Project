using Game.Domain.Board;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Events;
using Game.Domain.Ports;

namespace Game.Domain.Mechanics;

public class GameState
{
    private static readonly WinConditionChecker WinChecker = new();
    private readonly List<Entity> _entities;

    private (long HP, int Terrain) _turnStart;
    public int TurnsWithoutProgress { get; private set; }

    public GridMap Map { get; private set; }
    public IReadOnlyList<Entity> Entities => _entities;
    public TurnManager TurnManager { get; }
    public GameConfig Config { get; }
    public GameEventBus EventBus { get; }
    public bool IsGameOver { get; private set; }
    public MatchResult MatchResult { get; private set; } = MatchResult.Ongoing;
    public TeamType? Winner { get; private set; }

    public GameState(GridMap map, IEnumerable<Entity> entities, GameConfig config, GameEventBus? eventBus = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(config);
        config.Validate();

        Map = map;
        _entities = new List<Entity>(entities);
        Config = config;
        TurnManager = new TurnManager(config.TeamAP, config.StunnedAPReduction);
        EventBus = eventBus ?? new GameEventBus();
        _turnStart = MeasureProgress();
    }

    // HP only decreases, and a ring-out also sets HP to zero.
    private (long HP, int Terrain) MeasureProgress()
        => (_entities.Sum(e => (long)e.CurrentHP), Map.TerrainRevision);

    internal void FinishTurn()
    {
        var current = MeasureProgress();
        TurnsWithoutProgress = current == _turnStart ? TurnsWithoutProgress + 1 : 0;
        _turnStart = current;
        CheckWinCondition();
    }

    public Entity? GetAliveEntityAt(GridPosition position)
        => _entities.FirstOrDefault(e => e.IsAlive && e.Position == position);

    public Entity? GetEntityById(string entityId)
        => _entities.FirstOrDefault(e => e.Id == entityId);

    public bool IsPositionOccupied(GridPosition position)
        => GetAliveEntityAt(position) is not null;

    public IEnumerable<Entity> GetAliveEntities(TeamType team)
        => _entities.Where(e => e.IsAlive && e.Team == team);

    public MatchResult CheckWinCondition()
    {
        MatchResult = WinChecker.Evaluate(this);
        IsGameOver = MatchResult != MatchResult.Ongoing;
        Winner = MatchResult switch
        {
            MatchResult.PlayerWin => TeamType.Player,
            MatchResult.EnemyWin => TeamType.Enemy,
            _ => null
        };
        return MatchResult;
    }

    public GameStateSnapshot CreateSnapshot()
    {
        var entitySnapshots = _entities.Select(e => new EntitySnapshot(
            e.Id,
            e.Position,
            e.CurrentHP,
            e.APUsedThisTurn,
            e.IsRingedOut,
            e.IsStunned,
            e.IsAnchored,
            e.HasUsedAbilityThisTurn
            )).ToList();
        return new GameStateSnapshot(
            Map.Clone(),
            entitySnapshots,
            TurnManager.CurrentTeam,
            TurnManager.RemainingTeamAP,
            TurnManager.TurnNumber,
            IsGameOver,
            MatchResult,
            Winner,
            TurnsWithoutProgress,
            _turnStart);
    }

    public void Restore(GameStateSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Map = snapshot.MapClone.Clone();

        var snapshotById = snapshot.EntitySnapshots.ToDictionary(s => s.Id);
        foreach (var entity in _entities)
        {
            if (snapshotById.TryGetValue(entity.Id, out var entitySnapshot))
            {
                entity.RestoreFromSnapshot(entitySnapshot);
            }
        }

        TurnManager.Restore(snapshot.CurrentTeam, snapshot.RemainingTeamAP, snapshot.TurnNumber);
        IsGameOver = snapshot.IsGameOver;
        MatchResult = snapshot.MatchResult;
        Winner = snapshot.Winner;
        TurnsWithoutProgress = snapshot.TurnsWithoutProgress;
        _turnStart = snapshot.TurnStart ?? MeasureProgress();
    }
}
