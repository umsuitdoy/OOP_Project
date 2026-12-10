using Game.Domain.Common;

namespace Game.Tests.Entities;

public class EntityTests
{
    [Fact] // T2
    public void TakeDamage_ExceedingCurrentHP_ClampsToZero()
    {
        var entity = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxHP: 4);

        entity.TakeDamage(10);

        Assert.Equal(0, entity.CurrentHP);
        Assert.False(entity.IsAlive);
    }

    [Fact] // T3
    public void TakeDamage_NegativeAmount_ThrowsArgumentOutOfRangeException()
    {
        var entity = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxHP: 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => entity.TakeDamage(-1));
    }

    [Fact] // T3 companion
    public void EntityConfig_InvalidValues_ThrowsArgumentOutOfRangeException()
    {
        var zeroHp = TestHelpers.CreateConfig(maxHP: 0);
        var negativeMove = TestHelpers.CreateConfig(moveRange: -1);
        var invalidRange = TestHelpers.CreateConfig(abilityRangeMin: 3, abilityRangeMax: 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => zeroHp.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => negativeMove.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidRange.Validate());
    }
}
