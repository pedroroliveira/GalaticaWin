using System.Numerics;
using Galatica.Core.Config;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Entities;

public enum BeamPhase { Extending, Holding, Retracting, Finished }

/// <summary>Feixe trator emitido por um comandante parado.</summary>
public sealed class TractorBeam
{
    private readonly CaptureConfig _cfg;

    internal TractorBeam(Enemy owner, CaptureConfig config, float bottomY)
    {
        Owner = owner;
        _cfg = config;
        BottomY = bottomY;
    }

    public Enemy Owner { get; }
    public BeamPhase Phase { get; private set; } = BeamPhase.Extending;
    public float Extent { get; private set; }
    public float Age { get; private set; }
    public float BottomY { get; }
    public float BottomHalfWidth => _cfg.BeamBottomHalfWidth;

    /// <summary>Uma captura está em andamento (a nave está sendo puxada).</summary>
    public bool IsPulling { get; internal set; }

    public Vector2 Origin => Owner.Position + new Vector2(0f, 9f);
    public float CurrentBottom => Origin.Y + (BottomY - Origin.Y) * Extent;
    public bool CanCapture => !IsPulling && Phase is BeamPhase.Extending or BeamPhase.Holding;

    internal void Update(float dt)
    {
        Age += dt;
        switch (Phase)
        {
            case BeamPhase.Extending:
                Extent = MathF.Min(1f, Extent + dt / _cfg.ExtendTime);
                if (Extent >= 1f) { Phase = BeamPhase.Holding; _holdTimer = _cfg.HoldTime; }
                break;
            case BeamPhase.Holding:
                if (!IsPulling)
                {
                    _holdTimer -= dt;
                    if (_holdTimer <= 0f) Phase = BeamPhase.Retracting;
                }
                break;
            case BeamPhase.Retracting:
                Extent = MathF.Max(0f, Extent - dt / _cfg.RetractTime);
                if (Extent <= 0f) Phase = BeamPhase.Finished;
                break;
        }
    }

    internal void BeginRetract()
    {
        if (Phase is BeamPhase.Extending or BeamPhase.Holding) Phase = BeamPhase.Retracting;
        IsPulling = false;
    }

    private float _holdTimer;
}

public enum CaptiveState
{
    /// <summary>Sendo puxada pelo feixe em direção ao comandante.</summary>
    Pulled,
    /// <summary>Presa ao comandante (na formação ou acompanhando seus mergulhos).</summary>
    Held,
    /// <summary>Libertada: desce para se unir à nave ativa (resgate).</summary>
    Freed,
    /// <summary>Captura interrompida: volta para o jogador como nave simples.</summary>
    Returning,
}

/// <summary>A nave do jogador capturada por um comandante. Existe no máximo uma por vez.</summary>
public sealed class CapturedFighter
{
    internal CapturedFighter(Enemy holder, Vector2 position)
    {
        Holder = holder;
        Position = position;
    }

    public Enemy Holder { get; }
    public CaptiveState State { get; internal set; } = CaptiveState.Pulled;
    public Vector2 Position { get; internal set; }
    public float Rotation { get; internal set; }
    public float Timer { get; internal set; }

    internal float Settle;

    public RectF Bounds => RectF.FromCenter(Position, 11f, 12f);

    /// <summary>A nave capturada só pode ser atingida enquanto está presa ao comandante.</summary>
    public bool IsHittable => State == CaptiveState.Held;
}
