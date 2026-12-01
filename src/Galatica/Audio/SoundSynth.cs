namespace Galatica.Audio;

public enum Sfx
{
    PlayerShot,
    EnemyHit,
    CommanderDamaged,
    CommanderDestroyed,
    PlayerExplode,
    Dive,
    BeamLoop,
    CaptureStart,
    CaptureComplete,
    RescueStart,
    RescueComplete,
    ExtraLife,
    StageStart,
    ChallengeStart,
    ChallengeResult,
    Perfect,
    GroupBonus,
    Respawn,
    GameOver,
    Hostile,
    MenuSelect,
    Pause,
}

/// <summary>
/// Sintetizador simples (ondas quadrada, triangular, dente-de-serra e ruído) que gera PCM 16 bits mono.
/// Todos os sons e jingles são gerados por código: nenhum arquivo externo é necessário.
/// </summary>
internal static class SoundSynth
{
    public const int SampleRate = 22050;

    private enum Wave { Square, Pulse25, Triangle, Saw, Sine, Noise }

    public static byte[] Generate(Sfx sfx) => ToPcm16(sfx switch
    {
        Sfx.PlayerShot => Mix(Sweep(1500, 420, 0.09f, Wave.Pulse25, 0.22f), Noise(0.04f, 0.06f)),
        Sfx.EnemyHit => Mix(Noise(0.2f, 0.32f, decayPower: 2f), Sweep(700, 110, 0.16f, Wave.Square, 0.16f)),
        Sfx.CommanderDamaged => Concat(Sweep(1180, 1180, 0.05f, Wave.Square, 0.18f), Sweep(1580, 1500, 0.09f, Wave.Square, 0.16f)),
        Sfx.CommanderDestroyed => Mix(Noise(0.42f, 0.38f, decayPower: 1.6f), Sweep(420, 55, 0.4f, Wave.Saw, 0.2f)),
        Sfx.PlayerExplode => Mix(Noise(1.1f, 0.45f, decayPower: 1.3f), Sweep(160, 38, 0.9f, Wave.Square, 0.22f)),
        Sfx.Dive => Sweep(1250, 260, 0.55f, Wave.Triangle, 0.11f, decayPower: 0.6f),
        Sfx.BeamLoop => BeamLoop(),
        Sfx.CaptureStart => Notes(Wave.Triangle, 0.24f, 0.11f, 72, 69, 65, 62, 60, 57),
        Sfx.CaptureComplete => Notes(Wave.Square, 0.16f, 0.2f, 64, 63, 62, 61, 55),
        Sfx.RescueStart => Notes(Wave.Triangle, 0.24f, 0.07f, 60, 64, 67, 72, 76, 79, 84),
        Sfx.RescueComplete => Mix(Notes(Wave.Pulse25, 0.16f, 0.1f, 72, 76, 79, 84, 84), Notes(Wave.Triangle, 0.18f, 0.25f, 48, 55)),
        Sfx.ExtraLife => Notes(Wave.Square, 0.15f, 0.06f, 84, 88, 91, 96, 91, 96, 100),
        Sfx.StageStart => Mix(
            Notes(Wave.Pulse25, 0.15f, 0.13f, 67, 72, 76, 74, 72, 79, 0, 76, 79, 84),
            Notes(Wave.Triangle, 0.2f, 0.26f, 48, 55, 53, 52, 55)),
        Sfx.ChallengeStart => Mix(
            Notes(Wave.Pulse25, 0.15f, 0.1f, 72, 74, 76, 79, 76, 79, 81, 84, 0, 88),
            Notes(Wave.Triangle, 0.2f, 0.2f, 48, 52, 55, 57, 60)),
        Sfx.ChallengeResult => Notes(Wave.Square, 0.15f, 0.12f, 72, 69, 72, 76, 74),
        Sfx.Perfect => Mix(
            Notes(Wave.Pulse25, 0.15f, 0.09f, 72, 76, 79, 84, 79, 84, 88, 91, 96, 96),
            Notes(Wave.Triangle, 0.2f, 0.3f, 48, 52, 55)),
        Sfx.GroupBonus => Notes(Wave.Square, 0.13f, 0.05f, 88, 91, 96),
        Sfx.Respawn => Notes(Wave.Triangle, 0.2f, 0.07f, 67, 72, 79),
        Sfx.GameOver => Mix(
            Notes(Wave.Pulse25, 0.15f, 0.22f, 72, 71, 67, 64, 62, 60),
            Notes(Wave.Triangle, 0.2f, 0.44f, 48, 43, 41)),
        Sfx.Hostile => Sweep(220, 90, 0.5f, Wave.Saw, 0.16f),
        Sfx.MenuSelect => Notes(Wave.Square, 0.14f, 0.05f, 79, 84),
        Sfx.Pause => Notes(Wave.Square, 0.12f, 0.06f, 76, 72),
        _ => Silence(0.05f),
    });

