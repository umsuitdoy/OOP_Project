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
        bool canTransferMomentum = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(targetUnit);

        var result = new PushResolutionResult();
        ResolvePushInternal(state, targetUnit, direction, distance, canTransferMomentum, result);
        return result;
    }

    public PushResolutionResult SimulatePush(
        GameState state,
        Entity targetUnit,
        Direction direction,
        int distance)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(targetUnit);

        var snapshot = state.CreateSnapshot();
        bool prevMuted = state.EventBus.IsMuted;
        state.EventBus.IsMuted = true;

        try
        {
            return ResolvePush(state, targetUnit, direction, distance);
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
        PushResolutionResult result)
    {
        if (distance <= 0 || !targetUnit.IsAlive || targetUnit.IsAnchored)
            return;

        int remainingSteps = distance;
        int maxSteps = Math.Max(state.Map.Rows, state.Map.Cols) * 2 + distance;

        while (remainingSteps > 0 && targetUnit.IsAlive && maxSteps-- > 0)
        {
            GridPosition currentPos = targetUnit.Position;
            GridPosition nextPos = currentPos + direction;

            if (!state.Map.IsInsideBounds(nextPos))
            {
                targetUnit.TriggerRingOut();
                result.RingedOutEntityIds.Add(targetUnit.Id);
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
                int dmg = state.Config.CollisionDamage;
                targetUnit.TakeDamage(dmg);
                otherUnit.TakeDamage(dmg);

                result.DamagedEntityIds.Add(targetUnit.Id);
                result.DamagedEntityIds.Add(otherUnit.Id);
                result.CollisionPositions.Add(nextPos);
                state.EventBus.Publish(new CollisionEvent(targetUnit.Id, otherUnit.Id, nextPos, dmg, AppliedStun: false));

                if (canTransferMomentum && otherUnit.IsAlive && !otherUnit.IsAnchored)
                {
                    ResolvePushInternal(state, otherUnit, direction, distance: 1, canTransferMomentum: false, result);
                }

                break;
            }

            remainingSteps--;
            targetUnit.MoveTo(nextPos);
            result.Steps.Add(new PushStepRecord(targetUnit.Id, currentPos, nextPos));
            state.EventBus.Publish(new EntityPushedStepEvent(targetUnit.Id, currentPos, nextPos));

            nextTile.OnUnitPushedInto(targetUnit, state, ref remainingSteps);
            if (!targetUnit.IsAlive && targetUnit.IsRingedOut)
            {
                result.RingedOutEntityIds.Add(targetUnit.Id);
            }
        }
    }
}
