using Game.Presentation;
using Raylib_cs;

internal static class Program
{
    private static void Main()
    {
        const int screenWidth = 900;
        const int screenHeight = 600;

        Raylib.InitWindow(screenWidth, screenHeight, "Ring-Out Tactics - v0.1.0");
        Raylib.SetTargetFPS(60);

        var controller = new GameSessionController();

        while (!Raylib.WindowShouldClose())
        {
            controller.Update();

            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(30, 34, 42, 255));
            controller.Draw();
            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
    }
}
