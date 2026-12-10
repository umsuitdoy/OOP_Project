using Game.Domain.Board.Tiles;
using Game.Domain.Bot;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;

namespace Game.Tests.Bot;

public class BotStrategyTests
{
    [Fact] // T20
    public void GreedyBotStrategy_WhenRingOutOpportunityExists_ChoosesRingOutCommand()
    {
        var botUnit = TestHelpers.CreateEntity(
            "e1",
            TeamType.Enemy,
            2,
            2,
            maxHP: 4,
            ability: new GustPushAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 2,
            abilityDamage: 1,
            pushDistance: 2);
        var playerUnit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, botUnit, playerUnit);
        var chasmPos = new GridPosition(2, 0);
        state.Map.SetTile(chasmPos, new ChasmTile(chasmPos));
        state.TurnManager.BeginTurn(TeamType.Enemy, state.Entities);

        var greedyBot = new GreedyBotStrategy();
        var resolver = new PushResolver();

        var chosen = greedyBot.ChooseNextAction(state, resolver);

        Assert.IsType<UseAbilityCommand>(chosen);
        chosen!.Execute(state);
        Assert.True(playerUnit.IsRingedOut);
        Assert.False(playerUnit.IsAlive);
    }

    [Fact] // T21
    public void GreedyBotStrategy_AfterEvaluatingActions_DoesNotMutateGameState()
    {
        var botUnit = TestHelpers.CreateEntity(
            "e1",
            TeamType.Enemy,
            2,
            2,
            maxHP: 4,
            ability: new GustPushAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 2,
            abilityDamage: 1,
            pushDistance: 2);
        var playerUnit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 1, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, botUnit, playerUnit);
        var crackedPos = new GridPosition(2, 0);
        state.Map.SetTile(crackedPos, new CrackedTile(crackedPos));
        state.TurnManager.BeginTurn(TeamType.Enemy, state.Entities);

        var snapshotBefore = state.Entities
            .Select(e => (e.Id, e.Position, e.CurrentHP, e.IsAlive, e.IsStunned, e.IsAnchored, e.APUsedThisTurn))
            .ToList();
        int apBefore = state.TurnManager.RemainingTeamAP;
        string tileCodeBefore = state.Map.GetTile(crackedPos).TileCode;

        var greedyBot = new GreedyBotStrategy();
        var chosen = greedyBot.ChooseNextAction(state, new PushResolver());

        Assert.NotNull(chosen);
        Assert.Equal(apBefore, state.TurnManager.RemainingTeamAP);
        Assert.Equal(tileCodeBefore, state.Map.GetTile(crackedPos).TileCode);

        var snapshotAfter = state.Entities
            .Select(e => (e.Id, e.Position, e.CurrentHP, e.IsAlive, e.IsStunned, e.IsAnchored, e.APUsedThisTurn))
            .ToList();
        Assert.Equal(snapshotBefore, snapshotAfter);
    }
}
