using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Raylib_cs;

namespace Game.Presentation;

public class HudRenderer
{
    private const int DefaultScreenWidth = 900;
    private const int DefaultScreenHeight = 600;
    private const float ReferencePanelWidth = 261f;

    private readonly UiFont? _uiFont;

    public HudRenderer(UiFont? uiFont = null)
    {
        _uiFont = uiFont;
    }

    public static int GetPanelWidth(int screenWidth)
        => Math.Clamp((int)MathF.Round(screenWidth * 0.29f), 255, 520);

    public void Draw(
        GameState state,
        Entity? selectedEntity,
        bool isAbilityMode,
        string mapName,
        string botName,
        MatchResult matchResult,
        bool isTwoPlayerMode = false)
    {
        ArgumentNullException.ThrowIfNull(state);

        int screenWidth = Raylib.IsWindowReady() ? Raylib.GetScreenWidth() : DefaultScreenWidth;
        int screenHeight = Raylib.IsWindowReady() ? Raylib.GetScreenHeight() : DefaultScreenHeight;
        int panelWidth = GetPanelWidth(screenWidth);
        int panelX = screenWidth - panelWidth;

        float scale = GetHudScale(panelWidth, screenHeight);
        int pad = Scale(16, scale);
        int titleSize = Scale(23, scale);
        int turnSize = Scale(20, scale);
        int sectionSize = Scale(19, scale);
        int primarySize = Scale(17, scale);
        int bodySize = Scale(16, scale);
        int smallSize = Scale(15, scale);

        Raylib.DrawRectangle(panelX, 0, panelWidth, screenHeight, new Color(24, 28, 36, 255));
        Raylib.DrawLine(panelX, 0, panelX, screenHeight, new Color(60, 68, 82, 255));

        int x = panelX + pad;
        int y = pad;

        // 1. Match Info
        DrawText("RING-OUT TACTICS", x, y, titleSize, Color.Gold);
        y += Scale(30, scale);

        string safeMapName = string.IsNullOrWhiteSpace(mapName) ? "Unknown Map" : mapName;
        DrawText($"Map: {safeMapName}", x, y, primarySize, Color.LightGray);
        y += Scale(22, scale);

        DrawText($"Turn: {state.TurnManager.TurnNumber}", x, y, primarySize, Color.RayWhite);
        y += Scale(23, scale);

        bool isPlayerTurn = state.TurnManager.CurrentTeam == TeamType.Player;
        string turnLabel = isTwoPlayerMode
            ? (isPlayerTurn ? "PLAYER 1 TURN" : "PLAYER 2 TURN")
            : (isPlayerTurn ? "PLAYER TURN" : "BOT TURN");
        Color turnColor = isPlayerTurn ? Color.SkyBlue : new Color(255, 110, 100, 255);
        DrawText(turnLabel, x, y, turnSize, turnColor);
        y += Scale(27, scale);

        // Shared AP dots
        int remAP = state.TurnManager.RemainingTeamAP;
        int maxAP = state.TurnManager.MaxTeamAP;
        DrawText($"Shared AP: {remAP}/{maxAP}", x, y, primarySize, Color.RayWhite);
        y += Scale(23, scale);

        float dotRadius = 7.5f * scale;
        int dotStep = Scale(24, scale);
        int dotStartX = x + Scale(10, scale);
        int dotCenterY = y + Scale(7, scale);
        for (int i = 0; i < maxAP; i++)
        {
            int dotX = dotStartX + i * dotStep;
            Color dotColor = i < remAP ? Color.Gold : new Color(55, 60, 72, 255);
            Raylib.DrawCircle(dotX, dotCenterY, dotRadius, dotColor);
            Raylib.DrawCircleLines(dotX, dotCenterY, dotRadius, Color.Gray);
        }

        y += Scale(23, scale);
        if (isTwoPlayerMode)
        {
            DrawText("Mode: 2 Players (Local)", x, y, bodySize, new Color(110, 225, 145, 255));
        }
        else
        {
            DrawText($"Bot: {botName}", x, y, bodySize, new Color(190, 200, 220, 255));
        }
        y += Scale(24, scale);

        Raylib.DrawLine(x, y, panelX + panelWidth - pad, y, new Color(55, 62, 76, 255));
        y += Scale(14, scale);

        // 2. Selected Unit Info
        DrawText("SELECTED UNIT", x, y, sectionSize, Color.Gold);
        y += Scale(25, scale);

        if (selectedEntity is null)
        {
            DrawText("Click a unit to inspect", x, y, bodySize, Color.Gray);
            y += Scale(125, scale);
        }
        else
        {
            string teamText = isTwoPlayerMode
                ? (selectedEntity.Team == TeamType.Player ? "Player 1" : "Player 2")
                : (selectedEntity.Team == TeamType.Player ? "Player" : "Enemy");
            Color unitColor = selectedEntity.Team == TeamType.Player ? Color.SkyBlue : new Color(255, 120, 110, 255);
            DrawText($"{selectedEntity.Config.DisplayName} ({selectedEntity.Config.TypeCode})", x, y, primarySize, unitColor);
            y += Scale(22, scale);

            DrawText($"Team: {teamText}", x, y, bodySize, Color.LightGray);
            y += Scale(20, scale);

            string hpText = $"HP: {selectedEntity.CurrentHP}/{selectedEntity.Config.MaxHP}";
            string apText = $"AP: {selectedEntity.APUsedThisTurn}/{selectedEntity.GetEffectiveMaxAP(state.Config.StunnedAPReduction)}";
            DrawText(hpText, x, y, bodySize, Color.RayWhite);
            int apX = Math.Max(x + Scale(112, scale), x + MeasureText(hpText, bodySize) + Scale(18, scale));
            DrawText(apText, apX, y, bodySize, Color.Yellow);
            y += Scale(22, scale);

            int tagX = x;
            if (selectedEntity.IsStunned)
            {
                const string stunnedTag = "[STUNNED]";
                DrawText(stunnedTag, tagX, y, smallSize, Color.Gold);
                tagX += MeasureText(stunnedTag, smallSize) + Scale(10, scale);
            }

            if (selectedEntity.IsAnchored)
            {
                DrawText("[ANCHORED]", tagX, y, smallSize, Color.SkyBlue);
            }

            y += Scale(21, scale);

            if (selectedEntity.PrimaryAbility is not null)
            {
                var ab = selectedEntity.PrimaryAbility;
                DrawText($"Skill: {ab.Name}", x, y, bodySize, Color.RayWhite);
                y += Scale(20, scale);
                DrawText($"Cost: {ab.APCost} AP | Range: {selectedEntity.Config.AbilityRangeMax}", x, y, smallSize, Color.LightGray);
                y += Scale(21, scale);
            }
            else
            {
                DrawText("Skill: None", x, y, bodySize, Color.Gray);
                y += Scale(41, scale);
            }

            string modeLabel = isAbilityMode ? "[ABILITY MODE]" : "[MOVE MODE]";
            Color modeColor = isAbilityMode ? Color.Orange : new Color(110, 225, 145, 255);
            DrawText(modeLabel, x, y, bodySize, modeColor);
            y += Scale(24, scale);
        }

        Raylib.DrawLine(x, y, panelX + panelWidth - pad, y, new Color(55, 62, 76, 255));
        y += Scale(14, scale);

        // 3. Hotkeys
        DrawText("CONTROLS", x, y, sectionSize, Color.Gold);
        y += Scale(25, scale);

        string[] controls =
        [
            "Left Click: Select / Act",
            "[1] / Right: Ability Mode",
            "[Z]: Undo in Turn",
            "[Space]: End Turn",
            "[P]: 1P/2P | [B]: Bot",
            "[M] / [F1-F3]: Switch Map",
            "[R]: Restart Match"
        ];

        int controlStep = Scale(21, scale);
        foreach (string line in controls)
        {
            DrawText(line, x, y, bodySize, Color.LightGray);
            y += controlStep;
        }

        // 4. End-of-Match Banner
        if (matchResult != MatchResult.Ongoing)
        {
            DrawEndBanner(matchResult, screenWidth, screenHeight, isTwoPlayerMode);
        }
    }

