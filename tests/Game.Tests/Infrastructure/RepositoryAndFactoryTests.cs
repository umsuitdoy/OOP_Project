using Game.Domain.Board.Tiles;
using Game.Domain.Common;
using Game.Domain.Entities;
using Game.Domain.Entities.Abilities;
using Game.Domain.Ports;
using Game.Infrastructure;

namespace Game.Tests.Infrastructure;

public class RepositoryAndFactoryTests
{
    [Fact] // T22
    public void JsonMapRepository_ValidSquareAndRectangularMaps_LoadsDimensionsAndTilesCorrectly()
    {
        var resolver = new AssetPathResolver(TestHelpers.FindRepoRoot());
        var repository = new JsonMapRepository(resolver);

        var map1 = repository.LoadMap("map1");
        Assert.Equal(6, map1.Map.Rows);
        Assert.Equal(6, map1.Map.Cols);
        Assert.IsType<ChasmTile>(map1.Map.GetTile(new GridPosition(0, 0)));
        Assert.IsType<NormalTile>(map1.Map.GetTile(new GridPosition(0, 1)));
        Assert.IsType<PillarTile>(map1.Map.GetTile(new GridPosition(1, 2)));
        Assert.IsType<CrackedTile>(map1.Map.GetTile(new GridPosition(2, 2)));

        var map2 = repository.LoadMap("map2");
        Assert.Equal(5, map2.Map.Rows);
        Assert.Equal(8, map2.Map.Cols);
        Assert.IsType<ChasmTile>(map2.Map.GetTile(new GridPosition(0, 3)));
        Assert.IsType<CrackedTile>(map2.Map.GetTile(new GridPosition(1, 2)));
        Assert.IsType<PillarTile>(map2.Map.GetTile(new GridPosition(2, 2)));
    }

    [Fact] // T23
    public void JsonMapRepository_MissingOrMalformedFile_ThrowsDataLoadException()
    {
        var repoResolver = new AssetPathResolver(TestHelpers.FindRepoRoot());
        var repo = new JsonMapRepository(repoResolver);

        Assert.Throws<DataLoadException>(() => repo.LoadMap("non_existent_map"));

        string tempRoot = Path.Combine(Path.GetTempPath(), $"game_tests_{Guid.NewGuid():N}");
        string mapsDir = Path.Combine(tempRoot, "assets", "maps");
        Directory.CreateDirectory(mapsDir);
        try
        {
            File.WriteAllText(Path.Combine(mapsDir, "broken.json"), "{ invalid json ");
            var tempRepo = new JsonMapRepository(new AssetPathResolver(tempRoot));
            Assert.Throws<DataLoadException>(() => tempRepo.LoadMap("broken"));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact] // T24
    public void EntityFactory_CreateEntityE2_AssignsConfigAndAbilityFromProvider()
    {
        IConfigProvider provider = new FakeConfigProvider();
        var factory = new EntityFactory(provider);

        var entity = factory.CreateEntity("p1", "e2", TeamType.Player, new GridPosition(1, 2));

        Assert.Equal("e2", entity.Config.TypeCode);
        Assert.Equal(entity.Config.MaxHP, entity.CurrentHP);
        Assert.Equal(new GridPosition(1, 2), entity.Position);
        Assert.IsType<GrappleAnchorAbility>(entity.PrimaryAbility);
    }

    private sealed class FakeConfigProvider : IConfigProvider
    {
        private readonly GameConfig _gameConfig = TestHelpers.CreateGameConfig();
        private readonly Dictionary<string, EntityConfig> _entities = new()
        {
            ["e2"] = TestHelpers.CreateConfig(
                typeCode: "e2",
                displayName: "Stone Warden",
                maxHP: 6,
                moveRange: 2,
                maxAPPerTurn: 2,
                abilityCode: "grapple_anchor",
                abilityRangeMin: 0,
                abilityRangeMax: 3,
                abilityDamage: 1,
                pushDistance: 2)
        };

        public GameConfig GetGameConfig() => _gameConfig;

        public EntityConfig GetEntityConfig(string typeCode) => _entities[typeCode];

        public IReadOnlyDictionary<string, EntityConfig> GetAllEntityConfigs() => _entities;
    }
}
