using Game.Domain.Common;

namespace Game.Domain.Board.Tiles;

public class NormalTile : Tile
{
    public override string TileCode => ".";
    public override bool IsWalkable => true;
    public override bool BlocksPush => false;

    public NormalTile(GridPosition position) : base(position) { }

    public override Tile Clone() => new NormalTile(Position);
}