namespace Game.Domain.Ports;

public class GameConfig
{
    public int TeamAP { get; init; }
    public int DefaultMaxAPPerTurn { get; init; }
    public int CollisionDamage { get; init; }
    public int StunnedAPReduction { get; init; } = 1;
    public int MaxPushSteps { get; init; } = 10;

    public void Validate()
    {
        if (TeamAP <= 0)
            throw new ArgumentOutOfRangeException(nameof(TeamAP), TeamAP, "TeamAP must be greater than zero.");

        if (DefaultMaxAPPerTurn <= 0)
            throw new ArgumentOutOfRangeException(nameof(DefaultMaxAPPerTurn), DefaultMaxAPPerTurn, "DefaultMaxAPPerTurn must be greater than zero.");

        if (CollisionDamage <= 0)
            throw new ArgumentOutOfRangeException(nameof(CollisionDamage), CollisionDamage, "CollisionDamage must be greater than zero.");

        if (StunnedAPReduction < 0)
            throw new ArgumentOutOfRangeException(nameof(StunnedAPReduction), StunnedAPReduction, "StunnedAPReduction cannot be negative.");

        if (MaxPushSteps <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxPushSteps), MaxPushSteps, "MaxPushSteps must be greater than zero.");
    }
}
