using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class GrappleAnchorAbility : IAbility
{
    public string Code => "grapple_anchor";
    public string Name => "Grapple & Anchor";
    public int APCost => 1;
    public int Range => 3;

    public bool CanTarget(GameState state, Entity caster, GridPosition target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);

        var targets = AbilityHelpers.GetOrthogonalUnitTargets(
            caster,
            state,
            caster.Config.AbilityRangeMin,
            caster.Config.AbilityRangeMax,
            includeSelf: true);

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
            throw new InvalidOperationException("GrappleAnchorAbility cannot target the specified position.");

        caster.SetAnchored(true);
        var result = new PushResolutionResult();

        if (target == caster.Position)
            return result;

        var victim = state.GetAliveEntityAt(target)!;
        var pullDirection = DirectionExtensions.TryGetCardinalDirection(target, caster.Position)!.Value;

        if (caster.Config.AbilityDamage > 0 && victim.Team != caster.Team)
        {
            victim.TakeDamage(caster.Config.AbilityDamage);
            result.DamagedEntityIds.Add(victim.Id);
        }

        if (victim.IsAlive && caster.Config.PushDistance > 0)
        {
            pushResolver.ResolvePush(
                state,
                victim,
                pullDirection,
                caster.Config.PushDistance,
                canTransferMomentum: true,
                stopBeforeUnit: caster,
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
