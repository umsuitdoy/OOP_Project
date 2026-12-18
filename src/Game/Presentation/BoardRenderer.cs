using System.Numerics;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Raylib_cs;

namespace Game.Presentation;

public class BoardRenderer
{
    private readonly UiFont? _uiFont;
    private int _originX;
    private int _originY;
    private int _tileSize;

    public BoardRenderer(int boardOriginX = 24, int boardOriginY = 24, int tileSize = 72, UiFont? uiFont = null)
    {
        _uiFont = uiFont;
        SetBoardLayout(boardOriginX, boardOriginY, tileSize);
    }

    public void SetBoardLayout(int originX, int originY, int tileSize)
    {
        if (tileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(tileSize), tileSize, "TileSize must be greater than zero.");

        _originX = originX;
        _originY = originY;
        _tileSize = tileSize;
    }

    public void Draw(
        BoardSprites sprites,
        GameState state,
        Entity? selectedEntity,
        bool isAbilityMode = false,
        PushResolutionResult? preview = null,
        MatchResult matchResult = MatchResult.Ongoing)
    {
        ArgumentNullException.ThrowIfNull(state);

        for (int r = 0; r < state.Map.Rows; r++)
        {
            for (int c = 0; c < state.Map.Cols; c++)
            {
                var tile = state.Map.GetTile(new GridPosition(r, c));
                sprites.DrawTile(tile, _originX + c * _tileSize, _originY + r * _tileSize, _tileSize);
            }
        }

        if (matchResult == MatchResult.Ongoing && !state.IsGameOver && selectedEntity is not null)
            DrawTargets(state, selectedEntity, isAbilityMode);

        foreach (var entity in state.Entities)
        {
            if (entity.IsAlive)
                DrawUnit(sprites, entity, entity == selectedEntity, isAbilityMode, state.Config.StunnedAPReduction);
        }

        if (preview is not null)
            DrawPreview(state, preview);
    }

    private void DrawTargets(GameState state, Entity unit, bool abilityMode)
    {
        if (!abilityMode)
        {
            if (state.TurnManager.CanEntityAct(unit, MoveCommand.MoveAPCost))
            {
                foreach (var pos in MoveCommand.GetReachableTiles(unit, state))
                    Highlight(pos, new Color(52, 245, 139, 125));
            }
            return;
        }

        var ability = unit.PrimaryAbility;
        if (ability is null || !state.TurnManager.CanEntityUseAbility(unit, ability.APCost))
            return;

        for (int r = 0; r < state.Map.Rows; r++)
        {
            for (int c = 0; c < state.Map.Cols; c++)
            {
                var pos = new GridPosition(r, c);
                if (ability.CanTarget(state, unit, pos))
                    Highlight(pos, new Color(255, 125, 42, 145));
            }
        }
    }

    private void Highlight(GridPosition pos, Color color)
    {
        int x = _originX + pos.Col * _tileSize;
        int y = _originY + pos.Row * _tileSize;
        Raylib.DrawRectangle(x + 1, y + 1, _tileSize - 2, _tileSize - 2, color);
    }

    private void DrawUnit(BoardSprites sprites, Entity unit, bool selected, bool abilityMode, int stunReduction)
    {
        int x = _originX + unit.Position.Col * _tileSize;
        int y = _originY + unit.Position.Row * _tileSize;
        int pad = Math.Max(3, _tileSize / 18);
        if (selected)
        {
            var rect = new Rectangle(x + 1, y + 1, _tileSize - 2, _tileSize - 2);
            Raylib.DrawRectangleLinesEx(rect, pad - 1, abilityMode ? Color.Orange : Color.Yellow);
        }

        int size = _tileSize * 4 / 5;
        int cx = x + _tileSize / 2;
        if (!sprites.TryDrawUnit(unit, cx - size / 2, y + pad, size))
        {
            var color = unit.Team == TeamType.Player ? Color.Blue : Color.Red;
            Raylib.DrawCircle(cx, y + size / 2 + pad, size / 3f, color);
            int fontSize = Math.Max(12, size / 3);
            string code = unit.Config.TypeCode;
            DrawText(code, cx - MeasureText(code, fontSize) / 2, y + (size - fontSize) / 2 + pad, fontSize, Color.White);
        }

        int barWidth = _tileSize - 4 * pad;
        int hpWidth = barWidth * 2 / 3;
        int barY = y + _tileSize - pad * 2 - 1;
        int barX = x + 2 * pad;
        int maxAp = unit.GetEffectiveMaxAP(stunReduction);
        DrawSegments(barX, barY, hpWidth, pad, unit.CurrentHP, unit.Config.MaxHP, new Color(92, 245, 161, 255));
        DrawSegments(barX + hpWidth + 2, barY, barWidth - hpWidth - 2, pad, maxAp - unit.APUsedThisTurn, maxAp, Color.Gold);

        if (unit.IsStunned)
            DrawStatus("STUN", x + pad, y + pad, Color.Gold);
        if (unit.IsAnchored)
            DrawStatus("ANCHOR", x + pad, barY - Math.Max(10, _tileSize / 6) - 4, Color.SkyBlue);
    }

