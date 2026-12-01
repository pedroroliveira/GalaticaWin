using System.Numerics;
using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Session;

namespace Galatica.Tests;

internal static class TestUtil
{
    public const float Dt = 1f / 60f;

    /// <summary>Configuração "calma": nenhum ataque espontâneo nem tiro inimigo (só os forçados pelos testes).</summary>
    public static GameConfig Calm() => new()
    {
        Difficulty = new DifficultyConfig
        {
            BaseMaxDivers = 0,
            MaxDiversCap = 0,
            BaseShotsPerDive = 0,
            MaxShotsPerDive = 0,
            BaseEnemyBulletCap = 0,
            MaxEnemyBulletCap = 0,
            EntryFireStartStage = 999,
        },
    };

    public static GameSession NewSession(GameConfig? config = null, int stage = 1, int seed = 1234) =>
        new(config ?? Calm(), highScore: 0, seed: seed, startStage: stage);

    /// <summary>Sessão já com a formação completa e pronta para jogar.</summary>
    public static GameSession Ready(GameConfig? config = null, int stage = 1, int seed = 1234)
    {
        var s = NewSession(config, stage, seed);
        s.DebugFillFormation();
        return s;
    }

    public static List<GameEvent> Step(this GameSession s, int frames = 1, PlayerInput input = default)
    {
        var events = new List<GameEvent>();
        for (int i = 0; i < frames; i++)
        {
            s.Update(Dt, input);
            events.AddRange(s.Events);
        }
        return events;
    }

    /// <summary>Avança até a condição ser verdadeira; retorna os eventos coletados. Falha se exceder o limite.</summary>
    public static List<GameEvent> RunUntil(this GameSession s, Func<GameSession, bool> condition, int maxFrames = 60 * 30,
        Func<GameSession, PlayerInput>? input = null)
    {
        var events = new List<GameEvent>();
        for (int i = 0; i < maxFrames; i++)
        {
            if (condition(s)) return events;
            s.Update(Dt, input?.Invoke(s) ?? PlayerInput.None);
            events.AddRange(s.Events);
        }
        Assert.Fail($"Condition not reached after {maxFrames} frames (phase={s.Phase}, stage={s.Stage}, player={s.Player.State}).");
        return events;
    }

    /// <summary>Entrada que move a nave em direção a <paramref name="targetX"/>.</summary>
    public static PlayerInput MoveTowards(GameSession s, float targetX, bool fire = false)
    {
        float dx = targetX - s.Player.X;
        return new PlayerInput(dx < -0.8f, dx > 0.8f, fire, false);
    }

    public static Enemy FirstInFormation(this GameSession s, EnemyKind kind) =>
        s.Enemies.First(e => e.IsAlive && e.IsInFormation && e.Kind == kind);

    public static int Count(this IEnumerable<GameEvent> events, GameEventType type) => events.Count(e => e.Type == type);

    /// <summary>Executa uma captura completa (forçada) e retorna o comandante que segura a nave.</summary>
    public static Enemy CaptureShip(this GameSession s)
    {
        Assert.True(s.DebugForceCapture(), "capture dive should start");
        s.RunUntil(x => x.Captive is { State: CaptiveState.Held }, 60 * 15,
            x => x.Beam is { } b && x.Player.State == PlayerState.Active ? MoveTowards(x, b.Origin.X) : PlayerInput.None);
        return s.Captive!.Holder;
    }

    public static Vector2 Above(Vector2 p, float dy) => p + new Vector2(0f, -dy);
}
