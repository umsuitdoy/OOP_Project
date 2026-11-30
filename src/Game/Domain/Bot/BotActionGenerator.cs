using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Bot;

public static class BotActionGenerator
{
    public static List<IGameCommand> GenerateValidCommands(GameState state, PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(pushResolver);

        var commands = new List<IGameCommand>();
        if (state.TurnManager.RemainingTeamAP <= 0)
            return commands;

        TeamType currentTeam = state.TurnManager.CurrentTeam;

        foreach (var unit in state.GetAliveEntities(currentTeam))
        {
            for (int r = 0; r < state.Map.Rows; r++)
            {
                for (int c = 0; c < state.Map.Cols; c++)
                {
                    var pos = new GridPosition(r, c);

                    var moveCmd = new MoveCommand(unit.Id, pos);
                    if (moveCmd.CanExecute(state))
                    {
                        commands.Add(moveCmd);
                    }

                    if (unit.PrimaryAbility is not null)
                    {
                        var abilityCmd = new UseAbilityCommand(unit.Id, pos, pushResolver);
                        if (abilityCmd.CanExecute(state))
                        {
                            commands.Add(abilityCmd);
                        }
                    }
                }
            }
        }

        return commands;
    }
}