    private static void DrawSegments(int x, int y, int width, int height, int value, int max, Color color)
    {
        Raylib.DrawRectangle(x - 1, y - 1, width + 2, height + 2, new Color(20, 22, 43, 255));
        for (int i = 0; i < max; i++)
        {
            int left = i * width / max;
            int right = (i + 1) * width / max;
            Raylib.DrawRectangle(x + left, y, right - left - 1, height, i < value ? color : Color.DarkGray);
        }
    }

    private void DrawStatus(string text, int x, int y, Color color)
    {
        int size = Math.Max(10, _tileSize / 6);
        Raylib.DrawRectangle(x, y, MeasureText(text, size) + 4, size + 2, new Color(20, 22, 43, 235));
        DrawText(text, x + 2, y + 1, size, color);
    }

    private void DrawPreview(GameState state, PushResolutionResult preview)
    {
        foreach (var step in preview.Steps)
        {
            Vector2 from = GetTileCenter(step.From);
            Vector2 to = GetTileCenter(step.To);
            DrawArrow(from, to, Color.Gold);
        }

        bool hasStun = preview.StunnedEntityIds.Count > 0;
        foreach (var impactPos in preview.CollisionPositions)
        {
            Vector2 center = GetTileCenter(impactPos);
            float half = _tileSize * 0.22f;

            Raylib.DrawCircleLines((int)center.X, (int)center.Y, half + 4f, Color.Orange);
            Raylib.DrawLineEx(
                new Vector2(center.X - half, center.Y - half),
                new Vector2(center.X + half, center.Y + half),
                3f,
                Color.Red);
            Raylib.DrawLineEx(
                new Vector2(center.X + half, center.Y - half),
                new Vector2(center.X - half, center.Y + half),
                3f,
                Color.Red);

            string label = hasStun ? "-1 HP STUN" : "-1 HP";
            int textWidth = MeasureText(label, 13);
            DrawText(label, (int)center.X - textWidth / 2, (int)center.Y - (int)half - 17, 13, Color.Gold);
        }

        foreach (string ringedOutId in preview.RingedOutEntityIds)
        {
            GridPosition? markerPos = preview.Steps.LastOrDefault(s => s.EntityId == ringedOutId)?.To
                ?? state.GetEntityById(ringedOutId)?.Position;

            if (markerPos is null)
                continue;

            Vector2 center = GetTileCenter(markerPos.Value);
            const string ringOutText = "RING-OUT!";
            int textWidth = MeasureText(ringOutText, 14);
            int padX = 6;
            int boxX = (int)center.X - textWidth / 2 - padX;
            int boxY = (int)center.Y - 11;
            Raylib.DrawRectangle(boxX, boxY, textWidth + padX * 2, 22, new Color(170, 20, 20, 230));
            Raylib.DrawRectangleLines(boxX, boxY, textWidth + padX * 2, 22, Color.Gold);
            DrawText(ringOutText, boxX + padX, boxY + 4, 14, Color.Gold);
        }
    }

    private void DrawText(string text, int x, int y, int fontSize, Color color)
    {
        if (_uiFont is not null)
            _uiFont.DrawText(text, x, y, fontSize, color);
        else
            Raylib.DrawText(text, x, y, fontSize, color);
    }

    private int MeasureText(string text, int fontSize)
        => _uiFont is not null ? _uiFont.MeasureText(text, fontSize) : Raylib.MeasureText(text, fontSize);

    private Vector2 GetTileCenter(GridPosition pos)
    {
        float cx = _originX + pos.Col * _tileSize + _tileSize / 2f;
        float cy = _originY + pos.Row * _tileSize + _tileSize / 2f;
        return new Vector2(cx, cy);
    }

    private static void DrawArrow(Vector2 from, Vector2 to, Color color)
    {
        Raylib.DrawLineEx(from, to, 4f, color);

        Vector2 delta = to - from;
        float length = delta.Length();
        if (length < 1f)
            return;

        Vector2 dir = delta / length;
        Vector2 perp = new(-dir.Y, dir.X);

        const float headLength = 12f;
        const float headWidth = 7f;
        Vector2 tip = to;
        Vector2 left = tip - dir * headLength + perp * headWidth;
        Vector2 right = tip - dir * headLength - perp * headWidth;

        Raylib.DrawTriangle(tip, right, left, color);
        Raylib.DrawLineEx(tip, left, 3f, color);
        Raylib.DrawLineEx(tip, right, 3f, color);
    }
}
