using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Session;
using Galatica.Core.Systems;

namespace Galatica.Tests;

public class StageTests
{
    [Fact]
    public void NormalStage_Has40Enemies_InTheExpectedMix()
    {
        var s = TestUtil.Ready();
        Assert.Equal(40, s.AliveEnemyCount);
        Assert.Equal(4, s.Enemies.Count(e => e.Kind == EnemyKind.Commander));
        Assert.Equal(16, s.Enemies.Count(e => e.Kind == EnemyKind.Butterfly));
        Assert.Equal(20, s.Enemies.Count(e => e.Kind == EnemyKind.Bee));
        Assert.All(s.Enemies, e => Assert.Equal(EnemyState.InFormation, e.State));
        // Cada posição da formação é ocupada por um único inimigo.
        Assert.Equal(40, s.Enemies.Select(e => (e.Row, e.Col)).Distinct().Count());
    }

    [Fact]
    public void Enemies_EnterAlongCurves_AndSettleIntoFormation()
    {
        var s = TestUtil.NewSession();
        Assert.Equal(SessionPhase.StageIntro, s.Phase);
        var events = s.RunUntil(x => x.Phase == SessionPhase.Playing, 60 * 5);
        s.Step(60);
        Assert.Contains(s.Enemies, e => e.State == EnemyState.Entering);
        s.RunUntil(x => x.EnemiesToSpawn == 0 && x.Enemies.All(e => e.IsInFormation), 60 * 30);
        Assert.Equal(40, s.AliveEnemyCount);
    }

    [Fact]
    public void ClearingAllEnemies_AdvancesToNextStage()
    {
        var s = TestUtil.Ready();
        foreach (var e in s.Enemies.ToList()) { s.DebugHit(e); s.DebugHit(e); }
        s.Step();
        Assert.Equal(SessionPhase.StageClear, s.Phase);
        var events = s.RunUntil(x => x.Stage == 2, 60 * 5);
        Assert.Equal(SessionPhase.StageIntro, s.Phase);
        Assert.Equal(1, events.Count(GameEventType.StageStart));
        Assert.False(s.IsChallenge);
    }

    [Fact]
    public void Stage_DoesNotEnd_WhileEnemiesRemain()
    {
        var s = TestUtil.Ready();
        foreach (var e in s.Enemies.Skip(1).ToList()) { s.DebugHit(e); s.DebugHit(e); }
        s.Step(60 * 5);
        Assert.Equal(SessionPhase.Playing, s.Phase);
        Assert.Equal(1, s.Stage);
        Assert.Equal(1, s.AliveEnemyCount);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(7, true)]
    [InlineData(11, true)]
    [InlineData(1, false)]
    [InlineData(4, false)]
    [InlineData(8, false)]
    public void ChallengeStages_ArePeriodic(int stage, bool expected) =>
        Assert.Equal(expected, GameConfig.Default.Stages.IsChallenge(stage));

    [Fact]
    public void ChallengeStage_EnemiesNeverAttack_AndExitTheScreen()
    {
        var s = TestUtil.NewSession(GameConfig.Default, stage: 3);
        Assert.True(s.IsChallenge);
        var events = s.RunUntil(x => x.Phase == SessionPhase.ChallengeResults, 60 * 40);
        Assert.Equal(0, events.Count(GameEventType.EnemyDive));
        Assert.Equal(0, events.Count(GameEventType.BeamStart));
        Assert.Empty(s.EnemyBullets);
        Assert.Equal(40, s.Challenge!.Total);
        Assert.Equal(40, s.Challenge.Escaped);
        Assert.Equal(0, s.Challenge.Hits);
        Assert.Equal(1, events.Count(GameEventType.ChallengeResult));

        s.RunUntil(x => x.Stage == 4, 60 * 10);
        Assert.False(s.IsChallenge);
    }

    [Fact]
    public void ChallengeStage_PartialHits_GivePerHitBonus()
    {
        var s = TestUtil.NewSession(GameConfig.Default, stage: 3);
        int killed = 0;
        s.RunUntil(x =>
        {
            foreach (var e in x.Enemies.Where(e => e.IsAlive && e.Group == 0 && e.Position.Y > 0))
            {
                x.DebugHit(e);
                killed++;
            }
            return x.Phase == SessionPhase.ChallengeResults;
        }, 60 * 40);
        Assert.Equal(8, s.Challenge!.Hits);
        Assert.False(s.Challenge.IsPerfect);
        Assert.Equal(8 * 100, s.Challenge.ResultBonus);

        int before = s.Score.Score;
        s.RunUntil(x => x.Challenge is { BonusAwarded: true } || x.Stage == 4, 60 * 5);
        Assert.Equal(before + 800, s.Score.Score);
    }

