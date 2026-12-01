using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Session;

namespace Galatica.Tests;

/// <summary>
/// Partidas completas simuladas em velocidade máxima com um "piloto automático",
/// verificando invariantes a cada quadro (sem vidas negativas, sem duplicações, sem NaN).
/// </summary>
public class SimulationTests
{
    /// <summary>Mira no inimigo mais baixo e atira sem parar; desvia de projéteis próximos.</summary>
    private static PlayerInput Autopilot(GameSession s)
    {
        var p = s.Player;
        Enemy? target = null;
        foreach (var e in s.Enemies)
            if (e.IsAlive && e.Position.Y > 0 && e.Position.Y < p.Y - 20 && (target is null || e.Position.Y > target.Position.Y))
                target = e;
        float tx = target?.Position.X ?? 112f;
        foreach (var b in s.EnemyBullets)
            if (b.Position.Y > p.Y - 50 && MathF.Abs(b.Position.X - p.X) < 14)
                tx = b.Position.X > p.X ? p.X - 30 : p.X + 30;
        float dx = tx - p.X;
        bool fire = (int)(s.Time * 10) % 2 == 0;
        return new PlayerInput(dx < -1.5f, dx > 1.5f, true, fire);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    public void InvinciblePlayer_ProgressesThroughNormalAndChallengeStages(int seed)
    {
        var s = new GameSession(GameConfig.Default, 0, seed) { Invincible = true };
        var stagesSeen = new HashSet<int>();
        bool sawChallengeResults = false;
        for (int frame = 0; frame < 60 * 60 * 12 && s.Stage < 6; frame++)
        {
            s.Update(TestUtil.Dt, Autopilot(s));
            stagesSeen.Add(s.Stage);
            sawChallengeResults |= s.Phase == SessionPhase.ChallengeResults;
            AssertInvariants(s);
        }
        Assert.True(s.Stage >= 6, $"stuck at stage {s.Stage} phase {s.Phase} alive={s.AliveEnemyCount}");
        Assert.True(sawChallengeResults);
        Assert.Contains(3, stagesSeen);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    [InlineData(99)]
    [InlineData(2024)]
    public void MortalPlayer_GameAlwaysEndsCleanly(int seed)
    {
        var s = new GameSession(GameConfig.Default, 0, seed);
        int maxTotal = s.Player.TotalShips;
        int lastExtraLives = 0;
        int rescues = 0;
        var random = new Random(seed);
        int frames = 0;
        while (!s.IsFinished && frames < 60 * 60 * 30)
        {
            // Mistura de piloto automático e entradas aleatórias para variar situações (inclui capturas).
            var input = random.NextDouble() < 0.7 ? Autopilot(s) : new PlayerInput(random.Next(2) == 0, random.Next(2) == 0, random.Next(2) == 0, false);
            s.Update(TestUtil.Dt, input);
            frames++;
            AssertInvariants(s);

            rescues += s.Events.Count(GameEventType.RescueComplete);
            rescues += s.Events.Count(GameEventType.ShipRestored);
            int earned = s.Score.ExtraLivesAwarded - lastExtraLives;
            lastExtraLives = s.Score.ExtraLivesAwarded;
            // O total de naves só pode crescer por vida extra ou nave recuperada.
            int allowed = maxTotal + earned + s.Events.Count(GameEventType.RescueComplete) + s.Events.Count(GameEventType.ShipRestored);
            Assert.True(s.Player.TotalShips <= allowed, $"ships grew unexpectedly at frame {frames}");
            maxTotal = s.Player.TotalShips;
        }
        Assert.True(s.IsFinished, $"game did not end (stage {s.Stage}, phase {s.Phase})");
        Assert.Equal(0, s.Player.TotalShips);
    }

    private static void AssertInvariants(GameSession s)
    {
        Assert.InRange(s.Player.Reserve, 0, s.Config.Lives.MaxReserve);
        Assert.InRange(s.Player.ShipsInPlay, 0, 2);
        Assert.True(float.IsFinite(s.Player.X));
        Assert.InRange(s.AliveEnemyCount, 0, 41);
        Assert.True(s.EnemyBullets.Count <= s.Config.Difficulty.MaxEnemyBulletCap);
        Assert.True(s.PlayerBullets.Count <= 2 * s.Config.Player.MaxBulletsPerShip);
        foreach (var e in s.Enemies)
            Assert.True(float.IsFinite(e.Position.X) && float.IsFinite(e.Position.Y), "enemy position NaN");
        if (s.Captive is { } c)
        {
            Assert.True(c.Holder.IsAlive || c.State is CaptiveState.Freed or CaptiveState.Returning);
            Assert.False(s.Player.IsDual);
        }
        if (s.Player.IsDual) Assert.Equal(PlayerState.Active, s.Player.State);
        if (s.Beam is { } b) Assert.Equal(EnemyState.Beaming, b.Owner.State);
    }
}
