using Game.Domain.Board.Tiles;
using Game.Domain.Common;

namespace Game.Domain.Board;

public class GridMap
{
    private readonly Tile[,] _tiles;

    internal int TerrainRevision { get; private set; }
    public int Rows { get; }
    public int Cols { get; }

    public GridMap(int rows, int cols)
    {
        if (rows <= 0)
            throw new ArgumentOutOfRangeException(nameof(rows), rows, "Rows must be greater than zero.");
        if (cols <= 0)
            throw new ArgumentOutOfRangeException(nameof(cols), cols, "Cols must be greater than zero.");

        Rows = rows;
        Cols = cols;
        _tiles = new Tile[rows, cols];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                _tiles[r, c] = new NormalTile(new GridPosition(r, c));
            }
        }
    }

    public bool IsInsideBounds(GridPosition position)
        => position.Row >= 0 && position.Row < Rows && position.Col >= 0 && position.Col < Cols;

    public Tile GetTile(GridPosition position)
    {
        if (!IsInsideBounds(position))
            throw new ArgumentOutOfRangeException(nameof(position), position, $"Position {position} is outside the {Rows}x{Cols} grid.");

        return _tiles[position.Row, position.Col];
    }

    public void SetTile(GridPosition position, Tile tile)
    {
        if (!IsInsideBounds(position))
            throw new ArgumentOutOfRangeException(nameof(position), position, $"Position {position} is outside the {Rows}x{Cols} grid.");

        ArgumentNullException.ThrowIfNull(tile);

        if (tile.Position != position)
            throw new ArgumentException($"Tile position {tile.Position} does not match target position {position}.", nameof(tile));

        if (GetTile(position).TileCode != tile.TileCode)
            TerrainRevision++;

        _tiles[position.Row, position.Col] = tile;
    }

    public GridMap Clone()
    {
        var copy = new GridMap(Rows, Cols) { TerrainRevision = TerrainRevision };
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                copy._tiles[r, c] = _tiles[r, c].Clone();
            }
        }

        return copy;
    }
}
