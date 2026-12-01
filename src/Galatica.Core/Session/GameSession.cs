using System.Numerics;
using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Mathematics;
using Galatica.Core.Systems;

namespace Galatica.Core.Session;

/// <summary>
/// Uma partida completa: fases, jogador, inimigos, projéteis, captura/resgate e pontuação.
/// Não depende de MonoGame; a camada de apresentação apenas lê o estado e consome <see cref="Events"/>.
/// Criar uma nova instância reinicia tudo (sem temporizadores ou estados remanescentes).
/// </summary>
public sealed partial class GameSession
{
    public const float FieldWidth = 224f;
    public const float FieldHeight = 288f;

    /// <summary>Maior passo de simulação aceito; intervalos anormais são limitados a este valor.</summary>
    public const float MaxStep = 1f / 30f;

    private readonly List<GameEvent> _events = new();
    private readonly List<Enemy> _enemies = new();
    private readonly List<Enemy> _pendingEnemies = new();
    private readonly List<Projectile> _playerBullets = new();
    private readonly List<Projectile> _enemyBullets = new();
    private readonly List<Explosion> _explosions = new();
    private readonly List<ScorePopup> _popups = new();
    private readonly AttackDirector _director;
    private WaveSpawner _spawner = new([]);
    private float _phaseTimer;
    private float _gameOverTimer;

    public GameSession(GameConfig? config = null, int highScore = 0, int? seed = null, int startStage = 1)
    {
        Config = config ?? GameConfig.Default;
        Rng = new Rng(seed ?? Environment.TickCount);
        Score = new ScoreKeeper(Config.Lives, highScore);
        Player = new PlayerFleet(Config.Player);
        Player.Reset(FieldWidth / 2f, Math.Max(0, Config.Lives.StartingShips - 1));
        Formation = new Formation();
        _director = new AttackDirector(this);
        BeginStage(Math.Max(1, startStage));
    }

    // ---------------- Estado público (somente leitura para a apresentação) ----------------

    public GameConfig Config { get; }
    public Rng Rng { get; }
    public ScoreKeeper Score { get; }
    public PlayerFleet Player { get; }
    public Formation Formation { get; }
    public Banner Banner { get; } = new();
    public SessionStats Stats { get; } = new();
    public SessionPhase Phase { get; private set; }
    public int Stage { get; private set; }
    public bool IsChallenge { get; private set; }
    public StageDifficulty Difficulty { get; private set; }
    public ChallengeTracker? Challenge { get; private set; }
    public TractorBeam? Beam { get; private set; }
    public CapturedFighter? Captive { get; private set; }
    public float Time { get; private set; }

    /// <summary>A partida terminou e a mensagem de GAME OVER já foi exibida.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Somente para depuração/testes: o jogador não sofre dano.</summary>
    public bool Invincible { get; set; }

    public IReadOnlyList<GameEvent> Events => _events;
    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<Projectile> PlayerBullets => _playerBullets;
    public IReadOnlyList<Projectile> EnemyBullets => _enemyBullets;
    public IReadOnlyList<Explosion> Explosions => _explosions;
    public IReadOnlyList<ScorePopup> Popups => _popups;
    public int EnemiesToSpawn => _spawner.Total - _spawner.Spawned;

    internal List<Enemy> EnemiesInternal => _enemies;

    public int AliveEnemyCount
    {
        get
        {
            int n = 0;
            foreach (var e in _enemies) if (e.IsAlive) n++;
            return n + _pendingEnemies.Count;
        }
    }

    public int ActiveDiverCount
    {
        get
        {
            int n = 0;
            foreach (var e in _enemies) if (e.IsAlive && e.IsAttacking) n++;
            return n;
        }
    }

