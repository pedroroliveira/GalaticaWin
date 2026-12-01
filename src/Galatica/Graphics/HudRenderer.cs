using Galatica.Core.Session;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Graphics;

/// <summary>HUD: pontos, recorde, fase, vidas em reserva, marcadores de fase e mensagens centrais.</summary>
internal sealed class HudRenderer
{
    public static readonly Color Red = new(236, 48, 48);
    public static readonly Color White = new(236, 236, 246);
    public static readonly Color Cyan = new(90, 220, 255);
    public static readonly Color Yellow = new(255, 222, 60);
    public static readonly Color Blue = new(80, 120, 255);
    public static readonly Color Green = new(80, 230, 110);
    public static readonly Color Magenta = new(230, 100, 240);
    public static readonly Color Gray = new(120, 120, 140);

    private static readonly (int value, string sprite, int width)[] s_badges =
    [
        (50, "badge_50", 10), (30, "badge_30", 8), (20, "badge_20", 8), (10, "badge_10", 8), (5, "badge_5", 7), (1, "badge_1", 7),
    ];

    private readonly SpriteAtlas _atlas;
    private readonly PixelFont _font;

    public HudRenderer(SpriteAtlas atlas, PixelFont font)
    {
        _atlas = atlas;
        _font = font;
    }

    public static Color ToneColor(TextTone tone) => tone switch
    {
        TextTone.Red => Red,
        TextTone.Cyan => Cyan,
        TextTone.Yellow => Yellow,
        TextTone.Blue => Blue,
        TextTone.Green => Green,
        TextTone.Magenta => Magenta,
        _ => White,
    };

    public void DrawTop(SpriteBatch batch, int score, int highScore, int stage, bool blink1Up, float time)
    {
        if (!blink1Up || (int)(time * 2.5f) % 2 == 0)
            _font.Draw(batch, "1UP", new Vector2(14, 1), Red);
        _font.Draw(batch, score.ToString().PadLeft(2, '0'), new Vector2(62, 10), White, 1f, TextAlign.Right);
        _font.Draw(batch, "HIGH SCORE", new Vector2(112, 1), Red, 1f, TextAlign.Center);
        _font.Draw(batch, highScore.ToString().PadLeft(2, '0'), new Vector2(112, 10), White, 1f, TextAlign.Center);
        if (stage > 0)
        {
            _font.Draw(batch, "STAGE", new Vector2(218, 1), Cyan, 1f, TextAlign.Right);
            _font.Draw(batch, stage.ToString(), new Vector2(218, 10), White, 1f, TextAlign.Right);
        }
    }

    public void DrawBottom(SpriteBatch batch, int reserve, int stage, bool muted)
    {
        // Naves em reserva (até 7 ícones).
        var fighter = _atlas["fighter"];
        for (int i = 0; i < Math.Min(reserve, 7); i++)
        {
            batch.Draw(_atlas.Texture, new Vector2(3 + i * 14, 273), fighter, Color.White, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 0f);
        }

        // Marcadores de fase, da direita para a esquerda.
        if (stage > 0)
        {
            int remaining = stage;
            float x = 221;
            int drawn = 0;
            foreach (var (value, sprite, width) in s_badges)
            {
                while (remaining >= value && drawn < 14)
                {
                    var src = _atlas[sprite];
                    x -= width;
                    batch.Draw(_atlas.Texture, new Vector2(x, 287 - src.Height), src, Color.White);
                    remaining -= value;
                    drawn++;
                }
            }
        }

        if (muted)
            batch.Draw(_atlas.Texture, new Vector2(108, 278), _atlas["speaker_muted"], Gray);
    }

    public void DrawBanner(SpriteBatch batch, IReadOnlyList<BannerLine> lines, float time, float centerY = 150f)
    {
        if (lines.Count == 0) return;
        float y = centerY - lines.Count * 7f;
        foreach (var line in lines)
        {
            if (!line.Blink || (int)(time * 4f) % 2 == 0)
                _font.DrawShadowed(batch, line.Text, new Vector2(112, y), ToneColor(line.Tone), 1f, TextAlign.Center);
            y += 14f;
        }
    }

    /// <summary>Retângulo sólido semitransparente (sobreposições de pausa).</summary>
    public void Fill(SpriteBatch batch, Rectangle rect, Color color) =>
        batch.Draw(_atlas.Texture, rect, _atlas.Pixel, color);
}
