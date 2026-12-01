namespace Game.Domain.Common;

public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

public static class DirectionExtensions
{
    public static IReadOnlyList<Direction> All { get; } =
    [
        Direction.Up,
        Direction.Down,
        Direction.Left,
        Direction.Right
    ];

    public static (int dRow, int dCol) ToOffset(this Direction direction) => direction switch
    {
        Direction.Up => (-1, 0),
        Direction.Down => (1, 0),
        Direction.Left => (0, -1),
        Direction.Right => (0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported direction.")
    };

    public static Direction Opposite(this Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported direction.")
    };

    public static Direction? TryGetCardinalDirection(GridPosition from, GridPosition to)
    {
        if (from.Row == to.Row)
        {
            if (to.Col > from.Col)
                return Direction.Right;
            if (to.Col < from.Col)
                return Direction.Left;
            return null;
        }

        if (from.Col == to.Col)
        {
            if (to.Row > from.Row)
                return Direction.Down;
            if (to.Row < from.Row)
                return Direction.Up;
            return null;
        }

        return null;
    }

    public static Direction? FromDelta(GridPosition from, GridPosition to)
    {
        int dRow = to.Row - from.Row;
        int dCol = to.Col - from.Col;

        if (dRow == 0 && dCol == 0)
            return null;

        if (Math.Abs(dRow) >= Math.Abs(dCol))
            return dRow > 0 ? Direction.Down : Direction.Up;

        return dCol > 0 ? Direction.Right : Direction.Left;
    }
}
