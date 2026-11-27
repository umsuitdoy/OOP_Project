using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Game.Domain.Ports;
using Game.Infrastructure;

namespace Game.Presentation;

public class GameSessionController
{
    private readonly IMapRepository _mapRepository;
    private readonly IConfigProvider _configProvider;
    private readonly EntityFactory _entityFactory;
    private readonly BoardRenderer _boardRenderer;
    private readonly InputHandler _inputHandler;
    private readonly Stack<IGameCommand> _undoStack = new();
    private GameState? _state;
    private Entity? _selectedEntity;

    public GameSessionController(
        IMapRepository mapRepository,
        IConfigProvider configProvider,
        EntityFactory entityFactory)
    {
        _mapRepository = mapRepository ?? throw new ArgumentNullException(nameof(mapRepository));
        _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
        _entityFactory = entityFactory ?? throw new ArgumentNullException(nameof(entityFactory));

        const int originX = 150;
        const int originY = 80;
        const int tileSize = 72;

        _inputHandler = new InputHandler(originX, originY, tileSize);
        _boardRenderer = new BoardRenderer(originX, originY, tileSize);
    }

    public void StartMatch(string mapId)
    {
        _configProvider.GetGameConfig();
        var mapDef = _mapRepository.LoadMap(mapId);
        var entities = new List<Entity>(mapDef.Spawns.Count);

        for (int i = 0; i < mapDef.Spawns.Count; i++)
        {
            var spawn = mapDef.Spawns[i];
            var prefix = spawn.Team == TeamType.Player ? "p" : "e";
            var entityId = $"{prefix}{i + 1}";
            entities.Add(_entityFactory.CreateEntity(entityId, spawn.TypeCode, spawn.Team, spawn.Position));
        }

        _state = new GameState(mapDef.Map, entities);
        _undoStack.Clear();
        _selectedEntity = null;
    }

    public void SelectEntity(GridPosition pos)
    {
        if (_state is null)
            return;

        _selectedEntity = _state.GetAliveEntityAt(pos);
    }

    public bool TryMove(GridPosition target)
    {
        if (_state is null || _selectedEntity is null)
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
        if (_state is null || _undoStack.Count == 0)
            return false;

        var lastCommand = _undoStack.Pop();
        lastCommand.Undo(_state);
        return true;
    }

    public void Update()
    {
        if (_state is null)
            return;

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
        if (_state is null)
            return;

        _boardRenderer.Draw(_state, _selectedEntity);
    }
}
