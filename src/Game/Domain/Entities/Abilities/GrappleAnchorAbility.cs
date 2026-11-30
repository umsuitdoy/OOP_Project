using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class GrappleAnchorAbility : IAbility
{
    public const int PullDistance = 2;

    public string Code => "grapple_anchor";
    public string Name => "Grapple & Anchor";
    public int APCost => 1;
    public int Range => 3;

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
            throw new InvalidOperationException("GrappleAnchorAbility cannot target the specified position.");

        caster.SetAnchored(true);

        if (victim is null)
            return null;

        return pushResolver.ResolvePush(state, victim, direction.Opposite(), PullDistance);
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

        if (!TryResolveTarget(state, caster, target, out var direction, out var victim) || victim is null)
            return null;

        bool wasAnchored = caster.IsAnchored;
        caster.SetAnchored(true);
        try
        {
            return pushResolver.SimulatePush(state, victim, direction.Opposite(), PullDistance);
        }
        finally
        {
            caster.SetAnchored(wasAnchored);
        }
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

        if (target == caster.Position)
            return true;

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
