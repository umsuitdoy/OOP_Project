using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Tests.Mechanics;

public class TurnManagerTests
{
    [Fact] // T4
    public void TurnManager_AfterSpending3SharedAP_RejectsFourthAction()
    {
        var unit1 = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxAPPerTurn: 2);
        var unit2 = TestHelpers.CreateEntity("p2", TeamType.Player, 0, 1, maxAPPerTurn: 2);
        var turnManager = new TurnManager(maxTeamAP: 3, stunnedAPReduction: 1);

        Assert.True(turnManager.TrySpendAP(unit1, 2));
        Assert.True(turnManager.TrySpendAP(unit2, 1));

        Assert.Equal(0, turnManager.RemainingTeamAP);
        Assert.False(turnManager.CanEntityAct(unit2, 1));
    }

    [Fact] // T5
    public void TurnManager_EntityAtStaminaCap_CannotActThirdTime()
    {
        var unit1 = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxAPPerTurn: 2);
        var turnManager = new TurnManager(maxTeamAP: 3, stunnedAPReduction: 1);

        Assert.True(turnManager.TrySpendAP(unit1, 2));

        Assert.Equal(1, turnManager.RemainingTeamAP);
        Assert.False(turnManager.CanEntityAct(unit1, 1));
    }

    [Fact] // T6
    public void TurnManager_StunnedEntity_HasMaxOneAPThisTurn()
    {
        var unit1 = TestHelpers.CreateEntity("p1", TeamType.Player, 0, 0, maxAPPerTurn: 2);
        var turnManager = new TurnManager(maxTeamAP: 3, stunnedAPReduction: 1);

        unit1.ApplyStun();

        Assert.Equal(1, unit1.GetEffectiveMaxAP(stunnedAPReduction: 1));
        Assert.Equal(1, unit1.GetEffectiveMaxAP(stunnedAPReduction: 5));
        Assert.True(turnManager.TrySpendAP(unit1, 1));
        Assert.False(turnManager.CanEntityAct(unit1, 1));
    }
}
