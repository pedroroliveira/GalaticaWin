using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Graphics;

/// <summary>Campo de estrelas coloridas em três camadas de velocidade, com cintilação.</summary>
internal sealed class Starfield
{
    private struct Star
    {
        public float X, Y, Speed, Phase, Rate;
        public Color Color;
    }

    private static readonly Color[] s_colors =
    [
        new(255, 255, 255), new(255, 80, 80), new(90, 255, 120), new(90, 140, 255),
        new(255, 230, 80), new(90, 230, 255), new(230, 110, 255),
    ];

    private readonly Star[] _stars;
    private readonly Random _random;
    private readonly float _width, _height;
    private float _time;

    public Starfield(int count, float width, float height, int seed = 42)
    {
        _random = new Random(seed);
        _width = width;
        _height = height;
        _stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            _stars[i] = NewStar((float)_random.NextDouble() * height);
        }
    }

    private Star NewStar(float y)
    {
        int layer = _random.Next(3);
        return new Star
        {
            X = (float)_random.NextDouble() * _width,
            Y = y,
            Speed = layer switch { 0 => 14f, 1 => 30f, _ => 55f },
            Phase = (float)_random.NextDouble() * MathF.Tau,
            Rate = 2f + (float)_random.NextDouble() * 5f,
            Color = s_colors[_random.Next(s_colors.Length)],
        };
    }

    public void Update(float dt, float speedFactor)
    {
        _time += dt;
        for (int i = 0; i < _stars.Length; i++)
        {
            ref var s = ref _stars[i];
            s.Y += s.Speed * speedFactor * dt;
            if (s.Y >= _height)
            {
                s = NewStar(s.Y - _height);
            }
        }
    }

    public void Draw(SpriteBatch batch, SpriteAtlas atlas)
    {
        foreach (var s in _stars)
        {
            float blink = MathF.Sin(_time * s.Rate + s.Phase);
            if (blink < -0.35f) continue;
            var color = blink > 0.6f ? s.Color : s.Color * 0.6f;
            batch.Draw(atlas.Texture, new Vector2(MathF.Floor(s.X), MathF.Floor(s.Y)), atlas.Pixel, color);
        }
    }
}
