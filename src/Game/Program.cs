
using Raylib_cs;

internal static class Program
{
    static void Main()
    {
        const int screenWidth = 900;
        const int screenHeight = 600;

        Raylib.InitWindow(
            screenWidth,
            screenHeight,
            "Game"
        );

        Raylib.SetTargetFPS(60);

        while (!Raylib.WindowShouldClose())
        {
            Raylib.BeginDrawing();

            Raylib.ClearBackground(Color.White);

            Raylib.DrawText(
                "Game is running!",
                300, 200,
                32,
                Color.Black
            );

            Raylib.DrawText(
                "Raylib-cs is working!",
                300, 250,
                20,
                Color.DarkGray
            );

            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
    }
}
