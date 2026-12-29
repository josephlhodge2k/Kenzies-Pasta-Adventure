using System.Collections.Concurrent; using System.Speech.AudioFormat; using System.Speech.Synthesis;
using KenziesPasta.Data; using KenziesPasta.Game; using NAudio.CoreAudioApi; using NAudio.Wave;
namespace KenziesPasta.Audio;

/// <summary>Sounds, music and voices. Speech is rendered to memory with the Windows voices and played through the same mixer,
/// so music can drop under it, a stale line is never spoken, and Kenzie and the Snatcher can have voices of their own.</summary>
public sealed class Sound : IGameAudio, IDisposable
{
    private sealed record Line(string Text, Say Kind, long Born, int Gen);
    private readonly Mixer _mix = new(); private readonly ConcurrentDictionary<string, float[]> _s = new(); private readonly Settings _set; private IWavePlayer? _out;
    private readonly LinkedList<Line> _q = new(); private readonly object _k = new(); private readonly AutoResetEvent _wake = new(false); private readonly Thread _talker; private volatile bool _quit, _busy; private int _gen; private SpeechSynthesizer? _voice; private readonly Dictionary<string, float[]> _cache = new();
    private sealed class Held { public int Id; public string Sound = ""; public bool Fresh; } private readonly Dictionary<string, Held> _loops = new();
    public string? Problem { get; private set; } public string? Trouble { get; private set; } public string Last { get; private set; } = ""; public readonly ManualResetEventSlim Ready = new(false); public List<string> Voices { get; } = new();

    public Sound(Settings set, bool device = true)
    {
        _set = set; ApplyVolumes(); _talker = new Thread(Talker) { IsBackground = true, Name = "Voices" }; _talker.SetApartmentState(ApartmentState.MTA);
        try { _voice = new SpeechSynthesizer(); foreach (var v in _voice.GetInstalledVoices()) if (v.Enabled) Voices.Add(v.VoiceInfo.Name); } catch { _voice = null; }
        if (Voices.Count == 0) { _voice = null; Problem = "No Windows text to speech voice was found, so nobody in the game will talk. Captions still work."; } if (device) OpenDevice(); _talker.Start();
        Task.Run(() => { try { foreach (var (n, d) in Synth.BuildAll()) _s[n] = d; LoadOwn(); } catch (Exception e) { Problem = "Some sounds could not be created. " + e.Message; } finally { Ready.Set(); } });
    }
    private void OpenDevice()
    {
        try { var w = new WasapiOut(AudioClientShareMode.Shared, true, 30); w.Init(_mix); _out = w; } catch { try { var w = new WaveOutEvent { DesiredLatency = 90 }; w.Init(_mix); _out = w; } catch { Problem = "No sound device could be opened."; return; } }
        // carry on if headphones are unplugged or the default device changes
        _out.PlaybackStopped += (_, _) => { if (_quit) return; Task.Delay(600).ContinueWith(_ => { if (_quit) return; try { _out?.Dispose(); } catch { } OpenDevice(); }); }; _out.Play();
    }
    public void ApplyVolumes() { _mix.Vol[0] = _set.EffectsVolume / 10.0; _mix.Vol[1] = _set.CueVolume / 10.0 * 1.1; _mix.Vol[2] = _set.VoiceVolume / 10.0 * 1.25; _mix.Vol[3] = _set.MusicVolume / 10.0 * .6; _mix.Vol[4] = _set.PlaceVolume / 10.0 * .8; }
    public void ClearVoiceCache() { lock (_cache) _cache.Clear(); }
    private void LoadOwn()
    {
        string dir = Path.Combine(Store.Folder, "sounds"); if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.wav")) try { using var rd = new AudioFileReader(f); var mono = rd.WaveFormat.Channels == 1 ? rd : rd.ToMono(); var rs = new NAudio.Wave.SampleProviders.WdlResamplingSampleProvider(mono, Synth.Rate); var l = new List<float>(); var b = new float[8192]; int n; while ((n = rs.Read(b, 0, b.Length)) > 0) l.AddRange(b.Take(n)); if (l.Count > 0) _s[Path.GetFileNameWithoutExtension(f).ToLowerInvariant()] = l.ToArray(); } catch { }
    }
    public IEnumerable<string> Names => _s.Keys; public float[]? Data(string n) => _s.TryGetValue(n, out var d) ? d : null;

