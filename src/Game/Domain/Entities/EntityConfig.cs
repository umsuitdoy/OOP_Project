namespace Game.Domain.Entities;

public class EntityConfig
{
    public string TypeCode { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int MaxHP { get; init; }
    public int MoveRange { get; init; }
    public int MaxAPPerTurn { get; init; } = 2;
    public string AbilityCode { get; init; } = string.Empty;
    public int AbilityRangeMin { get; init; } = 1;
    public int AbilityRangeMax { get; init; } = 2;
    public int AbilityDamage { get; init; } = 1;
    public int PushDistance { get; init; } = 2;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(TypeCode))
            throw new ArgumentException("TypeCode cannot be empty.", nameof(TypeCode));

        if (MaxHP <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxHP), MaxHP, "MaxHP must be greater than zero.");

        if (MoveRange < 0)
            throw new ArgumentOutOfRangeException(nameof(MoveRange), MoveRange, "MoveRange cannot be negative.");

        if (MaxAPPerTurn <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxAPPerTurn), MaxAPPerTurn, "MaxAPPerTurn must be greater than zero.");

        if (AbilityRangeMin < 0)
            throw new ArgumentOutOfRangeException(nameof(AbilityRangeMin), AbilityRangeMin, "AbilityRangeMin cannot be negative.");

        if (AbilityRangeMax < AbilityRangeMin)
            throw new ArgumentOutOfRangeException(nameof(AbilityRangeMax), AbilityRangeMax, "AbilityRangeMax cannot be less than AbilityRangeMin.");

        if (AbilityDamage < 0)
            throw new ArgumentOutOfRangeException(nameof(AbilityDamage), AbilityDamage, "AbilityDamage cannot be negative.");

        if (PushDistance < 0)
            throw new ArgumentOutOfRangeException(nameof(PushDistance), PushDistance, "PushDistance cannot be negative.");
    }
}
