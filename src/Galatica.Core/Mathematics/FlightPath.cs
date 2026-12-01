using System.Numerics;

namespace Galatica.Core.Mathematics;

/// <summary>
/// Trajetória amostrada (polilinha) com parametrização por comprimento de arco:
/// os inimigos percorrem a curva com velocidade constante em pixels por segundo.
/// </summary>
public sealed class FlightPath
{
    private readonly Vector2[] _points;
    private readonly float[] _cumulative;

    internal FlightPath(Vector2[] points)
    {
        if (points.Length == 0) throw new ArgumentException("Path needs at least one point.", nameof(points));
        _points = points;
        _cumulative = new float[points.Length];
        float total = 0f;
        for (int i = 1; i < points.Length; i++)
        {
            total += Vector2.Distance(points[i - 1], points[i]);
            _cumulative[i] = total;
        }
        Length = total;
    }

    public float Length { get; }
    public Vector2 Start => _points[0];
    public Vector2 End => _points[^1];
    public IReadOnlyList<Vector2> Points => _points;

    public Vector2 PointAt(float distance)
    {
        if (_points.Length == 1 || distance <= 0f) return _points[0];
        if (distance >= Length) return _points[^1];
        int i = FindSegment(distance);
        float segLen = _cumulative[i + 1] - _cumulative[i];
        float t = segLen > 1e-6f ? (distance - _cumulative[i]) / segLen : 0f;
        return Vector2.Lerp(_points[i], _points[i + 1], t);
    }

    public Vector2 DirectionAt(float distance)
    {
        if (_points.Length < 2) return new Vector2(0, 1);
        int i = distance <= 0f ? 0 : distance >= Length ? _points.Length - 2 : FindSegment(distance);
        Vector2 d = _points[i + 1] - _points[i];
        float len = d.Length();
        return len > 1e-6f ? d / len : new Vector2(0, 1);
    }

    public FlightPath Translate(Vector2 offset)
    {
        var pts = new Vector2[_points.Length];
        for (int i = 0; i < pts.Length; i++) pts[i] = _points[i] + offset;
        return new FlightPath(pts);
    }

    /// <summary>Espelha horizontalmente em torno do eixo vertical x = <paramref name="axisX"/>.</summary>
    public FlightPath MirrorX(float axisX)
    {
        var pts = new Vector2[_points.Length];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(2f * axisX - _points[i].X, _points[i].Y);
        return new FlightPath(pts);
    }

    private int FindSegment(float distance)
    {
        int lo = 0, hi = _cumulative.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (_cumulative[mid] <= distance) lo = mid; else hi = mid;
        }
        return lo;
    }
}

/// <summary>Construtor fluente de trajetórias com curvas Bézier cúbicas, arcos e retas.</summary>
public sealed class PathBuilder
{
    private readonly List<Vector2> _points = new();

    public PathBuilder(Vector2 start)
    {
        _points.Add(start);
        Current = start;
    }

    public PathBuilder(float x, float y) : this(new Vector2(x, y)) { }

    public Vector2 Current { get; private set; }

    public PathBuilder LineTo(Vector2 end, int samples = 4)
    {
        Vector2 start = Current;
        for (int i = 1; i <= samples; i++) Add(Vector2.Lerp(start, end, i / (float)samples));
        return this;
    }

    public PathBuilder LineTo(float x, float y, int samples = 4) => LineTo(new Vector2(x, y), samples);

    public PathBuilder CubicTo(Vector2 c1, Vector2 c2, Vector2 end, int samples = 24)
    {
        Vector2 p0 = Current;
        for (int i = 1; i <= samples; i++)
        {
            float t = i / (float)samples;
            float u = 1f - t;
            Vector2 p = u * u * u * p0 + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * end;
            Add(p);
        }
        return this;
    }

    public PathBuilder CubicTo(float c1x, float c1y, float c2x, float c2y, float ex, float ey, int samples = 24) =>
        CubicTo(new Vector2(c1x, c1y), new Vector2(c2x, c2y), new Vector2(ex, ey), samples);

    /// <summary>
    /// Arco em torno de <paramref name="center"/> a partir do ponto atual.
    /// <paramref name="sweep"/> positivo gira no sentido horário na tela (y para baixo).
    /// </summary>
    public PathBuilder Arc(Vector2 center, float sweep)
    {
        Vector2 rel = Current - center;
        float radius = rel.Length();
        if (radius < 1e-3f) return this;
        float start = MathF.Atan2(rel.Y, rel.X);
        int samples = Math.Max(8, (int)(MathF.Abs(sweep) * radius / 3f));
        for (int i = 1; i <= samples; i++)
        {
            float a = start + sweep * (i / (float)samples);
            Add(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius);
        }
        return this;
    }

    public PathBuilder Arc(float cx, float cy, float sweep) => Arc(new Vector2(cx, cy), sweep);

    public FlightPath Build() => new(_points.ToArray());

    private void Add(Vector2 p)
    {
        if (Vector2.DistanceSquared(p, Current) < 1e-6f) return;
        _points.Add(p);
        Current = p;
    }
}
