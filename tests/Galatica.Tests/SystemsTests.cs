using System.Numerics;
using Galatica.Core.Mathematics;
using Galatica.Core.Persistence;
using Galatica.Core.Systems;

namespace Galatica.Tests;

public class PathTests
{
    [Fact]
    public void Path_HasArcLengthParameterization()
    {
        var path = new PathBuilder(0, 0).LineTo(100, 0, 10).Build();
        Assert.Equal(100f, path.Length, 3);
        Assert.Equal(new Vector2(25, 0), path.PointAt(25));
        Assert.Equal(new Vector2(0, 0), path.PointAt(-5));
        Assert.Equal(new Vector2(100, 0), path.PointAt(500));
        Assert.Equal(new Vector2(1, 0), path.DirectionAt(50));
    }

    [Fact]
    public void Arc_KeepsConstantRadius()
    {
        var center = new Vector2(50, 50);
        var path = new PathBuilder(80, 50).Arc(center, MathF.PI).Build();
        foreach (var p in path.Points) Assert.Equal(30f, Vector2.Distance(p, center), 2);
        Assert.Equal(20f, path.End.X, 2);
        Assert.Equal(30f * MathF.PI, path.Length, 0);
    }

    [Fact]
    public void Mirror_And_Translate_PreserveLength()
    {
        var path = StagePatterns.EntryTopRight();
        var mirrored = path.MirrorX(112);
        var moved = path.Translate(new Vector2(10, 5));
        Assert.Equal(path.Length, mirrored.Length, 2);
        Assert.Equal(path.Length, moved.Length, 2);
        Assert.Equal(224 - path.Start.X, mirrored.Start.X, 3);
    }

    [Fact]
    public void DivePaths_EndOffscreenOrAboveThePlayer()
    {
        var rng = new Rng(3);
        var start = new Vector2(60, 90);
        var bee = DivePaths.BeeAttack(start, -1, 100, loopBack: false, rng);
        Assert.True(bee.End.Y > 288);
        var loop = DivePaths.BeeAttack(start, -1, 100, loopBack: true, rng);
        Assert.True(loop.End.Y < 200);
        var capture = DivePaths.CaptureApproach(start, 1, 150, 168);
        Assert.Equal(new Vector2(150, 168), capture.End);
        Assert.Equal(start, capture.Start);
    }

    [Fact]
    public void Formation_StaysInsideTheField()
    {
        var f = new Formation();
        for (int i = 0; i < 2000; i++)
        {
            f.Update(1 / 60f);
            if (i == 600) f.Breathing = true;
            for (int r = 0; r < Formation.Rows; r++)
            {
                var left = f.SlotPosition(r, 0);
                var right = f.SlotPosition(r, Formation.Cols - 1);
                Assert.InRange(left.X, 8f, 216f);
                Assert.InRange(right.X, 8f, 216f);
            }
        }
    }
}

public class CollisionTests
{
    [Fact]
    public void Categories_OnlyContactConfiguredPairs()
    {
        Assert.True(CollisionRules.ShouldContact(CollisionCategory.PlayerBullet, CollisionCategory.Enemy));
        Assert.True(CollisionRules.ShouldContact(CollisionCategory.EnemyBullet, CollisionCategory.PlayerShip));
        Assert.True(CollisionRules.ShouldContact(CollisionCategory.Enemy, CollisionCategory.PlayerShip));
        Assert.True(CollisionRules.ShouldContact(CollisionCategory.Captive, CollisionCategory.PlayerBullet));
        Assert.False(CollisionRules.ShouldContact(CollisionCategory.PlayerBullet, CollisionCategory.PlayerShip));
        Assert.False(CollisionRules.ShouldContact(CollisionCategory.EnemyBullet, CollisionCategory.Enemy));
        Assert.False(CollisionRules.ShouldContact(CollisionCategory.Enemy, CollisionCategory.Enemy));
        Assert.False(CollisionRules.ShouldContact(CollisionCategory.PlayerBullet, CollisionCategory.EnemyBullet));
    }

    [Fact]
    public void Contacts_AreReportedOnce_AndLowerTargetFirst()
    {
        var world = new CollisionWorld();
        var bullet = new object();
        var upper = new object();
        var lower = new object();
        world.Add(CollisionCategory.Enemy, RectF.FromCenter(new Vector2(10, 10), 12, 12), upper);
        world.Add(CollisionCategory.PlayerBullet, RectF.FromCenter(new Vector2(10, 16), 3, 8), bullet);
        world.Add(CollisionCategory.Enemy, RectF.FromCenter(new Vector2(10, 20), 12, 12), lower);
        var contacts = new List<Contact>();
        world.FindContacts(contacts);
        Assert.Equal(2, contacts.Count);
        Assert.Same(lower, contacts[0].B.Owner);
        Assert.Equal(CollisionCategory.PlayerBullet, contacts[0].A.Category);
    }
}

public class SettingsTests
{
    private static string TempFile() =>
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "galatica-tests", Guid.NewGuid().ToString("N"), "settings.json");

    [Fact]
    public void Settings_RoundTrip()
    {
        var store = new SettingsStore(TempFile());
        Assert.True(store.Save(new GameSettings { HighScore = 12345, Muted = true, Volume = 0.5f, Fullscreen = true }));
        var loaded = store.Load();
        Assert.Equal(12345, loaded.HighScore);
        Assert.True(loaded.Muted);
        Assert.Equal(0.5f, loaded.Volume);
        Assert.True(loaded.Fullscreen);
    }

    [Fact]
    public void MissingOrCorruptFile_FallsBackToDefaults()
    {
        var path = TempFile();
        var store = new SettingsStore(path);
        Assert.Equal(0, store.Load().HighScore);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");
        var loaded = store.Load();
        Assert.Equal(0, loaded.HighScore);
        Assert.False(loaded.Muted);
    }

    [Fact]
    public void InvalidValues_AreSanitized()
    {
        var path = TempFile();
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{\"HighScore\": -50, \"Volume\": 7}");
        var loaded = new SettingsStore(path).Load();
        Assert.Equal(0, loaded.HighScore);
        Assert.Equal(1f, loaded.Volume);
    }
}
