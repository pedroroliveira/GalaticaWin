using Galatica.Core.Entities;
using Galatica.Core.Mathematics;
using Galatica.Core.Session;

namespace Galatica.Core.Systems;

/// <summary>
/// Decide quando e quem sai da formação para atacar: mergulhos simples, em pares,
/// comandantes com escolta e tentativas de captura com feixe trator.
/// </summary>
internal sealed class AttackDirector
{
    private readonly GameSession _s;
    private readonly List<Enemy> _candidates = new();
    private float _timer;
    private float _hold;

    public AttackDirector(GameSession session)
    {
        _s = session;
        Reset();
    }

    public void Reset()
    {
        _timer = 1.2f;
        _hold = 0f;
    }

    /// <summary>Suspende novos ataques por alguns segundos (renascimento, resgate...).</summary>
    public void Hold(float seconds) => _hold = MathF.Max(_hold, seconds);

    public void Update(float dt)
    {
        if (_hold > 0f)
        {
            _hold -= dt;
            return;
        }
        if (!_s.CanLaunchAttacks) return;

        _timer -= dt;
        if (_timer > 0f) return;

        var d = _s.Difficulty;
        _timer = d.DiveInterval * _s.Rng.Range(0.75f, 1.25f) * (_s.AliveEnemyCount <= 6 ? 0.55f : 1f);
        if (_s.ActiveDiverCount >= d.MaxDivers) return;

        if (_s.CanAttemptCapture && _s.Rng.Chance(d.CaptureChance) && TryCaptureDive()) return;
        if (_s.Rng.Chance(d.CommanderAttackChance) && TryCommanderAttack()) return;
        TryRegularDive();
    }

    internal static int SideFor(Enemy e) => e.Col < Systems.Formation.Cols / 2 ? -1 : 1;

    public bool TryCaptureDive(Enemy? forced = null)
    {
        Enemy? commander = forced ?? PickInFormation(e => e.Kind == EnemyKind.Commander);
        if (commander is null) return false;
        // Captura forçada (depuração) mira exatamente a nave; a normal tem imprecisão.
        float beamX = forced is null ? _s.Player.X + _s.Rng.Range(-20f, 20f) : _s.Player.X;
        var path = DivePaths.CaptureApproach(commander.Position, SideFor(commander), beamX, _s.Config.Capture.BeamAltitude);
        _s.StartDive(commander, path, _s.Difficulty.DiveSpeed * 0.9f, capture: true);
        return true;
    }

    public bool TryCommanderAttack(Enemy? forced = null)
    {
        Enemy? commander = forced ?? PickInFormation(e => e.Kind == EnemyKind.Commander);
        if (commander is null) return false;

        int side = SideFor(commander);
        var path = DivePaths.SweepAttack(commander.Position, side, _s.Player.X, _s.Rng);
        float speed = _s.Difficulty.DiveSpeed * 0.92f;
        _s.StartDive(commander, path, speed);

        // Escoltas: borboletas da fileira logo abaixo, nas colunas vizinhas.
        // Não há escolta quando o comandante carrega uma nave capturada (ela ocupa a posição de acompanhante).
        if (_s.Captive?.Holder == commander) return true;
        _candidates.Clear();
        foreach (var e in _s.EnemiesInternal)
        {
            if (e.IsInFormation && e.Kind == EnemyKind.Butterfly && e.Row == 1 && Math.Abs(e.Col - commander.Col) <= 1)
                _candidates.Add(e);
        }
        int escorts = Math.Min(2, _candidates.Count);
        for (int i = 0; i < escorts; i++)
        {
            int pick = _s.Rng.Next(_candidates.Count);
            var escort = _candidates[pick];
            _candidates.RemoveAt(pick);
            var offset = escort.Position - commander.Position;
            _s.StartDive(escort, path.Translate(offset), speed, leader: commander);
        }
        return true;
    }

    public bool TryRegularDive(Enemy? forced = null)
    {
        Enemy? e = forced ?? PickInFormation(x => x.Kind is EnemyKind.Bee or EnemyKind.Butterfly or EnemyKind.CapturedFighter);
        if (e is null) return false;

        var d = _s.Difficulty;
        int side = SideFor(e);
        FlightPath path;
        float speed;
        if (e.Kind == EnemyKind.Butterfly)
        {
            path = DivePaths.SweepAttack(e.Position, side, _s.Player.X, _s.Rng);
            speed = d.DiveSpeed;
        }
        else
        {
            bool loop = e.Kind == EnemyKind.Bee && _s.Rng.Chance(d.LoopBackChance);
            path = DivePaths.BeeAttack(e.Position, side, _s.Player.X, loop, _s.Rng);
            speed = d.DiveSpeed * 1.05f;
        }
        _s.StartDive(e, path, speed);

        // Em fases mais avançadas, abelhas vizinhas mergulham em dupla.
        if (e.Kind == EnemyKind.Bee && _s.Rng.Chance(d.PairDiveChance) && _s.ActiveDiverCount < d.MaxDivers)
        {
            foreach (var other in _s.EnemiesInternal)
            {
                if (other.IsInFormation && other.Kind == EnemyKind.Bee && other.Row == e.Row && other.Col == e.Col + side * -1)
                {
                    _s.StartDive(other, path.Translate(other.Position - e.Position), speed);
                    break;
                }
            }
        }
        return true;
    }

    private Enemy? PickInFormation(Func<Enemy, bool> filter)
    {
        _candidates.Clear();
        foreach (var e in _s.EnemiesInternal)
            if (e.IsInFormation && filter(e)) _candidates.Add(e);
        return _candidates.Count == 0 ? null : _candidates[_s.Rng.Next(_candidates.Count)];
    }
}
