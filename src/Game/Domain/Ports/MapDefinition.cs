using Game.Domain.Board;
using Game.Domain.Common;

namespace Game.Domain.Ports;

public record EntitySpawnInfo(string TypeCode, TeamType Team, GridPosition Position);

public class MapDefinition
{
    public string MapId { get; }
    public string Name { get; }
    public GridMap Map { get; }
    public IReadOnlyList<EntitySpawnInfo> Spawns { get; }

    public MapDefinition(string mapId, string name, GridMap map, IReadOnlyList<EntitySpawnInfo> spawns)
    {
        if (string.IsNullOrWhiteSpace(mapId))
            throw new ArgumentException("MapId cannot be empty.", nameof(mapId));

        MapId = mapId;
        Name = string.IsNullOrWhiteSpace(name) ? mapId : name;
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Spawns = spawns ?? throw new ArgumentNullException(nameof(spawns));
    }
}
