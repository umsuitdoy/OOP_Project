using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Tests.Mechanics;

public class PushResolverTests
{
    [Fact] // T9
    public void ResolvePush_OutOfBounds_TriggersRingOut()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 0);
        var state = TestHelpers.CreateState(5, 5, unit);
        var resolver = new PushResolver();

        var result = resolver.ResolvePush(state, unit, Direction.Left, distance: 1);

        Assert.True(unit.IsRingedOut);
        Assert.False(unit.IsAlive);
        Assert.Contains(unit.Id, result.RingedOutEntityIds);
    }

    [Fact] // T10
    public void ResolvePush_IntoChasmTile_TriggersRingOut()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 2);
        var state = TestHelpers.CreateState(5, 5, unit);
        var chasmPos = new GridPosition(2, 3);
        state.Map.SetTile(chasmPos, new ChasmTile(chasmPos));
        var resolver = new PushResolver();

        var result = resolver.ResolvePush(state, unit, Direction.Right, distance: 1);

        Assert.True(unit.IsRingedOut);
        Assert.False(unit.IsAlive);
        Assert.Contains(unit.Id, result.RingedOutEntityIds);
    }

    [Fact] // T11
    public void ResolvePush_IntoPillarTile_StopsDealsDamageAndAppliesStun()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, unit);
        var pillarPos = new GridPosition(2, 3);
        state.Map.SetTile(pillarPos, new PillarTile(pillarPos));
        var resolver = new PushResolver();

        var result = resolver.ResolvePush(state, unit, Direction.Right, distance: 3);

        Assert.Equal(new GridPosition(2, 2), unit.Position);
        Assert.Equal(3, unit.CurrentHP);
        Assert.True(unit.IsStunned);
        Assert.Contains(unit.Id, result.StunnedEntityIds);
        Assert.Contains(pillarPos, result.CollisionPositions);
    }

    [Fact] // T12
    public void ResolvePush_UnitHitsAnotherUnit_BothTakeDamageAndSecondMovesBackOne()
    {
        var unitA = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var unitB = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, unitA, unitB);
        var resolver = new PushResolver();

        resolver.ResolvePush(state, unitA, Direction.Right, distance: 2);

        Assert.Equal(new GridPosition(2, 1), unitA.Position);
        Assert.Equal(3, unitA.CurrentHP);
        Assert.Equal(new GridPosition(2, 3), unitB.Position);
        Assert.Equal(3, unitB.CurrentHP);
    }

    [Fact] // T13
    public void ResolvePush_ThreeUnitsInLine_MomentumTransfersOnlyOneHop()
    {
        var unitA = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var unitB = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var unitC = TestHelpers.CreateEntity("e2", TeamType.Enemy, 2, 3, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, unitA, unitB, unitC);
        var resolver = new PushResolver();

        resolver.ResolvePush(state, unitA, Direction.Right, distance: 2);

        Assert.Equal(new GridPosition(2, 1), unitA.Position);
        Assert.Equal(3, unitA.CurrentHP);
        Assert.Equal(new GridPosition(2, 2), unitB.Position);
        Assert.Equal(2, unitB.CurrentHP);
        Assert.Equal(new GridPosition(2, 3), unitC.Position);
        Assert.Equal(3, unitC.CurrentHP);
    }

    [Fact] // T14
    public void ResolvePush_SecondaryUnitKnockedIntoChasm_TriggersRingOut()
    {
        var unitA = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var unitB = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, unitA, unitB);
        var chasmPos = new GridPosition(2, 3);
        state.Map.SetTile(chasmPos, new ChasmTile(chasmPos));
        var resolver = new PushResolver();

        var result = resolver.ResolvePush(state, unitA, Direction.Right, distance: 2);

        Assert.True(unitB.IsRingedOut);
        Assert.False(unitB.IsAlive);
        Assert.Contains(unitB.Id, result.RingedOutEntityIds);
    }

    [Fact] // T15
    public void ResolvePush_AnchoredUnit_DoesNotMove()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        unit.SetAnchored(true);
        var state = TestHelpers.CreateState(5, 5, unit);
        var resolver = new PushResolver();

        var result = resolver.ResolvePush(state, unit, Direction.Right, distance: 3);

        Assert.Equal(new GridPosition(2, 1), unit.Position);
        Assert.True(result.WasStoppedByAnchor);
        Assert.Equal(4, unit.CurrentHP);
        Assert.False(unit.IsRingedOut);
    }
}