    private void DrawEndBanner(MatchResult matchResult, int screenWidth, int screenHeight, bool isTwoPlayerMode)
    {
        Raylib.DrawRectangle(0, 0, screenWidth, screenHeight, new Color(0, 0, 0, 145));

        float bannerScale = Math.Clamp(
            MathF.Min(screenWidth / (float)DefaultScreenWidth, screenHeight / (float)DefaultScreenHeight),
            0.85f,
            2.0f);
        bannerScale = MathF.Round(bannerScale * 20f) / 20f;

        int boxW = Scale(420, bannerScale);
        int boxH = Scale(140, bannerScale);
        int boxX = (screenWidth - boxW) / 2;
        int boxY = (screenHeight - boxH) / 2;

        Raylib.DrawRectangle(boxX, boxY, boxW, boxH, new Color(28, 33, 44, 245));
        Raylib.DrawRectangleLines(boxX, boxY, boxW, boxH, Color.Gold);

        (string title, Color titleColor) = (matchResult, isTwoPlayerMode) switch
        {
            (MatchResult.PlayerWin, true) => ("PLAYER 1 WINS!", Color.SkyBlue),
            (MatchResult.EnemyWin, true) => ("PLAYER 2 WINS!", new Color(255, 95, 95, 255)),
            (MatchResult.PlayerWin, false) => ("VICTORY!", Color.Gold),
            (MatchResult.EnemyWin, false) => ("DEFEAT!", new Color(255, 95, 95, 255)),
            (MatchResult.Draw, _) => ("DRAW!", Color.Gold),
            _ => (string.Empty, Color.White)
        };

        int titleSize = Scale(42, bannerScale);
        int titleWidth = MeasureText(title, titleSize);
        DrawText(title, boxX + (boxW - titleWidth) / 2, boxY + Scale(28, bannerScale), titleSize, titleColor);

        const string prompt = "Press [R] to Play Again";
        int promptSize = Scale(20, bannerScale);
        int promptWidth = MeasureText(prompt, promptSize);
        DrawText(prompt, boxX + (boxW - promptWidth) / 2, boxY + Scale(88, bannerScale), promptSize, Color.RayWhite);
    }

    private static float GetHudScale(int panelWidth, int screenHeight)
    {
        float rawScale = Math.Clamp(
            MathF.Min(screenHeight / (float)DefaultScreenHeight, panelWidth / ReferencePanelWidth),
            0.9f,
            2.0f);
        return MathF.Round(rawScale * 20f) / 20f;
    }

    private static int Scale(int baseValue, float scale)
        => Math.Max(1, (int)MathF.Round(baseValue * scale));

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
