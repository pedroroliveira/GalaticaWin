using System.Numerics;
using Galatica.Core.Entities;
using Galatica.Core.Session;

namespace Galatica.Tests;

public class LivesTests
{
    private static Vector2 PlayerPos(GameSession s) => new(s.Player.X, s.Player.Y);

    [Fact]
    public void Game_StartsWithThreeShipsTotal_IncludingActive()
    {
        var s = TestUtil.NewSession();
        Assert.Equal(3, s.Player.TotalShips);
        Assert.Equal(1, s.Player.ShipsInPlay);
        Assert.Equal(2, s.Player.Reserve);
        Assert.Equal(PlayerState.Active, s.Player.State);
    }

    [Fact]
    public void BeingHit_ConsumesOneShip_ThenRespawnsFromReserve()
    {
        var s = TestUtil.Ready();
        s.DebugSpawnEnemyBullet(PlayerPos(s));
        var events = s.Step();
        Assert.Equal(1, events.Count(GameEventType.PlayerExploded));
        Assert.Equal(PlayerState.Exploding, s.Player.State);
        Assert.Equal(2, s.Player.TotalShips);

        events = s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.Respawn));
        Assert.Equal(1, s.Player.Reserve);
        Assert.Equal(2, s.Player.TotalShips);
    }

    [Fact]
    public void SimultaneousContacts_ConsumeOnlyOneLife()
    {
        var s = TestUtil.Ready();
        var bee = s.FirstInFormation(EnemyKind.Bee);
        Assert.True(s.DebugForceDive(bee));
        // A nave acompanha o mergulho (invulnerável) até o corpo do inimigo sobrepô-la.
        s.Invincible = true;
        s.RunUntil(x => bee.Bounds.Intersects(x.Player.ShipBounds(x.Player.Ships[0])), 60 * 10,
            x => { x.DebugSetPlayerX(bee.Position.X); return PlayerInput.None; });
        s.Invincible = false;
        // Três ameaças no mesmo quadro: dois projéteis e o corpo do inimigo.
        s.DebugSpawnEnemyBullet(PlayerPos(s));
        s.DebugSpawnEnemyBullet(PlayerPos(s) + new Vector2(1, 0));
        var events = s.Step();

        Assert.Equal(1, events.Count(GameEventType.PlayerExploded));
        Assert.Equal(2, s.Player.TotalShips);
        Assert.Equal(2, s.Player.Reserve);
        // O primeiro contato (projétil) já destruiu a nave; o corpo do inimigo não gera outro contato
        // nem pontos duplicados no mesmo quadro.
        Assert.True(bee.IsAlive);
        Assert.Equal(0, s.Score.Score);

        // Nos quadros seguintes, a nave fora de jogo não sofre novos contatos.
        events = s.Step(30);
        Assert.Equal(0, events.Count(GameEventType.PlayerExploded));
        Assert.Equal(2, s.Player.TotalShips);
    }

    [Fact]
    public void EnemyRammingPlayer_DestroysBoth_Once()
    {
        var s = TestUtil.Ready();
        var bee = s.FirstInFormation(EnemyKind.Bee);
        Assert.True(s.DebugForceDive(bee));
        var events = s.RunUntil(x => !bee.IsAlive || x.Player.State != PlayerState.Active, 60 * 10,
            x => { x.DebugSetPlayerX(bee.Position.X); return PlayerInput.None; });
        events.AddRange(s.Step());
        Assert.Equal(1, events.Count(GameEventType.PlayerExploded));
        Assert.Equal(1, events.Count(GameEventType.EnemyHit));
        Assert.False(bee.IsAlive);
        Assert.Equal(100, s.Score.Score);
        Assert.Equal(2, s.Player.TotalShips);
    }

    [Fact]
    public void Invulnerability_AfterRespawn_PreventsImmediateDeath()
    {
        var s = TestUtil.Ready();
        s.DebugSpawnEnemyBullet(PlayerPos(s));
        s.Step();
        s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 10);
        Assert.True(s.Player.Invulnerable > 0f);
        s.DebugSpawnEnemyBullet(PlayerPos(s));
        var events = s.Step();
        Assert.Equal(0, events.Count(GameEventType.PlayerExploded));
        Assert.Equal(PlayerState.Active, s.Player.State);
    }

    [Fact]
    public void LosingLastShip_EndsTheGame()
    {
        var s = TestUtil.Ready();
        for (int life = 0; life < 3; life++)
        {
            s.RunUntil(x => x.Player.State == PlayerState.Active && x.Player.Invulnerable <= 0f, 60 * 15);
            s.DebugSpawnEnemyBullet(PlayerPos(s));
            s.Step();
        }
        Assert.Equal(0, s.Player.TotalShips);
        var events = s.RunUntil(x => x.Phase == SessionPhase.GameOver, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.GameOver));
        Assert.Equal(PlayerState.Inactive, s.Player.State);
        s.RunUntil(x => x.IsFinished, 60 * 10);
    }

    [Fact]
    public void PlayerCannotLeaveTheField()
    {
        var s = TestUtil.Ready();
        s.Step(600, new PlayerInput(true, false, false, false));
        Assert.Equal(s.Config.Player.MinX, s.Player.X, 3);
        s.Step(900, new PlayerInput(false, true, false, false));
        Assert.Equal(s.Config.Player.MaxX, s.Player.X, 3);
    }

    [Fact]
    public void HoldingFire_RepeatsShots_RespectingBulletLimit()
    {
        var s = TestUtil.Ready();
        var hold = new PlayerInput(false, false, true, false);
        s.Step(1, PlayerInput.Fire);
        Assert.Single(s.PlayerBullets);
        int maxSeen = 0;
        int shots = s.Stats.ShotsFired;
        for (int i = 0; i < 120; i++)
        {
            s.Step(1, hold);
            maxSeen = Math.Max(maxSeen, s.PlayerBullets.Count);
        }
        Assert.True(s.Stats.ShotsFired > shots + 3, "holding fire should auto-repeat");
        Assert.True(maxSeen <= s.Config.Player.MaxBulletsPerShip, "single ship keeps at most 2 bullets on screen");
    }

    [Fact]
    public void AbnormalDeltaTimes_AreClampedOrIgnored()
    {
        var s = TestUtil.Ready();
        float t0 = s.Time;
        s.Update(float.NaN, PlayerInput.None);
        s.Update(-1f, PlayerInput.None);
        Assert.Equal(t0, s.Time);
        s.Update(5f, PlayerInput.None); // pausa longa / depurador
        Assert.Equal(t0 + GameSession.MaxStep, s.Time, 4);
    }
}