    /// <summary>Velocidade relativa das estrelas (param quando o jogador está fora de jogo).</summary>
    public float StarSpeed => Phase switch
    {
        SessionPhase.GameOver => 0f,
        _ when Player.State is PlayerState.Waiting or PlayerState.Exploding => 0.15f,
        SessionPhase.StageIntro => 1.6f,
        _ => 1f,
    };

    internal bool CanLaunchAttacks =>
        Phase == SessionPhase.Playing
        && !IsChallenge
        && _spawner.Done
        && Player.State == PlayerState.Active
        && Captive is not { State: CaptiveState.Freed or CaptiveState.Returning or CaptiveState.Pulled }
        && !AnyEnemyIn(EnemyState.Entering);

    internal bool CanAttemptCapture =>
        Stage >= Config.Capture.FirstCaptureStage
        && Captive is null
        && Beam is null
        && !Player.IsDual
        && Player.State == PlayerState.Active;

    // ---------------- Laço principal ----------------

    public void Update(float dt, in PlayerInput input)
    {
        // Eventos emitidos entre quadros (construtor, atalhos de depuração) são entregues neste quadro.
        _events.Clear();
        _events.AddRange(_pendingEvents);
        _pendingEvents.Clear();
        if (IsFinished) return;
        if (!(dt > 0f)) return; // também descarta NaN
        dt = MathF.Min(dt, MaxStep);
        Time += dt;

        _updating = true;
        try
        {
            Banner.Update(dt);
            Formation.Update(dt);
            UpdatePhase(dt);
            UpdatePlayer(dt, input);
            UpdateEnemies(dt);
            _director.Update(dt);
            UpdateBeam(dt);
            UpdateCaptive(dt);
            UpdateProjectiles(dt);
            ResolveCollisions();
            UpdateEffects(dt);
            UpdateLifeCycle(dt);
            CheckStageCompletion();
            Cleanup();
        }
        finally
        {
            _updating = false;
        }
    }

    private readonly List<GameEvent> _pendingEvents = new();
    private bool _updating;

    private void Emit(GameEventType type, Vector2 position = default)
    {
        var ev = new GameEvent(type, position);
        if (_updating) _events.Add(ev);
        else _pendingEvents.Add(ev);
    }

    // ---------------- Fases ----------------

    private void BeginStage(int stage)
    {
        Stage = stage;
        IsChallenge = Config.Stages.IsChallenge(stage);
        Difficulty = Config.Difficulty.For(stage);
        Phase = SessionPhase.StageIntro;
        _phaseTimer = 0f;

        _enemies.Clear();
        _pendingEnemies.Clear();
        _enemyBullets.Clear();
        _playerBullets.Clear();
        if (Beam is not null) Emit(GameEventType.BeamStop);
        Beam = null;
        Captive = null;
        Formation.Reset();
        _director.Reset();

        if (IsChallenge)
        {
            int index = Config.Stages.ChallengeIndex(stage);
            _spawner = StagePatterns.Challenge(index, Difficulty);
            Challenge = new ChallengeTracker(index, _spawner.Total, StagePatterns.ChallengeGroups);
            foreach (var order in _spawner.Orders) Challenge.RegisterPlanned(order.Group);
            Banner.Show(Config.Stages.IntroTime, new BannerLine("CHALLENGE STAGE", TextTone.Cyan));
            Emit(GameEventType.ChallengeStart);
        }
        else
        {
            _spawner = StagePatterns.Normal(stage, Difficulty, Rng);
            Challenge = null;
            Banner.Show(Config.Stages.IntroTime, new BannerLine($"STAGE {stage}", TextTone.Cyan));
            Emit(GameEventType.StageStart);
        }

        if (Player.State == PlayerState.Waiting && Player.Reserve > 0) RespawnPlayer(showReady: false);
    }

