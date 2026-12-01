using System.Numerics;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Systems;

/// <summary>
/// Grade da formação inimiga. Durante a entrada ela balança lateralmente;
/// com todos posicionados, passa a "respirar" (expande e contrai) suavemente.
/// </summary>
public sealed class Formation
{
    public const int Rows = 5;
    public const int Cols = 10;
    public const float CenterX = 112f;
    public const float SpacingX = 16f;

    private static readonly float[] s_rowY = [42f, 60f, 76f, 94f, 110f];

    private float _time;
    private float _swayAmount = 1f;
    private float _breathAmount;

    /// <summary>Quando verdadeiro, a formação transita do balanço para a respiração.</summary>
    public bool Breathing { get; set; }

    public float Time => _time;

    public void Reset()
    {
        _time = 0f;
        _swayAmount = 1f;
        _breathAmount = 0f;
        Breathing = false;
    }

    public void Update(float dt)
    {
        _time += dt;
        float target = Breathing ? 1f : 0f;
        _breathAmount = MathUtil.Approach(_breathAmount, target, dt * 0.7f);
        _swayAmount = MathUtil.Approach(_swayAmount, 1f - target, dt * 0.7f);
    }

    private float Sway => MathF.Sin(_time * 1.15f) * 14f * _swayAmount;

    private float Breath => (1f - MathF.Cos(_time * 2.1f)) * 0.5f * 0.16f * _breathAmount;

    public Vector2 SlotPosition(int row, int col)
    {
        row = Math.Clamp(row, 0, Rows - 1);
        float breath = Breath;
        float dx = (col - (Cols - 1) * 0.5f) * SpacingX;
        float x = CenterX + dx * (1f + breath) + Sway;
        float y = s_rowY[0] + (s_rowY[row] - s_rowY[0]) * (1f + breath * 0.6f);
        return new Vector2(x, y);
    }

    public static float BaseRowY(int row) => s_rowY[Math.Clamp(row, 0, Rows - 1)];
}
