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

    public void Draw(GameState state, Entity? selectedEntity, MatchResult matchResult = MatchResult.Ongoing)
    {
        ArgumentNullException.ThrowIfNull(state);

        string statusText =
            $"Turn {state.TurnManager.TurnNumber} | Team: {state.TurnManager.CurrentTeam} | " +
            $"AP: {state.TurnManager.RemainingTeamAP}/{state.TurnManager.MaxTeamAP} | " +
            "[Z] Undo [Space] End Turn [R] Restart";
        Raylib.DrawText(statusText, 20, 20, 18, Color.RayWhite);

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
                    _ => Color.LightGray
                };

                Raylib.DrawRectangle(x, y, _tileSize, _tileSize, fillColor);

                if (tile is PillarTile)
                {
                    int inset = _tileSize / 5;
                    Raylib.DrawRectangle(x + inset, y + inset, _tileSize - inset * 2, _tileSize - inset * 2, Color.Gray);
                }

                Raylib.DrawRectangleLines(x, y, _tileSize, _tileSize, Color.Gray);

                if (matchResult == MatchResult.Ongoing
                    && selectedEntity is not null
                    && new MoveCommand(selectedEntity.Id, pos).CanExecute(state))
                {
                    Raylib.DrawRectangle(x, y, _tileSize, _tileSize, new Color(80, 200, 120, 90));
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
                Raylib.DrawCircleLines(cx, cy, radius + 4f, Color.Yellow);
                Raylib.DrawCircleLines(cx, cy, radius + 3f, Color.Yellow);
            }

            Raylib.DrawText(entity.Config.TypeCode, cx - 10, cy - 18, 15, Color.White);
            Raylib.DrawText($"HP:{entity.CurrentHP}", cx - 20, cy - 2, 13, Color.White);
            Raylib.DrawText($"AP:{entity.APUsedThisTurn}/{entity.GetEffectiveMaxAP()}", cx - 20, cy + 12, 12, Color.Yellow);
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

            Raylib.DrawText(resultText, 20, 50, 22, Color.Gold);
        }
    }
}
