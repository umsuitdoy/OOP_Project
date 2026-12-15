using Game.Domain.Common;
using Raylib_cs;

namespace Game.Presentation;

public class InputHandler
{
    public int BoardOriginX { get; set; }
    public int BoardOriginY { get; set; }
    public int TileSize { get; set; }

    public InputHandler(int boardOriginX = 150, int boardOriginY = 80, int tileSize = 72)
    {
        if (tileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(tileSize), tileSize, "TileSize must be greater than zero.");

        BoardOriginX = boardOriginX;
        BoardOriginY = boardOriginY;
        TileSize = tileSize;
    }

    public GridPosition? TryGetClickedGridPosition(int rows, int cols)
    {
        if (!Raylib.IsMouseButtonPressed(MouseButton.Left))
            return null;

        return GetGridPositionFromScreen(Raylib.GetMouseX(), Raylib.GetMouseY(), rows, cols);
    }

    public GridPosition? GetHoveredGridPosition(int rows, int cols)
        => GetGridPositionFromScreen(Raylib.GetMouseX(), Raylib.GetMouseY(), rows, cols);

    public GridPosition? GetGridPositionFromScreen(int mouseX, int mouseY, int rows, int cols)
    {
        int localX = mouseX - BoardOriginX;
        int localY = mouseY - BoardOriginY;

        if (localX < 0 || localY < 0)
            return null;

        int col = localX / TileSize;
        int row = localY / TileSize;

        if (row >= rows || col >= cols)
            return null;

        return new GridPosition(row, col);
    }

    public bool IsToggleAbilityModePressed()
        => Raylib.IsKeyPressed(KeyboardKey.One) || Raylib.IsMouseButtonPressed(MouseButton.Right);

    public bool IsUndoPressed() => Raylib.IsKeyPressed(KeyboardKey.Z);

    public bool IsEndTurnPressed()
        => Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Enter);

    public bool IsToggleBotStrategyPressed() => Raylib.IsKeyPressed(KeyboardKey.B);

    public bool IsToggleTwoPlayerModePressed() => Raylib.IsKeyPressed(KeyboardKey.P);

    public bool IsSwitchMapPressed() => Raylib.IsKeyPressed(KeyboardKey.M);

    public string? TryGetDirectMapSelection()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.F1))
            return "map1";
        if (Raylib.IsKeyPressed(KeyboardKey.F2))
            return "map2";
        if (Raylib.IsKeyPressed(KeyboardKey.F3))
            return "map3";

        return null;
    }

    public bool IsRestartPressed() => Raylib.IsKeyPressed(KeyboardKey.R);
}
