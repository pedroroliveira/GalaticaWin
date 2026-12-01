using System.Numerics;

namespace Galatica.Core.Session;

/// <summary>Entrada já normalizada (o jogo traduz teclado → ações; os testes injetam diretamente).</summary>
public readonly record struct PlayerInput(bool Left, bool Right, bool FireHeld, bool FirePressed)
{
    public static PlayerInput None => default;
    public static PlayerInput Fire => new(false, false, true, true);
}

public enum SessionPhase
{
    /// <summary>Mensagem "STAGE n" antes das ondas.</summary>
    StageIntro,
    /// <summary>Ondas de entrada, formação e ataques.</summary>
    Playing,
    /// <summary>Todos os inimigos eliminados; breve pausa antes da próxima fase.</summary>
    StageClear,
    /// <summary>Resultado da fase de desafio (acertos e bônus).</summary>
    ChallengeResults,
    /// <summary>Fim de jogo (mensagem GAME OVER e encerramento da sessão).</summary>
    GameOver,
}

/// <summary>Eventos emitidos a cada quadro para áudio e efeitos (consumidos pela camada de apresentação).</summary>
public enum GameEventType
{
    PlayerShot,
    EnemyHit,
    CommanderDamaged,
    CommanderDestroyed,
    CaptiveDestroyed,
    PlayerExploded,
    EnemyDive,
    BeamStart,
    BeamStop,
    CaptureStart,
    CaptureComplete,
    RescueStart,
    RescueComplete,
    ShipRestored,
    FighterTurnedHostile,
    ExtraLife,
    StageStart,
    ChallengeStart,
    ChallengeGroupBonus,
    ChallengeResult,
    ChallengePerfect,
    Respawn,
    GameOver,
}

public readonly record struct GameEvent(GameEventType Type, Vector2 Position);

public enum TextTone { White, Red, Cyan, Yellow, Blue, Green, Magenta }

public readonly record struct BannerLine(string Text, TextTone Tone, bool Blink = false);

/// <summary>Mensagens centrais temporárias (fase, READY, captura, resultados, GAME OVER).</summary>
public sealed class Banner
{
    private BannerLine[] _lines = [];
    private float _timer;

    public IReadOnlyList<BannerLine> Lines => _timer > 0f ? _lines : [];
    public bool IsVisible => _timer > 0f && _lines.Length > 0;

    public void Show(float duration, params BannerLine[] lines)
    {
        _lines = lines;
        _timer = duration;
    }

    public void Clear()
    {
        _lines = [];
        _timer = 0f;
    }

    public void Update(float dt)
    {
        if (_timer > 0f) _timer = MathF.Max(0f, _timer - dt);
    }
}

/// <summary>Estatísticas da partida para a tela de Game Over.</summary>
public sealed class SessionStats
{
    public int ShotsFired { get; internal set; }
    public int Hits { get; internal set; }
    public int EnemiesDestroyed { get; internal set; }
    public int Rescues { get; internal set; }
    public int Captures { get; internal set; }
    public float HitRatio => ShotsFired == 0 ? 0f : Hits * 100f / ShotsFired;
}

/// <summary>Contagem de acertos e grupos completos de uma fase de desafio.</summary>
public sealed class ChallengeTracker
{
    private readonly int[] _groupTotals;
    private readonly int[] _groupHits;

    public ChallengeTracker(int challengeIndex, int total, int groups)
    {
        ChallengeIndex = challengeIndex;
        Total = total;
        _groupTotals = new int[groups];
        _groupHits = new int[groups];
    }

    public int ChallengeIndex { get; }
    public int Total { get; }
    public int Hits { get; private set; }
    public int Escaped { get; private set; }
    public bool IsPerfect => Hits == Total && Total > 0;
    public int ResultBonus { get; internal set; }
    public bool BonusAwarded { get; internal set; }

    internal void RegisterPlanned(int group)
    {
        if ((uint)group < (uint)_groupTotals.Length) _groupTotals[group]++;
    }

    /// <summary>Registra um acerto; retorna true se o grupo inteiro foi destruído.</summary>
    internal bool RegisterHit(int group)
    {
        Hits++;
        if ((uint)group >= (uint)_groupHits.Length) return false;
        _groupHits[group]++;
        return _groupHits[group] == _groupTotals[group] && _groupTotals[group] > 0;
    }

    internal void RegisterEscape() => Escaped++;
}
