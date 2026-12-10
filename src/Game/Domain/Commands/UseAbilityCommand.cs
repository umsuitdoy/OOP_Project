using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Commands;

public class UseAbilityCommand : IGameCommand
{
    private readonly string _casterId;
    private readonly GridPosition _targetPosition;
    private readonly PushResolver _pushResolver;
    private GameStateSnapshot? _snapshot;

    public UseAbilityCommand(string casterId, GridPosition targetPosition, PushResolver pushResolver)
    {
        if (string.IsNullOrWhiteSpace(casterId))
            throw new ArgumentException("Caster id cannot be empty.", nameof(casterId));

        _casterId = casterId;
        _targetPosition = targetPosition;
        _pushResolver = pushResolver ?? throw new ArgumentNullException(nameof(pushResolver));
    }

    public bool CanExecute(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.IsGameOver)
            return false;

        var caster = state.GetEntityById(_casterId);
        if (caster is null || !caster.IsAlive || caster.PrimaryAbility is null)
            return false;

        if (!state.TurnManager.CanEntityUseAbility(caster, caster.PrimaryAbility.APCost))
            return false;

        return caster.PrimaryAbility.CanTarget(state, caster, _targetPosition);
    }

    public void Execute(GameState state)
    {
        if (!CanExecute(state))
            throw new InvalidOperationException("UseAbilityCommand cannot be executed.");

        var caster = state.GetEntityById(_casterId)!;
        _snapshot = state.CreateSnapshot();

        if (!state.TurnManager.TrySpendAP(caster, caster.PrimaryAbility!.APCost))
            throw new InvalidOperationException("Failed to spend AP for UseAbilityCommand.");
        caster.MarkAbilityUsed();
        caster.PrimaryAbility.Execute(state, caster, _targetPosition, _pushResolver);
        state.CheckWinCondition();
    }

    public void Undo(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (_snapshot is null)
            return;

        state.Restore(_snapshot);
        _snapshot = null;
    }
}
