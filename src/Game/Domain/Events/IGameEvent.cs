using Game.Domain.Common;

namespace Game.Domain.Events;

public interface IGameEvent
{
}

public record EntityMovedEvent(string EntityId, GridPosition From, GridPosition To) : IGameEvent;

public record EntityPushedStepEvent(string EntityId, GridPosition From, GridPosition To) : IGameEvent;

public record CollisionEvent(
    string PrimaryEntityId,
    string? SecondaryEntityId,
    GridPosition ImpactPosition,
    int DamageDealt,
    bool AppliedStun) : IGameEvent;

public record EntityRingOutEvent(string EntityId, GridPosition LastPosition) : IGameEvent;

public record TileChangedEvent(GridPosition Position, string OldTileCode, string NewTileCode) : IGameEvent;
