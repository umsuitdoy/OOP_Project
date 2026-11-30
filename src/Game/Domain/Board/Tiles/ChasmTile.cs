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

        unit.TriggerRingOut();
        remainingPushDistance = 0;
        state.EventBus.Publish(new EntityRingOutEvent(unit.Id, Position));
    }

    public override Tile Clone() => new ChasmTile(Position);
}