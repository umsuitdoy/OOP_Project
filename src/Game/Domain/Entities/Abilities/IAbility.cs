using Game.Domain.Common;
using Game.Domain.Mechanics;

namespace Game.Domain.Entities.Abilities;

public interface IAbility
{
    string Code { get; }
    string Name { get; }
    int APCost { get; }
    int Range { get; }

    bool CanTarget(GameState state, Entity caster, GridPosition target);
    PushResolutionResult? Execute(GameState state, Entity caster, GridPosition target, PushResolver pushResolver);
    PushResolutionResult? Preview(GameState state, Entity caster, GridPosition target, PushResolver pushResolver);
}
