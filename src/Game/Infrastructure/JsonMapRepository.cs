using System.Text.Json;
using Game.Domain.Board;
using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Ports;

namespace Game.Infrastructure;

public class JsonMapRepository : IMapRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly AssetPathResolver _pathResolver;

    public JsonMapRepository(AssetPathResolver pathResolver)
    {
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
    }

    public MapDefinition LoadMap(string mapId)
    {
        string path;
        try
        {
            path = _pathResolver.GetMapPath(mapId);
        }
        catch (ArgumentException ex)
        {
            throw new DataLoadException($"Mã bản đồ không hợp lệ: {ex.Message}", ex);
        }

        try
        {
            var json = File.ReadAllText(path);
            var dto = JsonSerializer.Deserialize<MapJsonDto>(json, JsonOptions);
            if (dto is null)
                throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Dữ liệu JSON rỗng.");

            var map = BuildGridMap(dto, path, mapId);
            var spawns = ParseSpawns(dto.Spawns, map, path);
            var resolvedMapId = string.IsNullOrWhiteSpace(dto.MapId) ? mapId : dto.MapId;
            var resolvedName = string.IsNullOrWhiteSpace(dto.Name) ? resolvedMapId : dto.Name;

            return new MapDefinition(resolvedMapId, resolvedName, map, spawns);
        }
        catch (DataLoadException)
        {
            throw;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or JsonException or ArgumentException)
        {
            throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': {ex.Message}", ex);
        }
    }

    public IReadOnlyList<string> GetAvailableMapIds()
    {
        var mapsDirectory = _pathResolver.GetMapsDirectory();
        if (!Directory.Exists(mapsDirectory))
            return Array.Empty<string>();

        return Directory.GetFiles(mapsDirectory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static GridMap BuildGridMap(MapJsonDto dto, string path, string mapId)
    {
        if (dto.Rows <= 0 || dto.Cols <= 0)
            throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Kích thước Rows/Cols phải lớn hơn 0.");

        if (dto.Layout is null || dto.Layout.Count != dto.Rows)
            throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Số dòng layout ({dto.Layout?.Count ?? 0}) không khớp Rows ({dto.Rows}).");

        var map = new GridMap(dto.Rows, dto.Cols);

        for (int r = 0; r < dto.Rows; r++)
        {
            var rowText = dto.Layout[r];
            if (rowText is null || rowText.Length != dto.Cols)
                throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Độ dài dòng {r} ({rowText?.Length ?? 0}) không khớp Cols ({dto.Cols}).");

            for (int c = 0; c < dto.Cols; c++)
            {
                var pos = new GridPosition(r, c);
                map.SetTile(pos, CreateTileFromChar(rowText[c], pos, mapId, path));
            }
        }

        return map;
    }

    private static Tile CreateTileFromChar(char symbol, GridPosition pos, string mapId, string path)
    {
        return symbol switch
        {
            '.' => new NormalTile(pos),
            '#' => new PillarTile(pos),
            'O' => new ChasmTile(pos),
            'X' => new CrackedTile(pos),
            _ => throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Ký tự ô '{symbol}' tại ({pos.Row}, {pos.Col}) của bản đồ '{mapId}' không hợp lệ.")
        };
    }

    private static IReadOnlyList<EntitySpawnInfo> ParseSpawns(List<SpawnJsonDto>? spawnDtos, GridMap map, string path)
    {
        if (spawnDtos is null || spawnDtos.Count == 0)
            return Array.Empty<EntitySpawnInfo>();

        var spawns = new List<EntitySpawnInfo>(spawnDtos.Count);
        foreach (var spawn in spawnDtos)
        {
            if (spawn is null || string.IsNullOrWhiteSpace(spawn.TypeCode))
                throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Thông tin spawn thiếu typeCode.");

            if (!Enum.TryParse<TeamType>(spawn.Team, ignoreCase: true, out var team))
                throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Phe '{spawn.Team}' không hợp lệ.");

            var pos = new GridPosition(spawn.Row, spawn.Col);
            if (!map.IsInsideBounds(pos))
                throw new DataLoadException($"Lỗi nạp bản đồ tại '{path}': Vị trí spawn ({pos.Row}, {pos.Col}) nằm ngoài biên bản đồ.");

            spawns.Add(new EntitySpawnInfo(spawn.TypeCode, team, pos));
        }

        return spawns;
    }

    private sealed class MapJsonDto
    {
        public string? MapId { get; init; }
        public string? Name { get; init; }
        public int Rows { get; init; }
        public int Cols { get; init; }
        public List<string>? Layout { get; init; }
        public List<SpawnJsonDto>? Spawns { get; init; }
    }

    private sealed class SpawnJsonDto
    {
        public string TypeCode { get; init; } = string.Empty;
        public string Team { get; init; } = string.Empty;
        public int Row { get; init; }
        public int Col { get; init; }
    }
}