    [Fact]
    public void ChallengeStage_Perfect_GivesSpecialBonus_AndGroupBonuses()
    {
        var s = TestUtil.NewSession(GameConfig.Default, stage: 3);
        var events = s.RunUntil(x =>
        {
            foreach (var e in x.Enemies.Where(e => e.IsAlive && e.Position.Y > 0 && e.Position.X is > 0 and < 224).ToList())
                x.DebugHit(e);
            return x.Phase == SessionPhase.ChallengeResults;
        }, 60 * 40);

        var c = s.Challenge!;
        Assert.True(c.IsPerfect);
        Assert.Equal(40, c.Hits);
        Assert.Equal(5, events.Count(GameEventType.ChallengeGroupBonus));
        Assert.Equal(1, events.Count(GameEventType.ChallengePerfect));
        Assert.Equal(GameConfig.Default.Score.ChallengePerfectBonus, c.ResultBonus);
        Assert.Contains(s.Banner.Lines, l => l.Text.Contains("PERFECT"));

        int before = s.Score.Score;
        s.RunUntil(x => x.Stage == 4, 60 * 10);
        Assert.Equal(before + 10000, s.Score.Score);
    }

    [Fact]
    public void GroupBonus_RequiresWholeGroup()
    {
        var s = TestUtil.NewSession(GameConfig.Default, stage: 3);
        // Destrói os 3 primeiros do grupo 0 assim que aparecem e deixa os demais escaparem.
        int hits = 0;
        var events = s.RunUntil(x =>
        {
            foreach (var e in x.Enemies.Where(e => e.IsAlive && e.Group == 0 && e.Position.X > 0).ToList())
                if (hits < 3) { x.DebugHit(e); hits++; }
            return x.Phase == SessionPhase.ChallengeResults;
        }, 60 * 40);
        Assert.Equal(0, events.Count(GameEventType.ChallengeGroupBonus));
    }

    [Fact]
    public void Difficulty_IncreasesWithStage_AndStaysWithinLimits()
    {
        var d = GameConfig.Default.Difficulty;
        var prev = d.For(1);
        for (int stage = 2; stage <= 60; stage++)
        {
            var cur = d.For(stage);
            Assert.True(cur.DiveInterval <= prev.DiveInterval);
            Assert.True(cur.MaxDivers >= prev.MaxDivers);
            Assert.True(cur.DiveSpeed >= prev.DiveSpeed);
            Assert.True(cur.EnemyBulletSpeed >= prev.EnemyBulletSpeed);
            Assert.True(cur.ShotsPerDive >= prev.ShotsPerDive);
            Assert.True(cur.EnemyBulletCap >= prev.EnemyBulletCap);
            prev = cur;
        }
        var max = d.For(500);
        Assert.Equal(d.MinDiveInterval, max.DiveInterval);
        Assert.Equal(d.MaxDiversCap, max.MaxDivers);
        Assert.Equal(d.MaxDiveSpeed, max.DiveSpeed);
        Assert.Equal(d.MaxEnemyBulletSpeed, max.EnemyBulletSpeed);
        Assert.Equal(d.MaxShotsPerDive, max.ShotsPerDive);
        Assert.Equal(d.MaxEnemyBulletCap, max.EnemyBulletCap);
        Assert.True(d.For(10).DiveInterval < d.For(1).DiveInterval);
    }

    [Fact]
    public void DebugJump_GoesToNextChallengeStage()
    {
        var s = TestUtil.Ready();
        s.DebugJumpToChallenge();
        Assert.Equal(3, s.Stage);
        Assert.True(s.IsChallenge);
        s.DebugJumpToChallenge();
        Assert.Equal(7, s.Stage);
    }

    [Fact]
    public void Attacks_StartAfterFormation_AndDiversReturn()
    {
        var s = TestUtil.Ready(GameConfig.Default);
        s.Invincible = true;
        var events = s.RunUntil(x => x.ActiveDiverCount > 0, 60 * 10);
        var diver = s.Enemies.First(e => e.IsAttacking);
        s.RunUntil(_ => !diver.IsAlive || diver.IsInFormation, 60 * 20);
        Assert.True(diver.IsInFormation);
    }

    [Fact]
    public void StageMarkers_AndSpawnTimeline_AreConsistent()
    {
        var d = GameConfig.Default.Difficulty.For(1);
        var spawner = StagePatterns.Normal(1, d, new Galatica.Core.Mathematics.Rng(1));
        Assert.Equal(40, spawner.Total);
        Assert.True(spawner.Orders.Zip(spawner.Orders.Skip(1)).All(p => p.First.Time <= p.Second.Time));
        var challenge = StagePatterns.Challenge(0, d);
        Assert.Equal(40, challenge.Total);
        Assert.All(challenge.Orders, o => Assert.False(o.HasSlot));
    }
}
