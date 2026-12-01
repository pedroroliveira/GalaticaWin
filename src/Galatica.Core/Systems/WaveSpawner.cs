using Galatica.Core.Entities;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Systems;

/// <summary>Ordem de criação de um inimigo em um instante da fase.</summary>
public sealed record SpawnOrder(
    float Time,
    EnemyKind Kind,
    FlightPath Path,
    float Speed,
    int Row,
    int Col,
    bool HasSlot,
    int Group,
    float EntryShotFraction);

/// <summary>Libera os inimigos das ondas de entrada nos instantes programados.</summary>
public sealed class WaveSpawner
{
    private readonly List<SpawnOrder> _orders;
    private int _next;
    private float _time;

    public WaveSpawner(IEnumerable<SpawnOrder> orders)
    {
        _orders = orders.OrderBy(o => o.Time).ToList();
    }

    public int Total => _orders.Count;
    public int Spawned => _next;
    public bool Done => _next >= _orders.Count;
    public IReadOnlyList<SpawnOrder> Orders => _orders;

    public void Update(float dt, Action<SpawnOrder> spawn)
    {
        _time += dt;
        while (_next < _orders.Count && _orders[_next].Time <= _time)
            spawn(_orders[_next++]);
    }

    /// <summary>Libera imediatamente todos os inimigos restantes.</summary>
    public void Flush(Action<SpawnOrder> spawn)
    {
        while (_next < _orders.Count) spawn(_orders[_next++]);
    }
}
