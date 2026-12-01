using System.Numerics;
using Galatica.Core.Entities;
using Galatica.Core.Mathematics;
using Galatica.Core.Systems;

namespace Galatica.Core.Session;

public sealed partial class GameSession
{
    private const float TurnRate = 12f;
    private const float MaxAimAngle = 0.45f;

    private void SpawnFromOrder(SpawnOrder order)
    {
        var e = new Enemy(order.Kind, order.Row, order.Col, order.HasSlot, order.Group)
        {
            State = EnemyState.Entering,
            Position = order.Path.Start,
            Rotation = MathUtil.HeadingFromDown(order.Path.DirectionAt(0f)),
            Path = order.Path,
            PathDistance = 0f,
            Speed = order.Speed,
            ExitsAtPathEnd = !order.HasSlot,
            EntryShotDistance = order.EntryShotFraction > 0f ? order.EntryShotFraction * order.Path.Length : -1f,
        };
        if (IsChallenge)
        {
            e.MaxHp = 1;
            e.Hp = 1;
        }
        _enemies.Add(e);
    }

    /// <summary>Máquina de estados dos inimigos: entrada → formação → mergulho/feixe → retorno.</summary>
    private void UpdateEnemies(float dt)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            var e = _enemies[i];
            if (!e.IsAlive) continue;
            e.AnimTime += dt;

            switch (e.State)
            {
                case EnemyState.Entering:
                    FollowPath(e, dt);
                    TryEntryShot(e);
                    if (e.PathDistance >= e.Path!.Length)
                    {
                        if (e.ExitsAtPathEnd)
                        {
                            e.Escaped = true;
                            e.State = EnemyState.Dead;
                            Challenge?.RegisterEscape();
                        }
                        else
                        {
                            BeginReturn(e);
                        }
                    }
                    break;

                case EnemyState.ToSlot:
                    MoveToSlot(e, dt);
                    break;

                case EnemyState.InFormation:
                    e.Position = Formation.SlotPosition(e.Row, e.Col);
                    e.Rotation = MathUtil.ApproachAngle(e.Rotation, 0f, 6f * dt);
                    break;

                case EnemyState.Diving:
                    FollowPath(e, dt);
                    TryDiveShot(e, dt);
                    if (e.PathDistance >= e.Path!.Length)
                    {
                        if (e.CaptureDive && e.Kind == EnemyKind.Commander && Beam is null && CanAttemptCaptureFor(e))
                        {
                            StartBeam(e);
                        }
                        else
                        {
                            if (e.Position.Y > FieldHeight)
                            {
                                // Saiu pela base: reaparece no topo e volta à formação.
                                e.Position = new Vector2(Formation.SlotPosition(e.Row, e.Col).X, -16f);
                                e.Rotation = 0f;
                            }
                            BeginReturn(e);
                        }
                    }
                    break;

                case EnemyState.Beaming:
                    e.BeamBob += dt;
                    break;
            }
        }
    }

    private bool CanAttemptCaptureFor(Enemy commander) =>
        Captive is null && !Player.IsDual && Player.State == PlayerState.Active && commander.IsAlive;

    private void FollowPath(Enemy e, float dt)
    {
        var path = e.Path!;
        e.PathDistance = MathF.Min(e.PathDistance + e.Speed * dt, path.Length);
        e.Position = path.PointAt(e.PathDistance);
        float heading = MathUtil.HeadingFromDown(path.DirectionAt(e.PathDistance));
        e.Rotation = MathUtil.ApproachAngle(e.Rotation, heading, TurnRate * dt);
    }

    private void BeginReturn(Enemy e)
    {
        e.State = EnemyState.ToSlot;
        e.Path = null;
        e.CaptureDive = false;
        e.Leader = null;
        e.ShotsRemaining = 0;
    }

    private void MoveToSlot(Enemy e, float dt)
    {
        Vector2 target = Formation.SlotPosition(e.Row, e.Col);
        Vector2 delta = target - e.Position;
        float dist = delta.Length();
        float speed = MathF.Max(60f, Difficulty.EntrySpeed * 0.85f);
        float step = speed * dt;
        if (dist <= MathF.Max(step, 0.5f))
        {
            e.Position = target;
            e.State = EnemyState.InFormation;
            return;
        }
        e.Position += delta / dist * step;
        float heading = dist < 18f ? 0f : MathUtil.HeadingFromDown(delta);
        e.Rotation = MathUtil.ApproachAngle(e.Rotation, heading, TurnRate * dt);
    }

    private void TryEntryShot(Enemy e)
    {
        if (e.EntryShotDistance < 0f || e.PathDistance < e.EntryShotDistance) return;
        e.EntryShotDistance = -1f;
        if (IsChallenge || !Player.IsTargetable) return;
        if (e.Position.Y < 20f || e.Position.Y > Player.Y - 60f) return;
        if (CanFireEnemyBullet) FireEnemyBullet(e.Position);
    }

    private void TryDiveShot(Enemy e, float dt)
    {
        if (e.ShotsRemaining <= 0 || !Player.IsTargetable) return;
        if (e.Position.Y < 70f || e.Position.Y > Player.Y - 70f) return;
        e.ShotTimer -= dt;
        if (e.ShotTimer > 0f) return;
        e.ShotTimer = Rng.Range(0.22f, 0.5f);
        if (!CanFireEnemyBullet) return;
        e.ShotsRemaining--;
        FireEnemyBullet(e.Position);
    }

    private bool CanFireEnemyBullet => CountActive(_enemyBullets) < Difficulty.EnemyBulletCap;

    private void FireEnemyBullet(Vector2 from)
    {
        Vector2 dir = new Vector2(Player.X, Player.Y) - from;
        float angle = MathUtil.Clamp(MathF.Atan2(dir.X, MathF.Max(1f, dir.Y)), -MaxAimAngle, MaxAimAngle);
        var velocity = new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * Difficulty.EnemyBulletSpeed;
        _enemyBullets.Add(new Projectile(from + new Vector2(0f, 6f), velocity, fromPlayer: false));
    }

    /// <summary>Inicia um mergulho; chamado pelo diretor de ataques e pelos atalhos de depuração.</summary>
    internal void StartDive(Enemy e, FlightPath path, float speed, bool capture = false, Enemy? leader = null)
    {
        e.State = EnemyState.Diving;
        e.Path = path;
        e.PathDistance = 0f;
        e.Speed = speed;
        e.CaptureDive = capture;
        e.Leader = leader;
        e.EscortsDestroyed = 0;
        e.ShotsRemaining = capture || e.Kind == EnemyKind.CapturedFighter || Difficulty.ShotsPerDive <= 0
            ? 0
            : Rng.Next(1, Difficulty.ShotsPerDive + 1);
        e.ShotTimer = Rng.Range(0.1f, 0.5f);
        Emit(GameEventType.EnemyDive, e.Position);
    }
}
