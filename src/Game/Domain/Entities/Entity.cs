using Game.Domain.Common;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities;

public class Entity
{
    public string Id { get; }
    public EntityConfig Config { get; }
    public TeamType Team { get; }
    public IAbility? PrimaryAbility { get; }

    public int CurrentHP { get; private set; }
    public GridPosition Position { get; private set; }
    public int APUsedThisTurn { get; private set; }
    public bool HasUsedAbilityThisTurn {get; private set;}
    public bool IsRingedOut { get; private set; }
    public bool IsStunned { get; private set; }
    public bool IsAnchored { get; private set; }
    public bool IsAlive => !IsRingedOut && CurrentHP > 0;
    
    public Entity(
        string id,
        EntityConfig config,
        TeamType team,
        GridPosition startPosition,
        IAbility? primaryAbility = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Entity id cannot be empty.", nameof(id));

        ArgumentNullException.ThrowIfNull(config);
        config.Validate();

        Id = id;
        Config = config;
        Team = team;
        PrimaryAbility = primaryAbility;
        CurrentHP = config.MaxHP;
        Position = startPosition;
    }

    public void MoveTo(GridPosition newPosition)
    {
        if (!IsAlive)
            return;

        Position = newPosition;
    }

    public void TakeDamage(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Damage cannot be negative.");

        if (!IsAlive || amount == 0)
            return;

        CurrentHP = Math.Max(0, CurrentHP - amount);
    }

    public void TriggerRingOut()
    {
        IsRingedOut = true;
        CurrentHP = 0;
    }

    public void ApplyStun()
    {
        if (!IsAlive)
            return;

        IsStunned = true;
    }

    public void SetAnchored(bool anchored)
    {
        if (!IsAlive)
            return;

        IsAnchored = anchored;
    }

    public int GetEffectiveMaxAP(int stunnedAPReduction = 1)
        => IsStunned
            ? Math.Max(1, Config.MaxAPPerTurn - stunnedAPReduction)
            : Config.MaxAPPerTurn;

    public bool CanSpendAP(int cost, int stunnedAPReduction = 1)
        => IsAlive && cost >= 0 && APUsedThisTurn + cost <= GetEffectiveMaxAP(stunnedAPReduction);

    public void SpendAP(int cost, int stunnedAPReduction = 1)
    {
        if (cost < 0)
            throw new ArgumentOutOfRangeException(nameof(cost), cost, "AP cost cannot be negative.");

        if (!CanSpendAP(cost, stunnedAPReduction))
            throw new InvalidOperationException($"Entity '{Id}' cannot spend {cost} AP.");

        APUsedThisTurn += cost;
    }

    public void RefundAP(int cost)
    {
        if (cost < 0)
            throw new ArgumentOutOfRangeException(nameof(cost), cost, "AP cost cannot be negative.");

        APUsedThisTurn = Math.Max(0, APUsedThisTurn - cost);
    }

    public void OnTurnStarted()
    {
        APUsedThisTurn = 0;
        IsAnchored = false;
        HasUsedAbilityThisTurn = false;
    }

    public void OnTurnEnded()
    {
        IsStunned = false;
        APUsedThisTurn = 0;
        HasUsedAbilityThisTurn = false;
    }

    internal void RestoreFromSnapshot(EntitySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Position = snapshot.Position;
        CurrentHP = snapshot.CurrentHP;
        APUsedThisTurn = snapshot.APUsedThisTurn;
        IsRingedOut = snapshot.IsRingedOut;
        IsStunned = snapshot.IsStunned;
        IsAnchored = snapshot.IsAnchored;
        HasUsedAbilityThisTurn = snapshot.HasUsedAbilityThisTurn;
    }
    public void MarkAbilityUsed()
    {
        if (!IsAlive) 
            return;
        HasUsedAbilityThisTurn = true; 
    }
}
