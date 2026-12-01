using System.Numerics;
using Galatica.Core.Config;
using Galatica.Core.Mathematics;

namespace Galatica.Core.Entities;

public enum PlayerState
{
    /// <summary>Controlável e vulnerável (exceto durante invulnerabilidade pós-renascimento).</summary>
    Active,
    /// <summary>A última nave explodiu; animação em curso.</summary>
    Exploding,
    /// <summary>Sem nave em jogo, aguardando renascer (ou fim de jogo).</summary>
    Waiting,
    /// <summary>A nave está sendo puxada pelo feixe trator.</summary>
    BeingCaptured,
    /// <summary>A nave resgatada está acoplando; controle desativado e invulnerável.</summary>
    Docking,
    /// <summary>Partida encerrada.</summary>
    Inactive,
}

/// <summary>Uma das naves da frota (1 na configuração simples, 2 na dupla).</summary>
public sealed class PlayerShip
{
    internal PlayerShip(float offsetX) => OffsetX = offsetX;

    public float OffsetX { get; internal set; }
}

/// <summary>
/// Nave do jogador: posição, configuração simples/dupla, reserva de vidas e estado.
/// Total de naves = naves em jogo + reserva.
/// </summary>
public sealed class PlayerFleet
{
    private readonly PlayerConfig _cfg;
    private readonly List<PlayerShip> _ships = new();
    private float _fireCooldown;

    public PlayerFleet(PlayerConfig config) => _cfg = config;

    public float X { get; internal set; }
    public float Y => _cfg.Y;
    public PlayerState State { get; internal set; }
    public float StateTimer { get; internal set; }
    public int Reserve { get; internal set; }
    public float Invulnerable { get; internal set; }

    /// <summary>Verdadeiro quando a espera atual foi causada por uma captura.</summary>
    public bool WaitingAfterCapture { get; internal set; }

    public IReadOnlyList<PlayerShip> Ships => _ships;
    public bool IsDual => _ships.Count == 2;
    public int ShipsInPlay => _ships.Count;
    public int TotalShips => _ships.Count + Reserve;

    public bool IsControllable => State == PlayerState.Active;
    public bool IsVulnerable => State == PlayerState.Active && Invulnerable <= 0f;
    public bool IsTargetable => State == PlayerState.Active;

    public Vector2 ShipPosition(PlayerShip ship) => new(X + ship.OffsetX, Y);

    public RectF ShipBounds(PlayerShip ship) => RectF.FromCenter(ShipPosition(ship), 10f, 11f);

    public float HalfWidth => IsDual ? _cfg.DualSpacing * 0.5f : 0f;

    internal void Reset(float x, int reserve)
    {
        Reserve = reserve;
        Spawn(x);
        Invulnerable = 0f;
    }

    internal void Spawn(float x)
    {
        _ships.Clear();
        _ships.Add(new PlayerShip(0f));
        X = x;
        State = PlayerState.Active;
        StateTimer = 0f;
        WaitingAfterCapture = false;
        _fireCooldown = 0f;
    }

    /// <summary>Atualiza movimento e retorna o número de projéteis a disparar neste quadro (0, 1 ou 2).</summary>
    internal int Update(float dt, in Session.PlayerInput input, int bulletsInFlight, float dockTargetX)
    {
        StateTimer += dt;
        if (Invulnerable > 0f) Invulnerable = MathF.Max(0f, Invulnerable - dt);
        _fireCooldown = MathF.Max(0f, _fireCooldown - dt);

        switch (State)
        {
            case PlayerState.Active:
            {
                float dir = (input.Right ? 1f : 0f) - (input.Left ? 1f : 0f);
                X += dir * _cfg.Speed * dt;
                ClampX();
                return TryFire(input, bulletsInFlight);
            }
            case PlayerState.Docking:
                X = MathUtil.Approach(X, dockTargetX, 60f * dt);
                return 0;
            case PlayerState.Exploding:
                if (StateTimer >= _cfg.ExplosionTime) SetState(PlayerState.Waiting);
                return 0;
            default:
                return 0;
        }
    }

    private int TryFire(in Session.PlayerInput input, int bulletsInFlight)
    {
        int ships = _ships.Count;
        if (ships == 0) return 0;
        bool wantsFire = input.FirePressed
            ? _fireCooldown <= _cfg.FireRepeatInterval - _cfg.MinTapInterval
            : input.FireHeld && _fireCooldown <= 0f;
        if (!wantsFire) return 0;
        if (bulletsInFlight + ships > _cfg.MaxBulletsPerShip * ships) return 0;
        _fireCooldown = _cfg.FireRepeatInterval;
        return ships;
    }

    internal void ClampX()
    {
        float half = HalfWidth;
        X = MathUtil.Clamp(X, _cfg.MinX + half, _cfg.MaxX - half);
    }

    internal void SetState(PlayerState state)
    {
        State = state;
        StateTimer = 0f;
    }

    /// <summary>
    /// Remove a nave atingida. Retorna true se a última nave foi perdida (consome a vida em jogo).
    /// Na configuração dupla, perde apenas uma nave e volta à simples.
    /// </summary>
    internal bool LoseShip(PlayerShip ship)
    {
        if (!_ships.Remove(ship)) return false;
        if (_ships.Count == 1)
        {
            var remaining = _ships[0];
            X += remaining.OffsetX;
            remaining.OffsetX = 0f;
            ClampX();
            return false;
        }
        SetState(PlayerState.Exploding);
        WaitingAfterCapture = false;
        return true;
    }

    internal void BeginCapture()
    {
        _ships.Clear();
        SetState(PlayerState.BeingCaptured);
    }

    internal void CompleteCapture()
    {
        _ships.Clear();
        SetState(PlayerState.Waiting);
        WaitingAfterCapture = true;
    }

    /// <summary>A nave volta ao jogador sem consumir vida (captura interrompida ou resgate sem nave ativa).</summary>
    internal void RestoreSingle(float x)
    {
        Spawn(x);
        Invulnerable = 1.0f;
    }

    internal void BeginDocking() => SetState(PlayerState.Docking);

    internal void CompleteDocking(float centerX)
    {
        _ships.Clear();
        float half = _cfg.DualSpacing * 0.5f;
        _ships.Add(new PlayerShip(-half));
        _ships.Add(new PlayerShip(half));
        X = centerX;
        SetState(PlayerState.Active);
        ClampX();
    }

    internal void Deactivate()
    {
        _ships.Clear();
        SetState(PlayerState.Inactive);
    }
}
