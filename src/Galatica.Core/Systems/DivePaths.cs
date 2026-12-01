using System.Numerics;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Systems;

/// <summary>
/// Trajetórias de mergulho geradas a partir da posição na formação e da posição do jogador.
/// Todas começam com um meio-laço para fora ("descolando" da formação) e então descem em curva.
/// </summary>
public static class DivePaths
{
    /// <summary>Abaixo deste Y o inimigo saiu pela base e reaparece no topo.</summary>
    public const float ExitY = 312f;

    private static PathBuilder Peel(Vector2 start, int side) =>
        new PathBuilder(start).Arc(start + new Vector2(side * 12f, 0f), side * MathUtil.Pi);

    private static float ClampX(float x) => MathUtil.Clamp(x, 16f, 208f);

    /// <summary>Mergulho direto em direção ao jogador; opcionalmente faz uma curva em U e volta subindo.</summary>
    public static FlightPath BeeAttack(Vector2 start, int side, float playerX, bool loopBack, Rng rng)
    {
        var b = Peel(start, side);
        Vector2 q = b.Current;
        float tx = ClampX(playerX + rng.Range(-18f, 18f));
        b.CubicTo(q + new Vector2(0f, 70f), new Vector2(tx - side * 30f, 170f), new Vector2(tx, 215f));
        if (loopBack)
        {
            float lx = MathUtil.Clamp(tx + side * 44f, 20f, 204f);
            b.CubicTo(new Vector2(tx + side * 6f, 262f), new Vector2(lx, 262f), new Vector2(lx, 222f));
            b.CubicTo(new Vector2(lx, 180f), new Vector2(lx - side * 10f, 150f), new Vector2(lx - side * 20f, 130f));
        }
        else
        {
            b.CubicTo(new Vector2(tx + side * 16f, 250f), new Vector2(tx + side * 36f, 280f), new Vector2(tx + side * 44f, ExitY));
        }
        return b.Build();
    }

    /// <summary>Mergulho serpenteante: abre para o lado, cruza na direção do jogador e sai pela base.</summary>
    public static FlightPath SweepAttack(Vector2 start, int side, float playerX, Rng rng)
    {
        var b = Peel(start, side);
        Vector2 q = b.Current;
        float x1 = MathUtil.Clamp(q.X + side * 40f, 20f, 204f);
        b.CubicTo(q + new Vector2(0f, 45f), new Vector2(x1, 85f), new Vector2(x1, 125f));
        float tx = ClampX(playerX + rng.Range(-12f, 12f));
        b.CubicTo(new Vector2(x1, 170f), new Vector2(tx + side * 40f, 185f), new Vector2(tx, 215f));
        b.CubicTo(new Vector2(tx - side * 30f, 240f), new Vector2(tx - side * 45f, 275f), new Vector2(tx - side * 50f, ExitY));
        return b.Build();
    }

    /// <summary>Comandante desce até a altitude do feixe, chegando na vertical sobre <paramref name="beamX"/>.</summary>
    public static FlightPath CaptureApproach(Vector2 start, int side, float beamX, float beamY)
    {
        var b = Peel(start, side);
        Vector2 q = b.Current;
        float x = ClampX(beamX);
        b.CubicTo(q + new Vector2(0f, 60f), new Vector2(x, beamY - 70f), new Vector2(x, beamY));
        return b.Build();
    }
}
