namespace Game.Domain.Common;

public readonly record struct GridPosition(int Row, int Col)
{
    public GridPosition Offset(Direction direction, int steps = 1)
    {
        var (dRow, dCol) = direction.ToOffset();
        return new GridPosition(Row + dRow * steps, Col + dCol * steps);
    }

    public static GridPosition operator +(GridPosition pos, Direction direction)
        => pos.Offset(direction, 1);

    public int ManhattanDistanceTo(GridPosition other)
        => Math.Abs(Row - other.Row) + Math.Abs(Col - other.Col);

    public override string ToString() => $"({Row}, {Col})";
}
