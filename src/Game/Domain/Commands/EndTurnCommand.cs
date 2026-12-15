using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public class EndTurnCommand : IGameCommand
{
    public bool CanExecute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return !state.IsGameOver;
    }

    public void Execute(GameState state)
    {
        if (!CanExecute(state))
            throw new InvalidOperationException("EndTurnCommand cannot be executed.");

        state.FinishTurn();
        if (state.IsGameOver)
            return;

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
