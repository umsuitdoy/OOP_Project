namespace Game.Infrastructure;

public class AssetPathResolver
{
    private readonly string _baseDir;

    public AssetPathResolver(string? baseDirectory = null)
    {
        _baseDir = string.IsNullOrWhiteSpace(baseDirectory)
            ? AppContext.BaseDirectory
            : baseDirectory;
    }

    public string GetConfigPath(string fileName) => GetAssetFilePath("config", fileName, nameof(fileName));

    public string GetMapPath(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId))
            throw new ArgumentException("Map ID cannot be empty.", nameof(mapId));

        return Path.Combine(_baseDir, "assets", "maps", $"{mapId}.json");
    }

    public string GetMapsDirectory() => Path.Combine(_baseDir, "assets", "maps");

    public string GetVfxPath(string fileName) => GetAssetFilePath("vfx", fileName, nameof(fileName));

    public string GetSpritePath(string fileName) => GetAssetFilePath("sprites", fileName, nameof(fileName));

    private string GetAssetFilePath(string subfolder, string fileName, string paramName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name cannot be empty.", paramName);

        return Path.Combine(_baseDir, "assets", subfolder, fileName);
    }
}
