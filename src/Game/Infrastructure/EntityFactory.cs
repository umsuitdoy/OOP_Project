using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Entities.Abilities;
using Game.Domain.Ports;

namespace Game.Infrastructure;

public class EntityFactory
{
    private readonly IConfigProvider _configProvider;

    public EntityFactory(IConfigProvider configProvider)
    {
        _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
    }

    public Entity CreateEntity(string id, string typeCode, TeamType team, GridPosition spawnPosition)
    {
        var config = _configProvider.GetEntityConfig(typeCode);
        var ability = CreateAbility(config.AbilityCode);
        return new Entity(id, config, team, spawnPosition, ability);
    }

    private static IAbility CreateAbility(string abilityCode)
    {
        return abilityCode switch
        {
            "gust_push" => new GustPushAbility(),
            "grapple_anchor" => new GrappleAnchorAbility(),
            "terraform" => new TerraformAbility(),
            _ => throw new DataLoadException($"Unknown abilityCode '{abilityCode}'.")
        };
    }
}
