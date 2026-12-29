namespace KenziesPasta.Audio;

/// <summary>Kenzie's own voice. A cat's throat and mouth are about nine centimetres long, half of a person's, so the tones that ring in
/// it sit near 1000, 2800 and 4700 Hz. A meow is a hummed M, a mouth opening wide, then closing round the OW, while the pitch
/// rises and falls. Each overtone is added separately, which avoids the electric buzz of a simple saw wave.</summary>
internal static class CatVoice
{
    /// <summary>A moment in a meow: when (0 to 1), pitch, how open the mouth is (0 shut, 1 wide), how far forward the lips are spread (1 EE, 0 OW), and loudness.</summary>
    private readonly record struct At(double K, double Hz, double Open, double Spread, double Loud);
    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    private static float[] Sing(double sec, Random r, At[] path, double breath = .05, double rough = 0, double trill = 0, double shake = 0)
    {
        int n = Synth.S(sec), max = 28; var o = new float[n]; var amp = new double[max + 1]; var want = new double[max + 1]; double ph = r.NextDouble(), drift = 0, air = 0, flutter = 0; var b1 = new Synth.Band(1100, 1.5); var b2 = new Synth.Band(3000, 2); int seg = 0;
        for (int i = 0; i < n; i++)
        {
            double k = i / (double)n, t = i / (double)Synth.Rate; while (seg < path.Length - 2 && k > path[seg + 1].K) seg++; var a = path[seg]; var b = path[seg + 1]; double u = Math.Clamp((k - a.K) / (b.K - a.K), 0, 1); u = u * u * (3 - 2 * u);
            double open = Lerp(a.Open, b.Open, u), spread = Lerp(a.Spread, b.Spread, u), loud = Lerp(a.Loud, b.Loud, u), hz = Lerp(a.Hz, b.Hz, u) * (1 + drift + shake * Synth.Sin(7.5, t));
            if (i % 64 == 0)
            {
                drift = drift * .93 + (r.NextDouble() - .5) * .006; flutter = flutter * .8 + (r.NextDouble() - .5) * .12; double f1 = 480 + 900 * open, f2 = 1350 + 900 * spread + 700 * open, f3 = 4300 + 500 * open;
                for (int h = 1; h <= max; h++) { double f = hz * h; if (f > 13000) { want[h] = 0; continue; } double Ring(double at, double wide, double g) { double d = (f - at) / (wide / 2); return g / Math.Sqrt(1 + d * d); } double tilt = Math.Pow(h, -.55 - .7 * (1 - open)); want[h] = tilt * (Ring(f1, 260 + 160 * open, 1) + Ring(f2, 420, .75 * (.25 + .75 * open)) + Ring(f3, 800, .4 * open) + .03); }
            }
            ph += hz / Synth.Rate; double s = 0; for (int h = 1; h <= max; h++) { amp[h] += (want[h] - amp[h]) * .01; if (amp[h] > 1e-4) s += amp[h] * Math.Sin(2 * Math.PI * h * ph + h * h * .37); }
            double w = r.NextDouble() * 2 - 1; air = (b1.Run(w) + b2.Run(w) * .8) * breath * 6 * (.3 + open); s = (s + air) * (1 + flutter * .5); if (rough > 0) s *= 1 - rough * open * (.5 + .5 * Math.Sin(Math.PI * ph)); // every second beat of the throat weaker: a rasp
            if (trill > 0) { double g = trill * Math.Clamp(1.4 - k * 4, 0, 1); s *= 1 - g * (.5 + .5 * Synth.Sin(24, t)); }
            o[i] = (float)(s * loud);
        }
        return Synth.Norm(o);
    }
    /// <summary>A few quiet reflections, as if he is in a room rather than inside the headphones.</summary>
    private static float[] Room(float[] d) { var o = new float[d.Length + Synth.S(.16)]; Array.Copy(d, o, d.Length); foreach (var (at, g) in new[] { (.011, .16), (.019, .12), (.031, .09), (.047, .07), (.071, .045), (.103, .03) }) Synth.Add(o, d, at, g); return Synth.Norm(o); }

    /// <summary>The everyday meow: mmm, ee-ah, ow.</summary>
    public static float[] Meow(Random r) => Room(Sing(.82, r, new At[] { new(0, 470, 0, .6, 0), new(.07, 510, .03, .7, .3), new(.2, 640, .4, 1, .75), new(.4, 735, 1, .7, 1), new(.6, 700, .9, .35, .9), new(.8, 570, .45, .05, .5), new(1, 430, .1, 0, 0) }, .05, .12));
    /// <summary>Small and sweet, like a kitten.</summary>
    public static float[] Mew(Random r) => Room(Sing(.48, r, new At[] { new(0, 760, 0, .8, 0), new(.1, 820, .1, 1, .4), new(.38, 985, .7, 1, 1), new(.68, 900, .55, .6, .7), new(1, 690, .1, .2, 0) }, .04));
    /// <summary>Starts with a rolled chirrup, then asks for supper.</summary>
    public static float[] Mrow(Random r) => Room(Sing(1.05, r, new At[] { new(0, 400, 0, .3, 0), new(.05, 430, .05, .3, .45), new(.22, 520, .15, .6, .55), new(.36, 640, .7, .9, .9), new(.54, 690, 1, .55, 1), new(.74, 600, .8, .15, .75), new(.9, 470, .3, 0, .35), new(1, 390, .05, 0, 0) }, .06, .2, .8));
    /// <summary>Ow! Loud, sudden and raspy.</summary>
    public static float[] Yowl(Random r) => Room(Sing(.44, r, new At[] { new(0, 780, .3, 1, 0), new(.08, 1040, .9, 1, 1), new(.4, 1120, 1, .8, 1), new(.75, 840, .8, .4, .6), new(1, 610, .3, .1, 0) }, .1, .45));
    /// <summary>One long wobbly wail, three little sobs and a sniff.</summary>
    public static float[] Cry(Random r, float[] sniff)
    {
        var o = new float[Synth.S(1.95)]; Synth.Add(o, Sing(.85, r, new At[] { new(0, 600, 0, .5, 0), new(.08, 660, .1, .7, .4), new(.32, 860, .8, .7, 1), new(.6, 760, .7, .3, .85), new(.85, 600, .35, 0, .5), new(1, 500, .1, 0, 0) }, .07, .1, 0, .03), 0);
        for (int i = 0; i < 3; i++) Synth.Add(o, Sing(.19, r, new At[] { new(0, 800 - i * 50, .1, .8, 0), new(.25, 860 - i * 55, .6, .8, 1), new(.6, 720 - i * 50, .4, .4, .6), new(1, 560, .1, .1, 0) }, .12), .95 + i * .235, .7 - i * .13); Synth.Add(o, sniff, 1.68, .6); return Room(o);
    }
}
