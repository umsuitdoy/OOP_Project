using System.Numerics;
using Game.Infrastructure;
using Raylib_cs;

namespace Game.Presentation;

public class UiFont : IDisposable
{
    private const int BaseFontSize = 64;
    private const string DefaultFontFileName = "ui.ttf";

    private readonly AssetPathResolver _pathResolver;
    private readonly string _fontFileName;
    private Font _font;
    private bool _hasCustomFont;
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
        string path = _pathResolver.GetFontPath(_fontFileName);
        if (!File.Exists(path))
            return;

        Font loaded = Raylib.LoadFontEx(path, BaseFontSize, null, 0);
        if (loaded.Texture.Id != 0)
        {
            var texture = loaded.Texture;
            Raylib.GenTextureMipmaps(ref texture);
            loaded.Texture = texture;
            Raylib.SetTextureFilter(loaded.Texture, TextureFilter.Trilinear);
            _font = loaded;
            _hasCustomFont = true;
        }
    }

    public void DrawText(string text, int x, int y, int fontSize, Color color)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (!_isLoaded)
            Load();

        if (_hasCustomFont)
        {
            float spacing = GetSpacing(fontSize);
            Raylib.DrawTextEx(_font, text, new Vector2(x, y), fontSize, spacing, color);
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

        if (_hasCustomFont)
        {
            float spacing = GetSpacing(fontSize);
            return (int)MathF.Ceiling(Raylib.MeasureTextEx(_font, text, fontSize, spacing).X);
        }

        return Raylib.MeasureText(text, fontSize);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_hasCustomFont && Raylib.IsWindowReady())
        {
            Raylib.UnloadFont(_font);
        }

        _hasCustomFont = false;
    }

    private static float GetSpacing(int fontSize) => MathF.Max(0.5f, fontSize * 0.03f);
}
