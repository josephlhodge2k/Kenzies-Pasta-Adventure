using System.Diagnostics; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game; using GKey = KenziesPasta.Game.Key;
namespace KenziesPasta.UI;

/// <summary>The game screen: takes the keys, runs the clock and shows the picture.</summary>
internal sealed class GameView : Control
{
    private readonly World _g; private readonly Sound _s; private readonly Input _in = new(); private readonly HashSet<Keys> _down = new(); private readonly System.Windows.Forms.Timer _timer = new() { Interval = 10 }; private readonly Stopwatch _w = Stopwatch.StartNew(); private double _then, _drawn; private readonly KeyHook? _keys; private readonly Painter _p; private readonly Bitmap _back = new(Painter.W, Painter.H, PixelFormat.Format32bppPArgb);
    public event Action? PauseAsked, KeysAsked; internal World World => _g; internal Painter Painter => _p;
    /// <summary>Tests can let a robot hold the keys.</summary>
    internal static Action<World, Input>? Robot = null;
    public GameView(World g, Sound s, Settings set, KeyHook? keys)
    {
        _g = g; _s = s; _keys = keys; _p = new Painter(g, set); Dock = DockStyle.Fill; TabStop = true; BackColor = Color.Black; SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true); AccessibleName = "Playing"; AccessibleRole = AccessibleRole.Client; _timer.Tick += (_, _) => Step();
    }
    public bool Running { get => _timer.Enabled; set { if (value) { _then = _w.Elapsed.TotalSeconds; _timer.Start(); } else { _timer.Stop(); Release(); } if (_keys != null) _keys.Driving = value; _s.Paused = !value; } }
    private void Release() { _down.Clear(); _in.Left = _in.Right = _in.Jump = _in.Down = false; _in.Clear(); }
    private void Step()
    {
        double now = _w.Elapsed.TotalSeconds, dt = Math.Min(.1, now - _then); _then = now; _p.Pass(dt); if (_keys != null) { while (Running && _keys.TryTake(out var k)) Press(k); if (!Running) return; }
        bool On(Keys k) => _down.Contains(k) || _keys?.IsDown(k) == true; _in.Left = On(Keys.Left); _in.Right = On(Keys.Right); _in.Jump = On(Keys.Up) || On(Keys.Space); _in.Down = On(Keys.Down);
        while (dt > 0 && Running) { double d = Math.Min(dt, 1 / 120.0); Robot?.Invoke(_g, _in); _g.Tick(d, _in); _in.Clear(); dt -= d; } _s.EndStep(); if (now - _drawn > .015) { _drawn = now; Invalidate(); }
    }
    protected override bool IsInputKey(Keys k) => true;
    /// <summary>A key still held down from a menu must not count as a new press here, except the arrows.</summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x100 && ((long)m.LParam & 0x40000000) != 0 && (Keys)(int)m.WParam is not (Keys.Left or Keys.Right)) return; _alt = m.Msg == 0x104; base.WndProc(ref m);
    }
    private bool _alt;
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Release(); }
    protected override void OnKeyDown(KeyEventArgs e) { if (_alt || e.KeyCode == Keys.F11) { base.OnKeyDown(e); return; } e.Handled = e.SuppressKeyPress = true; if (_down.Add(e.KeyCode)) Press(e.KeyCode); }
    protected override void OnKeyUp(KeyEventArgs e) { _down.Remove(e.KeyCode); base.OnKeyUp(e); }
    /// <summary>One new key press, from the keyboard hook or, if that is not available, from the window.</summary>
    private void Press(Keys key)
    {
        void P(GKey k) => _in.Pressed.Add(k);
        switch (key)
        {
            case Keys.Up or Keys.Space: _in.JumpHit = true; break; case Keys.Down: _in.DownHit = true; break; case Keys.Enter: P(GKey.Enter); if (_g.Holding) _s.Hush(); break; case Keys.F: P(GKey.Noodle); break; case Keys.C: P(GKey.Count); break; case Keys.H: P(GKey.Hearts); break; case Keys.W: P(GKey.Ahead); break; case Keys.N: P(GKey.Nearest); break; case Keys.P: P(GKey.Powers); break; case Keys.L: P(GKey.Where); break;
            case Keys.R: if (_s.Last != "") _s.Speak(_s.Last, Say.Info); break; case Keys.Q: _s.Hush(); break; case Keys.Escape: PauseAsked?.Invoke(); break; case Keys.F1: KeysAsked?.Invoke(); break;
        }
    }
    internal Bitmap Snap() { _p.Paint(_back); return _back; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Snap(); var g = e.Graphics; double k = Math.Min(Width / (double)Painter.W, Height / (double)Painter.H); int w = (int)(Painter.W * k), h = (int)(Painter.H * k), x = (Width - w) / 2, y = (Height - h) / 2; if (x > 0) { g.FillRectangle(Brushes.Black, 0, 0, x, Height); g.FillRectangle(Brushes.Black, x + w, 0, Width - x - w, Height); } if (y > 0) { g.FillRectangle(Brushes.Black, 0, 0, Width, y); g.FillRectangle(Brushes.Black, 0, y + h, Width, Height - y - h); }
        Blit.Show(g, _back, new Rectangle(x, y, w, h));
    }
    protected override void Dispose(bool d) { if (d) { _timer.Dispose(); _back.Dispose(); } base.Dispose(d); }
}
