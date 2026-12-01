using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Events;
using Game.Domain.Mechanics;

namespace Game.Domain.Board.Tiles;

public class ChasmTile : Tile
{
    public override string TileCode => "O";
    public override bool IsWalkable => false;
    public override bool BlocksPush => false;

    public ChasmTile(GridPosition position) : base(position) { }

    public override void OnUnitPushedInto(Entity unit, GameState state, ref int remainingPushDistance)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(state);

        remainingPushDistance = 0;
        FallIntoChasm(unit, state, result: null);
    }

    public override void OnUnitStoppedOn(
        Entity unit,
        GameState state,
        PushResolutionResult? result = null)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(state);

        FallIntoChasm(unit, state, result);
    }

    private void FallIntoChasm(Entity unit, GameState state, PushResolutionResult? result)
    {
        if (!unit.IsAlive)
            return;

        unit.TriggerRingOut();
        if (result is not null && !result.RingedOutEntityIds.Contains(unit.Id))
        {
            result.RingedOutEntityIds.Add(unit.Id);
        }

        state.EventBus.Publish(new EntityRingOutEvent(unit.Id, Position));
    }

    public override Tile Clone() => new ChasmTile(Position);
}