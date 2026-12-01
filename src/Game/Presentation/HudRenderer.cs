using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Raylib_cs;

namespace Game.Presentation;

public class HudRenderer
{
    private const int DefaultScreenWidth = 900;
    private const int DefaultScreenHeight = 600;

    private readonly UiFont? _uiFont;

    public HudRenderer(UiFont? uiFont = null)
    {
        _uiFont = uiFont;
    }

    public static int GetPanelWidth(int screenWidth)
        => Math.Clamp((int)MathF.Round(screenWidth * 0.29f), 250, 320);

    public void Draw(
        GameState state,
        Entity? selectedEntity,
        bool isAbilityMode,
        string mapName,
        string botName,
        MatchResult matchResult)
    {
        ArgumentNullException.ThrowIfNull(state);

        int screenWidth = Raylib.IsWindowReady() ? Raylib.GetScreenWidth() : DefaultScreenWidth;
        int screenHeight = Raylib.IsWindowReady() ? Raylib.GetScreenHeight() : DefaultScreenHeight;
        int panelWidth = GetPanelWidth(screenWidth);
        int panelX = screenWidth - panelWidth;

        Raylib.DrawRectangle(panelX, 0, panelWidth, screenHeight, new Color(24, 28, 36, 255));
        Raylib.DrawLine(panelX, 0, panelX, screenHeight, new Color(60, 68, 82, 255));

        int x = panelX + 16;
        int y = 16;

        // 1. Match Info
        DrawText("RING-OUT TACTICS", x, y, 21, Color.Gold);
        y += 28;

        string safeMapName = string.IsNullOrWhiteSpace(mapName) ? "Unknown Map" : mapName;
        DrawText($"Map: {safeMapName}", x, y, 16, Color.LightGray);
        y += 21;

        DrawText($"Turn: {state.TurnManager.TurnNumber}", x, y, 16, Color.RayWhite);
        y += 22;

        bool isPlayerTurn = state.TurnManager.CurrentTeam == TeamType.Player;
        string turnLabel = isPlayerTurn ? "PLAYER TURN" : "BOT TURN";
        Color turnColor = isPlayerTurn ? Color.SkyBlue : new Color(255, 110, 100, 255);
        DrawText(turnLabel, x, y, 18, turnColor);
        y += 26;

        // Shared AP dots
        int remAP = state.TurnManager.RemainingTeamAP;
        int maxAP = state.TurnManager.MaxTeamAP;
        DrawText($"Shared AP: {remAP}/{maxAP}", x, y, 16, Color.RayWhite);
        y += 22;

        for (int i = 0; i < maxAP; i++)
        {
            int dotX = x + 10 + i * 24;
            int dotY = y + 6;
            Color dotColor = i < remAP ? Color.Gold : new Color(55, 60, 72, 255);
            Raylib.DrawCircle(dotX, dotY, 7f, dotColor);
            Raylib.DrawCircleLines(dotX, dotY, 7f, Color.Gray);
        }

        y += 22;
        DrawText($"Bot: {botName}", x, y, 15, new Color(190, 200, 220, 255));
        y += 24;

        Raylib.DrawLine(x, y, panelX + panelWidth - 16, y, new Color(55, 62, 76, 255));
        y += 14;

        // 2. Selected Unit Info
        DrawText("SELECTED UNIT", x, y, 17, Color.Gold);
        y += 23;

        if (selectedEntity is null)
        {
            DrawText("Click a unit to inspect", x, y, 15, Color.Gray);
            y += 120;
        }
        else
        {
            string teamText = selectedEntity.Team == TeamType.Player ? "Player" : "Enemy";
            Color unitColor = selectedEntity.Team == TeamType.Player ? Color.SkyBlue : new Color(255, 120, 110, 255);
            DrawText($"{selectedEntity.Config.DisplayName} ({selectedEntity.Config.TypeCode})", x, y, 16, unitColor);
            y += 21;

            DrawText($"Team: {teamText}", x, y, 15, Color.LightGray);
            y += 19;

            DrawText($"HP: {selectedEntity.CurrentHP}/{selectedEntity.Config.MaxHP}", x, y, 15, Color.RayWhite);
            DrawText($"AP: {selectedEntity.APUsedThisTurn}/{selectedEntity.GetEffectiveMaxAP(state.Config.StunnedAPReduction)}", x + 110, y, 15, Color.Yellow);
            y += 21;

            int tagX = x;
            if (selectedEntity.IsStunned)
            {
                DrawText("[STUNNED]", tagX, y, 14, Color.Gold);
                tagX += 84;
            }

            if (selectedEntity.IsAnchored)
            {
                DrawText("[ANCHORED]", tagX, y, 14, Color.SkyBlue);
            }

            y += 20;

            if (selectedEntity.PrimaryAbility is not null)
            {
                var ab = selectedEntity.PrimaryAbility;
                DrawText($"Skill: {ab.Name}", x, y, 15, Color.RayWhite);
                y += 19;
                DrawText($"Cost: {ab.APCost} AP | Range: {selectedEntity.Config.AbilityRangeMax}", x, y, 14, Color.LightGray);
                y += 20;
            }
            else
            {
                DrawText("Skill: None", x, y, 15, Color.Gray);
                y += 39;
            }

            string modeLabel = isAbilityMode ? "[ABILITY MODE]" : "[MOVE MODE]";
            Color modeColor = isAbilityMode ? Color.Orange : new Color(110, 225, 145, 255);
            DrawText(modeLabel, x, y, 15, modeColor);
            y += 24;
        }

        Raylib.DrawLine(x, y, panelX + panelWidth - 16, y, new Color(55, 62, 76, 255));
        y += 14;

        // 3. Hotkeys
        DrawText("CONTROLS", x, y, 17, Color.Gold);
        y += 23;

        string[] controls =
        [
            "Left Click: Select / Act",
            "[1] / Right: Ability Mode",
            "[Z]: Undo in Turn",
            "[Space]: End Turn",
            "[B]: Switch Bot",
            "[M] / [F1-F3]: Switch Map",
            "[R]: Restart Match"
        ];

        foreach (string line in controls)
        {
            DrawText(line, x, y, 15, Color.LightGray);
            y += 20;
        }

        // 4. End-of-Match Banner
        if (matchResult != MatchResult.Ongoing)
        {
            DrawEndBanner(matchResult, screenWidth, screenHeight);
        }
    }

