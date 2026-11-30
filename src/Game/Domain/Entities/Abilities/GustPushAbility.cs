using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class GustPushAbility : IAbility
{
    public const int PushDistance = 2;

    public string Code => "gust_push";
    public string Name => "Gust Push";
    public int APCost => 1;
    public int Range => 2;

    public bool CanTarget(GameState state, Entity caster, GridPosition target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);

        return TryResolveTarget(state, caster, target, out _, out _);
    }

    public PushResolutionResult? Execute(
        GameState state,
        Entity caster,
        GridPosition target,
        PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(pushResolver);

        if (!TryResolveTarget(state, caster, target, out var direction, out var victim))
            throw new InvalidOperationException("GustPushAbility cannot target the specified position.");

        return pushResolver.ResolvePush(state, victim!, direction, PushDistance);
    }

    public PushResolutionResult? Preview(
        GameState state,
        Entity caster,
        GridPosition target,
        PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(pushResolver);

        if (!TryResolveTarget(state, caster, target, out var direction, out var victim))
            return null;

        return pushResolver.SimulatePush(state, victim!, direction, PushDistance);
    }

    private bool TryResolveTarget(
        GameState state,
        Entity caster,
        GridPosition target,
        out Direction direction,
        out Entity? victim)
    {
        direction = default;
        victim = null;

        if (!caster.IsAlive || !state.Map.IsInsideBounds(target))
            return false;

        var cardinalDirection = DirectionExtensions.TryGetCardinalDirection(caster.Position, target);
        if (cardinalDirection is null || caster.Position.ManhattanDistanceTo(target) > Range)
            return false;

        var targetEntity = state.GetAliveEntityAt(target);
        if (targetEntity is null || targetEntity.Id == caster.Id)
            return false;

        direction = cardinalDirection.Value;
        victim = targetEntity;
        return true;
    }
}
