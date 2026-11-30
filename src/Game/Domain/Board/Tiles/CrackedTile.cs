using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Events;
using Game.Domain.Mechanics;

namespace Game.Domain.Board.Tiles;

public class CrackedTile : Tile
{
    public override string TileCode => "X";
    public override bool IsWalkable => true;
    public override bool BlocksPush => false;

    public CrackedTile(GridPosition position) : base(position) { }

    public override void OnUnitPushedInto(Entity unit, GameState state, ref int remainingPushDistance)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(state);

        state.Map.SetTile(Position, new ChasmTile(Position));
        state.EventBus.Publish(new TileChangedEvent(Position, TileCode, "O"));

        if (remainingPushDistance == 0)
        {
            unit.TriggerRingOut();
            state.EventBus.Publish(new EntityRingOutEvent(unit.Id, Position));
        }
    }

    public override Tile Clone() => new CrackedTile(Position);
}
