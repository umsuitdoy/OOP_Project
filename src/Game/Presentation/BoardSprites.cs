using System.Numerics;
using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Infrastructure;
using Raylib_cs;

namespace Game.Presentation;

public sealed class BoardSprites : IDisposable
{
    private const int FrameSize = 32;
    private const int IdleFrames = 4;
    private const int ChasmFrames = 4;
    private const int StaticTiles = 4;
    private const int UnitTypes = 3;
    private Texture2D _tiles;
    private Texture2D _units;

    public BoardSprites(AssetPathResolver paths)
    {
        _tiles = LoadSheet(paths.GetSpritePath("tiles.png"), StaticTiles + ChasmFrames, 1);
        _units = LoadSheet(paths.GetSpritePath("units.png"), IdleFrames, UnitTypes * 2);
    }

    public void DrawTile(Tile tile, int x, int y, int size)
    {
        int frame = tile switch
        {
            CrackedTile => 2,
            PillarTile => 3,
            ChasmTile => StaticTiles + ((int)(Raylib.GetTime() * 5) + tile.Position.Row + tile.Position.Col) % ChasmFrames,
            _ => (tile.Position.Row + tile.Position.Col) % 2
        };

        if (_tiles.Id != 0)
        {
            DrawFrame(_tiles, frame, 0, x, y, size);
            return;
        }

        Color fill = tile switch
        {
            PillarTile => Color.DarkGray,
            ChasmTile => Color.Black,
            CrackedTile => Color.Brown,
            _ => Color.LightGray
        };
        Raylib.DrawRectangle(x, y, size, size, fill);
        Raylib.DrawRectangleLines(x, y, size, size, Color.Gray);
    }

    public bool TryDrawUnit(Entity unit, int x, int y, int size)
    {
        int row = unit.Config.TypeCode switch
        {
            "e1" => 0,
            "e2" => 1,
            "e3" => 2,
            _ => -1
        };
        if (_units.Id == 0 || row < 0)
            return false;

        if (unit.Team == TeamType.Enemy)
            row += UnitTypes;

        int frame = ((int)(Raylib.GetTime() * 6) + row) % IdleFrames;
        Raylib.DrawEllipse(x + size / 2, y + size * 9 / 10, size * .4f, size * .09f,
            new Color(16, 14, 41, 115));
        DrawFrame(_units, frame, row, x, y, size);
        return true;
    }

    private static void DrawFrame(Texture2D sheet, int frame, int row, int x, int y, int size)
    {
        var source = new Rectangle(frame * FrameSize, row * FrameSize, FrameSize, FrameSize);
        Raylib.DrawTexturePro(sheet, source, new Rectangle(x, y, size, size), Vector2.Zero, 0, Color.White);
    }

    private static Texture2D LoadSheet(string path, int columns, int rows)
    {
        if (!File.Exists(path))
            return default;

        var texture = Raylib.LoadTexture(path);
        if (texture.Id == 0)
            return default;
        if (texture.Width != columns * FrameSize || texture.Height != rows * FrameSize)
        {
            Raylib.UnloadTexture(texture);
            return default;
        }

        Raylib.SetTextureFilter(texture, TextureFilter.Point);
        return texture;
    }

    public void Dispose()
    {
        if (_tiles.Id != 0)
            Raylib.UnloadTexture(_tiles);
        if (_units.Id != 0)
            Raylib.UnloadTexture(_units);
        _tiles = _units = default;
    }
}
