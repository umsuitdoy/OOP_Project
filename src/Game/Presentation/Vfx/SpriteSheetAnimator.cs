using Game.Domain.Common;
using Game.Domain.Events;
using Game.Infrastructure;
using Raylib_cs;

namespace Game.Presentation.Vfx;

public class SpriteSheetAnimator : IGameEventListener, IDisposable
{
    private enum VfxKind
    {
        Collision,
        RingOut,
        TileChange
    }

    private sealed class ActiveVfx
    {
        public VfxKind Kind { get; init; }
        public GridPosition Position { get; init; }
        public float Duration { get; init; }
        public float Elapsed { get; set; }
    }

    private readonly AssetPathResolver _pathResolver;
    private readonly List<ActiveVfx> _activeEffects = new();
    private readonly Dictionary<VfxKind, Texture2D> _textures = new();
    private bool _assetsLoaded;
    private bool _disposed;

    private int _originX = 24;
    private int _originY = 24;
    private int _tileSize = 72;

    public SpriteSheetAnimator(AssetPathResolver pathResolver)
    {
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
    }

    public void SetBoardLayout(int originX, int originY, int tileSize)
    {
        if (tileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(tileSize), tileSize, "TileSize must be greater than zero.");

        _originX = originX;
        _originY = originY;
        _tileSize = tileSize;
    }

    public void LoadAssets()
    {
        if (_disposed || _assetsLoaded || !Raylib.IsWindowReady())
            return;

        _assetsLoaded = true;
        TryLoadTexture(VfxKind.Collision, "impact.png");
        TryLoadTexture(VfxKind.RingOut, "ringout.png");
        TryLoadTexture(VfxKind.TileChange, "tilechange.png");
    }

    public void OnEvent(IGameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);

        switch (gameEvent)
        {
            case CollisionEvent collision:
                _activeEffects.Add(new ActiveVfx
                {
                    Kind = VfxKind.Collision,
                    Position = collision.ImpactPosition,
                    Duration = 0.35f
                });
                break;

            case EntityRingOutEvent ringOut:
                _activeEffects.Add(new ActiveVfx
                {
                    Kind = VfxKind.RingOut,
                    Position = ringOut.LastPosition,
                    Duration = 0.50f
                });
                break;

            case TileChangedEvent tileChanged:
                _activeEffects.Add(new ActiveVfx
                {
                    Kind = VfxKind.TileChange,
                    Position = tileChanged.Position,
                    Duration = 0.30f
                });
                break;
        }
    }

    public void Update(float dt)
    {
        if (dt <= 0f || _activeEffects.Count == 0)
            return;

        for (int i = _activeEffects.Count - 1; i >= 0; i--)
        {
            _activeEffects[i].Elapsed += dt;
            if (_activeEffects[i].Elapsed >= _activeEffects[i].Duration)
            {
                _activeEffects.RemoveAt(i);
            }
        }
    }

    public void Draw()
    {
        if (_activeEffects.Count == 0)
            return;

        if (!_assetsLoaded)
            LoadAssets();

        foreach (var fx in _activeEffects)
        {
            float progress = Math.Clamp(fx.Elapsed / fx.Duration, 0f, 1f);
            int cx = _originX + fx.Position.Col * _tileSize + _tileSize / 2;
            int cy = _originY + fx.Position.Row * _tileSize + _tileSize / 2;

            if (_textures.TryGetValue(fx.Kind, out var texture) && texture.Height > 0 && texture.Width >= texture.Height)
            {
                DrawSpriteFrame(texture, progress, cx, cy);
            }
            else
            {
                DrawFallbackEffect(fx.Kind, progress, cx, cy);
            }
        }
    }

    public void Clear()
    {
        _activeEffects.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (Raylib.IsWindowReady())
        {
            foreach (var texture in _textures.Values)
            {
                Raylib.UnloadTexture(texture);
            }
        }

        _textures.Clear();
        _activeEffects.Clear();
    }

    private void TryLoadTexture(VfxKind kind, string fileName)
    {
        string path = _pathResolver.GetVfxPath(fileName);
        if (!File.Exists(path))
            return;

        var texture = Raylib.LoadTexture(path);
        if (texture.Id != 0)
        {
            Raylib.SetTextureFilter(texture, TextureFilter.Point);
            _textures[kind] = texture;
        }
    }

    private void DrawSpriteFrame(Texture2D texture, float progress, int cx, int cy)
    {
        int frameSize = texture.Height;
        int frameCount = Math.Max(1, texture.Width / frameSize);
        int frameIndex = Math.Min(frameCount - 1, (int)(progress * frameCount));

        var source = new Rectangle(frameIndex * frameSize, 0, frameSize, frameSize);
        var dest = new Rectangle(cx - _tileSize / 2f, cy - _tileSize / 2f, _tileSize, _tileSize);
        Raylib.DrawTexturePro(texture, source, dest, System.Numerics.Vector2.Zero, 0f, Color.White);
    }

    private void DrawFallbackEffect(VfxKind kind, float progress, int cx, int cy)
    {
        byte alpha = (byte)(255 * (1f - progress));

        switch (kind)
        {
            case VfxKind.Collision:
            {
                float radius = _tileSize * (0.18f + progress * 0.45f);
                var outerColor = new Color((byte)255, (byte)150, (byte)50, alpha);
                var innerColor = new Color((byte)255, (byte)230, (byte)120, alpha);
                Raylib.DrawCircleLines(cx, cy, radius, outerColor);
                Raylib.DrawCircleLines(cx, cy, Math.Max(2f, radius - 3f), innerColor);
                break;
            }

            case VfxKind.RingOut:
            {
                float radius = _tileSize * (0.45f * (1f - progress));
                var vortexColor = new Color((byte)255, (byte)75, (byte)75, alpha);
                Raylib.DrawCircleLines(cx, cy, Math.Max(3f, radius), vortexColor);
                Raylib.DrawCircle(cx, cy, Math.Max(2f, radius * 0.45f), new Color((byte)255, (byte)180, (byte)90, (byte)(alpha / 2)));
                break;
            }

            case VfxKind.TileChange:
            {
                float spread = _tileSize * (0.12f + progress * 0.30f);
                var shardColor = new Color((byte)200, (byte)165, (byte)115, alpha);
                Raylib.DrawRectangle((int)(cx - spread), (int)(cy - spread), 6, 6, shardColor);
                Raylib.DrawRectangle((int)(cx + spread - 6), (int)(cy - spread), 6, 6, shardColor);
                Raylib.DrawRectangle((int)(cx - spread), (int)(cy + spread - 6), 6, 6, shardColor);
                Raylib.DrawRectangle((int)(cx + spread - 6), (int)(cy + spread - 6), 6, 6, shardColor);
                break;
            }
        }
    }
}
