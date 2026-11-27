using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public class CommandManager
{
    private readonly Stack<IGameCommand> _undoStack = new();

    public bool CanUndo => _undoStack.Count > 0;
    public int HistoryCount => _undoStack.Count;

    public bool ExecuteCommand(IGameCommand command, GameState state)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(state);

        if (!command.CanExecute(state))
            return false;

        command.Execute(state);

        if (command is EndTurnCommand)
        {
            Clear();
        }
        else
        {
            _undoStack.Push(command);
        }

        return true;
    }

    public bool UndoLast(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (_undoStack.Count == 0)
            return false;

        var command = _undoStack.Pop();
        command.Undo(state);
        return true;
    }

    public void Clear() => _undoStack.Clear();
}
