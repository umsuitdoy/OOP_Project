using Game.Domain.Bot;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Game.Domain.Ports;
using Game.Infrastructure;

namespace Game.Presentation;

public class GameSessionController
{
    private const float BotActionDelaySeconds = 0.4f;

    private readonly IMapRepository _mapRepository;
    private readonly IConfigProvider _configProvider;
    private readonly EntityFactory _entityFactory;
    private readonly BoardRenderer _boardRenderer;
    private readonly InputHandler _inputHandler;
    private readonly CommandManager _commandManager = new();
    private readonly PushResolver _pushResolver = new();
    private readonly WinConditionChecker _winConditionChecker = new();
    private IBotStrategy _botStrategy = new GreedyBotStrategy();
    private GameState? _state;
    private Entity? _selectedEntity;
    private bool _isAbilityMode;
    private MatchResult _matchResult = MatchResult.Ongoing;
    private float _botActionTimer;
    private string _currentMapId = "map1";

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

    public void StartMatch(string mapId, IBotStrategy? botStrategy = null)
    {
        if (string.IsNullOrWhiteSpace(mapId))
            throw new ArgumentException("Map id cannot be empty.", nameof(mapId));

        _currentMapId = mapId;
        _botStrategy = botStrategy ?? _botStrategy;

        var gameConfig = _configProvider.GetGameConfig();
        var mapDef = _mapRepository.LoadMap(mapId);
        var entities = new List<Entity>(mapDef.Spawns.Count);

        for (int i = 0; i < mapDef.Spawns.Count; i++)
        {
            var spawn = mapDef.Spawns[i];
            var prefix = spawn.Team == TeamType.Player ? "p" : "e";
            var entityId = $"{prefix}{i + 1}";
            entities.Add(_entityFactory.CreateEntity(entityId, spawn.TypeCode, spawn.Team, spawn.Position));
        }

        _state = new GameState(mapDef.Map, entities, gameConfig);
        _commandManager.Clear();
        _selectedEntity = null;
        _isAbilityMode = false;
        _botActionTimer = 0f;
        _matchResult = CheckWinCondition();
    }

    public void SelectEntity(GridPosition pos)
    {
        if (_state is null)
            return;

        var entity = _state.GetAliveEntityAt(pos);
        _selectedEntity = entity is not null && entity.Team == _state.TurnManager.CurrentTeam
            ? entity
            : null;
        _isAbilityMode = false;
    }

    public bool TryMove(GridPosition target)
    {
        if (_state is null || _selectedEntity is null || _matchResult != MatchResult.Ongoing)
            return false;

        bool executed = _commandManager.ExecuteCommand(new MoveCommand(_selectedEntity.Id, target), _state);
        if (executed)
        {
            _matchResult = CheckWinCondition();
        }

        return executed;
    }

    public bool TryUseAbility(GridPosition target)
    {
        if (_state is null || _selectedEntity is null || _matchResult != MatchResult.Ongoing)
            return false;

        bool executed = _commandManager.ExecuteCommand(
            new UseAbilityCommand(_selectedEntity.Id, target, _pushResolver),
            _state);

        if (executed)
        {
            _isAbilityMode = false;
            _matchResult = CheckWinCondition();
        }

        return executed;
    }

    public bool Undo()
    {
        if (_state is null || _matchResult != MatchResult.Ongoing)
            return false;

        bool undone = _commandManager.UndoLast(_state);
        if (undone)
        {
            _isAbilityMode = false;
            _matchResult = CheckWinCondition();
        }

        return undone;
    }

    public void EndTurn()
    {
        if (_state is null || _matchResult != MatchResult.Ongoing)
            return;

        _commandManager.ExecuteCommand(new EndTurnCommand(), _state);
        _selectedEntity = null;
        _isAbilityMode = false;
        _botActionTimer = 0f;
        _matchResult = CheckWinCondition();
    }

    public MatchResult CheckWinCondition()
    {
        if (_state is null)
            return MatchResult.Ongoing;

        return _winConditionChecker.Evaluate(_state);
    }

    public void Restart()
    {
        StartMatch(_currentMapId, _botStrategy);
    }

    public void Update(float deltaTime)
    {
        if (_state is null)
            return;

        if (_inputHandler.IsRestartPressed())
        {
            Restart();
            return;
        }

        if (_inputHandler.IsToggleBotStrategyPressed())
        {
            _botStrategy = _botStrategy is GreedyBotStrategy
                ? new RandomBotStrategy()
                : new GreedyBotStrategy();
        }

        if (_matchResult != MatchResult.Ongoing)
            return;

        if (_state.TurnManager.CurrentTeam == TeamType.Enemy)
        {
            ExecuteBotTurn(deltaTime);
            return;
        }

        if (_inputHandler.IsEndTurnPressed())
        {
            EndTurn();
            return;
        }

        if (_inputHandler.IsUndoPressed())
        {
            Undo();
            return;
        }

        if (_inputHandler.IsToggleAbilityModePressed()
            && _selectedEntity is not null
            && _selectedEntity.PrimaryAbility is not null)
        {
            _isAbilityMode = !_isAbilityMode;
            return;
        }

        var clickedPos = _inputHandler.TryGetClickedGridPosition(_state.Map.Rows, _state.Map.Cols);
        if (clickedPos is null)
            return;

        if (_isAbilityMode && _selectedEntity is not null)
        {
            if (TryUseAbility(clickedPos.Value))
                return;
        }

        if (_state.GetAliveEntityAt(clickedPos.Value) is not null)
        {
            SelectEntity(clickedPos.Value);
            return;
        }

        if (_selectedEntity is not null && !_isAbilityMode)
        {
            TryMove(clickedPos.Value);
        }
    }

    private void ExecuteBotTurn(float deltaTime)
    {
        if (_state is null || _matchResult != MatchResult.Ongoing)
            return;

        _botActionTimer += deltaTime;
        if (_botActionTimer < BotActionDelaySeconds)
            return;

        _botActionTimer = 0f;

        if (_state.TurnManager.RemainingTeamAP <= 0)
        {
            EndTurn();
            return;
        }

        var cmd = _botStrategy.ChooseNextAction(_state, _pushResolver);
        if (cmd is null || !_commandManager.ExecuteCommand(cmd, _state))
        {
            EndTurn();
            return;
        }

        _matchResult = CheckWinCondition();
    }

    public void Draw()
    {
        if (_state is null)
            return;

        _boardRenderer.Draw(_state, _selectedEntity, _isAbilityMode, _matchResult, _botStrategy.Name);
    }
}