    // ------------------------------------------------------------------ effects, places and music
    private static Bus BusOf(string n) => n.StartsWith("warn_") || n.StartsWith("aim_") || n is "ting" or "tick" or "now_jump" or "now_slide" or "mushroom" or "onion" or "clatter" or "rumble" or "whirl" or "whistle" or "dizzy" or "charge" || n.StartsWith("mob_") ? Bus.Cues : Bus.Effects;
    public void Play(string name, double pan = 0, double gain = 1, double pitch = 1) { if (_s.TryGetValue(name, out var d)) _mix.Play(d, pan, gain, pitch, BusOf(name)); }
    public void Loop(string id, string sound, double pan, double gain, double pitch = 1)
    {
        if (_loops.TryGetValue(id, out var h) && h.Sound != sound) { _mix.Stop(h.Id, .05); _loops.Remove(id); h = null; } if (h == null) { if (!_s.TryGetValue(sound, out var d)) return; _loops[id] = h = new Held { Id = _mix.Play(d, pan, gain, pitch, BusOf(sound), true), Sound = sound }; } h.Fresh = true; _mix.Change(h.Id, pan, gain, pitch);
    }
    /// <summary>Called after each step of the game: anything that was not mentioned goes quiet.</summary>
    public void EndStep() { foreach (var (id, h) in _loops.ToArray()) { if (!h.Fresh) { _mix.Stop(h.Id, .08); _loops.Remove(id); } h.Fresh = false; } }
    private string _music = "", _place = "";
    public void Scene(string music, string place)
    {
        if (music != _music) { _music = music; _mix.StopBus(Bus.Music, .5); if (music != "" && Data($"mu_{music}_l") is { } l && Data($"mu_{music}_r") is { } r) { _mix.Play(l, -.9, 1, 1, Bus.Music, true); _mix.Play(r, .9, 1, 1, Bus.Music, true); } }
        if (place != _place) { _place = place; _mix.StopBus(Bus.Place, .5); if (place != "" && Data("amb_" + place) is { } a) _mix.Play(a, 0, 1, 1, Bus.Place, true); }
    }
    public double Woozy { set => _mix.Woozy = value; }
    public bool Paused { set { _mix.MenuTalk = false; _mix.Paused = value; } } public bool MenuTalk { set => _mix.MenuTalk = value; }
    public void StopSounds() { foreach (var h in _loops.Values) _mix.Stop(h.Id); _loops.Clear(); _mix.StopBus(Bus.Effects); _mix.StopBus(Bus.Cues); _mix.Woozy = 0; }

