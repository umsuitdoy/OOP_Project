using Game.Domain.Common;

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

    public abstract Tile Clone();
}
