using Game.Domain.Board.Tiles;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Bot;

public class GreedyBotStrategy : IBotStrategy
{
    public string Name => "Greedy Bot";

    public IGameCommand? ChooseNextAction(GameState state, PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(pushResolver);

        var actions = BotActionGenerator.GenerateValidCommands(state, pushResolver);
        if (actions.Count == 0)
            return null;

        TeamType botTeam = state.TurnManager.CurrentTeam;
        double baselineScore = EvaluateState(state, botTeam);

        IGameCommand? bestCommand = null;
        double bestScore = baselineScore;

        bool prevMuted = state.EventBus.IsMuted;
        state.EventBus.IsMuted = true;
        try
        {
            foreach (var cmd in actions)
            {
                cmd.Execute(state);
                double score = EvaluateState(state, botTeam);
                cmd.Undo(state);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCommand = cmd;
                }
            }
        }
        finally
        {
            state.EventBus.IsMuted = prevMuted;
        }

        return bestCommand;
    }

    private static double EvaluateState(GameState state, TeamType botTeam)
    {
        TeamType opponent = botTeam == TeamType.Player ? TeamType.Enemy : TeamType.Player;
        double score = 0.0;

        foreach (var unit in state.Entities)
        {
            bool isAlly = unit.Team == botTeam;
            int sign = isAlly ? 1 : -1;

            if (!unit.IsAlive)
            {
                score += -sign * 100.0;
                continue;
            }

            score += sign * unit.CurrentHP * 15.0;

            if (unit.IsStunned)
                score += -sign * 12.0;

            if (IsNearHazard(state, unit.Position))
                score += -sign * 6.0;
        }

        score -= ComputeAverageDistanceToNearestEnemy(state, botTeam, opponent) * 2.0;

        return score;
    }

    private static bool IsNearHazard(GameState state, GridPosition pos)
    {
        foreach (Direction dir in Enum.GetValues<Direction>())
        {
            var neighbor = pos + dir;
            if (!state.Map.IsInsideBounds(neighbor) || state.Map.GetTile(neighbor) is ChasmTile)
                return true;
        }

        return false;
    }

    private static double ComputeAverageDistanceToNearestEnemy(
        GameState state,
        TeamType botTeam,
        TeamType opponent)
    {
        var allies = state.GetAliveEntities(botTeam).ToList();
        var enemies = state.GetAliveEntities(opponent).ToList();

        if (allies.Count == 0 || enemies.Count == 0)
            return 0.0;

        double totalMinDistance = 0.0;
        foreach (var ally in allies)
        {
            int minDist = enemies.Min(enemy => ally.Position.ManhattanDistanceTo(enemy.Position));
            totalMinDistance += minDist;
        }

        return totalMinDistance / allies.Count;
    }
}
