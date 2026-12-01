using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Events;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class TerraformAbility : IAbility
{
    public string Code => "terraform";
    public string Name => "Rift Fracture";
    public int APCost => 1;
    public int Range => 3;

    public bool CanTarget(GameState state, Entity caster, GridPosition target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);

        if (!caster.IsAlive || !state.Map.IsInsideBounds(target))
            return false;

        int minRange = Math.Max(1, caster.Config.AbilityRangeMin);
        int dist = caster.Position.ManhattanDistanceTo(target);
        if (dist < minRange || dist > caster.Config.AbilityRangeMax)
            return false;

        var tile = state.Map.GetTile(target);
        return tile is NormalTile or CrackedTile;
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
            throw new InvalidOperationException("TerraformAbility cannot target the specified position.");

        var result = new PushResolutionResult();
        var oldTile = state.Map.GetTile(target);
        Tile newTile = oldTile is CrackedTile
            ? new ChasmTile(target)
            : new CrackedTile(target);

        state.Map.SetTile(target, newTile);
        state.EventBus.Publish(new TileChangedEvent(target, oldTile.TileCode, newTile.TileCode));

        var occupant = state.GetAliveEntityAt(target);
        if (occupant is not null)
        {
            if (caster.Config.AbilityDamage > 0)
            {
                occupant.TakeDamage(caster.Config.AbilityDamage);
                result.DamagedEntityIds.Add(occupant.Id);
            }

            if (occupant.IsAlive && caster.Config.PushDistance > 0)
            {
                var pushDir = DirectionExtensions.FromDelta(caster.Position, target);
                if (pushDir.HasValue)
                {
                    pushResolver.ResolvePush(
                        state,
                        occupant,
                        pushDir.Value,
                        caster.Config.PushDistance,
                        canTransferMomentum: true,
                        existingResult: result);
                }
            }

            // Ensure an occupant that stayed on the fractured tile (e.g. anchored) triggers Chasm ring-out.
            if (occupant.IsAlive && occupant.Position == target)
            {
                state.Map.GetTile(occupant.Position).OnUnitStoppedOn(occupant, state, result);
            }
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
