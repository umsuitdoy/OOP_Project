using Game.Domain.Ports;
using Game.Infrastructure;
using Game.Presentation;
using Raylib_cs;

internal static class Program
{
    private static void Main()
    {
        GameSessionController controller;

        try
        {
            var pathResolver = new AssetPathResolver();
            IConfigProvider configProvider = new JsonConfigProvider(pathResolver);
            IMapRepository mapRepository = new JsonMapRepository(pathResolver);
            var entityFactory = new EntityFactory(configProvider);

            controller = new GameSessionController(mapRepository, configProvider, entityFactory);
            controller.StartMatch("map1");
        }
        catch (DataLoadException ex)
        {
            Console.Error.WriteLine($"Không thể khởi tạo dữ liệu trò chơi: {ex.Message}");
            return;
        }

        const int screenWidth = 900;
        const int screenHeight = 600;

        Raylib.InitWindow(screenWidth, screenHeight, "Ring-Out Tactics - v0.3.0");
        Raylib.SetTargetFPS(60);

        while (!Raylib.WindowShouldClose())
        {
            controller.Update(Raylib.GetFrameTime());

            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(30, 34, 42, 255));
            controller.Draw();
            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
    }
}
