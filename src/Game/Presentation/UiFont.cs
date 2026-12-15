using System.Numerics;
using Game.Infrastructure;
using Raylib_cs;

namespace Game.Presentation;

public class UiFont : IDisposable
{
    private const int MinPixelFontSize = 8;
    private const int MaxPixelFontSize = 128;
    private const string DefaultFontFileName = "ui.ttf";
    private const float LetterSpacing = 0f;

    private readonly AssetPathResolver _pathResolver;
    private readonly string _fontFileName;
    private readonly Dictionary<int, Font> _fontsByPixelSize = new();
    private string? _fontPath;
    private bool _fontFileExists;
    private bool _isLoaded;
    private bool _disposed;

    public UiFont(AssetPathResolver pathResolver, string fontFileName = DefaultFontFileName)
    {
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
        if (string.IsNullOrWhiteSpace(fontFileName))
            throw new ArgumentException("Font file name cannot be empty.", nameof(fontFileName));

        _fontFileName = fontFileName;
    }

    public void Load()
    {
        if (_disposed || _isLoaded || !Raylib.IsWindowReady())
            return;

        _isLoaded = true;
        _fontPath = _pathResolver.GetFontPath(_fontFileName);
        _fontFileExists = File.Exists(_fontPath);
    }

    public void DrawText(string text, int x, int y, int fontSize, Color color)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (!_isLoaded)
            Load();

        if (TryGetFontForSize(fontSize, out Font font))
        {
            Raylib.DrawTextEx(font, text, new Vector2(x, y), fontSize, LetterSpacing, color);
        }
        else
        {
            Raylib.DrawText(text, x, y, fontSize, color);
        }
    }

    public int MeasureText(string text, int fontSize)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        if (!_isLoaded)
            Load();

        if (TryGetFontForSize(fontSize, out Font font))
        {
            return (int)MathF.Ceiling(Raylib.MeasureTextEx(font, text, fontSize, LetterSpacing).X);
        }

        return Raylib.MeasureText(text, fontSize);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (Raylib.IsWindowReady())
        {
            foreach (Font font in _fontsByPixelSize.Values)
            {
                Raylib.UnloadFont(font);
            }
        }

        _fontsByPixelSize.Clear();
    }

    private bool TryGetFontForSize(int fontSize, out Font font)
    {
        font = default;
        if (_disposed || !_fontFileExists || string.IsNullOrEmpty(_fontPath) || !Raylib.IsWindowReady())
            return false;

        float dpiScale = GetDpiScale();
        float targetPhysicalSize = fontSize * dpiScale;
        int pixelSize = Math.Clamp((int)MathF.Round(targetPhysicalSize), MinPixelFontSize, MaxPixelFontSize);

        if (_fontsByPixelSize.TryGetValue(pixelSize, out font))
            return true;

        Font loaded = Raylib.LoadFontEx(_fontPath, pixelSize, null, 0);
        if (loaded.Texture.Id == 0)
            return false;

        TextureFilter filter = MathF.Abs(pixelSize - targetPhysicalSize) < 0.01f
            ? TextureFilter.Point
            : TextureFilter.Bilinear;
        Raylib.SetTextureFilter(loaded.Texture, filter);

        _fontsByPixelSize[pixelSize] = loaded;
        font = loaded;
        return true;
    }

    private static float GetDpiScale()
    {
        Vector2 scale = Raylib.GetWindowScaleDPI();
        float dpi = MathF.Max(scale.X, scale.Y);
        return dpi > 0.5f ? dpi : 1f;
    }
}
