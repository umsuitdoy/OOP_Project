using Game.Domain.Common;

namespace Game.Domain.Board.Tiles;

public class ChasmTile : Tile
{
    public override string TileCode => "O";
    public override bool IsWalkable => false;
    public override bool BlocksPush => false;

    public ChasmTile(GridPosition position) : base(position) { }

    public override Tile Clone() => new ChasmTile(Position);
}