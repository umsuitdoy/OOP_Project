using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;

namespace Game.Domain.Board.Tiles;

public abstract class Tile
{
    public GridPosition Position { get; }
    public abstract string TileCode { get; }
    public abstract bool IsWalkable { get; }
    public abstract bool BlocksPush { get; }

    protected Tile(GridPosition position)
    {
        Position = position;
    }

    public virtual void OnUnitPushedInto(Entity unit, GameState state, ref int remainingPushDistance)
    {
    }

    public virtual void OnUnitStoppedOn(
        Entity unit,
        GameState state,
        PushResolutionResult? result = null)
    {
    }

    public abstract Tile Clone();
}
