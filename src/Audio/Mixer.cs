using NAudio.Wave;
namespace KenziesPasta.Audio;

public enum Bus { Effects, Cues, Voice, Music, Place }

/// <summary>A small stereo mixer. Panning uses level, a tiny time delay and a duller far ear, the three cues
/// ears really use, so it is much clearer on headphones than plain balance.</summary>
public sealed class Mixer : ISampleProvider
{
    private sealed class V { public int Id; public float[] Data = null!; public double Pos, Pitch, WantPitch, Pan, WantPan, Gain, WantGain, LpL, LpR, Fade = 1, FadeStep; public bool Loop; public Bus Bus; }
    private readonly List<V> _v = new(); private readonly object _k = new(); private int _next = 1;
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Synth.Rate, 2);
    public readonly double[] Vol = { .8, .8, .9, .4, .5 }; private double _duck = 1, _wob, _wobble, _t;
    /// <summary>Paused freezes every sound. MenuTalk lets the menu voice and clicks through.</summary>
    public volatile bool Paused, MenuTalk; public double Woozy { set => _wobble = value; }

    public int Play(float[] data, double pan = 0, double gain = 1, double pitch = 1, Bus bus = Bus.Effects, bool loop = false, double fadeIn = 0)
    {
        pan = Math.Clamp(pan, -1, 1); pitch = Math.Clamp(pitch, .3, 4); var v = new V { Data = data, Pitch = pitch, WantPitch = pitch, Pan = pan, WantPan = pan, Gain = loop ? 0 : gain, WantGain = gain, Loop = loop, Bus = bus };
        lock (_k) { v.Id = _next++; if (_v.Count < 80) _v.Add(v); return v.Id; }
    }
    public void Change(int id, double pan, double gain, double pitch) { lock (_k) foreach (var v in _v) if (v.Id == id) { v.WantPan = Math.Clamp(pan, -1, 1); v.WantGain = gain; v.WantPitch = Math.Clamp(pitch, .3, 4); } }
    public void Stop(int id, double secs = .03) { lock (_k) foreach (var v in _v) if (v.Id == id && v.FadeStep == 0) v.FadeStep = 1 / (secs * Synth.Rate); }
    public void StopBus(Bus b, double secs = .03) { lock (_k) foreach (var v in _v) if (v.Bus == b && v.FadeStep == 0) v.FadeStep = 1 / (secs * Synth.Rate); }
    /// <summary>Seconds of speech still to play.</summary>
    public double Remaining(Bus b) { lock (_k) { double m = 0; foreach (var v in _v) if (v.Bus == b && !v.Loop && v.FadeStep == 0) m = Math.Max(m, (v.Data.Length - v.Pos) / v.Pitch / Synth.Rate); return m; } }

    public int Read(float[] buf, int offset, int count)
    {
        // NAudio hands over a byte array dressed up as floats, so Array.Clear would wipe only a quarter of it and the rest would repeat as a frozen, loud sound
        for (int i = 0; i < count; i++) buf[offset + i] = 0; bool frozen = Paused; if (frozen && !MenuTalk) return count;
        lock (_k)
        {
            bool talk = false; foreach (var v in _v) if (v.Bus == Bus.Voice && v.FadeStep == 0) talk = true;
            foreach (var v in _v)
            {
                if (frozen && v.Bus is not Bus.Voice) continue; double vol = Vol[(int)v.Bus]; bool soft = v.Bus is Bus.Music or Bus.Place, effect = v.Bus == Bus.Effects; double duck = _duck, wob = _wob, t = _t;
                for (int n = 0; n < count && v.Fade > 0; n += 2)
                {
                    duck += ((talk ? .5 : 1) - duck) * .0003; wob += (_wobble - wob) * .00005; t += 1.0 / Synth.Rate;
                    v.Pan += (v.WantPan - v.Pan) * .002; v.Gain += (v.WantGain - v.Gain) * .002; v.Pitch += (v.WantPitch - v.Pitch) * .003;
                    double g = v.Gain * vol * v.Fade * (soft ? duck : effect ? .5 + .5 * duck : 1); if (v.FadeStep > 0) v.Fade -= v.FadeStep; double p = v.Pan, r = Math.Max(0, p), l = Math.Max(0, -p);
                    double sl = At(v, v.Pos - r * 28), sr = At(v, v.Pos - l * 28); v.LpL += (sl - v.LpL) * (1 - r * .7); v.LpR += (sr - v.LpR) * (1 - l * .7);
                    buf[offset + n] += (float)(v.LpL * Math.Sqrt((1 - p) / 2) * 1.25 * g); buf[offset + n + 1] += (float)(v.LpR * Math.Sqrt((1 + p) / 2) * 1.25 * g);
                    v.Pos += v.Pitch * (wob > .01 && v.Bus is not (Bus.Voice or Bus.Cues) ? 1 + wob * .13 * Math.Sin(t * 9) : 1); if (v.Pos >= v.Data.Length + (v.Loop ? 0 : 30)) { if (v.Loop) v.Pos -= v.Data.Length; else v.Fade = 0; }
                }
            }
            for (int n = 0; n < count; n += 2) { _duck += ((talk ? .5 : 1) - _duck) * .0003; _wob += (_wobble - _wob) * .00005; _t += 1.0 / Synth.Rate; }
            _v.RemoveAll(v => v.Fade <= 0);
        }
        for (int i = 0; i < count; i++) buf[offset + i] = Soft(buf[offset + i]); return count;
    }
    private static float Soft(double x) { x *= .62; return (float)(Math.Abs(x) < .6 ? x : Math.Sign(x) * (.6 + .39 * Math.Tanh((Math.Abs(x) - .6) / .39))); }
    private static double At(V v, double p)
    {
        int n = v.Data.Length; if (v.Loop) { if (p < 0) p += n; if (p >= n) p -= n; } if (p < 0 || p >= n) return 0; int k = (int)p; double f = p - k, a = v.Data[k], b = k + 1 < n ? v.Data[k + 1] : v.Loop ? v.Data[0] : 0; return a + (b - a) * f;
    }
}
