using System.Numerics;
using Galatica.Core.Entities;
using Galatica.Core.Session;

namespace Galatica.Tests;

public class CaptureRescueTests
{
    [Fact]
    public void Capture_ConsumesALife_AndANewShipEnters()
    {
        var s = TestUtil.Ready();
        var events = new List<GameEvent>();
        Assert.True(s.DebugForceCapture());
        events.AddRange(s.RunUntil(x => x.Captive is { State: CaptiveState.Held }, 60 * 15,
            x => x.Beam is { } b && x.Player.State == PlayerState.Active ? TestUtil.MoveTowards(x, b.Origin.X) : PlayerInput.None));

        Assert.Equal(PlayerState.Waiting, s.Player.State);
        Assert.Equal(2, s.Player.TotalShips);
        Assert.Equal(1, s.Stats.Captures);
        Assert.Equal(1, events.Count(GameEventType.CaptureStart));
        Assert.Equal(1, events.Count(GameEventType.CaptureComplete));

        events = s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 15);
        Assert.Equal(1, events.Count(GameEventType.Respawn));
        Assert.Equal(1, s.Player.Reserve);
        Assert.Equal(2, s.Player.TotalShips);
        Assert.Equal(EnemyState.InFormation, s.Captive!.Holder.State);
        Assert.Equal(CaptiveState.Held, s.Captive.State);
    }

    [Fact]
    public void CaptureOfLastShip_EndsTheGame()
    {
        var s = TestUtil.Ready();
        // Gasta as duas naves de reserva.
        for (int i = 0; i < 2; i++)
        {
            s.RunUntil(x => x.Player.State == PlayerState.Active && x.Player.Invulnerable <= 0f, 60 * 15);
            s.DebugSpawnEnemyBullet(new Vector2(s.Player.X, s.Player.Y));
            s.Step();
        }
        s.RunUntil(x => x.Player.State == PlayerState.Active && x.Player.Invulnerable <= 0f, 60 * 15);
        Assert.Equal(0, s.Player.Reserve);

        s.CaptureShip();
        Assert.Equal(0, s.Player.TotalShips);
        var events = s.RunUntil(x => x.Phase == SessionPhase.GameOver, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.GameOver));
        Assert.Equal(0, s.Player.Reserve);
    }

    [Fact]
    public void DestroyingHolderDuringDive_RescuesShip_IntoDualFighter()
    {
        var s = TestUtil.Ready();
        var holder = s.CaptureShip();
        s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 15);
        int scoreBefore = s.Score.Score;

        Assert.True(s.DebugForceRescueDive());
        s.Step(40);
        Assert.Equal(EnemyState.Diving, holder.State);
        s.DebugHit(holder);
        Assert.True(holder.IsAlive);
        s.DebugHit(holder);
        Assert.False(holder.IsAlive);
        Assert.Equal(scoreBefore + 400, s.Score.Score);
        Assert.Equal(CaptiveState.Freed, s.Captive!.State);

        var events = s.RunUntil(x => x.Captive is null, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.RescueComplete));
        Assert.True(s.Player.IsDual);
        Assert.Equal(PlayerState.Active, s.Player.State);
        Assert.Equal(1, s.Player.Reserve);          // reserva intacta
        Assert.Equal(3, s.Player.TotalShips);       // a nave voltou ao jogador
        Assert.Equal(1, s.Stats.Rescues);

        // Nenhum evento de resgate duplicado nos quadros seguintes.
        events = s.Step(120);
        Assert.Equal(0, events.Count(GameEventType.RescueComplete));
        Assert.Equal(3, s.Player.TotalShips);
    }

    [Fact]
    public void DualFighter_FiresTwoParallelShots_AndIsWider()
    {
        var s = RescuedDual();
        Assert.Equal(2, s.Player.ShipsInPlay);
        s.Step(1, PlayerInput.Fire);
        Assert.Equal(2, s.PlayerBullets.Count);
        var xs = s.PlayerBullets.Select(b => b.Position.X).OrderBy(x => x).ToArray();
        Assert.Equal(s.Config.Player.DualSpacing, xs[1] - xs[0], 3);
        Assert.Equal(s.PlayerBullets[0].Position.Y, s.PlayerBullets[1].Position.Y, 3);

        // Largura maior: limite de movimento é reduzido pela metade do espaçamento.
        s.Step(600, new PlayerInput(true, false, false, false));
        Assert.Equal(s.Config.Player.MinX + s.Config.Player.DualSpacing / 2f, s.Player.X, 3);
    }

    [Fact]
    public void DualFighter_HitOnOneShip_ReturnsToSingle_WithoutLosingReserve()
    {
        var s = RescuedDual();
        int reserve = s.Player.Reserve;
        var left = s.Player.Ships.First(sh => sh.OffsetX < 0);
        var right = s.Player.Ships.First(sh => sh.OffsetX > 0);
        float rightX = s.Player.ShipPosition(right).X;

        s.DebugSpawnEnemyBullet(s.Player.ShipPosition(left));
        var events = s.Step();
        Assert.Equal(1, events.Count(GameEventType.PlayerExploded));
        Assert.False(s.Player.IsDual);
        Assert.Equal(PlayerState.Active, s.Player.State);
        Assert.Equal(reserve, s.Player.Reserve);
        Assert.Equal(rightX, s.Player.X, 3); // a nave restante continua onde estava
    }

    [Fact]
    public void DualFighter_BothShipsHitSameFrame_LosesOnlyOneLife()
    {
        var s = RescuedDual();
        int total = s.Player.TotalShips;
        foreach (var ship in s.Player.Ships.ToList())
            s.DebugSpawnEnemyBullet(s.Player.ShipPosition(ship));
        s.Step();
        Assert.Equal(PlayerState.Exploding, s.Player.State);
        Assert.Equal(total - 2, s.Player.TotalShips); // as duas naves em jogo foram perdidas
        Assert.Equal(1, s.Player.Reserve);            // reserva não foi tocada
    }

    [Fact]
    public void NoCaptureAttempts_WhileDual()
    {
        var s = RescuedDual();
        Assert.False(s.DebugForceCapture());
    }

    [Fact]
    public void DestroyingHolderInFormation_TurnsCapturedShipHostile()
    {
        var s = TestUtil.Ready();
        var holder = s.CaptureShip();
        s.RunUntil(x => x.Player.State == PlayerState.Active && holder.IsInFormation, 60 * 15);

        s.DebugHit(holder);
        s.DebugHit(holder);
        var events = s.Step();
        Assert.Null(s.Captive);
        Assert.Equal(150, s.Score.Score); // comandante na formação
        Assert.Equal(1, events.Count(GameEventType.FighterTurnedHostile));
        var hostile = Assert.Single(s.Enemies, e => e.Kind == EnemyKind.CapturedFighter);
        Assert.Equal(holder.Row, hostile.Row);
        Assert.Equal(holder.Col, hostile.Col);

        // A nave hostil vale 1000 pontos e precisa ser destruída para encerrar a fase.
        s.RunUntil(_ => hostile.IsInFormation, 60 * 5);
        s.DebugSpawnPlayerBullet(hostile.Position);
        s.Step();
        Assert.False(hostile.IsAlive);
        Assert.Equal(1150, s.Score.Score);
        Assert.Equal(0, s.Stats.Rescues);
    }

    [Fact]
    public void ShootingHeldCapturedShip_DestroysIt_ForPoints_WithoutRescue()
    {
        var s = TestUtil.Ready();
        var holder = s.CaptureShip();
        s.RunUntil(x => x.Player.State == PlayerState.Active && holder.IsInFormation && x.Captive!.Settle >= 1f, 60 * 15);
        var captive = s.Captive!;

        s.DebugSpawnPlayerBullet(captive.Position);
        var events = s.Step();
        Assert.Null(s.Captive);
        Assert.True(holder.IsAlive);
        Assert.False(holder.IsDamaged);
        Assert.Equal(1000, s.Score.Score);
        Assert.Equal(1, events.Count(GameEventType.CaptiveDestroyed));

        // O comandante agora é um inimigo comum: destruí-lo não gera resgate.
        s.DebugHit(holder);
        s.DebugHit(holder);
        events = s.Step(60);
        Assert.Equal(0, events.Count(GameEventType.RescueStart));
        Assert.False(s.Player.IsDual);
    }

    [Fact]
    public void DestroyingHolderWhilePulling_ReturnsShip_WithoutLosingALife()
    {
        var s = TestUtil.Ready();
        Assert.True(s.DebugForceCapture());
        s.RunUntil(x => x.Captive is { State: CaptiveState.Pulled }, 60 * 15,
            x => x.Beam is { } b && x.Player.State == PlayerState.Active ? TestUtil.MoveTowards(x, b.Origin.X) : PlayerInput.None);
        var holder = s.Captive!.Holder;
        Assert.Equal(PlayerState.BeingCaptured, s.Player.State);

        s.DebugHit(holder);
        s.DebugHit(holder);
        Assert.Equal(CaptiveState.Returning, s.Captive!.State);
        Assert.Null(s.Beam);

        var events = s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.ShipRestored));
        Assert.Null(s.Captive);
        Assert.Equal(3, s.Player.TotalShips);
        Assert.Equal(0, s.Stats.Captures);
    }

    [Fact]
    public void FailedCapture_CommanderReturnsToFormation()
    {
        var s = TestUtil.Ready();
        Assert.True(s.DebugForceCapture());
        // O jogador foge do feixe.
        s.RunUntil(x => x.Beam is not null, 60 * 10, x => new PlayerInput(x.Player.X > 112, x.Player.X <= 112, false, false));
        var owner = s.Beam!.Owner;
        s.RunUntil(x => x.Beam is null, 60 * 10, x => TestUtil.MoveTowards(x, owner.Position.X > 112 ? 20 : 204));
        Assert.Null(s.Captive);
        Assert.Equal(3, s.Player.TotalShips);
        s.RunUntil(_ => owner.IsInFormation, 60 * 10);
    }

    [Fact]
    public void RescueWhilePlayerIsDead_RestoresShipWithoutUsingReserve()
    {
        var s = TestUtil.Ready();
        var holder = s.CaptureShip();
        s.RunUntil(x => x.Player.State == PlayerState.Active && x.Player.Invulnerable <= 0f, 60 * 15);
        Assert.True(s.DebugForceRescueDive());
        s.Step(30);
        // O jogador morre e, logo em seguida, o comandante é destruído (tiro já em voo).
        s.DebugSpawnEnemyBullet(new Vector2(s.Player.X, s.Player.Y));
        s.Step();
        Assert.Equal(PlayerState.Exploding, s.Player.State);
        int reserve = s.Player.Reserve;
        s.DebugHit(holder);
        s.DebugHit(holder);
        Assert.Equal(CaptiveState.Freed, s.Captive!.State);

        var events = s.RunUntil(x => x.Captive is null, 60 * 10);
        Assert.Equal(1, events.Count(GameEventType.RescueComplete));
        Assert.Equal(PlayerState.Active, s.Player.State);
        Assert.False(s.Player.IsDual);
        Assert.Equal(reserve, s.Player.Reserve);
        events = s.Step(60 * 5);
        Assert.Equal(0, events.Count(GameEventType.Respawn)); // não renasce em dobro
        Assert.Equal(1 + reserve, s.Player.TotalShips);
    }

    /// <summary>Cria uma sessão com a nave dupla formada (captura + resgate).</summary>
    private static GameSession RescuedDual()
    {
        var s = TestUtil.Ready();
        var holder = s.CaptureShip();
        s.RunUntil(x => x.Player.State == PlayerState.Active, 60 * 15);
        Assert.True(s.DebugForceRescueDive());
        s.Step(40);
        s.DebugHit(holder);
        s.DebugHit(holder);
        s.RunUntil(x => x.Captive is null && x.Player.IsDual, 60 * 10);
        s.RunUntil(x => x.Player.Invulnerable <= 0f, 60 * 5);
        return s;
    }
}
