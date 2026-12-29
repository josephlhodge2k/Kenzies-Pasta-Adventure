using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game; using System.Text.RegularExpressions;
static class AudioTest
{
    public static void Run(Action<bool, string> check)
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); var s = new Sound(new Settings(), false); s.Ready.Wait(60000); check(s.Problem == null, $"{s.Names.Count()} sounds built in {w.Elapsed.TotalSeconds:0.0} s, voices: {string.Join(", ", s.Voices)} {s.Problem}");
        // every sound the game asks for must exist
        var ears = new HashSet<string>(); for (int l = 0; l <= 4; l++) for (int i = 1; i < 5; i++) { var b = new EarBot(l, Skill.Cat, i); b.Play(); ears.UnionWith(b.E.All); } ears.UnionWith(new[] { "splash", "fall", "cry", "onion_hit", "mushroom_hit", "shield", "blast", "nope", "yowl", "bonk", "scramble", "select", "move", "purr", "meow" }); var none = ears.Where(n => s.Data(n) == null).ToList(); check(none.Count == 0, $"all {ears.Count} sounds the game uses exist {string.Join(" ", none)}");
        var odd = s.Names.Where(n => { var d = s.Data(n)!; return d.Any(float.IsNaN) || d.Max(Math.Abs) < .1; }).ToList(); check(odd.Count == 0, "no sound is silent or broken " + string.Join(" ", odd));
        foreach (var n in new[] { "mob_shop", "mob_rome", "mob_venice", "mob_tuscany", "clatter", "rumble", "whirl", "dizzy", "mushroom", "onion", "air", "glide", "amb_shop", "amb_rome", "amb_venice", "amb_tuscany", "mu_shop_l", "mu_boss_l" }) { var d = s.Data(n)!; double jump = Math.Abs(d[0] - d[^1]); if (jump > .35) check(false, $"{n} clicks when it repeats, {jump:0.00}"); }
        double Side(double pan) { s.Play("ting", pan); var b = s.Pull(.3); double l = 0, r = 0; for (int i = 0; i < b.Length; i += 2) { l += Math.Abs(b[i]); r += Math.Abs(b[i + 1]); } return (r - l) / (r + l); } double a = Side(-.9), c = Side(0), e = Side(.9); check(a < -.5 && Math.Abs(c) < .05 && e > .5, $"left sounds left and right sounds right: {a:0.00} {c:0.00} {e:0.00}");
        foreach (var k in Enum.GetValues<Say>()) { s.Speak($"This is the {k} voice.", k); var t = System.Diagnostics.Stopwatch.StartNew(); double peak = 0; while (peak < .05 && t.Elapsed.TotalSeconds < 5) { peak = s.Pull(.01).Max(Math.Abs); Thread.Sleep(4); } check(peak >= .05, $"{k} voice heard after {t.ElapsedMilliseconds} ms"); while (s.Talking) s.Pull(.2); }
        // the timing beeps must stand out over music, place and creatures
        s.Scene("tuscany", "tuscany"); double Loud(Action f) { f(); var b = s.Pull(.25); return Math.Sqrt(b.Average(x => x * x)); } s.Pull(2); double bed = Loud(() => { }), cue = Loud(() => s.Play("now_jump")); check(cue > bed * 1.5, $"the bing stands out over the music, {cue / bed:0.0} times as loud"); s.Dispose();
    }
}
