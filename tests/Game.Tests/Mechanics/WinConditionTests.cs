using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Tests.Mechanics;

public class WinConditionTests
{
    [Fact] // T19
    public void Evaluate_WhenOneTeamHasNoAliveEntities_ReturnsCorrectWinner()
    {
        var checker = new WinConditionChecker();

        var player = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxHP: 4);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 1, 1, maxHP: 4);
        var state = TestHelpers.CreateState(3, 3, player, enemy);

        Assert.Equal(MatchResult.Ongoing, checker.Evaluate(state));

        enemy.TakeDamage(4);
        Assert.Equal(MatchResult.PlayerWin, checker.Evaluate(state));

        var playerOnlyDead = TestHelpers.CreateEntity("p2", TeamType.Player, 0, 0, maxHP: 4);
        var enemyAlive = TestHelpers.CreateEntity("e2", TeamType.Enemy, 1, 1, maxHP: 4);
        var enemyWinState = TestHelpers.CreateState(3, 3, playerOnlyDead, enemyAlive);
        playerOnlyDead.TakeDamage(4);

        Assert.Equal(MatchResult.EnemyWin, checker.Evaluate(enemyWinState));
    }
}
