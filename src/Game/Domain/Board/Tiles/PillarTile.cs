using Game.Domain.Common;

namespace Game.Domain.Board.Tiles;

public class PillarTile : Tile
{
    public override string TileCode => "#";
    public override bool IsWalkable => false;
    public override bool BlocksPush => true;

    public PillarTile(GridPosition position) : base(position) { }

    public override Tile Clone() => new PillarTile(Position);
}