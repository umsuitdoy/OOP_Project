using Game.Domain.Bot;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Mechanics;
using Game.Domain.Ports;
using Game.Infrastructure;
using Game.Presentation.Vfx;
using Raylib_cs;

namespace Game.Presentation;

public class GameSessionController
{
    private const float BotActionDelaySeconds = 0.4f;

    private readonly IMapRepository _mapRepository;
    private readonly IConfigProvider _configProvider;
    private readonly EntityFactory _entityFactory;
    private readonly BoardRenderer _boardRenderer;
    private readonly HudRenderer _hudRenderer;
    private readonly InputHandler _inputHandler;
    private readonly SpriteSheetAnimator? _vfxAnimator;
    private readonly CommandManager _commandManager = new();
    private readonly PushResolver _pushResolver = new();

    private IBotStrategy _botStrategy = new GreedyBotStrategy();
    private bool _isTwoPlayerMode;
    private GameState? _state;
    private Entity? _selectedEntity;
    private bool _isAbilityMode;
    private PushResolutionResult? _currentPreview;
    private MatchResult _matchResult = MatchResult.Ongoing;
    private float _botActionTimer;
    private string _currentMapId = "map1";
    private string _currentMapName = "map1";

    public bool IsTwoPlayerMode => _isTwoPlayerMode;

    public GameSessionController(
        IMapRepository mapRepository,
        IConfigProvider configProvider,
        EntityFactory entityFactory,
        SpriteSheetAnimator? vfxAnimator = null,
        UiFont? uiFont = null)
    {
        _mapRepository = mapRepository ?? throw new ArgumentNullException(nameof(mapRepository));
        _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
        _entityFactory = entityFactory ?? throw new ArgumentNullException(nameof(entityFactory));
        _vfxAnimator = vfxAnimator;

        _inputHandler = new InputHandler();
        _boardRenderer = new BoardRenderer(uiFont: uiFont);
        _hudRenderer = new HudRenderer(uiFont);
    }

    public void StartMatch(string mapId, IBotStrategy? botStrategy = null, bool? isTwoPlayerMode = null)
    {
        if (string.IsNullOrWhiteSpace(mapId))
            throw new ArgumentException("Map id cannot be empty.", nameof(mapId));

        if (_state is not null && _vfxAnimator is not null)
        {
            _state.EventBus.Unsubscribe(_vfxAnimator);
        }

        _vfxAnimator?.Clear();

        _currentMapId = mapId;
        _botStrategy = botStrategy ?? _botStrategy;
        if (isTwoPlayerMode.HasValue)
        {
            _isTwoPlayerMode = isTwoPlayerMode.Value;
        }

        var gameConfig = _configProvider.GetGameConfig();
        var mapDef = _mapRepository.LoadMap(mapId);
        _currentMapName = mapDef.Name;

        var entities = new List<Entity>(mapDef.Spawns.Count);
        for (int i = 0; i < mapDef.Spawns.Count; i++)
        {
            var spawn = mapDef.Spawns[i];
            var prefix = spawn.Team == TeamType.Player ? "p" : "e";
            var entityId = $"{prefix}{i + 1}";
            entities.Add(_entityFactory.CreateEntity(entityId, spawn.TypeCode, spawn.Team, spawn.Position));
        }

        _state = new GameState(mapDef.Map, entities, gameConfig);
        if (_vfxAnimator is not null)
        {
            _state.EventBus.Subscribe(_vfxAnimator);
        }

        UpdateBoardLayout(mapDef.Map.Rows, mapDef.Map.Cols);

        _commandManager.Clear();
        _selectedEntity = null;
        _isAbilityMode = false;
        _currentPreview = null;
        _botActionTimer = 0f;
        _matchResult = CheckWinCondition();
    }