    private static float Midi(int note) => 440f * MathF.Pow(2f, (note - 69) / 12f);

    private static float Osc(Wave wave, float phase, Random rnd) => wave switch
    {
        Wave.Square => phase < 0.5f ? 1f : -1f,
        Wave.Pulse25 => phase < 0.25f ? 1f : -1f,
        Wave.Triangle => phase < 0.5f ? phase * 4f - 1f : 3f - phase * 4f,
        Wave.Saw => phase * 2f - 1f,
        Wave.Sine => MathF.Sin(phase * MathF.Tau),
        _ => (float)(rnd.NextDouble() * 2.0 - 1.0),
    };

    private static float[] Silence(float duration) => new float[Math.Max(1, (int)(duration * SampleRate))];

    /// <summary>Tom com glissando exponencial de f0 a f1 e envelope de ataque curto e decaimento.</summary>
    private static float[] Sweep(float f0, float f1, float duration, Wave wave, float volume, float decayPower = 1f)
    {
        int n = Math.Max(1, (int)(duration * SampleRate));
        var data = new float[n];
        var rnd = new Random(7);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f0 * MathF.Pow(f1 / f0, t);
            phase += f / SampleRate;
            phase -= MathF.Floor(phase);
            float env = MathF.Min(1f, i / (0.004f * SampleRate)) * MathF.Pow(1f - t, decayPower);
            data[i] = Osc(wave, phase, rnd) * volume * env;
        }
        return data;
    }

    /// <summary>Ruído com filtro passa-baixa simples e decaimento.</summary>
    private static float[] Noise(float duration, float volume, float decayPower = 1.5f)
    {
        int n = Math.Max(1, (int)(duration * SampleRate));
        var data = new float[n];
        var rnd = new Random(99);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float cutoff = 0.9f - 0.75f * t;
            lp += (Osc(Wave.Noise, 0f, rnd) - lp) * cutoff;
            data[i] = lp * volume * MathF.Pow(1f - t, decayPower);
        }
        return data;
    }

    /// <summary>Sequência de notas MIDI (0 = pausa) com duração fixa por nota.</summary>
    private static float[] Notes(Wave wave, float volume, float noteDuration, params int[] notes)
    {
        int per = Math.Max(1, (int)(noteDuration * SampleRate));
        var data = new float[per * notes.Length + SampleRate / 20];
        var rnd = new Random(3);
        for (int k = 0; k < notes.Length; k++)
        {
            if (notes[k] <= 0) continue;
            float f = Midi(notes[k]);
            float phase = 0f;
            bool last = k == notes.Length - 1;
            int len = last ? per + SampleRate / 20 : per;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                phase += f / SampleRate;
                phase -= MathF.Floor(phase);
                float env = MathF.Min(1f, i / (0.005f * SampleRate)) * (last ? 1f - t : MathF.Min(1f, (1f - t) * 4f));
                data[k * per + i] += Osc(wave, phase, rnd) * volume * env;
            }
        }
        return data;
    }

    /// <summary>Zumbido modulado do feixe trator; o ciclo de 1 s fecha a fase para repetir sem estalos.</summary>
    private static float[] BeamLoop()
    {
        int n = SampleRate;
        var data = new float[n];
        var rnd = new Random(5);
        float p1 = 0f, p2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float f = 300f + 150f * MathF.Sin(MathF.Tau * 6f * t);
            p1 += f / SampleRate; p1 -= MathF.Floor(p1);
            p2 += f * 2f / SampleRate; p2 -= MathF.Floor(p2);
            data[i] = (Osc(Wave.Triangle, p1, rnd) * 0.14f + Osc(Wave.Pulse25, p2, rnd) * 0.05f);
        }
        return data;
    }

    private static float[] Mix(params float[][] layers)
    {
        int n = layers.Max(l => l.Length);
        var data = new float[n];
        foreach (var layer in layers)
            for (int i = 0; i < layer.Length; i++) data[i] += layer[i];
        return data;
    }

    private static float[] Concat(params float[][] parts)
    {
        var data = new float[parts.Sum(p => p.Length)];
        int offset = 0;
        foreach (var p in parts)
        {
            Array.Copy(p, 0, data, offset, p.Length);
            offset += p.Length;
        }
        return data;
    }

    private static byte[] ToPcm16(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float s = MathF.Tanh(samples[i] * 1.2f); // saturação suave em vez de corte
            short v = (short)Math.Clamp((int)(s * 32000f), short.MinValue, short.MaxValue);
            bytes[i * 2] = (byte)(v & 0xFF);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return bytes;
    }
}
