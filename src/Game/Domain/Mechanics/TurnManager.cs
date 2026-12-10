using Game.Domain.Common;
using Game.Domain.Entities;

namespace Game.Domain.Mechanics;

public class TurnManager
{
    public int MaxTeamAP { get; }
    public int StunnedAPReduction { get; }
    public TeamType CurrentTeam { get; private set; }
    public int RemainingTeamAP { get; private set; }
    public int TurnNumber { get; private set; }

    public TurnManager(int maxTeamAP = 3, int stunnedAPReduction = 1)
    {
        if (maxTeamAP <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxTeamAP), maxTeamAP, "MaxTeamAP must be greater than zero.");

        if (stunnedAPReduction < 0)
            throw new ArgumentOutOfRangeException(nameof(stunnedAPReduction), stunnedAPReduction, "StunnedAPReduction cannot be negative.");

        MaxTeamAP = maxTeamAP;
        StunnedAPReduction = stunnedAPReduction;
        CurrentTeam = TeamType.Player;
        RemainingTeamAP = maxTeamAP;
        TurnNumber = 1;
    }

    public void BeginTurn(TeamType nextTeam, IEnumerable<Entity> allEntities)
    {
        ArgumentNullException.ThrowIfNull(allEntities);

        var entities = allEntities as ICollection<Entity> ?? allEntities.ToList();

        foreach (var entity in entities)
        {
            if (entity.Team == CurrentTeam)
                entity.OnTurnEnded();
        }

        CurrentTeam = nextTeam;
        RemainingTeamAP = MaxTeamAP;
        TurnNumber++;

        foreach (var entity in entities)
        {
            if (entity.Team == nextTeam)
                entity.OnTurnStarted();
        }
    }

    public bool CanEntityAct(Entity entity, int apCost = 1)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return apCost >= 0
            && entity.IsAlive
            && entity.Team == CurrentTeam
            && RemainingTeamAP >= apCost
            && entity.CanSpendAP(apCost, StunnedAPReduction);
    }

    public bool CanEntityUseAbility(Entity entity, int apCost = 1)
        => CanEntityAct(entity, apCost) && !entity.HasUsedAbilityThisTurn;

    public bool TrySpendAP(Entity entity, int apCost)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (!CanEntityAct(entity, apCost))
            return false;

        entity.SpendAP(apCost, StunnedAPReduction);
        RemainingTeamAP -= apCost;
        return true;
    }

    public void RefundAP(Entity entity, int apCost)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (apCost < 0)
            throw new ArgumentOutOfRangeException(nameof(apCost), apCost, "AP cost cannot be negative.");

        entity.RefundAP(apCost);
        RemainingTeamAP = Math.Min(MaxTeamAP, RemainingTeamAP + apCost);
    }

    internal void Restore(TeamType currentTeam, int remainingTeamAP, int turnNumber)
    {
        CurrentTeam = currentTeam;
        RemainingTeamAP = Math.Clamp(remainingTeamAP, 0, MaxTeamAP);
        TurnNumber = Math.Max(1, turnNumber);
    }
}