    private void DrawEndBanner(MatchResult matchResult, int screenWidth, int screenHeight)
    {
        Raylib.DrawRectangle(0, 0, screenWidth, screenHeight, new Color(0, 0, 0, 145));

        const int boxW = 420;
        const int boxH = 140;
        int boxX = (screenWidth - boxW) / 2;
        int boxY = (screenHeight - boxH) / 2;

        Raylib.DrawRectangle(boxX, boxY, boxW, boxH, new Color(28, 33, 44, 245));
        Raylib.DrawRectangleLines(boxX, boxY, boxW, boxH, Color.Gold);

        (string title, Color titleColor) = matchResult switch
        {
            MatchResult.PlayerWin => ("VICTORY!", Color.Gold),
            MatchResult.EnemyWin => ("DEFEAT!", new Color(255, 95, 95, 255)),
            MatchResult.Draw => ("DRAW!", Color.SkyBlue),
            _ => (string.Empty, Color.White)
        };

        int titleWidth = MeasureText(title, 42);
        DrawText(title, boxX + (boxW - titleWidth) / 2, boxY + 28, 42, titleColor);

        const string prompt = "Press [R] to Play Again";
        int promptWidth = MeasureText(prompt, 20);
        DrawText(prompt, boxX + (boxW - promptWidth) / 2, boxY + 88, 20, Color.RayWhite);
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
}
