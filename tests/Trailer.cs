using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Drawing.Text; using System.Runtime.InteropServices; using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game; using KenziesPasta.UI; using NAudio.MediaFoundation;
/// <summary>Makes the gameplay video: the real game, played by the robot that plays by ear, with the real sound.</summary>
static class Trailer
{
    const int Fps = 30, VW = 1920, VH = 1080;
    /// <summary>Lists what happens where, to help choose clips.</summary>
    public static void Scout(int l) { var v = Level.Make(l); Console.WriteLine(string.Join("\n", v.Gaps.Select(g => (g.X0, g.Wide ? "WIDE" : "gap")).Concat(v.Crates.Select(c => (c.X, "crate"))).Concat(v.Beams.Select(b => (b.X0, "beam"))).Concat(v.Mobs.Select(m => (m.X, "mob"))).Concat(v.Yucks.Select(y => (y.X, y.Onion ? "ONION" : "mushroom"))).Concat(v.Shelves.Select(s => (s.X0, "shelf"))).Concat(v.Ambushes.Select(a => (a.X, "ambush"))).Append((v.End, "end")).OrderBy(x => x.Item1).Select(x => $"{x.Item1:0.0} {x.Item2}"))); }
    public static int Make(string file)
    {
        var set = new Settings { MusicVolume = 6, VoiceVolume = 10 }; var s = new Sound(set, false); s.Ready.Wait(60000); if (s.Problem != null) { Console.WriteLine(s.Problem); return 1; }
        using var film = new Film(file, VW, VH, Fps, Synth.Rate); using var frame = new Bitmap(VW, VH, PixelFormat.Format32bppRgb); using var small = new Bitmap(Painter.W, Painter.H, PixelFormat.Format32bppPArgb); int frames = 0; float peak = 0;
        void Out(Action<Graphics> draw) { using (var g = Graphics.FromImage(frame)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.SmoothingMode = SmoothingMode.AntiAlias; draw(g); } s.Settle(); var a = s.Pull(1.0 / Fps); peak = Math.Max(peak, a.Max(Math.Abs)); film.Add(frame, a); if (++frames % 300 == 0) Console.WriteLine($"{frames / Fps} seconds"); }
        void Card(string art, double secs, double from, double to, double focus, params (string T, float Size, float Y, Color C)[] words)
        {
            var b = Art.Get(art); int n = (int)(secs * Fps); for (int i = 0; i < n; i++) { double k = i / (double)n, z = (from + (to - from) * k) * Math.Max(VW / (double)b.Width, VH / (double)b.Height); Out(g => { float w = (float)(b.Width * z), h = (float)(b.Height * z); g.DrawImage(b, (VW - w) / 2, (float)((VH - h) * focus), w, h); foreach (var (t, size, y, c) in words) Text(g, t, size, y, c); double fade = Math.Min(1, Math.Min(i / 8.0, (n - 1 - i) / 8.0)); if (fade < 1) using (var d = new SolidBrush(Color.FromArgb((int)(255 * (1 - Math.Max(0, fade))), 20, 8, 12))) g.FillRectangle(d, 0, 0, VW, VH); }); }
        }
        void Clip(int level, double x, double secs, string banner, Action<EarBot>? prepare = null, Func<World, bool>? until = null, string music = "", double blast = -1)
        {
            s.StopSounds(); s.Hush(); var bot = new EarBot(level, Skill.Cat, 3, true, 0); bot.E.Pass = null; var w = bot.W; w.Holding = false; w.X = x; w.L.Signs.Clear(); foreach (var n in w.L.Noodles.Where(n => n.X < x - 1)) { n.Got = true; w.Got++; } foreach (var b in w.L.Bells) if (b.X < x) b.Rung = true; for (int p = 0; p < 4; p++) if (w.Got >= w.L.Need(p)) w.Powers.Add(p); prepare?.Invoke(bot); w.Caption = ""; bot.E.Pass = s; s.Scene(music == "" ? w.L.Key : music, w.L.Key); var paint = new Painter(w, set); int last = (int)(secs * Fps);
            for (int i = 0; i < last; i++) { for (int q = 0; q < 120 / Fps; q++) if (w.Phase is not (Phase.Won or Phase.Lost)) { if (blast > 0 && i > blast * Fps && w.Blasts == 3 && w.Boss is World.Mood.Rest) bot.Press(Key.Noodle); bot.Step(); } s.EndStep(); paint.Paint(small); Out(g => { g.DrawImage(small, new Rectangle(0, 0, VW, VH)); double k = i / (double)Fps; if (banner != "" && k < 3.2) Banner(g, banner, Math.Min(1, Math.Min(k / .3, (3.2 - k) / .3))); double fade = Math.Min(1, Math.Min(i / 6.0, (last - 1 - i) / 6.0)); if (fade < 1) using (var d = new SolidBrush(Color.FromArgb((int)(255 * (1 - Math.Max(0, fade))), 20, 8, 12))) g.FillRectangle(d, 0, 0, VW, VH); }); if (until != null && last - i > 45 && until(w)) last = i + 45; }
            Console.WriteLine($"level {level}: {w.Got} noodles, hurt {bot.Hurts}, pounces {w.Pounces}, boss {w.BossHearts}, phase {w.Phase}; said: {string.Join(" / ", bot.E.Words.Select(q => q.Item1))}");
        }
        var gold = Color.FromArgb(255, 224, 120);
        s.Scene("shop", ""); s.Play("meow", 0, .9); s.Speak("Kenzie loves crunchy, uncooked noodles. But the Noodle Snatcher wants them all!", Say.Story);
        Card("face.jpg", 5.4, 1, 1.07, .5, ("KENZIE'S PASTA ADVENTURE", 104, 880, gold));
        Clip(1, 12, 9.6, "Run, jump and crunch!"); Clip(2, 84, 8.6, "Glide through Rome"); Clip(3, ClipX(3, "onion") - 9, 8, "Dodge the yucky stuff", b => b.Ignore = "onion"); Clip(4, 122, 6.4, "Pounce through Tuscany");
        Clip(4, 5, 16, "Beat the Noodle Snatcher!", b => { var w = b.W; w.X = w.L.End - .05; w.Got = w.L.Total; w.Powers.Clear(); w.Powers.AddRange(new[] { 0, 1, 2, 3 }); while (!w.InBoss) b.Step(); w.Holding = false; w.BossHearts = 2; w.MoodFor = .2; w.HurtFor = 0; }, w => w.Boss == World.Mood.Beaten && w.MoodFor < .3, "boss", 7.5);
        s.StopSounds(); s.Hush(); s.Scene("tuscany", ""); s.Speak("Kenzie's Pasta Adventure. Play by eye, or play by ear!", Say.Story); Card("cover.jpg", 5.2, 1.06, 1, .62, ("KENZIE'S PASTA ADVENTURE", 100, 60, gold), ("Every sight has a sound. Play by eye or by ear!", 56, 900, Color.White), ("For Windows", 44, 985, gold)); film.Dispose(); Console.WriteLine($"{frames / (double)Fps:0.0} seconds, loudest {peak:0.00}, saved {file}"); s.Dispose(); return 0;
        static double ClipX(int l, string what) => Level.Make(l).Yucks.First(y => y.Onion && y.Y < 1).X;
    }
    static void Text(Graphics g, string t, float size, float y, Color c) { using var p = new GraphicsPath(); using var f = new FontFamily("Segoe UI Black"); p.AddString(t, f, 0, size, new Point(0, 0), StringFormat.GenericTypographic); var b = p.GetBounds(); using var m = new Matrix(); m.Translate((VW - b.Width) / 2 - b.X, y - b.Y); p.Transform(m); using var pen = new Pen(Color.FromArgb(60, 20, 20), size / 5) { LineJoin = LineJoin.Round }; g.DrawPath(pen, p); using var br = new SolidBrush(c); g.FillPath(br, p); }
    static void Banner(Graphics g, string t, double k) => Text(g, t, 72, (float)(190 - (1 - k) * 60), Color.FromArgb((int)(255 * k), 255, 240, 200));
}
/// <summary>Writes an MP4 with the encoder that comes with Windows.</summary>
sealed class Film : IDisposable
{
    private readonly IMFSinkWriter _w; private readonly int _v, _a, _fps, _rate; private long _frame, _sound; private bool _done;
    static readonly Guid Major = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), Size = new("1652c33d-d6b2-4012-b834-72030849a37d"), Rate = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), Aspect = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), Inter = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"), Bits = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), Stride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),
        Video = new("73646976-0000-0010-8000-00aa00389b71"), Audio = new("73647561-0000-0010-8000-00aa00389b71"), H264 = new("34363248-0000-0010-8000-00aa00389b71"), Rgb32 = new("00000016-0000-0010-8000-00aa00389b71"), Aac = new("00001610-0000-0010-8000-00aa00389b71"), Pcm = new("00000001-0000-0010-8000-00aa00389b71"), Ch = new("37e48bf5-645e-4c5b-89de-ada9e29b696a"), Sps = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), Bps = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), Block = new("322de230-9eeb-43bd-ab7a-ff412251541d"), Avg = new("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    public Film(string file, int w, int h, int fps, int rate)
    {
        _fps = fps; _rate = rate; MediaFoundationApi.Startup(); if (File.Exists(file)) File.Delete(file); MediaFoundationInterop.MFCreateSinkWriterFromURL(file, null, null, out _w);
        IMFMediaType V(Guid sub) { var t = MediaFoundationApi.CreateMediaType(); t.SetGUID(Major, Video); t.SetGUID(Sub, sub); t.SetUINT64(Size, (long)w << 32 | (uint)h); t.SetUINT64(Rate, (long)fps << 32 | 1); t.SetUINT64(Aspect, 1L << 32 | 1); t.SetUINT32(Inter, 2); return t; }
        IMFMediaType A(Guid sub) { var t = MediaFoundationApi.CreateMediaType(); t.SetGUID(Major, Audio); t.SetGUID(Sub, sub); t.SetUINT32(Ch, 2); t.SetUINT32(Sps, rate); t.SetUINT32(Bps, 16); return t; }
        var vo = V(H264); vo.SetUINT32(Bits, 9_000_000); _w.AddStream(vo, out _v); var vi = V(Rgb32); vi.SetUINT32(Stride, w * 4); _w.SetInputMediaType(_v, vi, null); var ao = A(Aac); ao.SetUINT32(Avg, 24000); _w.AddStream(ao, out _a); var ai = A(Pcm); ai.SetUINT32(Block, 4); ai.SetUINT32(Avg, rate * 4); _w.SetInputMediaType(_a, ai, null); _w.BeginWriting();
    }
    private void Put(int stream, int size, long at, long len, Action<IntPtr> fill) { var b = MediaFoundationApi.CreateMemoryBuffer(size); b.Lock(out var p, out _, out _); fill(p); b.Unlock(); b.SetCurrentLength(size); var s = MediaFoundationApi.CreateSample(); s.AddBuffer(b); s.SetSampleTime(at); s.SetSampleDuration(len); _w.WriteSample(stream, s); Marshal.ReleaseComObject(s); Marshal.ReleaseComObject(b); }
    public void Add(Bitmap f, float[] sound)
    {
        var d = f.LockBits(new Rectangle(0, 0, f.Width, f.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var row = new byte[d.Stride * d.Height]; Marshal.Copy(d.Scan0, row, 0, row.Length); f.UnlockBits(d); Put(_v, row.Length, _frame * 10_000_000 / _fps, 10_000_000 / _fps, p => Marshal.Copy(row, 0, p, row.Length)); _frame++;
        var a = new short[sound.Length]; for (int i = 0; i < a.Length; i++) a[i] = (short)(Math.Clamp(sound[i], -1, 1) * 32767); Put(_a, a.Length * 2, _sound * 10_000_000 / _rate, a.Length / 2 * 10_000_000L / _rate, p => Marshal.Copy(a, 0, p, a.Length)); _sound += a.Length / 2;
    }
    public void Dispose() { if (_done) return; _done = true; _w.DoFinalize(); Marshal.ReleaseComObject(_w); }
}
