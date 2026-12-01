using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Graphics;

/// <summary>
/// Atlas único gerado em memória na inicialização: sprites, explosões, fonte, logotipo e pixel branco.
/// Uma textura só = um único lote de desenho por quadro (bom para GPUs integradas).
/// </summary>
internal sealed class SpriteAtlas : IDisposable
{
    public const int EnemyExplosionFrames = 5;
    public const int PlayerExplosionFrames = 6;

    private readonly Dictionary<string, Rectangle> _regions;
    private readonly Dictionary<char, Rectangle> _glyphs;

    private SpriteAtlas(Texture2D texture, Dictionary<string, Rectangle> regions, Dictionary<char, Rectangle> glyphs, Rectangle pixel)
    {
        Texture = texture;
        _regions = regions;
        _glyphs = glyphs;
        Pixel = pixel;
    }

    public Texture2D Texture { get; }
    public Rectangle Pixel { get; }

    public Rectangle this[string name] => _regions[name];

    public bool TryGetGlyph(char c, out Rectangle region) => _glyphs.TryGetValue(c, out region);

    public void Dispose() => Texture.Dispose();

    public static SpriteAtlas Create(GraphicsDevice device)
    {
        var b = new AtlasBuilder(512, 512);
        var regions = new Dictionary<string, Rectangle>();
        void Add(string name, Color[,] img) => regions[name] = b.Add(img);
        void AddRows(string name, string[] rows, Dictionary<char, Color> palette) => Add(name, FromRows(rows, palette));

        // Pixel branco (3x3; usa-se o texel central para evitar bordas).
        var white = new Color[3, 3];
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) white[y, x] = Color.White;
        var whiteRect = b.Add(white);
        var pixel = new Rectangle(whiteRect.X + 1, whiteRect.Y + 1, 1, 1);

        AddRows("fighter", PixelArt.Fighter, PixelArt.FighterPalette);
        AddRows("fighter_captured", PixelArt.Fighter, PixelArt.CapturedPalette);
        AddRows("bee_0", PixelArt.BeeA, PixelArt.BeePalette);
        AddRows("bee_1", PixelArt.BeeB, PixelArt.BeePalette);
        AddRows("butterfly_0", PixelArt.ButterflyA, PixelArt.ButterflyPalette);
        AddRows("butterfly_1", PixelArt.ButterflyB, PixelArt.ButterflyPalette);
        AddRows("commander_0", PixelArt.CommanderA, PixelArt.CommanderPalette);
        AddRows("commander_1", PixelArt.CommanderB, PixelArt.CommanderPalette);
        AddRows("commander_hurt_0", PixelArt.CommanderA, PixelArt.CommanderDamagedPalette);
        AddRows("commander_hurt_1", PixelArt.CommanderB, PixelArt.CommanderDamagedPalette);
        AddRows("bullet_player", PixelArt.PlayerBullet, PixelArt.PlayerBulletPalette);
        AddRows("bullet_enemy", PixelArt.EnemyBullet, PixelArt.EnemyBulletPalette);
        AddRows("badge_1", PixelArt.Pennant, PixelArt.Pennant1Palette);
        AddRows("badge_5", PixelArt.Pennant, PixelArt.Pennant5Palette);
        AddRows("badge_10", PixelArt.Shield, PixelArt.ShieldPalette);
        AddRows("badge_20", PixelArt.Star, PixelArt.StarPalette);
        AddRows("badge_30", PixelArt.Diamond, PixelArt.DiamondPalette);
        AddRows("badge_50", PixelArt.Crown, PixelArt.CrownPalette);
        var mono = new Dictionary<char, Color> { ['W'] = Color.White };
        AddRows("speaker", PixelArt.Speaker, mono);
        AddRows("speaker_muted", PixelArt.SpeakerMuted, mono);

        for (int f = 0; f < EnemyExplosionFrames; f++)
            Add($"exp_e_{f}", EnemyExplosionFrame(f));
        for (int f = 0; f < PlayerExplosionFrames; f++)
            Add($"exp_p_{f}", PlayerExplosionFrame(f));

        var glyphs = new Dictionary<char, Rectangle>();
        foreach (var (ch, rows) in PixelFont.Glyphs)
            glyphs[ch] = b.Add(FromRows(rows, new Dictionary<char, Color> { ['#'] = Color.White }));

        Add("logo", BuildLogo("GALATICA"));

