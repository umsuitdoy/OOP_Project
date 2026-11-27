namespace Game.Domain.Entities;

public class EntityConfig
{
    public string TypeCode { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int MaxHP { get; init; }
    public int MoveRange { get; init; }
    public int MaxAPPerTurn { get; init; } = 2;
    public string AbilityCode { get; init; } = string.Empty;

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
    }
}
