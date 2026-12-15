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
    bool IsAnchored,
    bool HasUsedAbilityThisTurn
    );

public class GameStateSnapshot
{
    public GridMap MapClone { get; }
    public IReadOnlyList<EntitySnapshot> EntitySnapshots { get; }
    public TeamType CurrentTeam { get; }
    public int RemainingTeamAP { get; }
    public int TurnNumber { get; }
    public bool IsGameOver { get; }
    public MatchResult MatchResult { get; }
    public TeamType? Winner { get; }
    public int TurnsWithoutProgress { get; }
    internal (long HP, int Terrain)? TurnStart { get; }

    public GameStateSnapshot(
        GridMap mapClone,
        IEnumerable<EntitySnapshot> entitySnapshots,
        TeamType currentTeam,
        int remainingTeamAP,
        int turnNumber,
        bool isGameOver = false,
        MatchResult matchResult = MatchResult.Ongoing,
        TeamType? winner = null,
        int turnsWithoutProgress = 0,
        (long HP, int Terrain)? turnStart = null)
    {
        ArgumentNullException.ThrowIfNull(mapClone);
        ArgumentNullException.ThrowIfNull(entitySnapshots);

        MapClone = mapClone;
        EntitySnapshots = entitySnapshots.ToList();
        CurrentTeam = currentTeam;
        RemainingTeamAP = remainingTeamAP;
        TurnNumber = turnNumber;
        IsGameOver = isGameOver;
        MatchResult = matchResult;
        Winner = winner;
        TurnsWithoutProgress = turnsWithoutProgress;
        TurnStart = turnStart;
    }
}
