using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Systems;

/// <summary>
/// Ondas de entrada das fases normais e grupos das fases de desafio.
/// Todas as trajetórias são curvas Bézier e arcos em coordenadas do campo (224 x 288).
/// </summary>
public static class StagePatterns
{
    public const float Axis = 112f;
    public const int NormalEnemyCount = 40;
    public const int ChallengeGroups = 5;
    public const int ChallengeGroupSize = 8;

    // ---------- Trajetórias de entrada (fases normais) ----------

    /// <summary>Do topo, desce pela direita e faz um laço.</summary>
    public static FlightPath EntryTopRight() => new PathBuilder(124, -12)
        .CubicTo(124, 70, 176, 100, 176, 150)
        .Arc(146, 150, MathUtil.Pi * 1.5f)
        .Build();

    /// <summary>Da lateral inferior esquerda, sobe e faz um laço.</summary>
    public static FlightPath EntryBottomLeft() => new PathBuilder(-12, 232)
        .CubicTo(60, 232, 110, 200, 110, 150)
        .Arc(80, 150, -MathUtil.Pi * 1.5f)
        .Build();

    /// <summary>Do alto à direita, cruza para a esquerda e faz meio laço.</summary>
    public static FlightPath EntrySideRight() => new PathBuilder(200, -12)
        .CubicTo(200, 90, 140, 170, 100, 170)
        .Arc(100, 140, MathUtil.Pi)
        .Build();

    public static WaveSpawner Normal(int stage, StageDifficulty d, Rng rng)
    {
        bool mirror = stage % 2 == 0;
        FlightPath M(FlightPath p) => mirror ? p.MirrorX(Axis) : p;

        FlightPath topRight = M(EntryTopRight());
        FlightPath topLeft = M(EntryTopRight().MirrorX(Axis));
        FlightPath bottomLeft = M(EntryBottomLeft());
        FlightPath bottomRight = M(EntryBottomLeft().MirrorX(Axis));
        FlightPath sideRight = M(EntrySideRight());
        FlightPath sideLeft = M(EntrySideRight().MirrorX(Axis));

        float speed = d.EntrySpeed;
        float spacing = 17f / speed;
        float waveGap = 2.7f * 130f / speed;
        var orders = new List<SpawnOrder>(NormalEnemyCount);

        void Line(float start, FlightPath path, params (EnemyKind kind, int row, int col)[] members)
        {
            for (int i = 0; i < members.Length; i++)
            {
                var m = members[i];
                float shot = rng.Chance(d.EntryFireChance) ? rng.Range(0.25f, 0.6f) : -1f;
                orders.Add(new SpawnOrder(start + i * spacing, m.kind, path, speed, m.row, m.col, true, -1, shot));
            }
        }

        const EnemyKind B = EnemyKind.Bee, F = EnemyKind.Butterfly, C = EnemyKind.Commander;
        float t = 0.3f;

        // Onda 1: duas colunas simultâneas pelo topo (borboletas e abelhas).
        Line(t, topRight, (F, 1, 4), (F, 1, 5), (F, 1, 3), (F, 1, 6));
        Line(t, topLeft, (B, 3, 4), (B, 3, 5), (B, 4, 4), (B, 4, 5));
        t += waveGap;
        // Onda 2: comandantes intercalados com borboletas pela esquerda inferior.
        Line(t, bottomLeft, (C, 0, 4), (F, 1, 2), (C, 0, 5), (F, 1, 7), (C, 0, 3), (F, 1, 1), (C, 0, 6), (F, 1, 8));
        t += waveGap;
        // Onda 3: borboletas pela direita inferior.
        Line(t, bottomRight, (F, 2, 4), (F, 2, 5), (F, 2, 3), (F, 2, 6), (F, 2, 2), (F, 2, 7), (F, 2, 1), (F, 2, 8));
        t += waveGap;
        // Onda 4: abelhas pelo alto à direita.
        Line(t, sideRight, (B, 3, 6), (B, 3, 7), (B, 4, 6), (B, 4, 7), (B, 3, 8), (B, 3, 9), (B, 4, 8), (B, 4, 9));
        t += waveGap;
        // Onda 5: abelhas pelo alto à esquerda.
        Line(t, sideLeft, (B, 3, 3), (B, 3, 2), (B, 4, 3), (B, 4, 2), (B, 3, 1), (B, 3, 0), (B, 4, 1), (B, 4, 0));

        return new WaveSpawner(orders);
    }

    // ---------- Trajetórias especiais (fases de desafio) ----------

