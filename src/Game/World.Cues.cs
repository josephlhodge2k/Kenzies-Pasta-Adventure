namespace KenziesPasta.Game;

/// <summary>What you hear before you get there. Every hazard has its own warning sound, then an even tick, tick, bing
/// whose last beat is the moment to act. A zip in place of the bing means slide.</summary>
public sealed partial class World
{
    private sealed class Seen { public bool Warned; public int Ticks; }
    private readonly Dictionary<object, Seen> _seen = new(); private readonly Dictionary<Hazard, int> _told = new(); private double _ting;
    /// <summary>The hazard being warned about, so the picture can show a sign for it.</summary>
    public (Hazard Kind, double X, double Act)? Sign { get; private set; }
    private const double Pulse = 1.75;

    /// <summary>Everything in the way, with the spot where Kenzie should act when heading in direction d.</summary>
    private IEnumerable<(object Who, Hazard Kind, double X, double Act)> Hazards(int d)
    {
        foreach (var g in L.Gaps) { double e = d > 0 ? g.X0 : g.X1; yield return (g, g.Wide ? Hazard.WideGap : Hazard.Gap, e, e - d * .55); }
        foreach (var c in L.Crates) yield return (c, Hazard.Crate, c.X, c.X - d * 2.1);
        foreach (var b in L.Beams) { double e = d > 0 ? b.X0 : b.X1; yield return (b, Hazard.Beam, e, e - d * 1.5); }
        foreach (var m in L.Mobs) if (!m.Out) yield return (m, Hazard.Mob, m.X, m.X - d * 3.5);
        foreach (var y in L.Yucks) if (y.Sleep <= 0) yield return (y, y.Onion ? Hazard.Onion : Hazard.Mushroom, y.X, y.X - d * 2.2);
    }
    private void ResetCues() => _seen.Clear();
    private static double Pan(double dx) => Math.Clamp(dx / 7, -1, 1);

    private void Cues(double dt)
    {
        Sign = null; if (InBoss || AmbushOn) return; int d = Face;
        foreach (var h in Hazards(d).Where(h => (h.X - X) * d is > -1 and < 14).OrderBy(h => (h.X - X) * d))
        {
            if (h.Who is Yuck q && Math.Abs(q.Y - Y) > 1 || h.Who is not Yuck && Y > 1.5 && OnGround && h.Kind is not (Hazard.Gap or Hazard.WideGap) || h.Who is Yuck { Y: > 0 } && Y < 1) continue;
            double to = (h.Act - X) * d; if (!_seen.TryGetValue(h.Who, out var s)) _seen[h.Who] = s = new Seen(); if (to > 9) { s.Warned = false; s.Ticks = 0; continue; } if (to < -2.2) continue;
            Sign ??= (h.Kind, h.X, h.Act); if (VX * d <= 0) continue;
            if (!s.Warned && to < Pulse * 3 + .9 && to > .4) { s.Warned = true; _a.Play("warn_" + Name(h.Kind), Pan(h.X - X), .85); Word(h.Kind switch { Hazard.Gap => "Gap", Hazard.WideGap => "Wide gap, glide", Hazard.Crate => Cap(L.CrateName), Hazard.Beam => "Slide", Hazard.Mob => Cap(L.MobName), Hazard.Mushroom => "Mushroom", _ => "Onion" }, h.Kind); }
            if (!OnGround) { if (to < 0) s.Ticks = 3; continue; }
            int due = to <= 0 ? 3 : to <= Pulse ? 2 : to <= Pulse * 2 ? 1 : 0; if (due > s.Ticks) { bool early = due == 3 && to < -1; s.Ticks = due; if (!early) _a.Play(due < 3 ? "tick" : h.Kind == Hazard.Beam ? "now_slide" : "now_jump", Pan(h.X - X) * .5, due < 3 ? .6 : .95); } break;
        }
        // the nearest noodle rings, higher when it is up in the air
        if ((_ting -= dt) <= 0)
        {
            var n = Left.Where(n => Math.Abs(n.X - X) < (Math.Sign(n.X - X) == Face ? 9 : 2.5)).OrderBy(n => Math.Abs(n.X - X)).FirstOrDefault(); _ting = .42;
            if (n != null) { double far = Math.Abs(n.X - X); _a.Play("ting", Pan(n.X - X), .25 + .55 * (1 - far / 9), n.Y > Y + 1.3 ? 1.6 : n.Y < Y - .6 ? .8 : 1); _ting = .2 + far * .035; }
        }
    }
    private static string Name(Hazard h) => h switch { Hazard.Gap => "gap", Hazard.WideGap => "wide", Hazard.Crate => "crate", Hazard.Beam => "beam", Hazard.Mob => "mob", Hazard.Mushroom => "mushroom", _ => "onion" };
    private static string Cap(string s) => char.ToUpper(s[0]) + s[1..];
    /// <summary>Says the name of a hazard, the first few times or always, as you like it.</summary>
    private void Word(string w, Hazard h) { _told.TryGetValue(h, out int n); if (Opt.Hints == 0 || Opt.Hints == 1 && n >= 3) return; _told[h] = n + 1; Shout(w + "."); }

    /// <summary>Steady sounds: creatures ahead, yucky things, and the air under Kenzie's paws.</summary>
    private void Ambient()
    {
        if (!Holding && !OnGround && Y > -.5) _a.Loop("air", Gliding ? "glide" : "air", 0, Gliding ? .5 : .32, Math.Pow(2, Math.Max(0, Y) * .42));
        if (InBoss) return;
        foreach (var m in L.Mobs) if (!m.Out && Math.Abs(m.X - X) < 9) _a.Loop("mob" + m.Home, "mob_" + L.Key, Pan(m.X - X), .75 * Near(m.X), 1);
        foreach (var y in L.Yucks) if (y.Sleep <= 0 && Math.Abs(y.X - X) < 7.5) _a.Loop("yuck" + y.X, y.Onion ? "onion" : "mushroom", Pan(y.X - X), .6 * Near(y.X), 1);
        if (!AmbushOn) foreach (var a in L.Ambushes) if (!a.Done && a.X + 8 - X is > 0 and < 22) _a.Loop("trap", "clatter", Pan(a.X + 8 - X), .8 * Math.Clamp(1 - (a.X + 8 - X) / 24, .05, 1), 1);
        if (L.End - X < 16) _a.Loop("door", "clatter", Pan(L.End + 2 - X), .5 * (1 - (L.End - X) / 17), .85);
    }
    private double Near(double x) => Math.Pow(Math.Clamp(1 - Math.Abs(x - X) / 10, 0, 1), 1.3);
}
