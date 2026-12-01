using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Events;
using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public class MoveCommand : IGameCommand
{
    public const int MoveAPCost = 1;

    private readonly string _entityId;
    private readonly GridPosition _targetPosition;
    private GridPosition _previousPosition;
    private bool _hasExecuted;

    public MoveCommand(string entityId, GridPosition targetPosition)
    {
        if (string.IsNullOrWhiteSpace(entityId))
            throw new ArgumentException("Entity id cannot be empty.", nameof(entityId));

        _entityId = entityId;
        _targetPosition = targetPosition;
    }

    public static IReadOnlyList<GridPosition> GetReachableTiles(Entity unit, GameState state)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(state);

        var parentMap = BuildReachableParentMap(unit, state);
        return parentMap.Keys.ToList();
    }

    public static List<GridPosition>? FindPath(Entity unit, GridPosition target, GameState state)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(state);

        if (target == unit.Position || !state.Map.IsInsideBounds(target))
            return null;

        var parentMap = BuildReachableParentMap(unit, state);
        if (!parentMap.ContainsKey(target))
            return null;

        var path = new List<GridPosition>();
        var current = target;
        while (current != unit.Position)
        {
            path.Add(current);
            current = parentMap[current];
        }

        path.Reverse();
        return path;
    }

    private static Dictionary<GridPosition, GridPosition> BuildReachableParentMap(Entity unit, GameState state)
    {
        var parentMap = new Dictionary<GridPosition, GridPosition>();
        if (!unit.IsAlive || unit.Config.MoveRange <= 0)
            return parentMap;

        var visited = new HashSet<GridPosition> { unit.Position };
        var queue = new Queue<(GridPosition Position, int Distance)>();
        queue.Enqueue((unit.Position, 0));

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            if (dist >= unit.Config.MoveRange)
                continue;

            foreach (var dir in DirectionExtensions.All)
            {
                var next = current + dir;
                if (!state.Map.IsInsideBounds(next))
                    continue;

                if (visited.Contains(next))
                    continue;

                if (!state.Map.GetTile(next).IsWalkable)
                    continue;

                if (state.IsPositionOccupied(next))
                    continue;

                visited.Add(next);
                parentMap[next] = current;
                queue.Enqueue((next, dist + 1));
            }
        }

        return parentMap;
    }

    public bool CanExecute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.IsGameOver)
            return false;

        var entity = state.GetEntityById(_entityId);
        if (entity is null || !entity.IsAlive)
            return false;

        if (!state.TurnManager.CanEntityAct(entity, MoveAPCost))
            return false;

        if (_targetPosition == entity.Position)
            return false;

        if (!state.Map.IsInsideBounds(_targetPosition))
            return false;

        if (!state.Map.GetTile(_targetPosition).IsWalkable)
            return false;

        if (state.IsPositionOccupied(_targetPosition))
            return false;

        return FindPath(entity, _targetPosition, state) is not null;
    }

    public void Execute(GameState state)
    {
        if (!CanExecute(state))
            throw new InvalidOperationException("MoveCommand cannot be executed.");

        var entity = state.GetEntityById(_entityId)!;
        _previousPosition = entity.Position;
        if (!state.TurnManager.TrySpendAP(entity, MoveAPCost))
            throw new InvalidOperationException("Failed to spend AP for MoveCommand.");

        entity.MoveTo(_targetPosition);
        _hasExecuted = true;
        state.EventBus.Publish(new EntityMovedEvent(entity.Id, _previousPosition, _targetPosition));
    }

    public void Undo(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!_hasExecuted)
            return;

        var entity = state.GetEntityById(_entityId);
        if (entity is not null)
        {
            entity.MoveTo(_previousPosition);
            state.TurnManager.RefundAP(entity, MoveAPCost);
        }

        _hasExecuted = false;
    }
}
