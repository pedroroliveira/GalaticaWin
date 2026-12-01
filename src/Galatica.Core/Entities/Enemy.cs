using System.Numerics;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Entities;

public enum EnemyKind
{
    /// <summary>Inimigo pequeno semelhante a abelha (amarelo/vermelho).</summary>
    Bee,
    /// <summary>Inimigo semelhante a borboleta (azul).</summary>
    Butterfly,
    /// <summary>Comandante verde, maior, resiste a dois disparos e captura naves.</summary>
    Commander,
    /// <summary>Nave do jogador que se tornou hostil após seu comandante morrer na formação.</summary>
    CapturedFighter,
}

/// <summary>Estados da máquina de estados de cada inimigo.</summary>
public enum EnemyState
{
    /// <summary>Percorrendo a trajetória curva de entrada (ou de desafio).</summary>
    Entering,
    /// <summary>Voando até a posição na formação (após entrada, mergulho ou feixe).</summary>
    ToSlot,
    /// <summary>Parado na formação, acompanhando o balanço/respiração.</summary>
    InFormation,
    /// <summary>Executando um mergulho de ataque por trajetória curva.</summary>
    Diving,
    /// <summary>Comandante parado emitindo o feixe trator.</summary>
    Beaming,
    /// <summary>Destruído ou saiu da tela (desafio).</summary>
    Dead,
}

public sealed class Enemy
{
    private static int s_nextId;

    public Enemy(EnemyKind kind, int row, int col, bool hasSlot = true, int group = -1)
    {
        Id = Interlocked.Increment(ref s_nextId);
        Kind = kind;
        Row = row;
        Col = col;
        HasSlot = hasSlot;
        Group = group;
        MaxHp = kind == EnemyKind.Commander ? 2 : 1;
        Hp = MaxHp;
    }

    public int Id { get; }
    public EnemyKind Kind { get; }
    public EnemyState State { get; internal set; } = EnemyState.Entering;
    public Vector2 Position { get; internal set; }

    /// <summary>Rotação do sprite (0 = olhando para baixo, em direção ao jogador).</summary>
    public float Rotation { get; internal set; }

    public int Row { get; }
    public int Col { get; }
    public bool HasSlot { get; }
    public int Group { get; }
    public int Hp { get; internal set; }
    public int MaxHp { get; internal set; }
    public float AnimTime { get; internal set; }

    /// <summary>Saiu da tela ao fim da trajetória (fase de desafio).</summary>
    public bool Escaped { get; internal set; }

    public bool IsAlive => State != EnemyState.Dead;
    public bool IsInFormation => State == EnemyState.InFormation;
    public bool IsAttacking => State is EnemyState.Diving or EnemyState.Beaming;
    public bool IsDamaged => Hp < MaxHp;

    /// <summary>Tamanho da caixa de colisão (menor que o sprite, para justiça).</summary>
    public Vector2 HitSize => Kind switch
    {
        EnemyKind.Bee => new Vector2(11, 10),
        EnemyKind.Butterfly => new Vector2(13, 10),
        EnemyKind.Commander => new Vector2(14, 13),
        _ => new Vector2(11, 12),
    };

    public RectF Bounds => RectF.FromCenter(Position, HitSize.X, HitSize.Y);

    // ---- Estado interno de movimento / ataque ----
    internal FlightPath? Path;
    internal float PathDistance;
    internal float Speed;
    internal bool ExitsAtPathEnd;
    internal bool CaptureDive;
    internal int ShotsRemaining;
    internal float ShotTimer;
    internal float EntryShotDistance = -1f;
    internal Enemy? Leader;
    internal int EscortsDestroyed;
    internal float BeamBob;
}
