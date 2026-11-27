using Game.Domain.Common;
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

    public bool CanExecute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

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

        return entity.Position.ManhattanDistanceTo(_targetPosition) <= entity.Config.MoveRange;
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
