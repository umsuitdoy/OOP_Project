using Game.Domain.Board;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;
using Game.Domain.Ports;

namespace Game.Tests;

internal static class TestHelpers
{
    public static GameConfig CreateGameConfig(
        int teamAP = 3,
        int defaultMaxAPPerTurn = 2,
        int collisionDamage = 1,
        int stunnedAPReduction = 1,
        int maxPushSteps = 10)
    {
        return new GameConfig
        {
            TeamAP = teamAP,
            DefaultMaxAPPerTurn = defaultMaxAPPerTurn,
            CollisionDamage = collisionDamage,
            StunnedAPReduction = stunnedAPReduction,
            MaxPushSteps = maxPushSteps
        };
    }

    public static EntityConfig CreateConfig(
        string typeCode = "e1",
        string displayName = "Test Unit",
        int maxHP = 4,
        int moveRange = 2,
        int maxAPPerTurn = 2,
        string abilityCode = "gust_push",
        int abilityRangeMin = 1,
        int abilityRangeMax = 2,
        int abilityDamage = 1,
        int pushDistance = 2)
    {
        return new EntityConfig
        {
            TypeCode = typeCode,
            DisplayName = displayName,
            MaxHP = maxHP,
            MoveRange = moveRange,
            MaxAPPerTurn = maxAPPerTurn,
            AbilityCode = abilityCode,
            AbilityRangeMin = abilityRangeMin,
            AbilityRangeMax = abilityRangeMax,
            AbilityDamage = abilityDamage,
            PushDistance = pushDistance
        };
    }

    public static Entity CreateEntity(
        string id,
        TeamType team,
        int row,
        int col,
        int maxHP = 4,
        int moveRange = 2,
        int maxAPPerTurn = 2,
        IAbility? ability = null,
        int abilityRangeMin = 1,
        int abilityRangeMax = 2,
        int abilityDamage = 1,
        int pushDistance = 2)
    {
        var config = CreateConfig(
            typeCode: ability?.Code ?? "e1",
            maxHP: maxHP,
            moveRange: moveRange,
            maxAPPerTurn: maxAPPerTurn,
            abilityCode: ability?.Code ?? string.Empty,
            abilityRangeMin: abilityRangeMin,
            abilityRangeMax: abilityRangeMax,
            abilityDamage: abilityDamage,
            pushDistance: pushDistance);

        return new Entity(id, config, team, new GridPosition(row, col), ability);
    }

    public static GameState CreateState(int rows, int cols, params Entity[] entities)
    {
        var map = new GridMap(rows, cols);
        return new GameState(map, entities, CreateGameConfig());
    }

    public static string FindRepoRoot()
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "src", "Game", "Domain")))
        {
            dir = Directory.GetParent(dir)?.FullName
                ?? throw new DirectoryNotFoundException("Cannot locate repository root containing src/Game/Domain.");
        }

        return dir;
    }
}
