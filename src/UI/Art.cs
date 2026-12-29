using System.Drawing.Imaging;
namespace KenziesPasta.UI;

/// <summary>The pictures, all built into the program. Made by the pages in the art folder.</summary>
internal static class Art
{
    private static readonly Dictionary<string, Bitmap> _b = new();
    public static Bitmap Get(string name)
    {
        lock (_b)
        {
            if (_b.TryGetValue(name, out var b)) return b; string file = name.Split('#')[0]; using var s = typeof(Art).Assembly.GetManifestResourceStream(file) ?? throw new FileNotFoundException("Missing picture " + file); using var raw = new Bitmap(s);
            b = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b))
            {
                if (name.EndsWith("#haze")) { using var a = new ImageAttributes(); const float k = .72f; a.SetColorMatrix(new ColorMatrix(new[] { new[] { k, 0, 0, 0, 0 }, new[] { 0, k, 0, 0, 0 }, new[] { 0, 0, k, 0, 0 }, new[] { 0, 0, 0, 1f, 0 }, new[] { .24f, .2f, .17f, 0, 1f } })); g.DrawImage(raw, new Rectangle(0, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a); }
                else g.DrawImage(raw, new Rectangle(0, 0, b.Width, b.Height));
            }
            return _b[name] = b;
        }
    }
    private static readonly Dictionary<string, Bitmap[]> _f = new();
    /// <summary>Cuts a strip into frames, facing the other way too if asked.</summary>
    public static Bitmap[] Frames(string name, int w, bool flip = false)
    {
        string key = name + flip; lock (_f) { if (_f.TryGetValue(key, out var f)) return f; var b = Get(name); f = new Bitmap[b.Width / w]; for (int i = 0; i < f.Length; i++) { f[i] = b.Clone(new Rectangle(i * w, 0, w, b.Height), PixelFormat.Format32bppPArgb); if (flip) f[i].RotateFlip(RotateFlipType.RotateNoneFlipX); } return _f[key] = f; }
    }
    public static Icon? Icon { get { try { return System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { return null; } } }
}