    public void UpdateBoardLayout(int rows, int cols)
    {
        if (rows <= 0 || cols <= 0)
            return;

        int screenWidth = Raylib.IsWindowReady() ? Raylib.GetScreenWidth() : 900;
        int screenHeight = Raylib.IsWindowReady() ? Raylib.GetScreenHeight() : 600;
        int panelWidth = HudRenderer.GetPanelWidth(screenWidth);

        const int padding = 20;
        int areaWidth = Math.Max(160, screenWidth - panelWidth - padding * 2);
        int areaHeight = Math.Max(160, screenHeight - padding * 2);

        int tileSize = Math.Clamp(Math.Min(areaWidth / cols, areaHeight / rows), 28, 160);
        int originX = padding + (areaWidth - cols * tileSize) / 2;
        int originY = padding + (areaHeight - rows * tileSize) / 2;

        _inputHandler.BoardOriginX = originX;
        _inputHandler.BoardOriginY = originY;
        _inputHandler.TileSize = tileSize;

        _boardRenderer.SetBoardLayout(originX, originY, tileSize);
        _vfxAnimator?.SetBoardLayout(originX, originY, tileSize);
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
        _currentPreview = null;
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

    public PushResolutionResult? PreviewAbility(GridPosition hoverTarget)
    {
        if (_state is null
            || _matchResult != MatchResult.Ongoing
            || IsBotControlledTurn()
            || !_isAbilityMode
            || _selectedEntity?.PrimaryAbility is null)
        {
            return null;
        }

        var ability = _selectedEntity.PrimaryAbility;
        if (!_state.TurnManager.CanEntityUseAbility(_selectedEntity, ability.APCost))
            return null;

        if (!ability.CanTarget(_state, _selectedEntity, hoverTarget))
            return null;

        return ability.Preview(_state, _selectedEntity, hoverTarget, _pushResolver);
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
            _currentPreview = null;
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
            _currentPreview = null;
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
        _currentPreview = null;
        _botActionTimer = 0f;
        _matchResult = CheckWinCondition();
    }

    public MatchResult CheckWinCondition()
    {
        if (_state is null)
            return MatchResult.Ongoing;

        return _state.CheckWinCondition();
    }

    public void ToggleTwoPlayerMode()
    {
        _isTwoPlayerMode = !_isTwoPlayerMode;
        _selectedEntity = null;
        _isAbilityMode = false;
        _currentPreview = null;
        _botActionTimer = 0f;
    }

    public void Restart()
    {
        StartMatch(_currentMapId, _botStrategy, _isTwoPlayerMode);
    }

    public void Update(float deltaTime)
    {
        if (_state is null)
            return;

        if (Raylib.IsWindowReady() && Raylib.IsWindowResized())
        {
            UpdateBoardLayout(_state.Map.Rows, _state.Map.Cols);
        }

        _vfxAnimator?.Update(deltaTime);

        if (_inputHandler.IsRestartPressed())
        {
            Restart();
            return;
        }

        if (_inputHandler.IsToggleTwoPlayerModePressed())
        {
            ToggleTwoPlayerMode();
        }

        if (_inputHandler.IsToggleBotStrategyPressed())
        {
            _botStrategy = _botStrategy is GreedyBotStrategy
                ? new RandomBotStrategy()
                : new GreedyBotStrategy();
        }

        if (HandleMapSwitching())
            return;

        if (_matchResult != MatchResult.Ongoing)
        {
            _currentPreview = null;
            return;
        }

        if (IsBotControlledTurn())
        {
            _currentPreview = null;
            ExecuteBotTurn(deltaTime);
            return;
        }

        UpdateAbilityPreview();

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
            UpdateAbilityPreview();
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

    public void ExecuteBotTurn(float deltaTime)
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

        _boardRenderer.Draw(_state, _selectedEntity, _isAbilityMode, _currentPreview, _matchResult);
        _vfxAnimator?.Draw();
        _hudRenderer.Draw(
            _state,
            _selectedEntity,
            _isAbilityMode,
            _currentMapName,
            _botStrategy.Name,
            _matchResult,
            _isTwoPlayerMode);
    }

    private bool IsBotControlledTurn()
        => !_isTwoPlayerMode && _state is not null && _state.TurnManager.CurrentTeam == TeamType.Enemy;

    private void UpdateAbilityPreview()
    {
        if (_state is null || !_isAbilityMode)
        {
            _currentPreview = null;
            return;
        }

        var hovered = _inputHandler.GetHoveredGridPosition(_state.Map.Rows, _state.Map.Cols);
        _currentPreview = hovered is not null ? PreviewAbility(hovered.Value) : null;
    }

    private bool HandleMapSwitching()
    {
        string? directMapId = _inputHandler.TryGetDirectMapSelection();
        if (directMapId is not null)
        {
            var available = _mapRepository.GetAvailableMapIds();
            if (available.Contains(directMapId, StringComparer.OrdinalIgnoreCase))
            {
                StartMatch(directMapId, _botStrategy);
                return true;
            }
        }

        if (_inputHandler.IsSwitchMapPressed())
        {
            var available = _mapRepository.GetAvailableMapIds();
            if (available.Count > 0)
            {
                int currentIndex = -1;
                for (int i = 0; i < available.Count; i++)
                {
                    if (string.Equals(available[i], _currentMapId, StringComparison.OrdinalIgnoreCase))
                    {
                        currentIndex = i;
                        break;
                    }
                }

                string nextMapId = available[(currentIndex + 1) % available.Count];
                StartMatch(nextMapId, _botStrategy);
                return true;
            }
        }

        return false;
    }
}
