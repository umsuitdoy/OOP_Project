using Game.Domain.Entities;

namespace Game.Domain.Ports;

public interface IConfigProvider
{
    GameConfig GetGameConfig();
    EntityConfig GetEntityConfig(string typeCode);
    IReadOnlyDictionary<string, EntityConfig> GetAllEntityConfigs();
}
