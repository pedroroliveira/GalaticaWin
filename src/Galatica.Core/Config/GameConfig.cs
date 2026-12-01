using Galatica.Core.Entities;

namespace Galatica.Core.Config;

/// <summary>
/// Ponto único de ajuste do jogo: pontuação, vidas, fases, dificuldade, captura e jogador.
/// Todos os valores podem ser alterados aqui sem mexer na lógica.
/// </summary>
public sealed class GameConfig
{
    public static GameConfig Default => new();

    public ScoreTable Score { get; init; } = new();
    public LivesConfig Lives { get; init; } = new();
    public StageConfig Stages { get; init; } = new();
    public DifficultyConfig Difficulty { get; init; } = new();
    public CaptureConfig Capture { get; init; } = new();
    public PlayerConfig Player { get; init; } = new();
}

/// <summary>Tabela de pontos por tipo de inimigo.</summary>
public sealed class ScoreTable
{
    public int BeeInFormation { get; init; } = 50;
    public int BeeAttacking { get; init; } = 100;
    public int ButterflyInFormation { get; init; } = 80;
    public int ButterflyAttacking { get; init; } = 160;
    public int CommanderInFormation { get; init; } = 150;

    /// <summary>Pontos do comandante em ataque; o índice é o número de escoltas abatidas antes dele.</summary>
    public int[] CommanderAttacking { get; init; } = [400, 800, 1600];

    /// <summary>Nave capturada destruída pelo jogador (presa ao comandante ou hostil).</summary>
    public int CapturedFighter { get; init; } = 1000;

    public int ChallengeHit { get; init; } = 100;
    public int ChallengeResultPerHit { get; init; } = 100;
    public int ChallengeGroupBonusBase { get; init; } = 1000;
    public int ChallengeGroupBonusStep { get; init; } = 500;
    public int ChallengeGroupBonusMax { get; init; } = 3000;
    public int ChallengePerfectBonus { get; init; } = 10000;

    public int PointsFor(EnemyKind kind, bool attacking, int escortsDestroyed = 0) => kind switch
    {
        EnemyKind.Bee => attacking ? BeeAttacking : BeeInFormation,
        EnemyKind.Butterfly => attacking ? ButterflyAttacking : ButterflyInFormation,
        EnemyKind.Commander => attacking
            ? CommanderAttacking[Math.Clamp(escortsDestroyed, 0, CommanderAttacking.Length - 1)]
            : CommanderInFormation,
        EnemyKind.CapturedFighter => CapturedFighter,
        _ => 0,
    };

    public int ChallengeGroupBonus(int challengeIndex) =>
        Math.Min(ChallengeGroupBonusMax, ChallengeGroupBonusBase + ChallengeGroupBonusStep * Math.Max(0, challengeIndex));
}

/// <summary>Vidas iniciais e vidas extras por pontuação.</summary>
public sealed class LivesConfig
{
    /// <summary>Total de naves no início, contando a nave ativa.</summary>
    public int StartingShips { get; init; } = 3;

    /// <summary>Pontuações fixas que concedem uma nave extra.</summary>
    public int[] ExtraLifeThresholds { get; init; } = [20000, 70000];

    /// <summary>Após o último limite fixo, uma nave extra a cada N pontos (0 desativa).</summary>
    public int ExtraLifeRepeatEvery { get; init; } = 70000;

    /// <summary>Quantidade máxima de naves extras concedidas por partida.</summary>
    public int MaxExtraLives { get; init; } = 5;

    /// <summary>Limite de naves em reserva.</summary>
    public int MaxReserve { get; init; } = 6;

    public int ExtraLifeThreshold(int index)
    {
        if (ExtraLifeThresholds.Length == 0) return int.MaxValue;
        if (index < ExtraLifeThresholds.Length) return ExtraLifeThresholds[index];
        if (ExtraLifeRepeatEvery <= 0) return int.MaxValue;
        long value = ExtraLifeThresholds[^1] + (long)(index - ExtraLifeThresholds.Length + 1) * ExtraLifeRepeatEvery;
        return value > int.MaxValue ? int.MaxValue : (int)value;
    }
}

/// <summary>Sequência de fases e tempos de transição.</summary>
public sealed class StageConfig
{
    public int FirstChallengeStage { get; init; } = 3;
    public int ChallengeInterval { get; init; } = 4;
    public float IntroTime { get; init; } = 2.4f;
    public float ClearDelay { get; init; } = 1.4f;
    public float ChallengeResultTime { get; init; } = 4.8f;
    public float ChallengeBonusDelay { get; init; } = 1.2f;
    public float GameOverDelay { get; init; } = 1.6f;
    public float GameOverBannerTime { get; init; } = 3.5f;

    public bool IsChallenge(int stage) =>
        ChallengeInterval > 0 && stage >= FirstChallengeStage && (stage - FirstChallengeStage) % ChallengeInterval == 0;

    /// <summary>Índice da fase de desafio (0 para a primeira) ou -1.</summary>
    public int ChallengeIndex(int stage) => IsChallenge(stage) ? (stage - FirstChallengeStage) / ChallengeInterval : -1;

    public int NextChallengeStage(int fromStage)
    {
        for (int s = Math.Max(1, fromStage); s < fromStage + 1000; s++)
            if (IsChallenge(s)) return s;
        return fromStage;
    }
}

/// <summary>Feixe trator, captura e resgate.</summary>
public sealed class CaptureConfig
{
    public int FirstCaptureStage { get; init; } = 1;
    public float BeamAltitude { get; init; } = 168f;
    public float ExtendTime { get; init; } = 0.9f;
    public float HoldTime { get; init; } = 2.2f;
    public float RetractTime { get; init; } = 0.6f;
    public float CaptureHalfWidth { get; init; } = 14f;
    public float BeamBottomHalfWidth { get; init; } = 24f;
    public float PullSpeed { get; init; } = 42f;
    public float RescueSpeed { get; init; } = 80f;
    public float DockSpeed { get; init; } = 60f;
    public float CapturedBannerTime { get; init; } = 2.6f;
}

/// <summary>Nave do jogador.</summary>
public sealed class PlayerConfig
{
    public float Y { get; init; } = 258f;
    public float Speed { get; init; } = 105f;
    public float MinX { get; init; } = 9f;
    public float MaxX { get; init; } = 215f;
    public float DualSpacing { get; init; } = 16f;
    public float BulletSpeed { get; init; } = 330f;
    public int MaxBulletsPerShip { get; init; } = 2;
    public float FireRepeatInterval { get; init; } = 0.2f;
    public float MinTapInterval { get; init; } = 0.09f;
    public float ExplosionTime { get; init; } = 1.2f;
    public float RespawnDelay { get; init; } = 2.0f;
    public float ReadyTime { get; init; } = 1.5f;
    public float InvulnerableAfterRespawn { get; init; } = 1.5f;
}
