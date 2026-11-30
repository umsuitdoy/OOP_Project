using Game.Domain.Commands;
using Game.Domain.Mechanics;

namespace Game.Domain.Bot;

public class RandomBotStrategy : IBotStrategy
{
    private readonly Random _random;

    public string Name => "Random Bot";

    public RandomBotStrategy(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public IGameCommand? ChooseNextAction(GameState state, PushResolver pushResolver)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(pushResolver);

        var actions = BotActionGenerator.GenerateValidCommands(state, pushResolver);
        if (actions.Count == 0)
            return null;

        return actions[_random.Next(actions.Count)];
    }
}
