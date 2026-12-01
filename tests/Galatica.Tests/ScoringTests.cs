using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Session;
using Galatica.Core.Systems;

namespace Galatica.Tests;

public class ScoringTests
{
    private readonly ScoreTable _table = GameConfig.Default.Score;

    [Theory]
    [InlineData(EnemyKind.Bee, false, 0, 50)]
    [InlineData(EnemyKind.Bee, true, 0, 100)]
    [InlineData(EnemyKind.Butterfly, false, 0, 80)]
    [InlineData(EnemyKind.Butterfly, true, 0, 160)]
    [InlineData(EnemyKind.Commander, false, 0, 150)]
    [InlineData(EnemyKind.Commander, true, 0, 400)]
    [InlineData(EnemyKind.Commander, true, 1, 800)]
    [InlineData(EnemyKind.Commander, true, 2, 1600)]
    [InlineData(EnemyKind.Commander, true, 7, 1600)]
    [InlineData(EnemyKind.CapturedFighter, false, 0, 1000)]
    public void PointsTable_MatchesConfiguration(EnemyKind kind, bool attacking, int escorts, int expected) =>
        Assert.Equal(expected, _table.PointsFor(kind, attacking, escorts));

    [Fact]
    public void AttackingEnemies_AreWorthMoreThanFormation()
    {
        foreach (var kind in new[] { EnemyKind.Bee, EnemyKind.Butterfly, EnemyKind.Commander })
            Assert.True(_table.PointsFor(kind, true) > _table.PointsFor(kind, false), kind.ToString());
    }

    [Fact]
    public void ExtraLives_AreAwardedOncePerThreshold_AndCapped()
    {
        var lives = new LivesConfig { ExtraLifeThresholds = [20000, 70000], ExtraLifeRepeatEvery = 70000, MaxExtraLives = 3 };
        var keeper = new ScoreKeeper(lives, 0);

        Assert.Equal(0, keeper.Add(19990));
        Assert.Equal(1, keeper.Add(10));        // 20000
        Assert.Equal(0, keeper.Add(10));        // não repete
        Assert.Equal(1, keeper.Add(50000));     // 70010
        Assert.Equal(1, keeper.Add(70000));     // 140010
        Assert.Equal(0, keeper.Add(1_000_000)); // limite de 3 atingido
        Assert.Equal(3, keeper.ExtraLivesAwarded);
    }

    [Fact]
    public void LargeBonus_CanAwardSeveralLivesAtOnce()
    {
        var keeper = new ScoreKeeper(GameConfig.Default.Lives, 0);
        Assert.Equal(2, keeper.Add(75000));
    }

    [Fact]
    public void HighScore_FollowsScore_AndFlagsNewRecord()
    {
        var keeper = new ScoreKeeper(GameConfig.Default.Lives, 500);
        keeper.Add(300);
        Assert.Equal(500, keeper.HighScore);
        Assert.False(keeper.NewHighScore);
        keeper.Add(300);
        Assert.Equal(600, keeper.HighScore);
        Assert.True(keeper.NewHighScore);
    }

    [Fact]
    public void ShootingBeeInFormation_GivesFormationPoints()
    {
        var s = TestUtil.Ready();
        var bee = s.FirstInFormation(EnemyKind.Bee);
        s.DebugSpawnPlayerBullet(bee.Position);
        s.Step();
        Assert.False(bee.IsAlive);
        Assert.Equal(50, s.Score.Score);
    }

    [Fact]
    public void ShootingDivingButterfly_GivesAttackPoints()
    {
        var s = TestUtil.Ready();
        var bf = s.FirstInFormation(EnemyKind.Butterfly);
        Assert.True(s.DebugForceDive(bf));
        s.Step(30);
        Assert.Equal(EnemyState.Diving, bf.State);
        s.DebugSpawnPlayerBullet(bf.Position);
        s.Step();
        Assert.False(bf.IsAlive);
        Assert.Equal(160, s.Score.Score);
    }

    [Fact]
    public void Commander_SurvivesFirstHit_ChangesAppearance_AndDiesOnSecond()
    {
        var s = TestUtil.Ready();
        var boss = s.FirstInFormation(EnemyKind.Commander);

        s.DebugSpawnPlayerBullet(boss.Position);
        var events = s.Step();
        Assert.True(boss.IsAlive);
        Assert.True(boss.IsDamaged);
        Assert.Equal(1, events.Count(GameEventType.CommanderDamaged));
        Assert.Equal(0, s.Score.Score);

        s.DebugSpawnPlayerBullet(boss.Position);
        events = s.Step();
        Assert.False(boss.IsAlive);
        Assert.Equal(1, events.Count(GameEventType.CommanderDestroyed));
        Assert.Equal(150, s.Score.Score);
    }

    [Fact]
    public void CommanderEscortBonus_DependsOnEscortsShotFirst()
    {
        var s = TestUtil.Ready();
        var boss = s.FirstInFormation(EnemyKind.Commander);
        Assert.True(s.DebugForceDive(boss));
        var escorts = s.Enemies.Where(e => e.State == EnemyState.Diving && e != boss).ToList();
        Assert.Equal(2, escorts.Count);

        s.Step(20);
        foreach (var e in escorts) s.DebugHit(e);   // 2 x 160
        s.DebugHit(boss);
        s.DebugHit(boss);                             // 1600 com duas escoltas abatidas antes
        Assert.Equal(2 * 160 + 1600, s.Score.Score);
        Assert.Contains(s.Popups, p => p.Value == 1600);
    }

    [Fact]
    public void OneBullet_HitsOnlyOneEnemy_AndScoresOnce()
    {
        var s = TestUtil.Ready();
        var bee = s.FirstInFormation(EnemyKind.Bee);
        // Dois inimigos e um único projétil: só o primeiro contato é resolvido.
        var bullet = s.DebugSpawnPlayerBullet(bee.Position);
        s.DebugSpawnPlayerBullet(new System.Numerics.Vector2(-50, -50)); // fora de tudo
        s.Step();
        Assert.False(bullet.Active);
        Assert.Equal(39, s.AliveEnemyCount);
        Assert.Equal(50, s.Score.Score);
        Assert.Equal(1, s.Stats.Hits);
    }

    [Fact]
    public void ExtraLife_IncreasesReserve_UpToLimit()
    {
        var cfg = TestUtil.Calm();
        var s = new GameSession(new GameConfig
        {
            Difficulty = cfg.Difficulty,
            Lives = new LivesConfig { ExtraLifeThresholds = [50], ExtraLifeRepeatEvery = 50, MaxExtraLives = 10, MaxReserve = 3 },
        }, 0, 1);
        s.DebugFillFormation();
        int before = s.Player.Reserve;
        var events = new List<GameEvent>();
        foreach (var bee in s.Enemies.Where(e => e.Kind == EnemyKind.Bee).Take(4).ToList())
        {
            s.DebugSpawnPlayerBullet(bee.Position);
            events.AddRange(s.Step());
        }
        Assert.Equal(2, before);
        Assert.Equal(3, s.Player.Reserve); // limitado por MaxReserve
        Assert.True(events.Count(GameEventType.ExtraLife) >= 1);
    }
}
