using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Events;

namespace Game.Domain.Mechanics;

public class PushResolver
{
    public PushResolutionResult ResolvePush(
        GameState state,
        Entity targetUnit,
        Direction direction,
        int distance,
        bool canTransferMomentum = true,
        Entity? stopBeforeUnit = null,
        PushResolutionResult? existingResult = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(targetUnit);

        var result = existingResult ?? new PushResolutionResult();
        ResolvePushInternal(state, targetUnit, direction, distance, canTransferMomentum, stopBeforeUnit, result);
        return result;
    }

    public PushResolutionResult SimulatePush(
        GameState state,
        Entity targetUnit,
        Direction direction,
        int distance,
        bool canTransferMomentum = true,
        Entity? stopBeforeUnit = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(targetUnit);

        var snapshot = state.CreateSnapshot();
        bool prevMuted = state.EventBus.IsMuted;
        state.EventBus.IsMuted = true;

        try
        {
            return ResolvePush(state, targetUnit, direction, distance, canTransferMomentum, stopBeforeUnit);
        }
        finally
        {
            state.Restore(snapshot);
            state.EventBus.IsMuted = prevMuted;
        }
    }

    private void ResolvePushInternal(
        GameState state,
        Entity targetUnit,
        Direction direction,
        int distance,
        bool canTransferMomentum,
        Entity? stopBeforeUnit,
        PushResolutionResult result)
    {
        if (distance <= 0 || !targetUnit.IsAlive)
            return;

        if (targetUnit.IsAnchored)
        {
            result.WasStoppedByAnchor = true;
            return;
        }

        int remainingSteps = distance;
        int maxSteps = Math.Max(1, state.Config.MaxPushSteps);

        while (remainingSteps > 0 && targetUnit.IsAlive)
        {
            if (maxSteps-- <= 0)
            {
                result.HitMaxStepsLimit = true;
                break;
            }

            GridPosition currentPos = targetUnit.Position;
            GridPosition nextPos = currentPos + direction;

            if (!state.Map.IsInsideBounds(nextPos))
            {
                targetUnit.TriggerRingOut();
                if (!result.RingedOutEntityIds.Contains(targetUnit.Id))
                {
                    result.RingedOutEntityIds.Add(targetUnit.Id);
                }
                state.EventBus.Publish(new EntityRingOutEvent(targetUnit.Id, currentPos));
                break;
            }

            Tile nextTile = state.Map.GetTile(nextPos);
            if (nextTile.BlocksPush)
            {
                int dmg = state.Config.CollisionDamage;
                targetUnit.TakeDamage(dmg);
                targetUnit.ApplyStun();

                result.DamagedEntityIds.Add(targetUnit.Id);
                result.StunnedEntityIds.Add(targetUnit.Id);
                result.CollisionPositions.Add(nextPos);
                state.EventBus.Publish(new CollisionEvent(targetUnit.Id, null, nextPos, dmg, AppliedStun: true));
                break;
            }

            if (state.GetAliveEntityAt(nextPos) is Entity otherUnit)
            {
                if (stopBeforeUnit is not null && ReferenceEquals(otherUnit, stopBeforeUnit))
                    break;

                int dmg = state.Config.CollisionDamage;
                targetUnit.TakeDamage(dmg);
                otherUnit.TakeDamage(dmg);

                result.DamagedEntityIds.Add(targetUnit.Id);
                result.DamagedEntityIds.Add(otherUnit.Id);
                result.CollisionPositions.Add(nextPos);
                state.EventBus.Publish(new CollisionEvent(targetUnit.Id, otherUnit.Id, nextPos, dmg, AppliedStun: false));

                if (canTransferMomentum && otherUnit.IsAlive && !otherUnit.IsAnchored)
                {
                    ResolvePushInternal(state, otherUnit, direction, distance: 1, canTransferMomentum: false, stopBeforeUnit, result);
                }

                break;
            }

            remainingSteps--;
            targetUnit.MoveTo(nextPos);
            result.Steps.Add(new PushStepRecord(targetUnit.Id, currentPos, nextPos));
            state.EventBus.Publish(new EntityPushedStepEvent(targetUnit.Id, currentPos, nextPos));

            nextTile.OnUnitPushedInto(targetUnit, state, ref remainingSteps);
            if (!targetUnit.IsAlive && targetUnit.IsRingedOut && !result.RingedOutEntityIds.Contains(targetUnit.Id))
            {
                result.RingedOutEntityIds.Add(targetUnit.Id);
            }
        }

        if (targetUnit.IsAlive && state.Map.IsInsideBounds(targetUnit.Position))
        {
            state.Map.GetTile(targetUnit.Position).OnUnitStoppedOn(targetUnit, state, result);
        }
    }
}
