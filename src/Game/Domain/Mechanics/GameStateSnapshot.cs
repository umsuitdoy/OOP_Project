using Game.Domain.Board;
using Game.Domain.Common;

namespace Game.Domain.Mechanics;

public record EntitySnapshot(
    string Id,
    GridPosition Position,
    int CurrentHP,
    int APUsedThisTurn,
    bool IsRingedOut,
    bool IsStunned,
    bool IsAnchored);

public class GameStateSnapshot
{
    public GridMap MapClone { get; }
    public IReadOnlyList<EntitySnapshot> EntitySnapshots { get; }
    public TeamType CurrentTeam { get; }
    public int RemainingTeamAP { get; }
    public int TurnNumber { get; }

    public GameStateSnapshot(
        GridMap mapClone,
        IEnumerable<EntitySnapshot> entitySnapshots,
        TeamType currentTeam,
        int remainingTeamAP,
        int turnNumber)
    {
        ArgumentNullException.ThrowIfNull(mapClone);
        ArgumentNullException.ThrowIfNull(entitySnapshots);

        MapClone = mapClone;
        EntitySnapshots = entitySnapshots.ToList();
        CurrentTeam = currentTeam;
        RemainingTeamAP = remainingTeamAP;
        TurnNumber = turnNumber;
    }
}
