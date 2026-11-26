using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public interface IGameCommand
{
    bool CanExecute(GameState state);
    void Execute(GameState state);
    void Undo(GameState state);
}