    // ------------------------------------------------------------------ voices
    public bool Talking { get { lock (_k) return _q.Count > 0 || _busy || _mix.Remaining(Bus.Voice) > .02; } }
    public void Speak(string text, Say kind)
    {
        if (string.IsNullOrWhiteSpace(text)) return; bool urgent = kind is Say.Info or Say.Call;
        lock (_k)
        {   // a warning cuts in at once; an old line is worse than silence
            if (urgent) { for (var n = _q.First; n != null;) { var x = n.Next; if (n.Value.Kind is Say.Info or Say.Call || kind == Say.Info && n.Value.Kind == Say.Coach) _q.Remove(n); n = x; } _mix.StopBus(Bus.Voice); _q.AddFirst(new Line(text, kind, Environment.TickCount64, _gen)); } else { while (_q.Count > 4) _q.RemoveFirst(); _q.AddLast(new Line(text, kind, Environment.TickCount64, _gen)); }
        }
        if (kind != Say.Call) Last = text; _wake.Set();
    }
    public void Hush() { lock (_k) { _q.Clear(); _gen++; } _mix.StopBus(Bus.Voice); }
    public void Rehearse(Level l) => Task.Run(() => { foreach (var t in new[] { "Gap.", "Wide gap, glide.", "Slide.", "Mushroom.", "Onion.", "Edge.", "Now! Pounce!", "Pot, jump.", "Pan, slide.", "Look out above, move.", "He's charging, jump.", char.ToUpper(l.CrateName[0]) + l.CrateName[1..] + ".", char.ToUpper(l.MobName[0]) + l.MobName[1..] + "." }) { if (_quit) return; try { Get(new Line(t, Say.Call, 0, 0)); } catch { return; } } });
    private void Talker()
    {
        while (!_quit)
        {
            Line? l = null; lock (_k) { if (_q.Count > 0 && _mix.Remaining(Bus.Voice) < .03) { l = _q.First!.Value; _q.RemoveFirst(); _busy = true; } } if (l == null) { _wake.WaitOne(_q.Count > 0 ? 10 : 200); continue; }
            try { long age = Environment.TickCount64 - l.Born; if (l.Kind == Say.Call && age > 900 || l.Kind == Say.Coach && age > 7000 || l.Kind == Say.Kenzie && age > 6000) continue; var d = Get(l); if (l.Gen == _gen && d.Length > 0) _mix.Play(d, 0, 1, 1, Bus.Voice); }
            catch (Exception e) { Problem = "The voices could not speak. " + e.Message; Trouble = e.ToString(); } finally { _busy = false; }
        }
    }
    private string Has(string want, string other) => want != "" && Voices.Contains(want) ? want : other;
    private string Main => Has(_set.MainVoice, Voices.FirstOrDefault() ?? "");
    private float[] Get(Line l)
    {
        string who = l.Kind switch { Say.Kenzie => "k", Say.Snatcher => "s", Say.Call => "c", _ => "m" }, key = who + l.Text; lock (_cache) if (_cache.TryGetValue(key, out var c)) return c; if (_voice == null) return Array.Empty<float>();
        // Kenzie is a voice played a little fast, so it comes out small and bright; the Snatcher is played slow, so he is big and gruff
        string Named(string n, string other) => Voices.FirstOrDefault(v => v.Contains(n)) ?? other; var (voice, pitch, rate) = l.Kind switch { Say.Kenzie => (Has(_set.KenzieVoice, Named("Zira", Voices.LastOrDefault() ?? Main)), 1.32, _set.VoiceRate - 3), Say.Snatcher => (Has(_set.SnatcherVoice, Named("David", Main)), .8, _set.VoiceRate + 1), Say.Call => (Main, 1.0, _set.VoiceRate + 2), _ => (Main, 1.0, _set.VoiceRate) };
        var d = Synth.Norm(Trim(Stretch(Render(l.Text, voice, Math.Clamp(rate, -8, 10)), pitch)), .85); lock (_cache) { if (_cache.Count > 500) _cache.Clear(); _cache[key] = d; } return d;
    }
    private float[] Render(string text, string voice, int rate)
    {
        lock (_voice!) { using var ms = new MemoryStream(); if (voice != "" && _voice.Voice.Name != voice) _voice.SelectVoice(voice); _voice.Rate = rate; _voice.SetOutputToAudioStream(ms, new SpeechAudioFormatInfo(22050, AudioBitsPerSample.Sixteen, AudioChannel.Mono)); _voice.Speak(text); _voice.SetOutputToNull(); var b = ms.ToArray(); var f = new float[b.Length / 2]; for (int i = 0; i < f.Length; i++) f[i] = BitConverter.ToInt16(b, i * 2) / 32768f; return f; }
    }
    /// <summary>From the voices' 22 kHz to the mixer's 44, higher or lower on the way.</summary>
    private static float[] Stretch(float[] d, double pitch) { double step = pitch / 2; var o = new float[(int)(d.Length / step)]; for (int i = 0; i < o.Length; i++) { double p = i * step; int k = (int)p; if (k + 1 >= d.Length) break; o[i] = (float)(d[k] + (d[k + 1] - d[k]) * (p - k)); } return o; }
    private static float[] Trim(float[] d) { int a = 0, b = d.Length - 1; while (a < b && Math.Abs(d[a]) < .006) a++; while (b > a && Math.Abs(d[b]) < .006) b--; return d.Length == 0 ? d : d[Math.Max(0, a - 150)..Math.Min(d.Length, b + 700)]; }
    /// <summary>For the trailer: waits until the next line of speech is ready.</summary>
    public void Settle() { for (int i = 0; i < 400; i++) { bool due; lock (_k) due = _busy || _q.Count > 0 && _mix.Remaining(Bus.Voice) < .03; if (!due) return; _wake.Set(); Thread.Sleep(2); } }
    /// <summary>For tests: mixes without a sound card.</summary>
    public float[] Pull(double sec) { var b = new float[(int)(sec * Synth.Rate) * 2]; _mix.Read(b, 0, b.Length); return b; }
    public void Dispose() { _quit = true; _wake.Set(); try { _out?.Stop(); _out?.Dispose(); } catch { } }
}
