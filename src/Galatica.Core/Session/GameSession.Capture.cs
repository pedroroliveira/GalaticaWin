using System.Numerics;
using Galatica.Core.Entities;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Session;

/// <summary>Feixe trator, captura, resgate e acoplamento da nave dupla.</summary>
public sealed partial class GameSession
{
    private const float CaptiveOffset = 15f;

    private void StartBeam(Enemy owner)
    {
        owner.State = EnemyState.Beaming;
        owner.CaptureDive = false;
        owner.BeamBob = 0f;
        owner.Rotation = 0f;
        Beam = new TractorBeam(owner, Config.Capture, Player.Y + 10f);
        Emit(GameEventType.BeamStart, owner.Position);
    }

    private void UpdateBeam(float dt)
    {
        if (Beam is not { } beam) return;
        if (!beam.Owner.IsAlive)
        {
            EndBeam();
            return;
        }

        beam.Update(dt);

        if (beam.CanCapture
            && Player.State == PlayerState.Active
            && !Player.IsDual
            && Player.Invulnerable <= 0f
            && !Invincible
            && Captive is null
            && MathF.Abs(Player.X - beam.Origin.X) <= Config.Capture.CaptureHalfWidth
            && beam.CurrentBottom >= Player.Y - 4f)
        {
            StartCapture(beam);
        }

        if (beam.Phase == BeamPhase.Finished) EndBeam();
    }

    private void EndBeam()
    {
        if (Beam is not { } beam) return;
        Beam = null;
        Emit(GameEventType.BeamStop, beam.Origin);
        if (beam.Owner.IsAlive && beam.Owner.State == EnemyState.Beaming) BeginReturn(beam.Owner);
    }

    private void StartCapture(TractorBeam beam)
    {
        Captive = new CapturedFighter(beam.Owner, new Vector2(Player.X, Player.Y));
        beam.IsPulling = true;
        Player.BeginCapture();
        _director.Hold(2f);
        Emit(GameEventType.CaptureStart, new Vector2(Player.X, Player.Y));
    }

    private void CompleteCapture(CapturedFighter c)
    {
        c.State = CaptiveState.Held;
        c.Settle = 0f;
        if (Beam is { } beam && beam.Owner == c.Holder) beam.BeginRetract();
        Player.CompleteCapture();
        Stats.Captures++;
        Banner.Show(Config.Capture.CapturedBannerTime, new BannerLine("SHIP CAPTURED", TextTone.Red));
        Emit(GameEventType.CaptureComplete, c.Position);
    }

    private void UpdateCaptive(float dt)
    {
        if (Captive is not { } c) return;
        c.Timer += dt;

        switch (c.State)
        {
            case CaptiveState.Pulled:
            {
                var target = c.Holder.Position + new Vector2(0f, 14f);
                var pos = c.Position;
                bool arrived = MathUtil.MoveTowards(ref pos, target, Config.Capture.PullSpeed * dt);
                c.Position = pos;
                c.Rotation = MathUtil.WrapAngle(c.Rotation + 9f * dt);
                if (arrived) CompleteCapture(c);
                break;
            }

            case CaptiveState.Held:
            {
                // Presa "atrás" do comandante: acima dele na formação, seguindo-o nos mergulhos.
                var anchor = c.Holder.Position + MathUtil.Rotate(new Vector2(0f, -CaptiveOffset), c.Holder.Rotation);
                c.Settle = MathF.Min(1f, c.Settle + dt * 2.5f);
                c.Position = Vector2.Lerp(c.Position, anchor, c.Settle);
                c.Rotation = MathUtil.ApproachAngle(c.Rotation, MathUtil.WrapAngle(c.Holder.Rotation + MathUtil.Pi), 8f * dt);
                break;
            }

            case CaptiveState.Freed:
                UpdateRescue(c, dt);
                break;

            case CaptiveState.Returning:
            {
                var pos = c.Position;
                bool arrived = MathUtil.MoveTowards(ref pos, new Vector2(c.Position.X, Player.Y), Config.Capture.RescueSpeed * dt);
                c.Position = pos;
                c.Rotation = MathUtil.ApproachAngle(c.Rotation, 0f, 8f * dt);
                if (arrived)
                {
                    Captive = null;
                    Player.RestoreSingle(MathUtil.Clamp(c.Position.X, Config.Player.MinX, Config.Player.MaxX));
                    Emit(GameEventType.ShipRestored, c.Position);
                }
                break;
            }
        }
    }

    /// <summary>
    /// O comandante que segurava a nave foi destruído:
    /// durante a captura → a nave volta ao jogador; em ataque → resgate; parado na formação → nave vira hostil.
    /// </summary>
    private void OnHolderDestroyed(CapturedFighter c, bool holderWasInFormation)
    {
        switch (c.State)
        {
            case CaptiveState.Pulled:
                c.State = CaptiveState.Returning;
                c.Timer = 0f;
                break;

            case CaptiveState.Held when holderWasInFormation:
                TurnCaptiveHostile(c);
                break;

            case CaptiveState.Held:
                c.State = CaptiveState.Freed;
                c.Timer = 0f;
                _director.Hold(3f);
                Emit(GameEventType.RescueStart, c.Position);
                break;
        }
    }

    private void TurnCaptiveHostile(CapturedFighter c)
    {
        Captive = null;
        var holder = c.Holder;
        var hostile = new Enemy(EnemyKind.CapturedFighter, holder.Row, holder.Col)
        {
            State = EnemyState.ToSlot,
            Position = c.Position,
            Rotation = 0f,
        };
        _pendingEnemies.Add(hostile);
        Emit(GameEventType.FighterTurnedHostile, c.Position);
    }

    private void UpdateRescue(CapturedFighter c, float dt)
    {
        // Gira enquanto desce; depois alinha para cima, como a nave do jogador.
        if (c.Timer < 1.0f) c.Rotation = MathUtil.WrapAngle(c.Rotation + 10f * dt);
        else c.Rotation = MathUtil.ApproachAngle(c.Rotation, 0f, 10f * dt);

        float speed = Config.Capture.RescueSpeed * dt;
        var pos = c.Position;

        if (Player.State is PlayerState.Active or PlayerState.Docking)
        {
            if (Player.State == PlayerState.Active) Player.BeginDocking();
            var target = new Vector2(DockLeftX + Config.Player.DualSpacing, Player.Y);
            bool arrived = MathUtil.MoveTowards(ref pos, target, speed);
            c.Position = pos;
            bool playerReady = MathF.Abs(Player.X - DockLeftX) < 0.01f;
            if (arrived && playerReady && c.Timer >= 1.0f)
            {
                Captive = null;
                Player.CompleteDocking(DockLeftX + Config.Player.DualSpacing * 0.5f);
                Stats.Rescues++;
                Emit(GameEventType.RescueComplete, c.Position);
            }
        }
        else
        {
            // Sem nave ativa: a nave resgatada passa a ser a nave em jogo (sem consumir a reserva).
            var target = new Vector2(FieldWidth / 2f, Player.Y);
            bool arrived = MathUtil.MoveTowards(ref pos, target, speed);
            c.Position = pos;
            if (arrived && c.Timer >= 1.0f && Player.State is PlayerState.Waiting or PlayerState.Exploding)
            {
                Captive = null;
                Player.RestoreSingle(target.X);
                Stats.Rescues++;
                Emit(GameEventType.RescueComplete, c.Position);
            }
        }
    }
}
