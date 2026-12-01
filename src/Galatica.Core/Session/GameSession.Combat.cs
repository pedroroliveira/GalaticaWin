using System.Numerics;
using Galatica.Core.Entities;
using Galatica.Core.Systems;

namespace Galatica.Core.Session;

public sealed partial class GameSession
{
    private readonly CollisionWorld _world = new();
    private readonly List<Contact> _contacts = new();

    /// <summary>
    /// Monta os colisores do quadro por categoria, detecta contatos e resolve cada um uma única vez.
    /// Participantes consumidos (projétil usado, inimigo morto, nave perdida) são ignorados nos contatos seguintes.
    /// </summary>
    private void ResolveCollisions()
    {
        _world.Clear();
        foreach (var b in _playerBullets)
            if (b.Active) _world.Add(CollisionCategory.PlayerBullet, b.Bounds, b);
        foreach (var b in _enemyBullets)
            if (b.Active) _world.Add(CollisionCategory.EnemyBullet, b.Bounds, b);
        foreach (var e in _enemies)
            if (e.IsAlive) _world.Add(CollisionCategory.Enemy, e.Bounds, e);
        if (Captive is { IsHittable: true } captive)
            _world.Add(CollisionCategory.Captive, captive.Bounds, captive);
        if (Player.IsVulnerable && !Invincible)
            foreach (var ship in Player.Ships)
                _world.Add(CollisionCategory.PlayerShip, Player.ShipBounds(ship), ship);

        if (_world.Count < 2) return;
        _world.FindContacts(_contacts);
        foreach (var c in _contacts) Resolve(c);
    }

    private void Resolve(in Contact c)
    {
        switch (c.A.Owner, c.B.Owner)
        {
            case (Projectile bullet, Enemy enemy) when bullet.FromPlayer:
                if (!bullet.Active || !enemy.IsAlive) return;
                bullet.Active = false;
                Stats.Hits++;
                DamageEnemy(enemy);
                break;

            case (Projectile bullet, CapturedFighter captive) when bullet.FromPlayer:
                if (!bullet.Active || Captive != captive || !captive.IsHittable) return;
                bullet.Active = false;
                Stats.Hits++;
                DestroyCaptive(captive, awardPoints: true);
                break;

            case (PlayerShip ship, Projectile bullet) when !bullet.FromPlayer:
                if (!bullet.Active || !IsShipInPlay(ship)) return;
                bullet.Active = false;
                HitPlayerShip(ship);
                break;

            case (PlayerShip ship, Enemy enemy):
                if (!enemy.IsAlive || !IsShipInPlay(ship)) return;
                KillEnemy(enemy);
                HitPlayerShip(ship);
                break;

            case (PlayerShip ship, CapturedFighter captive):
                if (Captive != captive || !captive.IsHittable || !IsShipInPlay(ship)) return;
                DestroyCaptive(captive, awardPoints: false);
                HitPlayerShip(ship);
                break;
        }
    }

    private bool IsShipInPlay(PlayerShip ship)
    {
        if (!Player.IsVulnerable || Invincible) return false;
        foreach (var s in Player.Ships) if (ReferenceEquals(s, ship)) return true;
        return false;
    }

    private void DamageEnemy(Enemy e)
    {
        if (e.Hp > 1)
        {
            e.Hp--;
            Emit(GameEventType.CommanderDamaged, e.Position);
            return;
        }
        KillEnemy(e);
    }

    /// <summary>Destrói o inimigo (uma única vez), soma pontos e trata efeitos colaterais de captura/escolta.</summary>
    private void KillEnemy(Enemy e)
    {
        if (!e.IsAlive) return;
        bool wasInFormation = e.State == EnemyState.InFormation;
        bool attacking = !wasInFormation;
        int escortsDestroyed = e.EscortsDestroyed;
        e.State = EnemyState.Dead;
        e.Hp = 0;
        Stats.EnemiesDestroyed++;

        int points;
        if (IsChallenge && Challenge is { } challenge)
        {
            points = Config.Score.ChallengeHit;
            if (challenge.RegisterHit(e.Group))
            {
                int bonus = Config.Score.ChallengeGroupBonus(challenge.ChallengeIndex);
                AddScore(bonus);
                _popups.Add(new ScorePopup(e.Position, bonus, 1.6f));
                Emit(GameEventType.ChallengeGroupBonus, e.Position);
            }
        }
        else
        {
            points = Config.Score.PointsFor(e.Kind, attacking, escortsDestroyed);
        }
        AddScore(points);

        bool big = e.Kind == EnemyKind.Commander;
        _explosions.Add(new Explosion(e.Position, e.Kind == EnemyKind.CapturedFighter ? ExplosionKind.Player : big ? ExplosionKind.Commander : ExplosionKind.Enemy, big ? 0.55f : 0.45f));
        Emit(big ? GameEventType.CommanderDestroyed : GameEventType.EnemyHit, e.Position);

        if ((e.Kind == EnemyKind.Commander && attacking && points >= Config.Score.CommanderAttacking[0])
            || e.Kind == EnemyKind.CapturedFighter)
        {
            _popups.Add(new ScorePopup(e.Position, points));
        }

        // Escolta abatida antes do comandante aumenta o valor dele.
        if (e.Leader is { } leader && leader.IsAlive && leader.State == EnemyState.Diving)
            leader.EscortsDestroyed++;
        e.Leader = null;

        if (Beam is { } beam && beam.Owner == e) EndBeam();
        if (Captive is { } captive && captive.Holder == e) OnHolderDestroyed(captive, wasInFormation);
    }

    /// <summary>Uma nave do jogador foi atingida. Na configuração dupla perde apenas uma nave.</summary>
    private void HitPlayerShip(PlayerShip ship)
    {
        Vector2 pos = Player.ShipPosition(ship);
        _explosions.Add(new Explosion(pos, ExplosionKind.Player, 0.9f));
        Emit(GameEventType.PlayerExploded, pos);

        bool lostLastShip = Player.LoseShip(ship);
        if (lostLastShip)
        {
            _director.Hold(1.0f);
            if (Beam is { } beam && beam.Owner.IsAlive) beam.BeginRetract();
        }
    }

    private void DestroyCaptive(CapturedFighter captive, bool awardPoints)
    {
        if (Captive != captive) return;
        Captive = null;
        _explosions.Add(new Explosion(captive.Position, ExplosionKind.Player, 0.7f));
        Emit(GameEventType.CaptiveDestroyed, captive.Position);
        if (awardPoints)
        {
            int points = Config.Score.CapturedFighter;
            AddScore(points);
            _popups.Add(new ScorePopup(captive.Position, points));
        }
    }
}
