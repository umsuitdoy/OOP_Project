using Game.Domain.Commands;
using Game.Domain.Mechanics;

namespace Game.Domain.Bot;

public interface IBotStrategy
{
    string Name { get; }
    IGameCommand? ChooseNextAction(GameState state, PushResolver pushResolver);
}
