using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public class EndTurnCommand : IGameCommand
{
    public bool CanExecute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return true;
    }

    public void Execute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var nextTeam = state.TurnManager.CurrentTeam == TeamType.Player
            ? TeamType.Enemy
            : TeamType.Player;

        state.TurnManager.BeginTurn(nextTeam, state.Entities);
    }

    public void Undo(GameState state)
    {
        throw new NotSupportedException("EndTurnCommand cannot be undone.");
    }
}
