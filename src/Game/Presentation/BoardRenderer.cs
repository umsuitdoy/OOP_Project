using System.Numerics;
using Game.Domain.Board.Tiles;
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
        GameState state,
        Entity? selectedEntity,
        bool isAbilityMode = false,
        PushResolutionResult? preview = null,
        MatchResult matchResult = MatchResult.Ongoing)
    {
        ArgumentNullException.ThrowIfNull(state);

        // 1. Tiles + 2. Move / Ability Highlights
        for (int r = 0; r < state.Map.Rows; r++)
        {
            for (int c = 0; c < state.Map.Cols; c++)
            {
                var pos = new GridPosition(r, c);
                var tile = state.Map.GetTile(pos);
                int x = _originX + c * _tileSize;
                int y = _originY + r * _tileSize;

                Color fillColor = tile switch
                {
                    NormalTile => Color.LightGray,
                    PillarTile => Color.DarkGray,
                    ChasmTile => new Color(20, 20, 35, 255),
                    CrackedTile => new Color(155, 118, 83, 255),
                    _ => Color.LightGray
                };

                Raylib.DrawRectangle(x, y, _tileSize, _tileSize, fillColor);

                if (tile is PillarTile)
                {
                    int inset = _tileSize / 5;
                    Raylib.DrawRectangle(x + inset, y + inset, _tileSize - inset * 2, _tileSize - inset * 2, Color.Gray);
                }
                else if (tile is CrackedTile)
                {
                    var crackColor = new Color(65, 45, 30, 255);
                    Raylib.DrawLineEx(new Vector2(x + 8, y + 10), new Vector2(x + _tileSize / 2f, y + _tileSize / 2f), 2f, crackColor);
                    Raylib.DrawLineEx(new Vector2(x + _tileSize / 2f, y + _tileSize / 2f), new Vector2(x + _tileSize - 10, y + _tileSize - 8), 2f, crackColor);
                    Raylib.DrawLineEx(new Vector2(x + _tileSize - 12, y + 14), new Vector2(x + _tileSize / 2f - 4, y + _tileSize / 2f + 6), 2f, crackColor);
                }

                Raylib.DrawRectangleLines(x, y, _tileSize, _tileSize, Color.Gray);

                if (matchResult == MatchResult.Ongoing && selectedEntity is not null)
                {
                    if (isAbilityMode)
                    {
                        var ability = selectedEntity.PrimaryAbility;
                        if (ability is not null
                            && state.TurnManager.CanEntityUseAbility(selectedEntity, ability.APCost)
                            && ability.CanTarget(state, selectedEntity, pos))
                        {
                            Raylib.DrawRectangle(x, y, _tileSize, _tileSize, new Color(235, 110, 60, 110));
                        }
                    }
                    else if (new MoveCommand(selectedEntity.Id, pos).CanExecute(state))
                    {
                        Raylib.DrawRectangle(x, y, _tileSize, _tileSize, new Color(80, 200, 120, 90));
                    }
                }
            }
        }

        // 3. Alive Entities
        foreach (var entity in state.Entities.Where(e => e.IsAlive))
        {
            int x = _originX + entity.Position.Col * _tileSize;
            int y = _originY + entity.Position.Row * _tileSize;
            int cx = x + _tileSize / 2;
            int cy = y + _tileSize / 2;
            float radius = _tileSize * 0.34f;

            Color teamColor = entity.Team == TeamType.Player ? Color.Blue : Color.Red;
            Raylib.DrawCircle(cx, cy, radius, teamColor);

            if (entity == selectedEntity)
            {
                Color selectColor = isAbilityMode ? Color.Orange : Color.Yellow;
                Raylib.DrawCircleLines(cx, cy, radius + 4f, selectColor);
                Raylib.DrawCircleLines(cx, cy, radius + 3f, selectColor);
            }

            float scale = _tileSize / 72f;
            int codeSize = Math.Clamp((int)MathF.Round(15 * scale), 12, 26);
            int hpSize = Math.Clamp((int)MathF.Round(13 * scale), 10, 22);
            int apSize = Math.Clamp((int)MathF.Round(12 * scale), 9, 20);
            int tagSize = Math.Clamp((int)MathF.Round(11 * scale), 9, 18);

            string codeText = entity.Config.TypeCode;
            int codeWidth = MeasureText(codeText, codeSize);
            DrawText(codeText, cx - codeWidth / 2, cy - (int)MathF.Round(20 * scale), codeSize, Color.White);

            string hpText = $"HP:{entity.CurrentHP}";
            int hpWidth = MeasureText(hpText, hpSize);
            DrawText(hpText, cx - hpWidth / 2, cy - (int)MathF.Round(3 * scale), hpSize, Color.White);

            string apText = $"AP:{entity.APUsedThisTurn}/{entity.GetEffectiveMaxAP(state.Config.StunnedAPReduction)}";
            int apWidth = MeasureText(apText, apSize);
            DrawText(apText, cx - apWidth / 2, cy + (int)MathF.Round(12 * scale), apSize, Color.Yellow);

            if (entity.IsStunned)
            {
                DrawText("STUN", x + 4, y + 3, tagSize, Color.Gold);
            }

            if (entity.IsAnchored)
            {
                DrawText("ANCHOR", x + 4, y + _tileSize - tagSize - 3, tagSize, Color.SkyBlue);
            }
        }

        // 4. Push Preview Overlay
        if (preview is not null)
        {
            DrawPreview(state, preview);
        }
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
