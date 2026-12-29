using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game; using KenziesPasta.UI;
static class P
{
    static int bad; public static void Check(bool ok, string what) { if (!ok) bad++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); }
    [STAThread] static int Main(string[] a)
    {
        Store.Folder = Path.Combine(Path.GetTempPath(), "kenzie-tests", Environment.ProcessId.ToString()); if (Directory.Exists(Store.Folder)) Directory.Delete(Store.Folder, true); string w = a.FirstOrDefault() ?? "all";
        if (w is "ear" or "all") Ear(); if (w is "noodles" or "all") Noodles(); if (w is "audio" or "all") AudioTest.Run(Check); if (w == "one") { var b = new EarBot(int.Parse(a[1]), Enum.Parse<Skill>(a[2]), int.Parse(a[3])) { Log = true }; b.Play(); } if (w is "keys" or "all") KeyRules(); if (w == "meows") Meows.Make(a[1]); if (w == "prints") foreach (var (n, d) in Synth.BuildAll().OrderBy(x => x.Item1)) Console.WriteLine($"{n} {Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(d.AsSpan())))}"); if (w == "scout") Trailer.Scout(int.Parse(a[1])); if (w == "trailer") return Trailer.Make(a[1]); if (w == "ui") return UiTest.Run(a.Length > 1 ? a[1] : "menus", Check);
        Console.WriteLine(bad == 0 ? "ALL GOOD" : $"{bad} FAILED"); return bad;
    }
    /// <summary>The keyboard listener that beats JAWS to the arrow keys: what it keeps for Kenzie and what it leaves alone.</summary>
    static void KeyRules()
    {
        bool front = true; var h = new KeyHook(() => front); bool Dn(Keys k, bool ext = false) => h.Take((uint)k, false, ext, false); bool Up(Keys k, bool ext = false) => h.Take((uint)k, true, ext, false);
        Check(!Dn(Keys.Right, true) && !Up(Keys.Right, true), "in menus the arrows go to the screen reader"); h.Driving = true;
        Check(Dn(Keys.Right, true) && h.IsDown(Keys.Right) && Dn(Keys.Space) && h.IsDown(Keys.Space), "while playing, run and jump can be held together"); int n = 0; while (h.TryTake(out _)) n++; Dn(Keys.Space); Dn(Keys.Space); Check(n == 2 && !h.TryTake(out _), "holding a key counts as one press"); Up(Keys.Space); Check(!h.IsDown(Keys.Space) && h.IsDown(Keys.Right), "letting go of jump keeps running"); Up(Keys.Right, true);
        Dn(Keys.Insert, true); Check(!Dn(Keys.Down, true), "Insert with an arrow stays with the screen reader"); Up(Keys.Down, true); Up(Keys.Insert, true); front = false; Check(!Dn(Keys.Right, true), "nothing is kept when another program is in front");
    }
    /// <summary>Plays every level by its sounds alone: jump on the bing, slide on the zip, chase the wobble.</summary>
    static void Ear()
    {
        for (int l = 0; l <= 4; l++) foreach (var s in Enum.GetValues<Skill>()) foreach (bool edge in new[] { true, false })
        {
            var rs = Enumerable.Range(1, 6).AsParallel().Select(i => { var b = new EarBot(l, s, i, edge); b.Play(); return b; }).ToList(); int won = rs.Count(b => b.W.Phase == Phase.Won);
            Check(won >= (s == Skill.Tiger ? 5 : 6), $"level {l} {s,-6} edge help {(edge ? "on " : "off")}: won {won} of 6, noodles {rs.Average(b => b.W.Got):0} of {rs[0].W.L.Total}, lives left {rs.Average(b => b.W.Lives):0.0}, {rs.Average(b => b.W.Time):0} seconds, hurt {rs.Average(b => b.Hurts):0.0}");
        }
    }
    /// <summary>Tries jumps and glides at every noodle until one of them grabs it.</summary>
    static void Noodles()
    {
        for (int l = 0; l <= 4; l++)
        {
            var lv = Level.Make(l, Skill.Tiger); var miss = Enumerable.Range(0, lv.Noodles.Count).AsParallel().Where(i => !Reach(l, i)).Select(i => $"{lv.Noodles[i].X:0.0},{lv.Noodles[i].Y:0.0}").ToList(); Check(miss.Count == 0, $"level {l}: all {lv.Total} noodles can be reached, level is {lv.End:0} steps long {string.Join("  ", miss)}"); foreach (var s in Enum.GetValues<Skill>()) { var q = Level.Make(l, s); int half = q.Noodles.Count(n => n.X < q.End / 2); Check(q.Total == Level.Count(l, s), $"level {l} {s}: {q.Total} noodles, {half} in the first half"); }
        }
    }
    static bool Reach(int l, int i)
    {
        for (double back = 0; back < 12; back += .4) foreach (double hold in new[] { 0, .3, .6, .9, 1.3, 1.8, 2.4 }) foreach (bool duck in new[] { false, true })
        {
            if (duck && hold > 0) continue; var lv = Level.Make(l, Skill.Tiger); var n = lv.Noodles[i]; lv.Signs.Clear(); lv.Ambushes.Clear(); lv.Mobs.Clear(); var w = new World(lv, new Options { EdgeHelp = false }, new Ears()) { X = Math.Max(1, n.X - back) }; w.Holding = false; if (w.GapAt(w.X, -.4) != null || lv.Yucks.Any(y => y.Y < 1 && y.X > w.X - 1 && y.X < n.X && back < 1)) continue; if (lv.Shelves.FirstOrDefault(s => w.X > s.X0 && w.X < s.X1 && n.Y > s.Y) is { } sh) w.Y = sh.Y;
            var k = new KenziesPasta.Game.Input { Right = true }; double t = 0; int hearts = w.Hearts; while (t < 4 && !n.Got && w.Hearts == hearts) { k.Clear(); if (t == 0) { k.JumpHit = !duck; k.DownHit = duck; } k.Jump = t < hold; k.Down = duck; w.Tick(1 / 120.0, k); t += 1 / 120.0; } if (n.Got) return true;
        }
        return false;
    }
}
/// <summary>Stands in for the sound system and remembers what was heard.</summary>
class Ears : IGameAudio
{
    public readonly List<(string Name, double Pan)> Heard = new(); public readonly Dictionary<string, (string Sound, double Pan)> Loops = new(); public readonly List<(string, Say)> Words = new(); public readonly HashSet<string> All = new();
    public IGameAudio? Pass; public void Play(string n, double pan, double gain, double pitch) { Heard.Add((n, pan)); All.Add(n); Pass?.Play(n, pan, gain, pitch); } public void Loop(string id, string s, double pan, double gain, double pitch) { Loops[id] = (s, pan); All.Add(s); Pass?.Loop(id, s, pan, gain, pitch); } public void Speak(string t, Say w) { Words.Add((t, w)); Pass?.Speak(t, w); } public bool Talking => false; public double Woozy { set { if (Pass != null) Pass.Woozy = value; } }
}
/// <summary>A player with no eyes and human reactions.</summary>
sealed class EarBot
{
    public readonly World W; public readonly Ears E = new(); public int Hurts; public bool Log; private readonly KenziesPasta.Game.Input _k = new(); private readonly Random _r; private readonly List<(double At, string Do, double Pan)> _todo = new(); private double _jump, _down, _run, _dir; private bool _wide; private string _last = "";
    public EarBot(int level, Skill s, int seed, bool edge = true, int hints = 1) { W = new World(Level.Make(level, s), new Options { Skill = s, Seed = seed, EdgeHelp = edge, Hints = hints }, E); _r = new Random(seed); }
    private double t, stuck, lastX; public string Ignore = "?"; public void Press(Key k) => _k.Pressed.Add(k);
    public void Play()
    {
        while (W.Phase is not (Phase.Won or Phase.Lost) && t < 900) Step();
        if (Log) Console.WriteLine($"{W.Phase} after {t:0}s, x {W.X:0.0}, noodles {W.Got}/{W.L.Total}, lives {W.Lives}");
    }
    public void Step()
    {
            const double dt = 1 / 120.0;
            E.Loops.Clear(); E.Heard.Clear(); int hearts = W.Hearts; int from = E.Words.Count; W.Tick(dt, _k); t += dt; _k.Clear(); if (W.Hearts < hearts || E.Heard.Any(h => h.Name == "life")) { Hurts++; if (Log) Console.WriteLine($"{t:0.00} HURT at {W.X:0.0},{W.Y:0.0} boss {W.Boss} {W.Attack} bx {W.BossX:0.0} shots {string.Join(";", W.Shots.Select(s => $"{s.Kind}{s.X:0.0}"))}"); }
            // the beat is even, so a player lands close to the bing: a little early or a little late
            foreach (var h in E.Heard) { if (h.Name is "warn_wide") _wide = true; else if (h.Name.StartsWith("warn_")) _wide = false; if (h.Name.StartsWith("warn_")) _last = h.Name; if ((h.Name is "now_jump" or "now_slide") && !_last.EndsWith(Ignore)) _todo.Add((t + .02 + _r.NextDouble() * .09, h.Name, h.Pan)); if (h.Name == "aim_drop") _todo.Add((t + .3, "move", 0)); if (Log && h.Name is not ("ting" or "tick") && !h.Name.StartsWith("paw")) Console.WriteLine($"{t:0.00} x{W.X:0.0} y{W.Y:0.0} {h.Name}"); }
            if (Log) foreach (var q in E.Words.Skip(from)) Console.WriteLine($"      {q.Item2}: {q.Item1}");
            foreach (var d in _todo.Where(d => d.At <= t).ToList()) { _todo.Remove(d); if (d.Do == "now_jump") { _k.JumpHit = true; _jump = t + (_wide && !W.InBoss && !W.AmbushOn ? 1.35 : .2); } else if (d.Do == "now_slide") { _k.DownHit = true; _down = t + .7; } else { _run = t + .55; _dir = _dir > 0 ? -1 : 1; } }
            bool arena = W.InBoss || W.AmbushOn; double want = arena ? 0 : 1; if (arena) { if (E.Loops.TryGetValue("boss", out var b) && b.Sound == "dizzy") want = Math.Sign(b.Pan); else if (t < _run) want = _dir; }
            _k.Right = want > 0; _k.Left = want < 0; _k.Jump = t < _jump; _k.Down = t < _down;
            if (!arena && Math.Abs(W.X - lastX) < .001 && !W.Holding) { stuck += dt; if (stuck > .5) { _k.JumpHit = true; _jump = t + 1.3; stuck = 0; } } else stuck = 0; lastX = W.X; if (W.Phase == Phase.AtDoor) _k.Pressed.Add(Key.Enter);
    }
}
