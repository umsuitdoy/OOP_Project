using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Events;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public class TerraformAbility : IAbility
{
    public string Code => "terraform";
    public string Name => "Terraform";
    public int APCost => 1;
    public int Range => 2;

    public bool CanTarget(GameState state, Entity caster, GridPosition target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);

        if (!caster.IsAlive || !state.Map.IsInsideBounds(target))
            return false;

        if (caster.Position.ManhattanDistanceTo(target) > Range)
            return false;

        if (state.IsPositionOccupied(target))
            return false;

        var tile = state.Map.GetTile(target);
        return tile is NormalTile or PillarTile;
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

        var currentTile = state.Map.GetTile(target);
        if (currentTile is NormalTile)
        {
            state.Map.SetTile(target, new PillarTile(target));
            state.EventBus.Publish(new TileChangedEvent(target, currentTile.TileCode, "#"));
        }
        else if (currentTile is PillarTile)
        {
            state.Map.SetTile(target, new CrackedTile(target));
            state.EventBus.Publish(new TileChangedEvent(target, currentTile.TileCode, "X"));
        }

        return null;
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

        return null;
    }
}
