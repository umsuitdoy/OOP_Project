using Game.Domain.Board.Tiles;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Raylib_cs;

namespace Game.Presentation;

public class BoardRenderer
{
    private readonly int _originX;
    private readonly int _originY;
    private readonly int _tileSize;

    public BoardRenderer(int boardOriginX = 150, int boardOriginY = 80, int tileSize = 72)
    {
        if (tileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(tileSize), tileSize, "TileSize must be greater than zero.");

        _originX = boardOriginX;
        _originY = boardOriginY;
        _tileSize = tileSize;
    }

    public void Draw(
        GameState state,
        Entity? selectedEntity,
        bool isAbilityMode = false,
        MatchResult matchResult = MatchResult.Ongoing,
        string? botName = null)
    {
        ArgumentNullException.ThrowIfNull(state);

        string modeText = isAbilityMode ? "ABILITY" : "MOVE";
        string abilityText = selectedEntity?.PrimaryAbility is not null
            ? $" | Ability: {selectedEntity.PrimaryAbility.Name}"
            : string.Empty;
        string botText = string.IsNullOrWhiteSpace(botName)
            ? string.Empty
            : $" | Bot: {botName}";

        string statusText =
            $"Turn {state.TurnManager.TurnNumber} | Team: {state.TurnManager.CurrentTeam} | " +
            $"AP: {state.TurnManager.RemainingTeamAP}/{state.TurnManager.MaxTeamAP} | Mode: {modeText}{abilityText}{botText}";
        Raylib.DrawText(statusText, 20, 16, 17, Color.RayWhite);
        Raylib.DrawText("[1/Right-Click] Ability  [Z] Undo  [Space] End Turn  [B] Switch Bot  [R] Restart", 20, 42, 15, Color.LightGray);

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
                    Raylib.DrawLine(x + 8, y + 10, x + _tileSize / 2, y + _tileSize / 2, crackColor);
                    Raylib.DrawLine(x + _tileSize / 2, y + _tileSize / 2, x + _tileSize - 10, y + _tileSize - 8, crackColor);
                    Raylib.DrawLine(x + _tileSize - 12, y + 14, x + _tileSize / 2 - 4, y + _tileSize / 2 + 6, crackColor);
                }

                Raylib.DrawRectangleLines(x, y, _tileSize, _tileSize, Color.Gray);

                if (matchResult == MatchResult.Ongoing && selectedEntity is not null)
                {
                    if (isAbilityMode)
                    {
                        var ability = selectedEntity.PrimaryAbility;
                        if (ability is not null
                            && state.TurnManager.CanEntityAct(selectedEntity, ability.APCost)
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

            Raylib.DrawText(entity.Config.TypeCode, cx - 10, cy - 18, 15, Color.White);
            Raylib.DrawText($"HP:{entity.CurrentHP}", cx - 20, cy - 2, 13, Color.White);
            Raylib.DrawText($"AP:{entity.APUsedThisTurn}/{entity.GetEffectiveMaxAP()}", cx - 20, cy + 12, 12, Color.Yellow);

            if (entity.IsStunned)
            {
                Raylib.DrawText("STUN", x + 4, y + 3, 11, Color.Gold);
            }

            if (entity.IsAnchored)
            {
                Raylib.DrawText("ANCHOR", x + 4, y + _tileSize - 14, 11, Color.SkyBlue);
            }
        }

        if (matchResult != MatchResult.Ongoing)
        {
            string resultText = matchResult switch
            {
                MatchResult.PlayerWin => "PLAYER WINS! Press [R] to Restart",
                MatchResult.EnemyWin => "ENEMY WINS! Press [R] to Restart",
                MatchResult.Draw => "DRAW! Press [R] to Restart",
                _ => string.Empty
            };

            Raylib.DrawText(resultText, 20, 520, 24, Color.Gold);
        }
    }
}
