using Game.Domain.Ports;
using Game.Infrastructure;
using Game.Presentation;
using Game.Presentation.Vfx;
using Raylib_cs;

internal static class Program
{
    private static void Main()
    {
        const int screenWidth = 900;
        const int screenHeight = 600;

        var pathResolver = new AssetPathResolver();
        using var vfxAnimator = new SpriteSheetAnimator(pathResolver);
        using var uiFont = new UiFont(pathResolver);
        GameSessionController controller;

        try
        {
            IConfigProvider configProvider = new JsonConfigProvider(pathResolver);
            IMapRepository mapRepository = new JsonMapRepository(pathResolver);
            var entityFactory = new EntityFactory(configProvider);

            controller = new GameSessionController(mapRepository, configProvider, entityFactory, vfxAnimator, uiFont);
            controller.StartMatch("map1");
        }
        catch (DataLoadException ex)
        {
            Console.Error.WriteLine($"Không thể khởi tạo dữ liệu trò chơi: {ex.Message}");
            return;
        }

        Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.ResizableWindow | ConfigFlags.HighDpiWindow);
        Raylib.InitWindow(screenWidth, screenHeight, "Ring-Out Tactics - v0.4.0");
        Raylib.SetWindowMinSize(760, 560);
        Raylib.SetTargetFPS(60);
        uiFont.Load();
        vfxAnimator.LoadAssets();

        while (!Raylib.WindowShouldClose())
        {
            controller.Update(Raylib.GetFrameTime());

            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(30, 34, 42, 255));
            controller.Draw();
            Raylib.EndDrawing();
        }

        uiFont.Dispose();
        vfxAnimator.Dispose();
        Raylib.CloseWindow();
    }
}
