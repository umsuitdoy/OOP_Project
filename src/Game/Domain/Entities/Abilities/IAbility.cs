using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public interface IAbility
{
    string Code { get; }
    string Name { get; }
    int APCost { get; }
    int Range { get; }

    bool CanTarget(GameState state, Entity caster, GridPosition target);
    PushResolutionResult? Execute(GameState state, Entity caster, GridPosition target, PushResolver pushResolver);
    PushResolutionResult? Preview(GameState state, Entity caster, GridPosition target, PushResolver pushResolver);
}

internal static class AbilityHelpers
{
    /// <summary>
    /// Collects cardinal targets along 4 directions while respecting Line-of-Sight blockers (pillars and units).
    /// </summary>
    public static List<GridPosition> GetOrthogonalUnitTargets(
        Entity caster,
        GameState state,
        int minRange,
        int maxRange,
        bool includeSelf = false)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(state);

        var targets = new List<GridPosition>();
        if (!caster.IsAlive || maxRange < 0)
            return targets;

        if (includeSelf && minRange == 0)
        {
            targets.Add(caster.Position);
        }

        int effectiveMin = Math.Max(1, minRange);
        foreach (var dir in DirectionExtensions.All)
        {
            var pos = caster.Position;
            for (int step = 1; step <= maxRange; step++)
            {
                pos += dir;
                if (!state.Map.IsInsideBounds(pos))
                    break;

                if (state.Map.GetTile(pos).BlocksPush)
                    break;

                if (state.GetAliveEntityAt(pos) is not null)
                {
                    if (step >= effectiveMin)
                    {
                        targets.Add(pos);
                    }
                    break;
                }
            }
        }

        return targets;
    }

    /// <summary>
    /// Simulates an ability execution inside a Memento snapshot with muted events to produce an exact preview.
    /// </summary>
    public static PushResolutionResult? SimulatePreview(
        IAbility ability,
        GameState state,
        Entity caster,
        GridPosition target,
        PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(pushResolver);

        if (!ability.CanTarget(state, caster, target))
            return null;

        var snapshot = state.CreateSnapshot();
        bool prevMuted = state.EventBus.IsMuted;
        state.EventBus.IsMuted = true;

        try
        {
            return ability.Execute(state, caster, target, pushResolver);
        }
        finally
        {
            state.Restore(snapshot);
            state.EventBus.IsMuted = prevMuted;
        }
    }
}
