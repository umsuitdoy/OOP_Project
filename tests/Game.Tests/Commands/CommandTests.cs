using Game.Domain.Board.Tiles;
using Game.Domain.Commands;
using Game.Domain.Common;
using Game.Domain.Entities.Abilities;
using Game.Domain.Mechanics;

namespace Game.Tests.Commands;

public class CommandTests
{
    [Fact] // T7
    public void MoveCommand_IntoPillarChasmOrOccupiedTile_CanExecuteIsFalse()
    {
        var mover = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 2, moveRange: 2);
        var blocker = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 3);
        var state = TestHelpers.CreateState(5, 5, mover, blocker);

        var pillarPos = new GridPosition(2, 1);
        var chasmPos = new GridPosition(1, 2);
        state.Map.SetTile(pillarPos, new PillarTile(pillarPos));
        state.Map.SetTile(chasmPos, new ChasmTile(chasmPos));

        Assert.False(new MoveCommand(mover.Id, pillarPos).CanExecute(state));
        Assert.False(new MoveCommand(mover.Id, chasmPos).CanExecute(state));
        Assert.False(new MoveCommand(mover.Id, blocker.Position).CanExecute(state));
    }

    [Fact] // T8
    public void MoveCommand_ExecuteThenUndo_RestoresPositionAndAP()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 2, moveRange: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 4, 4);
        var state = TestHelpers.CreateState(5, 5, unit, enemy);

        var targetPos = new GridPosition(2, 3);
        var cmd = new MoveCommand(unit.Id, targetPos);

        Assert.True(cmd.CanExecute(state));
        cmd.Execute(state);

        Assert.Equal(targetPos, unit.Position);
        Assert.Equal(2, state.TurnManager.RemainingTeamAP);
        Assert.Equal(1, unit.APUsedThisTurn);

        cmd.Undo(state);

        Assert.Equal(new GridPosition(2, 2), unit.Position);
        Assert.Equal(3, state.TurnManager.RemainingTeamAP);
        Assert.Equal(0, unit.APUsedThisTurn);
    }

    [Fact] // T17
    public void UseAbilityCommand_ChainPushAndCrackedTile_UndoRestoresEntireState()
    {
        var caster = TestHelpers.CreateEntity(
            "p1",
            TeamType.Player,
            2,
            0,
            maxHP: 4,
            ability: new GustPushAbility(),
            abilityRangeMin: 1,
            abilityRangeMax: 2,
            abilityDamage: 1,
            pushDistance: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 1, maxHP: 4);
        var state = TestHelpers.CreateState(5, 5, caster, enemy);

        var crackedPos = new GridPosition(2, 2);
        var chasmPos = new GridPosition(2, 3);
        state.Map.SetTile(crackedPos, new CrackedTile(crackedPos));
        state.Map.SetTile(chasmPos, new ChasmTile(chasmPos));

        var cmd = new UseAbilityCommand(caster.Id, enemy.Position, new PushResolver());
        cmd.Execute(state);

        Assert.False(enemy.IsAlive);
        Assert.True(enemy.IsRingedOut);
        Assert.IsType<ChasmTile>(state.Map.GetTile(crackedPos));
        Assert.True(state.IsGameOver);

        cmd.Undo(state);

        Assert.True(enemy.IsAlive);
        Assert.False(enemy.IsRingedOut);
        Assert.Equal(4, enemy.CurrentHP);
        Assert.Equal(new GridPosition(2, 1), enemy.Position);
        Assert.IsType<CrackedTile>(state.Map.GetTile(crackedPos));
        Assert.False(state.IsGameOver);
        Assert.Equal(3, state.TurnManager.RemainingTeamAP);
        Assert.Equal(0, caster.APUsedThisTurn);
    }

    [Fact] // T18
    public void CommandManager_AfterEndTurnCommand_CannotUndoPreviousTurn()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 2, 2, moveRange: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 4, 4);
        var state = TestHelpers.CreateState(5, 5, unit, enemy);
        var manager = new CommandManager();

        Assert.True(manager.ExecuteCommand(new MoveCommand(unit.Id, new GridPosition(2, 3)), state));
        Assert.True(manager.CanUndo);

        Assert.True(manager.ExecuteCommand(new EndTurnCommand(), state));
        Assert.False(manager.CanUndo);
        Assert.False(manager.UndoLast(state));
        Assert.Equal(TeamType.Enemy, state.TurnManager.CurrentTeam);
    }

    [Fact] // T26
    public void MoveCommand_BlockedByWallOrUnits_CannotJumpOverObstacles()
    {
        var unit = TestHelpers.CreateEntity("p1", TeamType.Player, 1, 0, moveRange: 2);
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 2, 2);
        var state = TestHelpers.CreateState(3, 3, unit, enemy);

        for (int r = 0; r < 3; r++)
        {
            var wallPos = new GridPosition(r, 1);
            state.Map.SetTile(wallPos, new PillarTile(wallPos));
        }

        // Manhattan distance is 2, but column 1 is completely blocked by PillarTiles.
        var behindWall = new GridPosition(1, 2);
        Assert.False(new MoveCommand(unit.Id, behindWall).CanExecute(state));
    }

    [Fact] // T30
    public void Commands_WhenGameIsOver_CannotExecute()
    {
        var player = TestHelpers.CreateEntity("p1", TeamType.Player, 1, 1, ability: new GustPushAbility());
        var enemy = TestHelpers.CreateEntity("e1", TeamType.Enemy, 1, 2, maxHP: 1);
        var state = TestHelpers.CreateState(4, 4, player, enemy);

        enemy.TakeDamage(1);
        state.CheckWinCondition();

        Assert.True(state.IsGameOver);
        Assert.False(new MoveCommand(player.Id, new GridPosition(1, 0)).CanExecute(state));
        Assert.False(new UseAbilityCommand(player.Id, new GridPosition(1, 2), new PushResolver()).CanExecute(state));
        Assert.False(new EndTurnCommand().CanExecute(state));
    }
}
