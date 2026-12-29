using System.Drawing.Imaging; using System.Runtime.InteropServices;
namespace KenziesPasta.UI;

/// <summary>Puts the big background layers and the finished picture on the screen quickly. The usual drawing calls are fine for
/// Kenzie, but too slow for whole screens sixty times a second.</summary>
internal static unsafe class Blit
{
    private static readonly Dictionary<string, int[]> _px = new();
    private static int[] Pixels(string name) { lock (_px) { if (_px.TryGetValue(name, out var p)) return p; var b = Art.Get(name); p = new int[b.Width * b.Height]; var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < b.Height; y++) Marshal.Copy(d.Scan0 + y * d.Stride, p, y * b.Width, b.Width); b.UnlockBits(d); return _px[name] = p; } }
    /// <summary>Two layers that repeat for ever: the far one solid, the near one see-through.</summary>
    public static void Scenery(Bitmap to, string far, int farX, string mid, int midX)
    {
        int[] a = Pixels(far), b = Pixels(mid); int fw = Art.Get(far).Width, mw = Art.Get(mid).Width, W = to.Width, H = to.Height; farX = (farX % fw + fw) % fw; midX = (midX % mw + mw) % mw; var d = to.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); var at = d.Scan0; int stride = d.Stride;
        Parallel.For(0, 8, part =>
        {
            for (int y = H * part / 8; y < H * (part + 1) / 8; y++)
            {
                var o = (uint*)((byte*)at + y * stride); int one = Math.Min(W, fw - farX); Marshal.Copy(a, y * fw + farX, (IntPtr)o, one); if (one < W) Marshal.Copy(a, y * fw, (IntPtr)(o + one), W - one);
                fixed (int* row = &b[y * mw]) for (int x = 0, s = midX; x < W; x++) { uint c = (uint)row[s]; if (++s == mw) s = 0; uint al = c >> 24; if (al == 0) continue; if (al == 255) { o[x] = c; continue; } uint q = o[x], k = 256 - al; o[x] = c + (((q & 0xFF00FF) * k >> 8) & 0xFF00FF) + (((q >> 8) & 0xFF00FF) * k & 0xFF00FF00); }
            }
        }); to.UnlockBits(d);
    }
    [StructLayout(LayoutKind.Sequential)] private struct Info { public int Size, W, H; public short Planes, Bits; public int Comp, Image, XP, YP, Used, Imp, Colors; }
    [DllImport("gdi32.dll")] private static extern int StretchDIBits(IntPtr dc, int x, int y, int w, int h, int sx, int sy, int sw, int sh, IntPtr bits, ref Info i, uint use, uint rop); [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr dc, int m); [DllImport("gdi32.dll")] private static extern bool SetBrushOrgEx(IntPtr dc, int x, int y, IntPtr p);
    public static void Show(Graphics g, Bitmap b, Rectangle r)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var i = new Info { Size = 40, W = b.Width, H = -b.Height, Planes = 1, Bits = 32 }; var dc = g.GetHdc(); SetStretchBltMode(dc, 4); SetBrushOrgEx(dc, 0, 0, IntPtr.Zero); StretchDIBits(dc, r.X, r.Y, r.Width, r.Height, 0, 0, b.Width, b.Height, d.Scan0, ref i, 0, 0xCC0020); g.ReleaseHdc(dc); b.UnlockBits(d);
    }
}