    private void UpdatePhase(float dt)
    {
        _phaseTimer += dt;
        switch (Phase)
        {
            case SessionPhase.StageIntro:
                if (_phaseTimer >= Config.Stages.IntroTime)
                {
                    Phase = SessionPhase.Playing;
                    _phaseTimer = 0f;
                }
                break;

            case SessionPhase.Playing:
                _spawner.Update(dt, SpawnFromOrder);
                if (!IsChallenge && _spawner.Done && !AnyEnemyIn(EnemyState.Entering) && !AnyEnemyIn(EnemyState.ToSlot))
                    Formation.Breathing = true;
                break;

            case SessionPhase.StageClear:
                if (_phaseTimer >= Config.Stages.ClearDelay) BeginStage(Stage + 1);
                break;

            case SessionPhase.ChallengeResults:
                if (Challenge is { BonusAwarded: false } c && _phaseTimer >= Config.Stages.ChallengeBonusDelay)
                {
                    c.BonusAwarded = true;
                    AddScore(c.ResultBonus);
                }
                if (_phaseTimer >= Config.Stages.ChallengeResultTime) BeginStage(Stage + 1);
                break;

            case SessionPhase.GameOver:
                if (_phaseTimer >= Config.Stages.GameOverBannerTime) IsFinished = true;
                break;
        }
    }

    private void CheckStageCompletion()
    {
        if (Phase != SessionPhase.Playing || !_spawner.Done) return;
        if (AliveEnemyCount > 0) return;
        if (Captive is not null) return; // resgate ou retorno em andamento
        if (Player.State is PlayerState.Docking or PlayerState.BeingCaptured) return;
        if (Player.State is PlayerState.Waiting or PlayerState.Exploding && Player.Reserve == 0) return; // fim de jogo pendente

        _phaseTimer = 0f;
        _enemyBullets.Clear();
        if (IsChallenge && Challenge is { } c)
        {
            Phase = SessionPhase.ChallengeResults;
            var s = Config.Score;
            if (c.IsPerfect)
            {
                c.ResultBonus = s.ChallengePerfectBonus;
                Banner.Show(Config.Stages.ChallengeResultTime,
                    new BannerLine($"HITS  {c.Hits} / {c.Total}", TextTone.Cyan),
                    new BannerLine("PERFECT!", TextTone.Yellow, Blink: true),
                    new BannerLine($"PERFECT BONUS  {c.ResultBonus}", TextTone.Yellow));
                Emit(GameEventType.ChallengePerfect);
            }
            else
            {
                c.ResultBonus = c.Hits * s.ChallengeResultPerHit;
                Banner.Show(Config.Stages.ChallengeResultTime,
                    new BannerLine($"HITS  {c.Hits} / {c.Total}", TextTone.Cyan),
                    new BannerLine($"BONUS  {c.ResultBonus}", TextTone.Yellow));
                Emit(GameEventType.ChallengeResult);
            }
        }
        else
        {
            Phase = SessionPhase.StageClear;
        }
    }

    // ---------------- Jogador, vidas e fim de jogo ----------------

    private void UpdatePlayer(float dt, in PlayerInput input)
    {
        bool allowFire = Phase is SessionPhase.Playing or SessionPhase.StageIntro or SessionPhase.StageClear;
        var effective = allowFire ? input : input with { FireHeld = false, FirePressed = false };
        int shots = Player.Update(dt, effective, CountActive(_playerBullets), DockLeftX);
        if (shots <= 0) return;

        foreach (var ship in Player.Ships)
        {
            var pos = Player.ShipPosition(ship) + new Vector2(0f, -8f);
            _playerBullets.Add(new Projectile(pos, new Vector2(0f, -Config.Player.BulletSpeed), fromPlayer: true));
            Stats.ShotsFired++;
        }
        Emit(GameEventType.PlayerShot, new Vector2(Player.X, Player.Y));
    }

