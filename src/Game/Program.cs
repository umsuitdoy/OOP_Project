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

        Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.ResizableWindow | ConfigFlags.HighDpiWindow);
        Raylib.InitWindow(screenWidth, screenHeight, "Ring-Out Tactics");
        try
        {
            Run();
        }
        catch (DataLoadException ex)
        {
            Console.Error.WriteLine($"Không thể nạp dữ liệu trò chơi: {ex.Message}");
        }
        finally
        {
            Raylib.CloseWindow();
        }
    }

    private static void Run()
    {
        var paths = new AssetPathResolver();
        using var sprites = new BoardSprites(paths);
        using var vfxAnimator = new SpriteSheetAnimator(paths);
        using var uiFont = new UiFont();
        var configProvider = new JsonConfigProvider(paths);
        var mapRepository = new JsonMapRepository(paths);
        var entityFactory = new EntityFactory(configProvider);
        var controller = new GameSessionController(mapRepository, configProvider, entityFactory, vfxAnimator, uiFont);
        controller.StartMatch("map1");

        Raylib.SetWindowMinSize(760, 560);
        Raylib.SetTargetFPS(60);
        uiFont.Load();
        vfxAnimator.LoadAssets();

        while (!Raylib.WindowShouldClose())
        {
            controller.Update(Raylib.GetFrameTime());

            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(30, 34, 42, 255));
            controller.Draw(sprites);
            Raylib.EndDrawing();
        }
    }
}
