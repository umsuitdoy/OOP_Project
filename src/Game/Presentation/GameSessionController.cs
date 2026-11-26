using Game.Domain.Board;
using Game.Domain.Board.Tiles;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;

namespace Game.Presentation;

public class GameSessionController
{
    private readonly GameState _state;
    private readonly BoardRenderer _boardRenderer;
    private readonly InputHandler _inputHandler;
    private readonly Stack<IGameCommand> _undoStack = new();
    private Entity? _selectedEntity;

    public GameSessionController()
    {
        const int originX = 150;
        const int originY = 80;
        const int tileSize = 72;

        _inputHandler = new InputHandler(originX, originY, tileSize);
        _boardRenderer = new BoardRenderer(originX, originY, tileSize);
        _state = CreateSampleGameState();
    }

    public void SelectEntity(GridPosition pos)
    {
        _selectedEntity = _state.GetAliveEntityAt(pos);
    }

    public bool TryMove(GridPosition target)
    {
        if (_selectedEntity is null)
            return false;

        var command = new MoveCommand(_selectedEntity.Id, target);
        if (!command.CanExecute(_state))
            return false;

        command.Execute(_state);
        _undoStack.Push(command);
        return true;
    }

    public bool Undo()
    {
        if (_undoStack.Count == 0)
            return false;

        var lastCommand = _undoStack.Pop();
        lastCommand.Undo(_state);
        return true;
    }

    public void Update()
    {
        if (_inputHandler.IsUndoPressed())
        {
            Undo();
            return;
        }

        var clickedPos = _inputHandler.TryGetClickedGridPosition(_state.Map.Rows, _state.Map.Cols);
        if (clickedPos is null)
            return;

        if (_state.GetAliveEntityAt(clickedPos.Value) is not null)
        {
            SelectEntity(clickedPos.Value);
            return;
        }

        if (_selectedEntity is not null)
        {
            TryMove(clickedPos.Value);
        }
    }

    public void Draw()
    {
        _boardRenderer.Draw(_state, _selectedEntity);
    }

    private static GameState CreateSampleGameState()
    {
        var map = new GridMap(6, 6);

        map.SetTile(new GridPosition(1, 2), new PillarTile(new GridPosition(1, 2)));
        map.SetTile(new GridPosition(3, 3), new PillarTile(new GridPosition(3, 3)));
        map.SetTile(new GridPosition(4, 1), new PillarTile(new GridPosition(4, 1)));

        map.SetTile(new GridPosition(0, 5), new ChasmTile(new GridPosition(0, 5)));
        map.SetTile(new GridPosition(2, 5), new ChasmTile(new GridPosition(2, 5)));
        map.SetTile(new GridPosition(5, 0), new ChasmTile(new GridPosition(5, 0)));
        map.SetTile(new GridPosition(5, 5), new ChasmTile(new GridPosition(5, 5)));

        var vanguardConfig = new EntityConfig
        {
            TypeCode = "e1",
            DisplayName = "Vanguard",
            MaxHP = 3,
            MoveRange = 2,
            MaxAPPerTurn = 2
        };

        var strikerConfig = new EntityConfig
        {
            TypeCode = "e2",
            DisplayName = "Striker",
            MaxHP = 3,
            MoveRange = 2,
            MaxAPPerTurn = 2
        };

        var entities = new List<Entity>
        {
            new("p1", vanguardConfig, TeamType.Player, new GridPosition(1, 1)),
            new("p2", strikerConfig, TeamType.Player, new GridPosition(2, 1)),
            new("e1", vanguardConfig, TeamType.Enemy, new GridPosition(1, 4)),
            new("e2", strikerConfig, TeamType.Enemy, new GridPosition(3, 4))
        };

        return new GameState(map, entities);
    }
}
