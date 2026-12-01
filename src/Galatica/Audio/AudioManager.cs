using System.Diagnostics;
using Galatica.Core.Session;
using Microsoft.Xna.Framework.Audio;

namespace Galatica.Audio;

/// <summary>
/// Reprodução dos efeitos sintetizados. Se não houver dispositivo de áudio (ou o OpenAL falhar),
/// o jogo continua normalmente em silêncio.
/// </summary>
internal sealed class AudioManager : IDisposable
{
    private readonly Dictionary<Sfx, SoundEffect> _effects = new();
    private SoundEffectInstance? _beamLoop;
    private bool _muted;
    private float _volume = 0.8f;
    private double _lastDive;
    private double _clock;

    public bool Available { get; private set; }
    public string? FailureReason { get; private set; }

    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            ApplyVolume();
            if (_muted) StopLoops();
        }
    }

    public void Initialize(bool muted, float volume)
    {
        _muted = muted;
        _volume = Math.Clamp(volume, 0f, 1f);
        if (Environment.GetEnvironmentVariable("GALATICA_DISABLE_AUDIO") == "1")
        {
            // Simula a ausência de dispositivo de áudio (útil para testes).
            FailureReason = "disabled by GALATICA_DISABLE_AUDIO";
            Available = false;
            return;
        }
        try
        {
            foreach (var id in Enum.GetValues<Sfx>())
                _effects[id] = new SoundEffect(SoundSynth.Generate(id), SoundSynth.SampleRate, AudioChannels.Mono);
            Available = true;
            ApplyVolume();
        }
        catch (Exception ex)
        {
            // NoAudioHardwareException, DllNotFoundException (OpenAL), TypeInitializationException...
            FailureReason = ex.GetType().Name + ": " + ex.Message;
            Debug.WriteLine("Audio disabled: " + FailureReason);
            Available = false;
            DisposeEffects();
        }
    }

    private void ApplyVolume()
    {
        if (!Available) return;
        try { SoundEffect.MasterVolume = _muted ? 0f : _volume; }
        catch (Exception) { /* sem áudio: ignora */ }
    }

    public void Update(float dt) => _clock += dt;

    public void Play(Sfx id, float volume = 1f, float pitch = 0f)
    {
        if (!Available || _muted) return;
        if (!_effects.TryGetValue(id, out var fx)) return;
        try { fx.Play(Math.Clamp(volume, 0f, 1f), pitch, 0f); }
        catch (Exception) { /* limite de instâncias ou falha do dispositivo */ }
    }

    public void SetBeamLoop(bool on)
    {
        if (!Available) return;
        try
        {
            if (on && !_muted)
            {
                _beamLoop ??= CreateLoop(Sfx.BeamLoop);
                if (_beamLoop is { State: not SoundState.Playing }) _beamLoop.Play();
            }
            else
            {
                _beamLoop?.Stop();
            }
        }
        catch (Exception) { }
    }

    private SoundEffectInstance? CreateLoop(Sfx id)
    {
        if (!_effects.TryGetValue(id, out var fx)) return null;
        var instance = fx.CreateInstance();
        instance.IsLooped = true;
        instance.Volume = 0.8f;
        return instance;
    }

    public void StopLoops()
    {
        try { _beamLoop?.Stop(); } catch (Exception) { }
    }

    /// <summary>Traduz os eventos da sessão em sons.</summary>
    public void HandleEvents(IReadOnlyList<GameEvent> events)
    {
        foreach (var ev in events)
        {
            switch (ev.Type)
            {
                case GameEventType.PlayerShot: Play(Sfx.PlayerShot, 0.7f); break;
                case GameEventType.EnemyHit: Play(Sfx.EnemyHit, 0.8f); break;
                case GameEventType.CommanderDamaged: Play(Sfx.CommanderDamaged); break;
                case GameEventType.CommanderDestroyed: Play(Sfx.CommanderDestroyed); break;
                case GameEventType.CaptiveDestroyed: Play(Sfx.PlayerExplode, 0.7f, 0.3f); break;
                case GameEventType.PlayerExploded: Play(Sfx.PlayerExplode); break;
                case GameEventType.EnemyDive:
                    if (_clock - _lastDive > 0.35) { _lastDive = _clock; Play(Sfx.Dive, 0.6f); }
                    break;
                case GameEventType.BeamStart: SetBeamLoop(true); break;
                case GameEventType.BeamStop: SetBeamLoop(false); break;
                case GameEventType.CaptureStart: Play(Sfx.CaptureStart); break;
                case GameEventType.CaptureComplete: Play(Sfx.CaptureComplete); break;
                case GameEventType.RescueStart: Play(Sfx.RescueStart); break;
                case GameEventType.RescueComplete: Play(Sfx.RescueComplete); break;
                case GameEventType.ShipRestored: Play(Sfx.Respawn); break;
                case GameEventType.FighterTurnedHostile: Play(Sfx.Hostile); break;
                case GameEventType.ExtraLife: Play(Sfx.ExtraLife); break;
                case GameEventType.StageStart: Play(Sfx.StageStart); break;
                case GameEventType.ChallengeStart: Play(Sfx.ChallengeStart); break;
                case GameEventType.ChallengeGroupBonus: Play(Sfx.GroupBonus); break;
                case GameEventType.ChallengeResult: Play(Sfx.ChallengeResult); break;
                case GameEventType.ChallengePerfect: Play(Sfx.Perfect); break;
                case GameEventType.Respawn: Play(Sfx.Respawn); break;
                case GameEventType.GameOver: StopLoops(); Play(Sfx.GameOver); break;
            }
        }
    }

    private void DisposeEffects()
    {
        try { _beamLoop?.Dispose(); } catch (Exception) { }
        _beamLoop = null;
        foreach (var fx in _effects.Values)
        {
            try { fx.Dispose(); } catch (Exception) { }
        }
        _effects.Clear();
    }

    public void Dispose() => DisposeEffects();
}
