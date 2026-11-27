using System.Text.Json;
using Game.Domain.Entities;
using Game.Domain.Ports;

namespace Game.Infrastructure;

public class JsonConfigProvider : IConfigProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly AssetPathResolver _pathResolver;
    private GameConfig? _gameConfig;
    private IReadOnlyDictionary<string, EntityConfig>? _entityConfigs;

    public JsonConfigProvider(AssetPathResolver pathResolver)
    {
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
    }

    public GameConfig GetGameConfig()
    {
        if (_gameConfig is not null)
            return _gameConfig;

        var path = _pathResolver.GetConfigPath("game_config.json");
        var config = ReadJsonFile<GameConfig>(path);
        ValidateInLoadContext(path, config.Validate);
        _gameConfig = config;
        return _gameConfig;
    }

    public EntityConfig GetEntityConfig(string typeCode)
    {
        if (string.IsNullOrWhiteSpace(typeCode))
            throw new DataLoadException("Mã thực thể không được để trống.");

        var configs = GetAllEntityConfigs();
        if (!configs.TryGetValue(typeCode, out var config))
            throw new DataLoadException($"Không tìm thấy cấu hình thực thể '{typeCode}'.");

        return config;
    }

    public IReadOnlyDictionary<string, EntityConfig> GetAllEntityConfigs()
    {
        if (_entityConfigs is not null)
            return _entityConfigs;

        var path = _pathResolver.GetConfigPath("units.json");
        var list = ReadJsonFile<List<EntityConfig>>(path);
        var dictionary = new Dictionary<string, EntityConfig>(StringComparer.Ordinal);

        ValidateInLoadContext(path, () =>
        {
            foreach (var item in list)
            {
                if (item is null)
                    throw new ArgumentException("Mục cấu hình thực thể bị null.");

                item.Validate();

                if (!dictionary.TryAdd(item.TypeCode, item))
                    throw new ArgumentException($"Trùng lặp mã thực thể '{item.TypeCode}'.");
            }
        });

        _entityConfigs = dictionary;
        return _entityConfigs;
    }

    private static T ReadJsonFile<T>(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            var data = JsonSerializer.Deserialize<T>(json, JsonOptions);
            if (data is null)
                throw new DataLoadException($"Lỗi nạp cấu hình tại '{path}': Dữ liệu JSON rỗng.");

            return data;
        }
        catch (DataLoadException)
        {
            throw;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or JsonException or ArgumentException)
        {
            throw new DataLoadException($"Lỗi nạp cấu hình tại '{path}': {ex.Message}", ex);
        }
    }

    private static void ValidateInLoadContext(string path, Action validateAction)
    {
        try
        {
            validateAction();
        }
        catch (ArgumentException ex)
        {
            throw new DataLoadException($"Lỗi nạp cấu hình tại '{path}': {ex.Message}", ex);
        }
    }
}
