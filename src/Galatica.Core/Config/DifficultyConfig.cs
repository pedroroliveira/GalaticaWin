namespace Galatica.Core.Config;

/// <summary>Parâmetros de dificuldade calculados para uma fase.</summary>
public readonly record struct StageDifficulty(
    float DiveInterval,
    int MaxDivers,
    float DiveSpeed,
    float EntrySpeed,
    float ChallengeSpeed,
    float EnemyBulletSpeed,
    int ShotsPerDive,
    int EnemyBulletCap,
    float CaptureChance,
    float CommanderAttackChance,
    float EntryFireChance,
    float LoopBackChance,
    float PairDiveChance);

/// <summary>
/// Curvas de dificuldade: cada parâmetro cresce linearmente por fase e é limitado por um teto jogável.
/// </summary>
public sealed class DifficultyConfig
{
    public float BaseDiveInterval { get; init; } = 2.6f;
    public float DiveIntervalStep { get; init; } = 0.12f;
    public float MinDiveInterval { get; init; } = 0.85f;

    public int BaseMaxDivers { get; init; } = 2;
    public int StagesPerExtraDiver { get; init; } = 3;
    public int MaxDiversCap { get; init; } = 6;

    public float BaseDiveSpeed { get; init; } = 98f;
    public float DiveSpeedStep { get; init; } = 3.5f;
    public float MaxDiveSpeed { get; init; } = 150f;

    public float BaseEntrySpeed { get; init; } = 130f;
    public float EntrySpeedStep { get; init; } = 3f;
    public float MaxEntrySpeed { get; init; } = 175f;

    public float BaseChallengeSpeed { get; init; } = 140f;
    public float ChallengeSpeedStep { get; init; } = 2.5f;
    public float MaxChallengeSpeed { get; init; } = 185f;

    public float BaseEnemyBulletSpeed { get; init; } = 118f;
    public float EnemyBulletSpeedStep { get; init; } = 5f;
    public float MaxEnemyBulletSpeed { get; init; } = 180f;

    public int BaseShotsPerDive { get; init; } = 1;
    public int StagesPerExtraShot { get; init; } = 2;
    public int MaxShotsPerDive { get; init; } = 4;

    public int BaseEnemyBulletCap { get; init; } = 4;
    public int MaxEnemyBulletCap { get; init; } = 10;

    public float BaseCaptureChance { get; init; } = 0.35f;
    public float CommanderAttackChance { get; init; } = 0.25f;

    public int EntryFireStartStage { get; init; } = 4;
    public float EntryFireBase { get; init; } = 0.08f;
    public float EntryFireStep { get; init; } = 0.03f;
    public float EntryFireMax { get; init; } = 0.4f;

    public float LoopBackStep { get; init; } = 0.08f;
    public float LoopBackMax { get; init; } = 0.45f;

    public int PairDiveStartStage { get; init; } = 4;
    public float PairDiveChance { get; init; } = 0.3f;

    public StageDifficulty For(int stage)
    {
        int n = Math.Max(0, stage - 1);
        return new StageDifficulty(
            DiveInterval: MathF.Max(MinDiveInterval, BaseDiveInterval - DiveIntervalStep * n),
            MaxDivers: Math.Min(MaxDiversCap, BaseMaxDivers + n / Math.Max(1, StagesPerExtraDiver)),
            DiveSpeed: MathF.Min(MaxDiveSpeed, BaseDiveSpeed + DiveSpeedStep * n),
            EntrySpeed: MathF.Min(MaxEntrySpeed, BaseEntrySpeed + EntrySpeedStep * n),
            ChallengeSpeed: MathF.Min(MaxChallengeSpeed, BaseChallengeSpeed + ChallengeSpeedStep * n),
            EnemyBulletSpeed: MathF.Min(MaxEnemyBulletSpeed, BaseEnemyBulletSpeed + EnemyBulletSpeedStep * n),
            ShotsPerDive: Math.Min(MaxShotsPerDive, BaseShotsPerDive + n / Math.Max(1, StagesPerExtraShot)),
            EnemyBulletCap: Math.Min(MaxEnemyBulletCap, BaseEnemyBulletCap + n),
            CaptureChance: BaseCaptureChance,
            CommanderAttackChance: CommanderAttackChance,
            EntryFireChance: stage >= EntryFireStartStage
                ? MathF.Min(EntryFireMax, EntryFireBase + EntryFireStep * (stage - EntryFireStartStage))
                : 0f,
            LoopBackChance: MathF.Min(LoopBackMax, LoopBackStep * n),
            PairDiveChance: stage >= PairDiveStartStage ? PairDiveChance : 0f);
    }
}