        var texture = new Texture2D(device, b.Width, b.Height, false, SurfaceFormat.Color);
        texture.SetData(b.Pixels);
        return new SpriteAtlas(texture, regions, glyphs, pixel);
    }

    public static Color[,] FromRows(string[] rows, Dictionary<char, Color> palette)
    {
        int h = rows.Length, w = rows.Max(r => r.Length);
        var img = new Color[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < rows[y].Length; x++)
                img[y, x] = palette.TryGetValue(rows[y][x], out var c) ? c : Color.Transparent;
        return img;
    }

    // ---------------------------------------------------------------- Explosões procedurais

    private static Color[,] EnemyExplosionFrame(int frame)
    {
        const int size = 17;
        float t = frame / (float)(EnemyExplosionFrames - 1);
        float radius = 2.5f + frame * 1.5f;
        var img = new Color[size, size];
        var rnd = new Random(1234 + frame);
        Color core = Color.Lerp(new Color(255, 255, 255), new Color(255, 120, 40), t);
        Color mid = Color.Lerp(new Color(255, 220, 60), new Color(220, 40, 60), t);
        Color edge = Color.Lerp(new Color(255, 90, 40), new Color(120, 40, 160), t);
        float c = size / 2;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * MathF.PI / 4f + (frame % 2) * 0.12f;
            for (float d = radius * (0.25f + t * 0.45f); d <= radius; d += 0.5f)
            {
                int x = (int)MathF.Round(c + MathF.Cos(ang) * d), y = (int)MathF.Round(c + MathF.Sin(ang) * d);
                Plot(img, x, y, d / radius < 0.5f ? mid : edge);
            }
            float sa = ang + MathF.PI / 8f;
            float sr = radius * 0.7f;
            Plot(img, (int)MathF.Round(c + MathF.Cos(sa) * sr), (int)MathF.Round(c + MathF.Sin(sa) * sr), mid);
        }
        if (frame <= 1)
        {
            int r = 2 - frame;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r + 1) Plot(img, (int)c + x, (int)c + y, core);
        }
        for (int k = 0; k < 4 + frame * 2; k++)
        {
            float ang = (float)(rnd.NextDouble() * MathF.Tau);
            float d = radius * (0.6f + (float)rnd.NextDouble() * 0.5f);
            Plot(img, (int)MathF.Round(c + MathF.Cos(ang) * d), (int)MathF.Round(c + MathF.Sin(ang) * d), edge);
        }
        return img;
    }

    private static Color[,] PlayerExplosionFrame(int frame)
    {
        const int size = 33;
        float t = frame / (float)(PlayerExplosionFrames - 1);
        float radius = 4f + frame * 2.6f;
        var img = new Color[size, size];
        var rnd = new Random(777);
        Color[] palette =
        [
            new(255, 255, 255), new(255, 230, 80), new(255, 140, 40), new(235, 50, 50), new(90, 120, 255), new(150, 60, 200),
        ];
        float c = size / 2;
        for (int i = 0; i < 14; i++)
        {
            float ang = i * MathF.Tau / 14f + (float)rnd.NextDouble() * 0.3f;
            float len = radius * (0.65f + (float)rnd.NextDouble() * 0.45f);
            for (float d = len * t * 0.55f; d <= len; d += 0.5f)
            {
                int x = (int)MathF.Round(c + MathF.Cos(ang) * d), y = (int)MathF.Round(c + MathF.Sin(ang) * d);
                int idx = Math.Clamp((int)(d / len * 3f) + frame / 2, 0, palette.Length - 1);
                Plot(img, x, y, palette[idx]);
            }
        }
        if (frame <= 2)
        {
            int r = 4 - frame;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r)
                        Plot(img, (int)c + x, (int)c + y, palette[Math.Min(frame + (x * x + y * y > r ? 1 : 0), 2)]);
        }
        for (int k = 0; k < 10 + frame * 4; k++)
        {
            float ang = (float)(rnd.NextDouble() * MathF.Tau);
            float d = radius * (0.4f + (float)rnd.NextDouble() * 0.7f);
            Plot(img, (int)MathF.Round(c + MathF.Cos(ang) * d), (int)MathF.Round(c + MathF.Sin(ang) * d), palette[Math.Min(palette.Length - 1, 2 + frame / 2)]);
        }
        return img;
    }

    private static void Plot(Color[,] img, int x, int y, Color color)
    {
        if (y < 0 || x < 0 || y >= img.GetLength(0) || x >= img.GetLength(1)) return;
        img[y, x] = color;
    }

    // ---------------------------------------------------------------- Logotipo

    private static Color[,] BuildLogo(string text)
    {
        int w = text.Length * PixelFont.Advance - 1 + 2;
        int h = PixelFont.GlyphHeight + 2;
        var mask = new bool[h, w];
        for (int i = 0; i < text.Length; i++)
        {
            if (!PixelFont.Glyphs.TryGetValue(text[i], out var rows)) continue;
            for (int y = 0; y < PixelFont.GlyphHeight; y++)
                for (int x = 0; x < PixelFont.GlyphWidth; x++)
                    if (rows[y][x] == '#') mask[y + 1, i * PixelFont.Advance + x + 1] = true;
        }
        Color[] gradient =
        [
            new(255, 246, 120), new(255, 222, 70), new(255, 186, 50), new(255, 146, 40),
            new(250, 100, 40), new(236, 60, 50), new(210, 30, 70),
        ];
        var outline = new Color(36, 44, 170);
        var img = new Color[h, w];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (mask[y, x]) { img[y, x] = gradient[Math.Clamp(y - 1, 0, gradient.Length - 1)]; continue; }
                bool near = false;
                for (int dy = -1; dy <= 1 && !near; dy++)
                    for (int dx = -1; dx <= 1 && !near; dx++)
                    {
                        int ny = y + dy, nx = x + dx;
                        if (ny >= 0 && nx >= 0 && ny < h && nx < w && mask[ny, nx]) near = true;
                    }
                img[y, x] = near ? outline : Color.Transparent;
            }
        }
        return img;
    }

    private sealed class AtlasBuilder
    {
        private int _cursorX = 1, _cursorY = 1, _rowHeight;

        public AtlasBuilder(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color[width * height];
        }

        public int Width { get; }
        public int Height { get; }
        public Color[] Pixels { get; }

        public Rectangle Add(Color[,] img)
        {
            int h = img.GetLength(0), w = img.GetLength(1);
            if (_cursorX + w + 1 > Width)
            {
                _cursorX = 1;
                _cursorY += _rowHeight + 2;
                _rowHeight = 0;
            }
            if (_cursorY + h + 1 > Height) throw new InvalidOperationException("Sprite atlas is full.");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    Pixels[(_cursorY + y) * Width + _cursorX + x] = img[y, x];
            var rect = new Rectangle(_cursorX, _cursorY, w, h);
            _cursorX += w + 2;
            _rowHeight = Math.Max(_rowHeight, h);
            return rect;
        }
    }
}
