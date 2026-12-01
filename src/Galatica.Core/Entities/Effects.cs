using System.Numerics;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Entities;

/// <summary>Projétil do jogador ou de inimigo.</summary>
public sealed class Projectile
{
    internal Projectile(Vector2 position, Vector2 velocity, bool fromPlayer)
    {
        Position = position;
        Velocity = velocity;
        FromPlayer = fromPlayer;
    }

    public Vector2 Position { get; internal set; }
    public Vector2 Velocity { get; }
    public bool FromPlayer { get; }
    public bool Active { get; internal set; } = true;

    public RectF Bounds => FromPlayer
        ? RectF.FromCenter(Position, 3f, 8f)
        : RectF.FromCenter(Position, 3f, 6f);
}

public enum ExplosionKind { Enemy, Commander, Player }

/// <summary>Efeito visual de explosão (somente lógica de tempo; o desenho fica no renderizador).</summary>
public sealed class Explosion
{
    internal Explosion(Vector2 position, ExplosionKind kind, float duration)
    {
        Position = position;
        Kind = kind;
        Duration = duration;
    }

    public Vector2 Position { get; }
    public ExplosionKind Kind { get; }
    public float Age { get; internal set; }
    public float Duration { get; }
    public float Progress => Duration <= 0f ? 1f : MathF.Min(1f, Age / Duration);
    public bool Finished => Age >= Duration;
}

/// <summary>Pontuação flutuante exibida ao destruir comandantes, naves capturadas ou grupos de desafio.</summary>
public sealed class ScorePopup
{
    internal ScorePopup(Vector2 position, int value, float duration = 1.2f)
    {
        Position = position;
        Value = value;
        Duration = duration;
    }

    public Vector2 Position { get; }
    public int Value { get; }
    public float Age { get; internal set; }
    public float Duration { get; }
    public bool Finished => Age >= Duration;
}
