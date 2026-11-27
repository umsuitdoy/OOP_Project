namespace Game.Domain.Ports;

public interface IMapRepository
{
    MapDefinition LoadMap(string mapId);
    IReadOnlyList<string> GetAvailableMapIds();
}
