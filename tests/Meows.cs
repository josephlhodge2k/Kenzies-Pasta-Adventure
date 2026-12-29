using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game; using System.Drawing.Imaging; using System.Numerics; using NAudio.Wave;
/// <summary>A listening file that says a number, then plays that cat sound twice, and a picture of each sound's overtones.</summary>
static class Meows
{
    public static void Make(string folder)
    {
        Directory.CreateDirectory(folder); var s = new Sound(new Settings { VoiceVolume = 7 }, false); s.Ready.Wait(60000); if (s.Problem != null) Console.WriteLine(s.Problem); using var w = new WaveFileWriter(Path.Combine(folder, "Kenzie meow choices.wav"), new WaveFormat(Synth.Rate, 16, 2)); void Out(double sec) => w.WriteSamples(s.Pull(sec), 0, (int)(sec * Synth.Rate) * 2);
        var l = new[] { ("meow", "One. Everyday meow."), ("mew", "Two. Little kitten mew."), ("mrow", "Three. Chirrup, then meow."), ("yowl", "Four. Kenzie gets bumped."), ("cry", "Five. Crying over an onion.") }; int H = 260; using var b = new Bitmap(1000, H * l.Length);
        foreach (var ((n, say), row) in l.Select((x, i) => (x, i)))
        {
            s.Speak(say, Say.Story); s.Settle(); while (s.Talking) { Out(.05); s.Settle(); } Out(.3); for (int i = 0; i < 2; i++) { s.Play(n); Out(s.Data(n)!.Length / (double)Synth.Rate + .45); } Out(.3);
            var d = s.Data(n)!; const int N = 1024; double peak = 0, at = 0; for (int x = 0; x < 1000; x++) { int o = (int)(x / 1000.0 * 2 * Synth.Rate); if (o + N > d.Length) break; for (int y = 0; y < H; y++) { double f = (H - y) / (double)H * 8000; Complex c = 0; for (int q = 0; q < N; q += 2) c += d[o + q] * (.5 - .5 * Math.Cos(2 * Math.PI * q / N)) * Complex.Exp(new Complex(0, -2 * Math.PI * f * q / Synth.Rate)); double m = c.Magnitude; if (m > peak) { peak = m; at = f; } int v = (int)Math.Clamp((20 * Math.Log10(m + 1e-6) + 12) * 5, 0, 255); b.SetPixel(x, y + row * H, Color.FromArgb(v, v * v / 255, v / 3)); } }
            Console.WriteLine($"{n}: {d.Length / (double)Synth.Rate:0.00} s, strongest tone {at:0} Hz");
        }
        b.Save(Path.Combine(folder, "spectrum.png")); s.Dispose();
    }
}
