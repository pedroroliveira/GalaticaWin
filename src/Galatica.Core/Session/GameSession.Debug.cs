using Galatica.Core.Entities;

namespace Galatica.Core.Session;

/// <summary>
/// Ganchos de teste e depuração. O jogo só os associa a teclas em builds Debug (#if DEBUG);
/// os testes automatizados os usam para montar cenários rapidamente.
/// </summary>
public sealed partial class GameSession
{
    /// <summary>Pula a introdução e coloca imediatamente todos os inimigos da fase em suas posições.</summary>
    public void DebugFillFormation()
    {
        if (Phase is SessionPhase.GameOver) return;
        if (Phase == SessionPhase.StageIntro) { Phase = SessionPhase.Playing; _phaseTimer = 0f; }
        _spawner.Flush(SpawnFromOrder);
        if (IsChallenge) return;
        foreach (var e in _enemies)
        {
            if (!e.IsAlive || !e.HasSlot) continue;
            if (e.State is EnemyState.Entering or EnemyState.ToSlot)
            {
                e.State = EnemyState.InFormation;
                e.Path = null;
                e.Position = Formation.SlotPosition(e.Row, e.Col);
                e.Rotation = 0f;
            }
        }
        _director.Reset();
    }

    /// <summary>Vai direto para a próxima fase de desafio.</summary>
    public void DebugJumpToChallenge()
    {
        if (Phase is SessionPhase.GameOver) return;
        int target = Config.Stages.NextChallengeStage(Stage + 1);
        BeginStage(target);
    }

    /// <summary>Encerra a fase atual e avança para a seguinte.</summary>
    public void DebugSkipStage()
    {
        if (Phase is SessionPhase.GameOver) return;
        BeginStage(Stage + 1);
    }

    /// <summary>Faz um comandante da formação descer imediatamente para capturar a nave.</summary>
    public bool DebugForceCapture()
    {
        if (IsChallenge || Phase is SessionPhase.GameOver) return false;
        if (Phase != SessionPhase.Playing || EnemiesToSpawn > 0) DebugFillFormation();
        if (!CanAttemptCapture) return false;
        var commander = _enemies.FirstOrDefault(e => e.IsInFormation && e.Kind == EnemyKind.Commander);
        return commander is not null && _director.TryCaptureDive(commander);
    }

    /// <summary>Faz o comandante que segura a nave capturada mergulhar (para testar o resgate).</summary>
    public bool DebugForceRescueDive()
    {
        if (Captive is not { State: CaptiveState.Held } c) return false;
        if (!c.Holder.IsInFormation) return false;
        return _director.TryCommanderAttack(c.Holder);
    }

    /// <summary>
    /// Atalho de resgate em duas etapas: com o comandante na formação, inicia o mergulho;
    /// com ele já mergulhando, destrói-o (libertando a nave capturada).
    /// </summary>
    public string DebugRescueStep()
    {
        if (Captive is not { State: CaptiveState.Held } c) return "NO CAPTURED SHIP";
        var holder = c.Holder;
        if (holder.IsInFormation)
            return _director.TryCommanderAttack(holder) ? "RESCUE DIVE - F3 AGAIN" : "RESCUE DIVE FAILED";
        if (holder.State == EnemyState.Diving)
        {
            Stats.Hits++;
            KillEnemy(holder);
            return "COMMANDER DOWN - RESCUE";
        }
        return "WAIT FOR FORMATION";
    }

    /// <summary>Força o mergulho de um inimigo específico (testes).</summary>
    internal bool DebugForceDive(Enemy e) =>
        e.Kind == EnemyKind.Commander ? _director.TryCommanderAttack(e) : _director.TryRegularDive(e);

    /// <summary>Aplica um acerto direto em um inimigo, como se fosse um disparo do jogador (testes).</summary>
    internal void DebugHit(Enemy e)
    {
        if (!e.IsAlive) return;
        Stats.Hits++;
        DamageEnemy(e);
    }

    /// <summary>Cria um projétil do jogador em uma posição arbitrária (testes de colisão).</summary>
    internal Projectile DebugSpawnPlayerBullet(System.Numerics.Vector2 position)
    {
        var b = new Projectile(position, new System.Numerics.Vector2(0f, -Config.Player.BulletSpeed), fromPlayer: true);
        _playerBullets.Add(b);
        return b;
    }

    /// <summary>Cria um projétil inimigo parado em uma posição arbitrária (testes de colisão).</summary>
    internal Projectile DebugSpawnEnemyBullet(System.Numerics.Vector2 position)
    {
        var b = new Projectile(position, System.Numerics.Vector2.Zero, fromPlayer: false);
        _enemyBullets.Add(b);
        return b;
    }

    internal void DebugSetPlayerX(float x)
    {
        Player.X = x;
        Player.ClampX();
    }
}
