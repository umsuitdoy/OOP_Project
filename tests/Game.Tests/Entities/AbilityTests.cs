using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;

namespace Game.Tests.Entities;

public class AbilityTests
{
    [Fact] // T27
    public void GustPushAndGrapple_BlockedByPillarOrUnit_CannotTargetThroughLineOfSight()
    {
        var gustUnit = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            ability: new GustPushAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 3,
            abilityDamage: 1,
            pushDistance: 2);
        var grappleUnit = TestHelpers.CreateEntity(
            "p2",
            TeamType.Player,
            0,
            0,
            ability: new GrappleAnchorAbility(),
            abilityRangeMin: 0,
            abilityRangeMax: 3,
            abilityDamage: 1,
            pushDistance: 2);
        var middleUnit = TestHelpers.CreateEntity("e2", TeamType.Enemy, 0, 1, maxHP: 4);
        var farEnemy1 = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var farEnemy2 = TestHelpers.CreateEntity("e3", TeamType.Enemy, 0, 2, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, gustUnit, grappleUnit, middleUnit, farEnemy1, farEnemy2);

        var pillarPos = new GridPosition(2, 1);
        state.Map.SetTile(pillarPos, new PillarTile(pillarPos));

        // Pillar blocks GustPush targeting (2,2); unit at (0,1) blocks GrappleAnchor targeting (0,2).
        Assert.False(gustUnit.PrimaryAbility!.CanTarget(state, gustUnit, farEnemy1.Position));
        Assert.False(grappleUnit.PrimaryAbility!.CanTarget(state, grappleUnit, farEnemy2.Position));
        Assert.True(grappleUnit.PrimaryAbility!.CanTarget(state, grappleUnit, middleUnit.Position));
    }

    [Fact] // T27 companion
    public void GustPush_OnOpenPath_DealsAbilityDamageAndPushes()
    {
        var caster = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            ability: new GustPushAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 2,
            abilityDamage: 1,
            pushDistance: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 1, maxHP: 4);
        var state = TestHelpers.CreateState(5, 6, caster, enemy);

        var result = caster.PrimaryAbility!.Execute(state, caster, enemy.Position, new PushResolver());

        Assert.NotNull(result);
        Assert.Equal(3, enemy.CurrentHP);
        Assert.Equal(new GridPosition(2, 3), enemy.Position);
        Assert.Contains(enemy.Id, result!.DamagedEntityIds);
    }

    [Fact] // T28
    public void GrappleAnchor_PullsEnemyToAdjacentTile_StopsBeforeCasterWithoutSelfCollision()
    {
        var caster = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            maxHP: 6,
            ability: new GrappleAnchorAbility(),
            abilityRangeMin: 0,
            abilityRangeMax: 3,
            abilityDamage: 1,
            pushDistance: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, caster, enemy);

        caster.PrimaryAbility!.Execute(state, caster, enemy.Position, new PushResolver());

        Assert.True(caster.IsAnchored);
        Assert.Equal(6, caster.CurrentHP);
        Assert.Equal(new GridPosition(2, 1), enemy.Position);
        Assert.Equal(3, enemy.CurrentHP);
    }

    [Fact] // T28 companion
    public void GrappleAnchor_PullsAlly_DoesNotDealAbilityDamage()
    {
        var caster = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            maxHP: 6,
            ability: new GrappleAnchorAbility(),
            abilityRangeMin: 0,
            abilityRangeMax: 3,
            abilityDamage: 1,
            pushDistance: 2);
        var ally = TestHelpers.CreateEntity("p2", TeamType.Player, 2, 3, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, caster, ally);

        caster.PrimaryAbility!.Execute(state, caster, ally.Position, new PushResolver());

        Assert.Equal(new GridPosition(2, 1), ally.Position);
        Assert.Equal(4, ally.CurrentHP);
        Assert.Equal(6, caster.CurrentHP);
    }

    [Fact] // T29
    public void TerraformAbility_RiftFracture_TransitionsNormalToCrackedToChasmAndAffectsOccupant()
    {
        var caster = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            maxHP: 4,
            ability: new TerraformAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 3,
            abilityDamage: 1,
            pushDistance: 1);
        var enemyOpen = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var enemyPinned = TestHelpers.CreateEntity("e2", TeamType.Enemy, 1, 2, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, caster, enemyOpen, enemyPinned);
        var resolver = new PushResolver();
        var ability = caster.PrimaryAbility!;

        var emptyTarget = new GridPosition(3, 0);
        var pillarTarget = new GridPosition(0, 0);
        var behindPinned = new GridPosition(1, 3);
        state.Map.SetTile(pillarTarget, new PillarTile(pillarTarget));
        state.Map.SetTile(behindPinned, new PillarTile(behindPinned));
        state.Map.SetTile(enemyPinned.Position, new CrackedTile(enemyPinned.Position));

        // Cannot target PillarTile; empty Normal -> Cracked -> Chasm.
        Assert.False(ability.CanTarget(state, caster, pillarTarget));
        ability.Execute(state, caster, emptyTarget, resolver);
        Assert.IsType<CrackedTile>(state.Map.GetTile(emptyTarget));
        ability.Execute(state, caster, emptyTarget, resolver);
        Assert.IsType<ChasmTile>(state.Map.GetTile(emptyTarget));

        // Occupied NormalTile: deals 1 damage, pushes 1 tile, cracks tile.
        var openPos = enemyOpen.Position;
        ability.Execute(state, caster, openPos, resolver);
        Assert.IsType<CrackedTile>(state.Map.GetTile(openPos));
        Assert.Equal(3, enemyOpen.CurrentHP);
        Assert.Equal(new GridPosition(2, 3), enemyOpen.Position);

        // Occupied CrackedTile blocked behind by PillarTile: collapses to Chasm & OnUnitStoppedOn rings out occupant.
        var pinnedPos = enemyPinned.Position;
        var pinnedResult = ability.Execute(state, caster, pinnedPos, resolver);
        Assert.IsType<ChasmTile>(state.Map.GetTile(pinnedPos));
        Assert.True(enemyPinned.IsRingedOut);
        Assert.False(enemyPinned.IsAlive);
        Assert.Contains(enemyPinned.Id, pinnedResult!.RingedOutEntityIds);
    }
}
