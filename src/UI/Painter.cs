using System.Drawing.Drawing2D; using System.Drawing.Text; using KenziesPasta.Data; using KenziesPasta.Game;
namespace KenziesPasta.UI;

/// <summary>Draws the game. Everything that makes a sound has a picture, and everything that is said has a caption.</summary>
internal sealed class Painter
{
    public const int W = 1280, H = 720, U = 80, Floor = 580; private readonly World _g; private readonly Settings _set; private double _cam = -4, _shown; private readonly Random _r = new();
    private static readonly Font Big = new("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel), Mid = new("Segoe UI", 26, FontStyle.Bold, GraphicsUnit.Pixel), Need = new("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel), Sign = new("Segoe UI Black", 24, FontStyle.Bold, GraphicsUnit.Pixel), Cap = new("Segoe UI Semibold", 27, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Color Ink = Color.FromArgb(75, 35, 16); private static readonly string[] MobArt = { "meatball", "meatball", "pigeon", "crab", "goose" };
    public Painter(World g, Settings s) { _g = g; _set = s; _cam = g.X - 5; }
    private float SX(double x) => (float)((x - _cam) * U); private static float SY(double y) => (float)(Floor - y * U);
    private static void Put(Graphics g, Bitmap b, double x, double y) => g.DrawImageUnscaled(b, (int)Math.Round(x), (int)Math.Round(y));

    private bool _arena; private double _camAt;
    /// <summary>Follows Kenzie smoothly, however fast pictures are being drawn.</summary>
    private void Follow() { bool arena = _g.InBoss || _g.AmbushOn; double want = arena ? (_g.ArenaL + _g.ArenaR) / 2 - 8 : _g.X - 6.4 + _g.Face * 1.4, t = _g.Time, dt = Math.Clamp(t - _camAt, 0, .1); _camAt = t; if (Math.Abs(want - _cam) > 12 || _g.InBoss && !_arena) _cam = want; _arena = _g.InBoss; _cam += (want - _cam) * (1 - Math.Exp(-dt * 5)); }
    public void Paint(Bitmap to)
    {
        Follow(); double now = _g.Time + _shown; var L = _g.L; string k = L.Key; if (!_set.Contrast) Blit.Scenery(to, $"far_{k}.jpg", (int)(_cam * U * .1), $"mid_{k}.png#haze", (int)(_cam * U * .4)); using var g = Graphics.FromImage(to);
        g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.HighSpeed; g.SmoothingMode = SmoothingMode.None; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; var home = g.Transform; if (_set.Shake && _g.Shake > 0) g.TranslateTransform((float)((_r.NextDouble() - .5) * 22 * _g.Shake), (float)((_r.NextDouble() - .5) * 16 * _g.Shake));
        if (_set.Contrast) g.Clear(Color.FromArgb(12, 12, 30));
        Ground(g, k, now);
        // ---- things standing around
        foreach (var s in L.Shelves) if (Seen(s.X0, s.X1)) { int x = (int)SX(s.X0), w = (int)((s.X1 - s.X0) * U); g.DrawImage(Art.Get($"shelf_{k}.png"), new Rectangle(x, (int)SY(s.Y) - 4, w, 56)); if (_set.Contrast) Edge(g, x, SY(s.Y), x + w); }
        foreach (var c in L.Crates) if (Seen(c.X - 1, c.X + 1)) { Put(g, Art.Get($"crate_{k}.png"), SX(c.X) - 44, Floor - 88); if (_set.Contrast) Box(g, SX(c.X) - 44, Floor - 88, 88, 88); }
        foreach (var b in L.Beams) if (Seen(b.X0, b.X1)) { var a = Art.Get($"beam_{k}.png"); float x = SX(b.X0); g.DrawImage(a, new Rectangle((int)x, 0, 160, 140), 0, 60, 160, 140, GraphicsUnit.Pixel); Put(g, a, x, SY(Beam.Bottom) - 392); if (_set.Contrast) Box(g, x, SY(Beam.Bottom) - 100, 160, 100); }
        foreach (var b in L.Bells) if (Seen(b.X - 1, b.X + 1)) { var st = g.Save(); if (b.Rung) { g.TranslateTransform(SX(b.X), Floor); g.RotateTransform((float)(Math.Sin(now * 9) * 3)); g.TranslateTransform(-SX(b.X), -Floor); } Put(g, Art.Get("bell.png"), SX(b.X) - 40, Floor - 165); g.Restore(st); }
        if (!_g.InBoss && Seen(L.End - 2, L.End + 3)) Put(g, Art.Get("door.png"), SX(L.End + .3), Floor - 300);
        var nood = Art.Frames("noodles.png", 56); foreach (var n in L.Noodles) if (!n.Got && Seen(n.X - 1, n.X + 1)) { float x = SX(n.X), y = SY(n.Y) + (float)Math.Sin(now * 4 + n.X) * 5; if (!_set.Contrast) { using var glow = new SolidBrush(Color.FromArgb(70, 255, 246, 190)); g.FillEllipse(glow, x - 34, y - 34, 68, 68); } else Box(g, x - 28, y - 28, 56, 56, Color.Yellow); Put(g, nood[n.Shape], x - 28, y - 28); }
        foreach (var y in L.Yucks) if (Seen(y.X - 1, y.X + 1)) { var f = Art.Frames(y.Onion ? "yuck_onion.png" : "yuck_mushroom.png", 80)[(int)(now * 3) % 2]; if (y.Sleep > 0 && (int)(now * 8) % 2 == 0) continue; Put(g, f, SX(y.X) - 40, SY(y.Y) - 76); if (_set.Contrast) Box(g, SX(y.X) - 40, SY(y.Y) - 76, 80, 76, Color.Magenta); }
        string mob = MobArt[L.Number]; foreach (var m in L.Mobs) { if (!Seen(m.X - 1, m.X + 1) || m.Out && m.OutFor > .5) continue; var fr = Art.Frames($"mob_{mob}.png", 120, m.V > 0); var f = fr[(int)(now * (mob == "meatball" ? 5 : 6) + m.Home) % fr.Length]; if (m.Out) { int h = (int)(110 * Math.Max(.15, 1 - m.OutFor * 2.4)); g.DrawImage(f, new Rectangle((int)SX(m.X) - 66, Floor + 4 - h, 132, h)); } else { Shadow(g, SX(m.X), 70); Put(g, f, SX(m.X) - 60, Floor - 104); if (_set.Contrast) Box(g, SX(m.X) - 50, Floor - 96, 100, 96, Color.OrangeRed); } }
        Villain(g, now); Cat(g, now); Flying(g, now); Puffs(g); Signs(g, now); g.Transform = home; Keep(g, ref _board, $"{_g.Hearts} {_g.MaxHearts} {_g.Lives} {_g.Got} {_g.L.Total} {_g.Powers.Count} {_g.Blasts} {_g.InBoss} {_g.BossHearts}", 0, 0, W, 110, Board); if (_set.Captions && _g.Caption != "" && (_g.CaptionFor > 0 || _g.Holding)) Keep(g, ref _words, _g.CaptionWho + _g.Caption, 60, H - 210, W - 120, 210, Words); if (_g.Holding) Tag(g, "Press Enter to skip", W - 130, H - 150, Color.FromArgb(200, 40, 20, 30), Color.White);
    }
    /// <summary>Counts time for things that keep moving while the story holds the world still.</summary>
    public void Pass(double dt) { if (_g.Holding) _shown += dt; }
    private bool Seen(double a, double b) => b > _cam - 1 && a < _cam + 17;
    private static void Shadow(Graphics g, float x, float w, int a = 80) { using var b = new SolidBrush(Color.FromArgb(a, 40, 16, 20)); g.FillEllipse(b, x - w / 2, Floor - 4, w, 14); }
    private static void Box(Graphics g, float x, float y, float w, float h, Color? c = null) { using var p = new Pen(c ?? Color.White, 4); g.DrawRectangle(p, x, y, w, h); }
    private static void Edge(Graphics g, float x0, float y, float x1) { using var p = new Pen(Color.White, 5); g.DrawLine(p, x0, y, x1, y); }

    private void Ground(Graphics g, string k, double now)
    {
        var t = Art.Get($"ground_{k}.png"); var gaps = _g.InBoss ? new List<Gap>() : _g.L.Gaps.Where(q => Seen(q.X0, q.X1)).ToList(); double from = _cam - 1; foreach (var q in gaps.Append(new Gap { X0 = _cam + 18, X1 = _cam + 18 })) { Piece(from, q.X0); from = q.X1; }
        void Piece(double a, double b) { int x0 = Math.Max(-4, (int)SX(a)), x1 = Math.Min(W + 4, (int)SX(b)); if (x1 <= x0) return; g.SetClip(new Rectangle(x0, Floor - 8, x1 - x0, H), CombineMode.Intersect); int o = (int)Math.Floor(SX(Math.Floor(_cam / 4) * 4)); for (int x = o; x < x1; x += 320) if (x + 320 > x0) g.DrawImageUnscaled(t, x, Floor - 4); g.ResetClip(); using var p = new Pen(_set.Contrast ? Color.White : Ink, 6); if (a > _cam - .5) g.DrawLine(p, x0, Floor, x0, H); if (b < _cam + 17) g.DrawLine(p, x1, Floor, x1, H); if (_set.Contrast) Edge(g, x0, Floor, x1); }
        foreach (var q in gaps)
        {
            float x0 = SX(q.X0) + 3, w = SX(q.X1) - SX(q.X0) - 6; if (k == "venice") { using var b = new LinearGradientBrush(new Rectangle(0, 610, 10, 120), Color.FromArgb(60, 160, 180), Color.FromArgb(16, 60, 90), 90f); g.FillRectangle(b, x0, 616, w, 104); using var p = new Pen(Color.FromArgb(210, 240, 236), 4); for (float x = x0; x < x0 + w - 30; x += 40) g.DrawArc(p, x, 612 + (float)Math.Sin(now * 3 + x * .05) * 4, 40, 10, 180, 180); }
            else { using var b = new LinearGradientBrush(new Rectangle(0, Floor - 2, 10, 144), Color.FromArgb(150, 40, 16, 24), Color.FromArgb(255, 16, 6, 14), 90f); g.FillRectangle(b, x0, Floor, w, 144); }
        }
    }
    private void Cat(Graphics g, double now)
    {
        float x = SX(_g.X), y = SY(_g.Y); if (_g.GapAt(_g.X) == null) Shadow(g, x, 120 - (float)Math.Min(60, _g.Y * 25), 70); if (_g.HurtFor > .1 && _g.Move != Move.Hurt && (int)(now * 14) % 2 == 0) return;
        int i = _g.Move switch { Move.Run => (int)(now * (_g.Woozy > 0 ? 9 : 16)) % 8, Move.Jump => 12, Move.Fall => 13, Move.Glide => 14 + (int)(now * 6) % 2, Move.Slide => 16 + (int)(now * 8) % 2, Move.Hurt => 18, _ => 8 + (int)(now * 3) % 4 };
        var st = g.Save(); if (_g.Woozy > 0) { g.TranslateTransform(x, y); g.RotateTransform((float)Math.Sin(now * 7) * 9); g.TranslateTransform(-x, -y); }
        if (_set.Contrast) { using var b = new SolidBrush(Color.FromArgb(90, 255, 255, 255)); g.FillEllipse(b, x - 100, y - 160, 200, 170); } Put(g, Art.Frames("kenzie.png", 260, _g.Face < 0)[i], x - 130, y - 218);
        if (_g.Shield > 0 && _g.InBoss) { using var p = new Pen(Color.FromArgb(170, 120, 200, 255), 5); g.SmoothingMode = SmoothingMode.AntiAlias; g.DrawEllipse(p, x - 105, y - 165, 210, 185); g.SmoothingMode = SmoothingMode.None; }
        if (_g.Teary > 0) { using var b = new SolidBrush(Color.FromArgb(230, 90, 190, 240)); for (int q = 0; q < 5; q++) { double t = (now * 1.6 + q * .2) % 1; g.FillEllipse(b, x + _g.Face * 44 + (q % 2 * 2 - 1) * (float)t * 50, y - 100 + (float)(t * t * 110 - t * 50), 11, 15); } }
        if (_g.Woozy > 0) for (int q = 0; q < 3; q++) Star(g, x + _g.Face * 40 + Math.Cos(now * 5 + q * 2.1) * 50, y - 150 + Math.Sin(now * 5 + q * 2.1) * 12, 10, Color.FromArgb(200, 150, 255)); g.Restore(st);
    }
    private void Villain(Graphics g, double now)
    {
        if (_g.Boss == World.Mood.Away) return; int n = (int)(now * 3) % 2, i = _g.Boss switch { World.Mood.Talk => 15 + (int)(now * 6) % 2, World.Mood.Laugh => 15 + (int)(now * 8) % 2, World.Mood.Aim => _g.Attack == "charge" ? 6 : _g.Attack == "roll" ? 9 : 6, World.Mood.Throw => _g.Attack == "roll" ? 7 : 8, World.Mood.Raise => 9, World.Mood.Charge => 10 + (int)(now * 10) % 2, World.Mood.Dizzy => 12 + (int)(now * 4) % 2, World.Mood.Hurt => 14, World.Mood.Swap => 2 + (int)(now * 14) % 4, World.Mood.Beaten => 17, _ => n };
        float x = SX(_g.BossX), hop = _g.Boss == World.Mood.Beaten ? (float)Math.Abs(Math.Sin(now * 7)) * 24 : 0; Shadow(g, x, 190); Put(g, Art.Frames("snatcher.png", 360, _g.BossFace > 0)[i], x - 180, Floor - 290 - hop);
        if (_g.Boss is World.Mood.Aim or World.Mood.Raise or World.Mood.Throw or World.Mood.Charge) { string t = _g.Attack switch { "roll" => "▲ JUMP!", "fling" => "▼ SLIDE!", "drop" => "◄ MOVE! ►", _ => "▲ JUMP!" }; if (_set.Signs) Tag(g, t, _g.Attack == "drop" ? SX(_g.X) : x, Floor - (_g.Attack == "drop" ? 210 : 330), Color.FromArgb(230, 190, 30, 30), Color.White); } else if (_g.Boss == World.Mood.Dizzy && _set.Signs) Tag(g, "★ POUNCE! ★", x, Floor - 300 - (float)Math.Abs(Math.Sin(now * 6)) * 10, Color.FromArgb(235, 40, 130, 50), Color.White);
    }
    private void Flying(Graphics g, double now)
    {
        foreach (var s in _g.Shots)
        {
            float x = SX(s.X); int f = (int)(now * 14) % 8; if (s.V > 0) f = 7 - f;
            if (s.Kind == "pot") { Shadow(g, x, 80); Put(g, Art.Frames("pots.png", 84)[f], x - 42, Floor - 80); } else if (s.Kind == "pan") { Shadow(g, x, 80, 50); Put(g, Art.Frames("pans.png", 110)[f], x - 55, SY(s.Y + .35) - 55); } else if (s.Kind == "noodle") Put(g, Art.Frames("noodles.png", 56)[f % 4], x - 28, SY(s.Y) - 28);
            else { float k = (float)(s.T / s.Land); using var b = new SolidBrush(Color.FromArgb(60 + (int)(110 * k), 160, 10, 10)); g.FillEllipse(b, x - 85 * k - 20, Floor - 10, 170 * k + 40, 24); Put(g, Art.Get("droppot.png"), x - 70, SY(s.Y) - 125); }
            if (_set.Contrast) Box(g, x - 45, s.Kind == "pot" ? Floor - 84 : SY(s.Y) - 60, 90, 84, Color.OrangeRed);
        }
    }
    private void Puffs(Graphics g)
    {
        foreach (var p in _g.Puffs) { double k = 1 - p.T / p.Life; float x = SX(p.X), y = SY(p.Y); int a = (int)(255 * Math.Clamp(k * 1.5, 0, 1)); if (p.Kind == "text") { Outline(g, "+1  " + p.Text, Mid, x, y, Color.FromArgb(a, 255, 230, 110)); continue; } if (p.Kind == "star" || p.Kind == "spark") { Star(g, x, y, (p.Kind == "star" ? 15 : 9) * (.4 + k), Color.FromArgb(a, 255, p.Kind == "star" ? 214 : 245, p.Kind == "star" ? 70 : 170)); continue; } using var b = new SolidBrush(p.Kind == "yuck" ? Color.FromArgb(a, 170, 110, 210) : Color.FromArgb(a / 2, 230, 200, 160)); float s = (float)(10 + 14 * (1 - k)); g.FillEllipse(b, x - s / 2, y - s / 2, s, s); }
    }
    private static void Star(Graphics g, double x, double y, double r, Color c) { var p = new PointF[10]; for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5 - Math.PI / 2, q = i % 2 == 0 ? r : r * .45; p[i] = new((float)(x + Math.Cos(a) * q), (float)(y + Math.Sin(a) * q)); } using var b = new SolidBrush(c); g.FillPolygon(b, p); }

