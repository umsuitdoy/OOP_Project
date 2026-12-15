using Game.Domain.Common;
using Game.Domain.Commands;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;

namespace Game.Tests.Mechanics;

public class WinConditionTests
{
    [Fact]
    public void EndTurn_DrawsAfterTwentyQuietTurnsIncludingMovement()
    {
        var player = TestHelpers.CreateEntity("p", TeamType.Player, 0, 0);
        var enemy = TestHelpers.CreateEntity("e", TeamType.Enemy, 2, 2);
        var state = TestHelpers.CreateState(3, 3, player, enemy);
        var end = new EndTurnCommand();
        new MoveCommand("p", new GridPosition(0, 1)).Execute(state);
        for (int i = 1; i <= 19; i++)
        {
            end.Execute(state);
            Assert.Equal(MatchResult.Ongoing, state.CheckWinCondition());
            Assert.Equal(i, state.TurnsWithoutProgress);
        }

        var before = state.CreateSnapshot();
        end.Execute(state);
        Assert.Equal(MatchResult.Draw, state.MatchResult);
        Assert.Null(state.Winner);
        Assert.False(end.CanExecute(state));
        Assert.Equal(20, state.TurnManager.TurnNumber);

        state.Restore(before);
        player.TakeDamage(1);
        end.Execute(state);
        Assert.Equal(0, state.TurnsWithoutProgress);
        Assert.Equal(MatchResult.Ongoing, state.MatchResult);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Terraform_OnlyCommittedTerrainChangesResetCounter(bool undo)
    {
        var player = TestHelpers.CreateEntity("p", TeamType.Player, 0, 0, ability: new TerraformAbility());
        var enemy = TestHelpers.CreateEntity("e", TeamType.Enemy, 2, 2);
        var state = TestHelpers.CreateState(3, 3, player, enemy);
        var end = new EndTurnCommand();
        end.Execute(state);
        end.Execute(state);
        var command = new UseAbilityCommand("p", new GridPosition(0, 1), new PushResolver());
        command.Execute(state);
        if (undo)
            command.Undo(state);

        end.Execute(state);
        Assert.Equal(undo ? 3 : 0, state.TurnsWithoutProgress);
    }

    [Fact]
    public void BothTeamsEliminated_DrawsImmediately()
    {
        var player = TestHelpers.CreateEntity("p", TeamType.Player, 0, 0);
        var enemy = TestHelpers.CreateEntity("e", TeamType.Enemy, 2, 2);
        var state = TestHelpers.CreateState(3, 3, player, enemy);
        player.TriggerRingOut();
        enemy.TriggerRingOut();
        Assert.Equal(MatchResult.Draw, state.CheckWinCondition());
    }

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