    private void UpdateLifeCycle(float dt)
    {
        if (Phase == SessionPhase.GameOver) return;
        if (Player.State != PlayerState.Waiting) { _gameOverTimer = 0f; return; }

        bool rescueInFlight = Captive is { State: CaptiveState.Freed or CaptiveState.Returning };
        if (Player.Reserve <= 0)
        {
            if (rescueInFlight) return;
            _gameOverTimer += dt;
            float delay = Config.Stages.GameOverDelay + (Player.WaitingAfterCapture ? Config.Capture.CapturedBannerTime * 0.5f : 0f);
            if (_gameOverTimer >= delay) EnterGameOver();
            return;
        }

        if (CanRespawnNow()) RespawnPlayer(showReady: true);
    }

    private bool CanRespawnNow()
    {
        if (Phase != SessionPhase.Playing) return false;
        float wait = Config.Player.RespawnDelay + (Player.WaitingAfterCapture ? Config.Capture.CapturedBannerTime * 0.5f : 0f);
        if (Player.StateTimer < wait) return false;
        if (Beam is not null) return false;
        if (Captive is { } c)
        {
            if (c.State != CaptiveState.Held) return false;
            if (c.Holder.State != EnemyState.InFormation) return false;
        }
        // Espera os atacantes voltarem à formação (com tolerância máxima para não travar).
        return ActiveDiverCount == 0 || Player.StateTimer > wait + 6f;
    }

    private void RespawnPlayer(bool showReady)
    {
        Player.Reserve--;
        Player.Spawn(FieldWidth / 2f);
        Player.Invulnerable = Config.Player.InvulnerableAfterRespawn;
        if (showReady) Banner.Show(Config.Player.ReadyTime, new BannerLine("READY", TextTone.Cyan));
        _director.Hold(1.5f);
        Emit(GameEventType.Respawn, new Vector2(Player.X, Player.Y));
    }

    private void EnterGameOver()
    {
        Phase = SessionPhase.GameOver;
        _phaseTimer = 0f;
        Player.Deactivate();
        if (Beam is not null) Emit(GameEventType.BeamStop);
        Beam = null;
        Banner.Show(float.MaxValue, new BannerLine("GAME OVER", TextTone.Red));
        Emit(GameEventType.GameOver);
    }

    private void AddScore(int points)
    {
        int earned = Score.Add(points);
        if (earned <= 0) return;
        Player.Reserve = Math.Min(Config.Lives.MaxReserve, Player.Reserve + earned);
        Emit(GameEventType.ExtraLife, new Vector2(Player.X, Player.Y));
    }

    // ---------------- Projéteis e efeitos ----------------

    private void UpdateProjectiles(float dt)
    {
        foreach (var b in _playerBullets)
        {
            b.Position += b.Velocity * dt;
            if (b.Position.Y < -10f) b.Active = false;
        }
        foreach (var b in _enemyBullets)
        {
            b.Position += b.Velocity * dt;
            if (b.Position.Y > FieldHeight + 10f || b.Position.X < -10f || b.Position.X > FieldWidth + 10f) b.Active = false;
        }
    }

    private void UpdateEffects(float dt)
    {
        foreach (var e in _explosions) e.Age += dt;
        foreach (var p in _popups) p.Age += dt;
    }

    private void Cleanup()
    {
        _playerBullets.RemoveAll(static b => !b.Active);
        _enemyBullets.RemoveAll(static b => !b.Active);
        _explosions.RemoveAll(static e => e.Finished);
        _popups.RemoveAll(static p => p.Finished);
        _enemies.RemoveAll(static e => !e.IsAlive);
        if (_pendingEnemies.Count > 0)
        {
            _enemies.AddRange(_pendingEnemies);
            _pendingEnemies.Clear();
        }
    }

    private static int CountActive(List<Projectile> list)
    {
        int n = 0;
        foreach (var p in list) if (p.Active) n++;
        return n;
    }

    private bool AnyEnemyIn(EnemyState state)
    {
        foreach (var e in _enemies) if (e.State == state) return true;
        return false;
    }

    private static float DockLeftX => FieldWidth / 2f - 8f;
}
