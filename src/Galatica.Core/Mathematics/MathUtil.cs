using System.Numerics;

namespace Galatica.Core.Mathematics;

/// <summary>Retângulo alinhado aos eixos em coordenadas virtuais do campo de jogo.</summary>
public readonly record struct RectF(float X, float Y, float Width, float Height)
{
    public float Left => X;
    public float Right => X + Width;
    public float Top => Y;
    public float Bottom => Y + Height;

    public static RectF FromCenter(Vector2 center, float width, float height) =>
        new(center.X - width * 0.5f, center.Y - height * 0.5f, width, height);

    public bool Intersects(in RectF other) =>
        Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;

    public bool Contains(Vector2 p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;
}

public static class MathUtil
{
    public const float Pi = MathF.PI;
    public const float TwoPi = MathF.PI * 2f;

    public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    public static float Approach(float current, float target, float maxDelta)
    {
        if (current < target) return MathF.Min(current + maxDelta, target);
        return MathF.Max(current - maxDelta, target);
    }

    public static float WrapAngle(float a)
    {
        a %= TwoPi;
        if (a > Pi) a -= TwoPi;
        else if (a < -Pi) a += TwoPi;
        return a;
    }

    /// <summary>Gira <paramref name="current"/> em direção a <paramref name="target"/> pelo caminho mais curto.</summary>
    public static float ApproachAngle(float current, float target, float maxDelta)
    {
        float diff = WrapAngle(target - current);
        if (MathF.Abs(diff) <= maxDelta) return WrapAngle(target);
        return WrapAngle(current + MathF.Sign(diff) * maxDelta);
    }

    /// <summary>
    /// Rotação de sprite para um inimigo desenhado "olhando para baixo" seguir a direção <paramref name="dir"/>.
    /// Ângulo 0 = para baixo; positivo = horário na tela (y para baixo).
    /// </summary>
    public static float HeadingFromDown(Vector2 dir)
    {
        if (dir.LengthSquared() < 1e-8f) return 0f;
        return WrapAngle(MathF.Atan2(dir.Y, dir.X) - Pi * 0.5f);
    }

    public static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>Move <paramref name="position"/> até <paramref name="target"/>; retorna true ao chegar.</summary>
    public static bool MoveTowards(ref Vector2 position, Vector2 target, float maxStep)
    {
        Vector2 delta = target - position;
        float dist = delta.Length();
        if (dist <= maxStep || dist < 1e-4f)
        {
            position = target;
            return true;
        }
        position += delta / dist * maxStep;
        return false;
    }
}

/// <summary>Gerador aleatório determinístico (semente fixa nos testes).</summary>
public sealed class Rng
{
    private readonly Random _random;

    public Rng(int seed) => _random = new Random(seed);

    public float Next01() => (float)_random.NextDouble();

    public float Range(float min, float max) => min + (max - min) * Next01();

    public int Next(int maxExclusive) => maxExclusive <= 0 ? 0 : _random.Next(maxExclusive);

    public int Next(int minInclusive, int maxExclusive) =>
        maxExclusive <= minInclusive ? minInclusive : _random.Next(minInclusive, maxExclusive);

    public bool Chance(float probability) => probability > 0f && Next01() < probability;

    public int Sign() => _random.Next(2) == 0 ? -1 : 1;
}