    /// <summary>The picture version of the warning sounds: a sign over the next hazard, which turns green when it is time.</summary>
    private void Signs(Graphics g, double now)
    {
        if (!_set.Signs || _g.Sign is not { } s || _g.InBoss || _g.AmbushOn) return; double to = (s.Act - _g.X) * _g.Face; if (to > 6.5 || to < -1.5) return; bool go = to < 1; string t = s.Kind switch { Hazard.Gap => "▲ JUMP", Hazard.WideGap => "▲ HOLD TO GLIDE", Hazard.Crate => "▲ JUMP", Hazard.Beam => "▼ SLIDE", Hazard.Mob => "▲ POUNCE", _ => "▲ YUCK! JUMP" };
        Tag(g, t, SX(s.X + (s.Kind is Hazard.Gap or Hazard.WideGap ? _g.Face * 1.3 : s.Kind == Hazard.Beam ? _g.Face : 0)), s.Kind == Hazard.Beam ? Floor + 40 : 390 + (float)Math.Sin(now * 6) * 4, go ? Color.FromArgb(240, 30, 130, 50) : Color.FromArgb(215, 60, 30, 50), Color.White);
    }
    private static void Tag(Graphics g, string t, float x, float y, Color back, Color fore)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; var z = g.MeasureString(t, Sign); float w = z.Width + 24, h = z.Height + 10; x = Math.Clamp(x, w / 2 + 6, W - w / 2 - 6); using var p = Round(x - w / 2, y - h / 2, w, h, 14); using var b = new SolidBrush(back); using var e = new Pen(Color.White, 3); g.FillPath(b, p); g.DrawPath(e, p); using var f = new SolidBrush(fore); g.DrawString(t, Sign, f, x - z.Width / 2, y - z.Height / 2); g.SmoothingMode = SmoothingMode.None;
    }
    private static GraphicsPath Round(float x, float y, float w, float h, float r) { var p = new GraphicsPath(); r *= 2; p.AddArc(x, y, r, r, 180, 90); p.AddArc(x + w - r, y, r, r, 270, 90); p.AddArc(x + w - r, y + h - r, r, r, 0, 90); p.AddArc(x, y + h - r, r, r, 90, 90); p.CloseFigure(); return p; }
    private static void Outline(Graphics g, string t, Font f, float x, float y, Color c) { using var d = new SolidBrush(Color.FromArgb(c.A * 3 / 4, 40, 16, 20)); foreach (var (a, b) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) }) g.DrawString(t, f, d, x + a, y + b); using var q = new SolidBrush(c); g.DrawString(t, f, q, x, y); }

    private (string Key, Bitmap Pic)? _board, _words;
    /// <summary>Text is slow to draw, so the scoreboard and captions are drawn once and kept until they change.</summary>
    private static void Keep(Graphics g, ref (string Key, Bitmap Pic)? was, string key, int x, int y, int w, int h, Action<Graphics> draw)
    {
        if (was?.Key != key) { was?.Pic.Dispose(); var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(b)) { q.TextRenderingHint = TextRenderingHint.AntiAlias; q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.TranslateTransform(-x, -y); draw(q); } was = (key, b); } g.DrawImageUnscaled(was!.Value.Pic, x, y);
    }
    private void Board(Graphics g)
    {
        using (var b = new SolidBrush(Color.FromArgb(150, 40, 18, 26))) { using var p = Round(12, 10, 340, 92, 18); using var q = Round(W - 392, 10, 380, 92, 18); g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(b, p); g.FillPath(b, q); g.SmoothingMode = SmoothingMode.None; }
        var h = Art.Frames("hearts.png", 40); for (int i = 0; i < _g.MaxHearts; i++) Put(g, h[i < _g.Hearts ? 0 : 1], 22 + i * 40, 18); Put(g, h[2], 22, 58); Outline(g, $"x {_g.Lives}", Big, 66, 62, Color.White); Outline(g, _g.L.Name, Big, 130, 62, Color.FromArgb(255, 226, 170));
        var L = _g.L; Put(g, Art.Frames("noodles.png", 56)[0], W - 386, 12); Outline(g, $"{_g.Got} / {L.Total}", Mid, W - 332, 18, Color.FromArgb(255, 230, 110)); var pw = Art.Frames("powers.png", 56);
        if (!L.Training) for (int i = 0; i < 4; i++) { bool on = _g.Powers.Contains(i); int x = W - 198 + i * 45; if (on) g.DrawImage(pw[i], new Rectangle(x, 18, 42, 42)); else { using var e = new Pen(Color.FromArgb(150, 255, 255, 255), 3); g.DrawEllipse(e, x + 1, 19, 40, 40); Outline(g, $"{L.Need(i)}", Need, x + (L.Need(i) > 99 ? 4 : 9), 29, Color.FromArgb(200, 255, 255, 255)); } }
        using (var d = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillRectangle(d, W - 376, 74, 348, 12); using (var d = new SolidBrush(Color.FromArgb(255, 210, 80))) g.FillRectangle(d, W - 376, 74, 348f * _g.Got / Math.Max(1, L.Total), 12);
        if (_g.Blasts > 0) Outline(g, $"F: noodle x {_g.Blasts}", Big, W - 330, 48, Color.White);
        if (_g.InBoss && _g.BossMax > 0) { Outline(g, "THE NOODLE SNATCHER", Mid, 472, 16, Color.FromArgb(255, 200, 190)); for (int i = 0; i < _g.BossMax; i++) { using var b = new SolidBrush(i < _g.BossHearts ? Color.FromArgb(225, 50, 50) : Color.FromArgb(70, 30, 36)); g.FillRectangle(b, 472 + i * (330f / _g.BossMax), 54, 330f / _g.BossMax - 6, 22); using var p = new Pen(Color.White, 2); g.DrawRectangle(p, 472 + i * (330f / _g.BossMax), 54, 330f / _g.BossMax - 6, 22); } }
    }
    private void Words(Graphics g)
    {
        var (who, c) = _g.CaptionWho switch { Say.Kenzie => ("Kenzie: ", Color.FromArgb(255, 190, 90)), Say.Snatcher => ("Noodle Snatcher: ", Color.FromArgb(255, 150, 140)), _ => ("", Color.White) };
        string t = who + _g.Caption; var z = g.MeasureString(t, Cap, 1060); float w = z.Width + 40, h = z.Height + 18, x = (W - w) / 2, y = H - h - 14; g.SmoothingMode = SmoothingMode.AntiAlias; using var p = Round(x, y, w, h, 16); using var b = new SolidBrush(Color.FromArgb(215, 26, 12, 20)); g.FillPath(b, p); g.SmoothingMode = SmoothingMode.None; using var f = new SolidBrush(c); g.DrawString(t, Cap, f, new RectangleF(x + 20, y + 9, w - 20, h));
    }
}
