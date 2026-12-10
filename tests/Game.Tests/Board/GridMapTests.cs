using Game.Domain.Board;
using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Tests.Board;

public class GridMapTests
{
    [Fact] // T1
    public void IsInsideBounds_RectangularMap_ReturnsFalseOutsideBounds()
    {
        var map = new GridMap(rows: 4, cols: 6);

        Assert.True(map.IsInsideBounds(new GridPosition(0, 0)));
        Assert.True(map.IsInsideBounds(new GridPosition(3, 5)));

        Assert.False(map.IsInsideBounds(new GridPosition(-1, 0)));
        Assert.False(map.IsInsideBounds(new GridPosition(4, 0)));
        Assert.False(map.IsInsideBounds(new GridPosition(0, -1)));
        Assert.False(map.IsInsideBounds(new GridPosition(0, 6)));
    }

    [Fact] // T16
    public void CrackedTile_WhenUnitPushedThrough_BecomesChasmTile()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1);
        var state = TestHelpers.CreateState(5, 5, unit);
        var crackedPos = new GridPosition(2, 2);
        state.Map.SetTile(crackedPos, new CrackedTile(crackedPos));

        var pushResolver = new PushResolver();
        pushResolver.ResolvePush(state, unit, Direction.Right, distance: 2);

        Assert.IsType<ChasmTile>(state.Map.GetTile(crackedPos));
        Assert.True(unit.IsAlive);
        Assert.Equal(new GridPosition(2, 3), unit.Position);
    }

    [Fact] // T16 companion
    public void CrackedTile_WhenUnitStopsOn_BecomesChasmTileAndTriggersRingOut()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1);
        var state = TestHelpers.CreateState(5, 5, unit);
        var crackedPos = new GridPosition(2, 2);
        state.Map.SetTile(crackedPos, new CrackedTile(crackedPos));

        var pushResolver = new PushResolver();
        var result = pushResolver.ResolvePush(state, unit, Direction.Right, distance: 1);

        Assert.IsType<ChasmTile>(state.Map.GetTile(crackedPos));
        Assert.True(unit.IsRingedOut);
        Assert.False(unit.IsAlive);
        Assert.Contains(unit.Id, result.RingedOutEntityIds);
    }
}
