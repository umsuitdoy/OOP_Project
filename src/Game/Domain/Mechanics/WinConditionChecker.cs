using Game.Domain.Common;

namespace Game.Domain.Mechanics;

public enum MatchResult
{
    Ongoing,
    PlayerWin,
    EnemyWin,
    Draw
}

public class WinConditionChecker
{
    public const int DrawTurnLimit = 20;

    public MatchResult Evaluate(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        bool playerHasAlive = state.GetAliveEntities(TeamType.Player).Any();
        bool enemyHasAlive = state.GetAliveEntities(TeamType.Enemy).Any();

        if (!playerHasAlive && !enemyHasAlive)
            return MatchResult.Draw;

        if (!enemyHasAlive)
            return MatchResult.PlayerWin;

        if (!playerHasAlive)
            return MatchResult.EnemyWin;

        return state.TurnsWithoutProgress >= DrawTurnLimit
            ? MatchResult.Draw
            : MatchResult.Ongoing;
    }
}
