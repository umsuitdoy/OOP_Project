using Game.Domain.Common;

namespace Game.Domain.Mechanics;

public record PushStepRecord(string EntityId, GridPosition From, GridPosition To);

public class PushResolutionResult
{
    public List<PushStepRecord> Steps { get; } = new();
    public List<string> RingedOutEntityIds { get; } = new();
    public List<string> DamagedEntityIds { get; } = new();
    public List<string> StunnedEntityIds { get; } = new();
    public List<GridPosition> CollisionPositions { get; } = new();
    public bool WasStoppedByAnchor { get; set; }
    public bool HitMaxStepsLimit { get; set; }
}
