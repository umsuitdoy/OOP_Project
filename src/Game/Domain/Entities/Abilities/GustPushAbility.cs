using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class GustPushAbility : IAbility
{
    public string Code => "gust_push";
    public string Name => "Gust Strike";
    public int APCost => 1;
    public int Range => 2;

    public bool CanTarget(GameState state, Entity caster, GridPosition target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);

        var targets = AbilityHelpers.GetOrthogonalUnitTargets(
            caster,
            state,
            caster.Config.AbilityRangeMin,
            caster.Config.AbilityRangeMax,
            includeSelf: false);

        return targets.Contains(target);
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

        if (!CanTarget(state, caster, target))
            throw new InvalidOperationException("GustPushAbility cannot target the specified position.");

        var victim = state.GetAliveEntityAt(target)!;
        var direction = DirectionExtensions.TryGetCardinalDirection(caster.Position, target)!.Value;
        var result = new PushResolutionResult();

        if (caster.Config.AbilityDamage > 0)
        {
            victim.TakeDamage(caster.Config.AbilityDamage);
            result.DamagedEntityIds.Add(victim.Id);
        }

        if (victim.IsAlive && caster.Config.PushDistance > 0)
        {
            pushResolver.ResolvePush(
                state,
                victim,
                direction,
                caster.Config.PushDistance,
                canTransferMomentum: true,
                existingResult: result);
        }

        return result;
    }

    public PushResolutionResult? Preview(
        GameState state,
        Entity caster,
        GridPosition target,
        PushResolver pushResolver)
    {
        return AbilityHelpers.SimulatePreview(this, state, caster, target, pushResolver);
    }
}