    /// <summary>Entra pela esquerda, faz um círculo completo e sai pela direita.</summary>
    public static FlightPath ChallengeLoop() => new PathBuilder(-12, 60)
        .CubicTo(70, 60, 80, 200, 112, 200)
        .Arc(112, 160, -MathUtil.TwoPi)
        .CubicTo(160, 200, 220, 120, 244, 40)
        .Build();

    /// <summary>Desce pelo centro, desenha um oito e sai pela esquerda.</summary>
    public static FlightPath ChallengeFigureEight() => new PathBuilder(112, -12)
        .CubicTo(112, 30, 112, 80, 112, 110)
        .Arc(142, 110, -MathUtil.TwoPi)
        .Arc(82, 110, MathUtil.TwoPi)
        .CubicTo(112, 160, 60, 220, -20, 200)
        .Build();

    /// <summary>Entra pela direita, espirala em volta do centro e sai pelo alto.</summary>
    public static FlightPath ChallengeSpiral() => new PathBuilder(236, 180)
        .CubicTo(180, 180, 150, 120, 150, 90)
        .Arc(112, 90, -MathUtil.TwoPi)
        .CubicTo(150, 40, 60, 20, -20, 30)
        .Build();

    /// <summary>Zigue-zague amplo de um lado ao outro, saindo pelo topo.</summary>
    public static FlightPath ChallengeZigZag() => new PathBuilder(40, -12)
        .CubicTo(40, 80, 184, 60, 184, 140)
        .CubicTo(184, 215, 40, 200, 40, 125)
        .CubicTo(40, 60, 112, 40, 112, -20)
        .Build();

    /// <summary>Sobe da lateral inferior, faz um grande laço e sai pela direita.</summary>
    public static FlightPath ChallengeBigLoop() => new PathBuilder(-12, 228)
        .CubicTo(40, 228, 70, 150, 112, 150)
        .Arc(112, 105, -MathUtil.TwoPi)
        .CubicTo(160, 150, 200, 225, 244, 235)
        .Build();

    private static readonly Func<FlightPath>[] s_challengeTemplates =
    [
        ChallengeLoop, ChallengeFigureEight, ChallengeSpiral, ChallengeZigZag, ChallengeBigLoop,
    ];

    private static readonly EnemyKind[][] s_challengeKinds =
    [
        [EnemyKind.Bee, EnemyKind.Butterfly, EnemyKind.Bee, EnemyKind.Butterfly, EnemyKind.Commander],
        [EnemyKind.Butterfly, EnemyKind.Bee, EnemyKind.Commander, EnemyKind.Bee, EnemyKind.Butterfly],
        [EnemyKind.Commander, EnemyKind.Butterfly, EnemyKind.Bee, EnemyKind.Butterfly, EnemyKind.Bee],
    ];

    public static WaveSpawner Challenge(int challengeIndex, StageDifficulty d)
    {
        var orders = new List<SpawnOrder>(ChallengeGroups * ChallengeGroupSize);
        float speed = d.ChallengeSpeed;
        float spacing = 15f / speed;
        float groupGap = 3.4f * 140f / speed;
        var kinds = s_challengeKinds[Math.Abs(challengeIndex) % s_challengeKinds.Length];

        for (int g = 0; g < ChallengeGroups; g++)
        {
            int template = (g + challengeIndex) % s_challengeTemplates.Length;
            bool mirror = (g + challengeIndex) % 2 == 1;
            FlightPath basePath = s_challengeTemplates[template]();
            if (mirror) basePath = basePath.MirrorX(Axis);
            EnemyKind kind = kinds[g % kinds.Length];
            float start = 0.4f + g * groupGap;

            if (g % 2 == 1)
            {
                // Duas filas espelhadas de 4.
                FlightPath mirrored = basePath.MirrorX(Axis);
                for (int i = 0; i < ChallengeGroupSize / 2; i++)
                {
                    orders.Add(new SpawnOrder(start + i * spacing, kind, basePath, speed, -1, -1, false, g, -1f));
                    orders.Add(new SpawnOrder(start + i * spacing, kind, mirrored, speed, -1, -1, false, g, -1f));
                }
            }
            else
            {
                // Uma fila única de 8.
                for (int i = 0; i < ChallengeGroupSize; i++)
                    orders.Add(new SpawnOrder(start + i * spacing, kind, basePath, speed, -1, -1, false, g, -1f));
            }
        }
        return new WaveSpawner(orders);
    }
}
