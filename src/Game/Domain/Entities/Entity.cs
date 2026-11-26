using Game.Domain.Common;

namespace Game.Domain.Entities;

public class Entity
{
    public string Id { get; }
    public EntityConfig Config { get; }
    public TeamType Team { get; }

    public int CurrentHP { get; private set; }
    public GridPosition Position { get; private set; }
    public int APUsedThisTurn { get; private set; }
    public bool IsRingedOut { get; private set; }
    public bool IsStunned { get; private set; }
    public bool IsAnchored { get; private set; }

    public bool IsAlive => !IsRingedOut && CurrentHP > 0;

    public Entity(string id, EntityConfig config, TeamType team, GridPosition startPosition)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Entity id cannot be empty.", nameof(id));

        ArgumentNullException.ThrowIfNull(config);
        config.Validate();

        Id = id;
        Config = config;
        Team = team;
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
}
