namespace KenziesPasta.Audio;

/// <summary>Original tunes in Italian styles, played by a small make believe band: mandolin, accordion, bass, flute, horn and tambourine.
/// Each comes as a left and a right half, mu_name_l and mu_name_r.</summary>
internal static class Music
{
    private const int R = Synth.Rate;
    private static double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);
    private static int Note(string s) { int n = "C D EF G A B".IndexOf(s[0]), i = 1; if (s[i] == '#') { n++; i++; } else if (s[i] == 'b') { n--; i++; } return n + 12 * (s[i] - '0' + 1); }

    /// <summary>A plucked string: a burst of noise going round a loop that dulls it a little each time.</summary>
    private static float[] Pluck(double hz, double sec, double bright, Random r)
    {
        var o = new float[(int)(sec * R)]; double len = R / hz; int n = (int)len; var d = new double[n + 2]; double lp = 0; for (int i = 0; i < d.Length; i++) { lp += (r.NextDouble() * 2 - 1 - lp) * bright; d[i] = lp; } double fr = len - n, last = 0; double loss = Math.Pow(.001, 1 / (hz * Math.Max(.5, sec * 1.1)));
        for (int i = 0, p = 0; i < o.Length; i++) { int q = (p + 1) % (n + 1); double a = d[p] * (1 - fr) + d[q] * fr; double y = (a * .55 + last * .45) * loss; last = a; o[i] = (float)a; d[p] = y; p = q; } int f = Math.Min(o.Length, 1500); for (int i = 0; i < f; i++) o[^(i + 1)] *= i / (float)f; return Synth.Norm(o, .7);
    }
    private static float[] Reed(double hz, double sec, double wah = 0) { double a = 0, b = 0; return Synth.Norm(Synth.Make(sec, t => { a += hz / R; b += hz * 1.006 / R; double s = ((a % 1) < .5 ? 1 : -1) * .5 + ((b % 1) * 2 - 1) * .5; _ = wah; return s * Math.Clamp(Math.Min(t / .03, (sec - t) / .06), 0, 1); }), .5); }
    private static float[] Flute(double hz, double sec, Random r) { double p = 0; return Synth.Make(sec, t => { p += hz * (1 + .006 * Synth.Sin(5.2, t) * Math.Min(1, t * 3)) / R; return (Math.Sin(2 * Math.PI * p) + .18 * Math.Sin(4 * Math.PI * p) + (r.NextDouble() - .5) * .08) * Math.Clamp(Math.Min(t / .05, (sec - t) / .09), 0, 1) * .6; }); }
    private static float[] Horn(double hz, double sec) { double p = 0; return Synth.Make(sec, t => { p += hz / R; double e = Math.Clamp(Math.Min(t / .05, (sec - t) / .08), 0, 1), s = 0; for (int k = 1; k <= 6; k++) s += Math.Sin(2 * Math.PI * k * p) / k * Math.Pow(e, k * .6); return s * e * .45; }); }
    private static float[] Tamb(Random r) { var b = new Synth.Band(7500, 1.2); return Synth.Norm(Synth.Make(.12, t => b.Run(r.NextDouble() * 2 - 1) * Math.Exp(-t / .028)), .5); }
    private static float[] Drum(double f) => Synth.Make(.35, t => Math.Sin(2 * Math.PI * (f * t + 1.6 * (1 - Math.Exp(-t * 30)))) * Math.Exp(-t / .09));

    /// <summary>chords: one name a bar. tune: notes as Name/length, r for a rest, lengths in eighths, bars split with |.</summary>
    private static (string, float[])[] Song(string name, double eighth, int bar, string chords, string tune, string lead, string style, int seed)
    {
        var r = new Random(seed); var ch = chords.Split(' '); double total = ch.Length * bar * eighth; var L = new float[(int)(total * R)]; var Rt = new float[L.Length];
        void Put(float[] s, double beat, double g, double pan) { Synth.Add(L, s, beat * eighth, g * (1 - pan) * .7, 1, true); Synth.Add(Rt, s, beat * eighth, g * (1 + pan) * .7, 1, true); }
        for (int i = 0; i < ch.Length; i++)
        {
            string c = ch[i]; int root = Note(c.TrimEnd('m', '7') + "3"); bool minor = c.Contains('m'); int[] k = c.EndsWith('7') ? new[] { 0, 4, 7, 10 } : minor ? new[] { 0, 3, 7, 12 } : new[] { 0, 4, 7, 12 }; double at = i * bar; while (root > 57) root -= 12;
            if (style == "dance") { Put(Pluck(Hz(root - 12), .7, .25, r), at, .8, 0); Put(Pluck(Hz(root - 5), .6, .25, r), at + 3, .65, 0); foreach (int b in new[] { 1, 2, 4, 5 }) for (int q = 0; q < 3; q++) Put(Reed(Hz(root + 12 + k[q]), eighth * .7), at + b, b is 2 or 5 ? .13 : .16, -.5); for (int b = 0; b < 6; b++) Put(Tamb(r), at + b, b is 0 or 3 ? .32 : .14, .5); }
            else if (style == "march") { Put(Horn(Hz(root - 12), eighth * 3), at, .5, -.3); Put(Horn(Hz(root - 5), eighth * 3), at + 4, .4, -.3); foreach (double b in new[] { 0, 3, 4, 6, 7 }) Put(Drum(b is 0 or 4 ? 62 : 95), at + b, b is 0 or 4 ? .7 : .35, .2); for (int q = 0; q < 3; q++) Put(Reed(Hz(root + 12 + k[q]), eighth * 7.5), at, .1, .4); }
            else if (style == "boat") { Put(Pluck(Hz(root - 12), 1.8, .2, r), at, .8, -.1); int[] o = { 0, 1, 2, 3, 2, 1 }; for (int b = 1; b < 6; b++) Put(Pluck(Hz(root + k[o[b]]), 1.2, .4, r), at + b, .38, b % 2 == 0 ? -.5 : .3); }
            else if (style == "hills") { Put(Pluck(Hz(root - 12), 2, .2, r), at, .7, -.1); int[] o = { 0, 2, 3, 2, 1, 2, 3, 2 }; for (int b = 0; b < 8; b++) Put(Pluck(Hz(root + k[o[b]]), 1.6, .35, r), at + b, .36, b % 2 == 0 ? -.45 : .35); }
            else { for (int b = 0; b < 6; b++) { Put(Pluck(Hz(root - 12 + (b % 3 == 2 ? 7 : 0)), .4, .4, r), at + b, .7, 0); Put(Tamb(r), at + b, .22, .5); } Put(Drum(58), at, .9, 0); Put(Drum(80), at + 3, .7, 0); foreach (int b in new[] { 0, 3 }) for (int q = 0; q < 3; q++) Put(Horn(Hz(root + 12 + k[q]), eighth * 1.3), at + b, .16, -.4); }
        }
        double pos = 0; foreach (var tok in tune.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (tok == "|") { double want = Math.Round(pos / bar) * bar; if (Math.Abs(pos - want) > .01) throw new InvalidOperationException($"{name}: a bar is the wrong length near {pos / bar:0.0}"); continue; }
            var p = tok.Split('/'); double len = p.Length > 1 ? double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 1; if (p[0] != "r")
            {
                double hz = Hz(Note(p[0])), sec = len * eighth; if (lead == "mandolin") { if (sec > .34) for (double t = 0; t < sec - .04; t += .085) Put(Pluck(hz, .25, .75, r), pos + t / eighth, .42, .25); else Put(Pluck(hz, .5, .75, r), pos, .62, .25); } else if (lead == "flute") Put(Flute(hz, sec * .96, r), pos, .42, .2); else Put(Horn(hz, sec * .92), pos, .42, .15);
                if (style is "dance" or "boss") Put(Reed(hz, sec * .85), pos, .12, -.4);
            } pos += len;
        }
        if (Math.Abs(pos - ch.Length * bar) > .01) throw new InvalidOperationException($"{name}: the tune is {pos / bar} bars, the chords {ch.Length}"); float m = Math.Max(L.Max(Math.Abs), Rt.Max(Math.Abs)); for (int i = 0; i < L.Length; i++) { L[i] *= .7f / m; Rt[i] *= .7f / m; } return new[] { ($"mu_{name}_l", L), ($"mu_{name}_r", Rt) };
    }
    public static IEnumerable<Func<(string, float[])[]>> All() => new Func<(string, float[])[]>[]
    {
        () => Song("shop", .165, 6, "Am Am E7 E7 E7 E7 Am Am C C G G Dm Am E7 Am",
            "A4 B4 C5 E5/2 E5 | F5 E5 D5 C5/3 | B4 C5 D5 E5/2 G#4 | B4/3 E4/2 r | G#4 A4 B4 D5/2 D5 | F5 E5 D5 B4/3 | C5 B4 A4 E5 D5 C5 | A4/3 A4/2 r | G5 E5 G5 C5 E5 G5 | A5 G5 F5 E5/3 | D5 B4 D5 G4 B4 D5 | G5 F5 D5 B4/3 | A4 D5 F5 A5/2 F5 | E5 C5 E5 A4/3 | G#4 B4 E5 D5 C5 B4 | A4/3 A4/2 r", "mandolin", "dance", 1),
        () => Song("rome", .21, 8, "Dm Dm Bb C Dm Gm A7 A7 F C Gm Dm Bb C Dm Dm",
            "D4/3 A4 A4/4 | G4 F4 E4/2 D4/4 | Bb4/3 A4 G4/2 F4/2 | E4/3 F4 G4/4 | A4/3 D5 D5/4 | Bb4/2 A4/2 G4/4 | A4/3 G4 F4/2 E4/2 | A4/6 r/2 | C5/3 A4 F4/4 | G4/2 E4/2 C4/4 | Bb4/3 G4 D4/2 G4/2 | A4/2 F4/2 D4/4 | F4/3 G4 Bb4/4 | C5/2 Bb4/2 G4/4 | A4/3 F4 E4/2 C#4/2 | D4/6 r/2", "horn", "march", 2),
        () => Song("venice", .25, 6, "G G D7 G C G D7 D7 Em Bm C G C G D7 G",
            "B4/2 D5 G5/3 | F#5 E5 D5 B4/3 | C5/2 A4 F#5/3 | E5 D5 C5 B4/3 | E5/2 G5 E5/3 | D5/2 B4 G4/3 | A4/2 B4 C5/3 | D5/5 r | G5/2 F#5 E5/3 | D5/2 C#5 B4/3 | C5/2 E5 G5/3 | B4/2 D5 G4/3 | E5 F#5 G5 E5/3 | D5/2 B4 D5/3 | C5 B4 A4 F#4/3 | G4/5 r", "mandolin", "boat", 3),
        () => Song("tuscany", .235, 8, "D G D A7 D G A7 D Bm G D A7 G D A7 D",
            "F#5/3 E5 D5/2 A4/2 | B4/3 D5 G5/4 | F#5/2 A5/2 F#5/2 D5/2 | E5/6 r/2 | F#5/3 G5 A5/2 F#5/2 | G5/2 E5/2 B4/4 | C#5/2 E5/2 G5/2 E5/2 | D5/6 r/2 | D5/2 F#5/2 B5/4 | A5/3 G5 D5/4 | F#5/2 E5/2 D5/2 A4/2 | C#5/6 r/2 | B4/2 D5/2 G5/2 B5/2 | A5/4 F#5/2 D5/2 | E5/3 F#5 E5/2 C#5/2 | D5/6 r/2", "flute", "hills", 4),
        () => Song("boss", .135, 6, "Em Em C B7 Em Em Am B7 G D Am Em C Am B7 Em",
            "E5 D#5 E5 B4 E5 G5 | F#5 E5 D#5 E5/3 | C5 E5 G5 E5/2 C5 | B4 D#5 F#5 B5/3 | E5 D#5 E5 G5 F#5 E5 | B5/3 G5/3 | A5 G5 E5 C5/2 A4 | B4/2 D#5 F#5/3 | G5 F#5 G5 D5/2 B4 | A4 D5 F#5 A5/3 | C5 B4 A4 E5 D5 C5 | B4/2 G4 E4/3 | E5 G5 E5 C5 E5 C5 | A4 C5 E5 A5/3 | F#5 D#5 B4 A5 F#5 D#5 | E5/3 E5/2 r", "mandolin", "boss", 5),
    };
}
