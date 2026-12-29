using System.Drawing.Drawing2D; using System.Runtime.InteropServices; using System.Windows.Forms.Automation; using KenziesPasta.Audio; using KenziesPasta.Data; using KenziesPasta.Game;
namespace KenziesPasta.UI;

/// <summary>Every menu is one ordinary Windows list beside a picture. Screen readers handle the list natively:
/// arrows to read, letters to jump, Enter to choose, Escape to go back.</summary>
internal sealed class MainForm : Form
{
    private sealed class Item { public Func<string> Text = null!; public Action? Do; public Action<int>? Adjust; public override string ToString() => Text(); }
    /// <summary>A picture that fills its space. It is decoration, so screen readers are not told about it.</summary>
    private sealed class Poster : Control
    {
        private string _file = "cover.jpg"; public string File { set { if (_file == value) return; _file = value; Invalidate(); } } public Poster() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; AccessibleRole = AccessibleRole.Graphic; }
        protected override void OnPaint(PaintEventArgs e) { var b = Art.Get(_file); bool wide = b.Width > b.Height; double k = wide ? Math.Min(Width / (double)b.Width, Height / (double)b.Height) : Math.Max(Width / (double)b.Width, Height / (double)b.Height); int w = (int)(b.Width * k), h = (int)(b.Height * k); e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(b, new Rectangle((Width - w) / 2, wide ? (Height - h) / 2 : (int)((Height - h) * .7), w, h)); }
    }
    internal Sound SoundForTests => _snd; internal GameView? ViewForTests => _view; internal ListBox? ListForTests => _content as ListBox; internal Settings SettingsForTests => _set;
    private readonly Settings _set; private readonly Progress _pro; private readonly Sound _snd; private readonly Random _r = new(); private readonly Label _title; private readonly Poster _poster; private readonly Panel _menu; private Control? _content; private World? _world; private GameView? _view; private readonly KeyHook _keys;
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int m, nint w, nint l); private volatile IntPtr _hwnd; [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint a, uint b, ref bool c, uint d);
    private static bool ScreenReader { get { bool on = false; SystemParametersInfo(0x46, 0, ref on, 0); return on; } } private bool SelfVoice => _set.SelfVoice || !ScreenReader;
    /// <summary>Off in tests, so a test window neither takes the focus nor minds losing it.</summary>
    internal static bool Mute, PauseWhenAway = true; protected override bool ShowWithoutActivation => !PauseWhenAway;

    public MainForm()
    {
        _set = Store.Load<Settings>("settings") ?? new(); _pro = Store.Load<Progress>("progress") ?? new(); if (_pro.Best.Length != 4 || _pro.Of.Length != 4) { _pro.Best = new int[4]; _pro.Of = new int[4]; }
        Text = "Kenzie's Pasta Adventure"; ClientSize = new Size(1280, 720); MinimumSize = new Size(800, 500); StartPosition = FormStartPosition.CenterScreen; BackColor = Color.FromArgb(34, 14, 20); ForeColor = Color.White; if (Art.Icon is { } ic) Icon = ic;
        _menu = new Panel { Dock = DockStyle.Fill, BackColor = BackColor }; _poster = new Poster { Dock = DockStyle.Left, BackColor = BackColor }; _title = new Label { Dock = DockStyle.Top, Height = 110, Font = new Font("Segoe UI", 21, FontStyle.Bold), ForeColor = Color.FromArgb(255, 214, 110), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0) }; _menu.Controls.Add(_title); _menu.Controls.Add(_poster); Controls.Add(_menu); Resize += (_, _) => Fit(); Fit();
        _snd = new Sound(_set, !Mute);
        Shown += (_, _) => { if (_set.FullScreen) Full(true); Task.Run(() => { _snd.Ready.Wait(); if (IsHandleCreated && _world == null) BeginInvoke(() => { if (_world != null) return; _snd.Scene("shop", ""); _snd.Play("meow", 0, .6); }); }); if (_set.Played) Main(); else Pages("The story", Guide.Story, "Main menu", Main, "face.jpg"); if (_snd.Problem != null) Announce(_snd.Problem); };
        // only while this window is in front: the game never listens to what you type anywhere else
        _keys = new KeyHook(() => GetForegroundWindow() == _hwnd); Activated += (_, _) => { if (PauseWhenAway) { _hwnd = Handle; _keys.Start(); _snd.Paused = _view is { Visible: true, Running: false }; } }; Deactivate += (_, _) => { _keys.Stop(); if (!PauseWhenAway) return; if (_view is { Running: true }) Pause(); else _snd.Paused = true; };
        FormClosing += (_, _) => { if (_view != null) _view.Running = false; _keys.Dispose(); _snd.Dispose(); };
    }
    /// <summary>F11 or Alt+Enter, anywhere, switches full screen.</summary>
    protected override bool ProcessCmdKey(ref Message m, Keys k) { var key = (Keys)(int)m.WParam; if (m.Msg == 0x100 && key == Keys.F11 || m.Msg == 0x104 && key == Keys.Enter) { if (((long)m.LParam & 0x40000000) == 0) Full(!_set.FullScreen); return true; } return base.ProcessCmdKey(ref m, k); }
    private void Fit() => _poster.Width = _wide ? ClientSize.Width * 55 / 100 : Math.Min(ClientSize.Width * 45 / 100, ClientSize.Height * 4 / 5); private bool _wide;
    private void Full(bool on) { _set.FullScreen = on; SaveSettings(); if (on) { FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Normal; WindowState = FormWindowState.Maximized; } else { WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.Sizable; } }

    // ------------------------------------------------------------------ the menu system
    private static Item I(string t, Action? a = null) => new() { Text = () => t, Do = a };
    private void Menu(string title, IEnumerable<Item> items, Action? back, int select = 0, string? art = null)
    {
        if (art != null) { _poster.File = art; _wide = art == "face.jpg"; Fit(); }
        var l = new SafeList { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 17), BackColor = BackColor, ForeColor = Color.White, BorderStyle = BorderStyle.None, IntegralHeight = false, AccessibleName = title, DrawMode = DrawMode.OwnerDrawVariable }; var pad = l.Font; int room = 600;
        int Tall(int i, int w) => TextRenderer.MeasureText(l.Items[i].ToString(), pad, new Size(Math.Max(100, w - 28), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 12; l.MeasureItem += (_, e) => { if (e.Index >= 0) e.ItemHeight = Math.Min(250, Tall(e.Index, room)); };
        l.DrawItem += (_, e) => { if (e.Index < 0 || e.Index >= l.Items.Count) return; bool on = (e.State & DrawItemState.Selected) != 0; using var b = new SolidBrush(on ? Color.FromArgb(255, 200, 80) : BackColor); e.Graphics.FillRectangle(b, e.Bounds); TextRenderer.DrawText(e.Graphics, l.Items[e.Index].ToString(), l.Font, Rectangle.Inflate(e.Bounds, -14, -5), on ? Color.FromArgb(40, 14, 10) : Color.White, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix); };
        room = _menu.ClientSize.Width - _poster.Width - 22; foreach (var i in items) l.Items.Add(i); if (l.Items.Count > 0) l.SelectedIndex = Math.Clamp(select, 0, l.Items.Count - 1);
        l.Resize += (_, _) => { if (!l.IsHandleCreated) return; room = l.ClientSize.Width; for (int i = 0; i < l.Items.Count; i++) SendMessage(l.Handle, 0x1A0, i, Math.Min(250, Tall(i, room))); l.Invalidate(); }; // rows wrap to fit the window
        l.KeyDown += (_, e) =>
        {
            var it = l.SelectedItem as Item; if (l.WithAlt) return;
            if (e.KeyCode == Keys.Enter) { e.Handled = e.SuppressKeyPress = true; Choose(); } else if (e.KeyCode is Keys.Escape or Keys.Back) { e.Handled = e.SuppressKeyPress = true; back?.Invoke(); } else if (e.KeyCode is Keys.Left or Keys.Right) { e.Handled = true; if (it?.Adjust != null) Change(e.KeyCode == Keys.Right ? 1 : -1); }
        };
        void Choose() { var it = l.SelectedItem as Item; if (it?.Do != null) { _snd.Play("select", 0, .7); it.Do(); } else if (it?.Adjust != null) Change(1); else if (it != null) Announce(it.Text()); }
        void Change(int d) { if (l.SelectedItem is not Item it) return; it.Adjust!(d); if (l.IsDisposed) return; int n = l.SelectedIndex; _quiet = true; l.Items[n] = it; l.SelectedIndex = n; _quiet = false; Announce(it.Text()); }
        l.MouseClick += (_, e) => { int i = l.IndexFromPoint(e.Location); if (i >= 0 && i == l.SelectedIndex) Choose(); }; l.SelectedIndexChanged += (_, _) => { if (_quiet || !l.Focused) return; _snd.Play("move", 0, .5); if (SelfVoice && l.SelectedItem != null) SelfSay(l.SelectedItem.ToString()!); };
        var old = _content; _content = l; _title.Height = Math.Clamp(TextRenderer.MeasureText(title, _title.Font, new Size(room - 10, 0), TextFormatFlags.WordBreak).Height + 24, 60, 230); _title.Text = title; Text = title + " - Kenzie's Pasta Adventure"; _menu.Controls.Add(l); l.BringToFront(); _menu.Visible = true; _menu.BringToFront(); l.Focus(); if (old != null && old != _view) { _menu.Controls.Remove(old); old.Dispose(); } if (_view != null) _view.Visible = false; if (SelfVoice && l.SelectedItem != null) SelfSay($"{title}. {l.SelectedItem}");
    }
    private bool _quiet;
    private void SelfSay(string t) { _snd.Hush(); _snd.MenuTalk = true; _snd.Speak(t, Say.Info); }
    private void Announce(string t) { if (SelfVoice) { SelfSay(t); return; } (_content ?? this).AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.ImportantMostRecent, t); }
    private void Page(string title, IEnumerable<string> lines, Action back) => Menu(title, lines.Select(x => I(x)).Append(I("Back", back)), back);
    /// <summary>Story pages: arrow through the lines, Enter on any of them carries on.</summary>
    private void Pages(string title, IEnumerable<string> lines, string next, Action go, string art) => Menu(title + ". Down arrow reads on, Enter continues", lines.Select(x => I(x, go)).Append(I(next, go)), go, 0, art);
    private void Confirm(string q, Action yes, Action no) => Menu(q, new[] { I("No", no), I("Yes", yes) }, no);

    // ------------------------------------------------------------------ main menu
    private void Main() => Main(0);
    private void Main(int at)
    {
        _snd.Scene("shop", ""); int next = Math.Min(_pro.Beaten + 1, 4); var l = new List<Item>(); if (!_set.Played) l.Add(I("Training kitchen. Start here if you are new", () => Play(0)));
        l.Add(I(_pro.Beaten == 0 ? $"Play level 1, {Level.Names[0]}" : _pro.Beaten >= 4 ? "Play again. Choose a level" : $"Continue with level {next}, {Level.Names[next - 1]}", () => { if (_pro.Beaten >= 4) Levels(); else Play(next); })); if (_pro.Beaten is > 0 and < 4) l.Add(I("Choose a level", Levels)); if (_set.Played) l.Add(I("Training kitchen", () => Play(0)));
        l.Add(Difficulty()); l.Add(I("Learn the sounds", Learn)); l.Add(I("How to play", () => Page("How to play", Guide.HowTo, Main))); l.Add(I("Keys", () => Page("Keys", Guide.Keys, Main))); l.Add(I("The story", () => Pages("The story", Guide.Story, "Main menu", Main, "face.jpg"))); if (_pro.SeenEnding) l.Add(I("Watch the ending again", () => Ending(Main))); l.Add(I("Settings", Options)); l.Add(I("Quit", Close));
        Menu(_set.Played ? $"Main menu. {(_pro.Noodles > 0 ? $"{_pro.Noodles} of {_pro.All(_set.Skill)} noodles saved" : "Kenzie's Pasta Adventure")}" : "Welcome to Kenzie's Pasta Adventure", l, () => Confirm("Quit Kenzie's Pasta Adventure?", Close, Main), at, "cover.jpg");
    }
    private Item Difficulty() => Cycle("Difficulty", Enum.GetValues<Skill>(), () => _set.Skill, x => _set.Skill = x, x => x switch { Skill.Kitten => "Kitten, gentle, six hearts, 220 noodles", Skill.Cat => "Cat, the normal game, four hearts, 330 noodles", _ => "Tiger, fast and fierce, three hearts, 440 noodles" });
    private void Levels() => Menu("Choose a level", Enumerable.Range(1, 4).Select(n => n <= _pro.Beaten + 1 ? I($"Level {n}, {Level.Names[n - 1]}. {(_pro.Beaten >= n ? $"Best {_pro.Best[n - 1]} of {_pro.Of[n - 1]} noodles" : $"{Level.Count(n, _set.Skill)} noodles to find")}", () => Play(n)) : I($"Level {n}, {Level.Names[n - 1]}. Locked. Beat level {n - 1} first")).Append(I("Back", Main)), Main, Math.Min(_pro.Beaten, 3), "cover.jpg");

    // ------------------------------------------------------------------ playing
    private void Play(int level)
    {
        EndGame(); if (!_snd.Ready.IsSet) { Announce("Loading."); _snd.Ready.Wait(20000); } _set.Played = true; SaveSettings(); _snd.Hush(); _snd.StopSounds(); var l = Level.Make(level, _set.Skill); _snd.Rehearse(l); _snd.Scene(l.Key, l.Key);
        var g = _world = new World(l, new Options { Skill = _set.Skill, EdgeHelp = _set.EdgeHelp, AutoRun = _set.AutoRun, Hints = l.Training ? 2 : _set.Hints, Seed = _r.Next(), Speed = Settings.Speeds[Math.Clamp(_set.Speed, 0, 4)], Quips = _set.Quips }, _snd); _view = new GameView(g, _snd, _set, _keys); _view.PauseAsked += Pause; _view.KeysAsked += () => { _view!.Running = false; Menu("Keys", Guide.Keys.Select(x => I(x)).Append(I("Back to the game", Resume)), Resume); };
        g.Ended += () => { if (!IsDisposed) BeginInvoke(() => { if (_world == g) { EndGame(); Done(g, level); } }); }; g.BossStarted += () => _snd.Scene("boss", l.Key); Controls.Add(_view); Resume();
    }
    private void Resume() { if (_view == null) return; var old = _content; _content = _view; _view.Visible = true; _view.BringToFront(); _view.Focus(); Text = _world!.L.Name + " - Kenzie's Pasta Adventure"; _menu.Visible = false; if (old != null && old != _view) { _menu.Controls.Remove(old); old.Dispose(); } _snd.Hush(); if (_world.Holding) _snd.Speak(_world.Caption, Say.Story); _view.Running = true; }
    private void EndGame() { _snd.Hush(); _world = null; if (_view == null) return; var v = _view; _view = null; v.Running = false; _snd.Paused = false; _snd.StopSounds(); if (_content == v) _content = null; Controls.Remove(v); v.Dispose(); }
    private void Pause()
    {
        var g = _world; if (g == null || _view == null) return; _view.Running = false; var l = new List<Item> { I("Back to the game", Resume), I($"{g.Got} of {g.L.Total} noodles, {g.Hearts} hearts, {g.Lives} lives") };
        l.Add(Pace(() => g.Opt.Speed = Settings.Speeds[_set.Speed])); l.Add(HintItem(() => { if (!g.L.Training) g.Opt.Hints = _set.Hints; })); l.Add(Flag("Stop at edges", () => _set.EdgeHelp, x => g.Opt.EdgeHelp = _set.EdgeHelp = x)); l.AddRange(Volumes()); l.Add(I("How to play", () => Page("How to play", Guide.HowTo, Pause))); l.Add(I("Keys", () => Page("Keys", Guide.Keys, Pause))); l.Add(I("Start this level again", () => Confirm("Start this level again?", () => Play(g.L.Number), Pause))); l.Add(I("Quit to the main menu", () => Confirm("Quit this level? Noodles from this try will not be saved.", () => { EndGame(); Main(); }, Pause)));
        Menu("Paused", l, Resume, 0, "villain.jpg");
    }
    private void Done(World g, int n)
    {
        if (g.Phase == Phase.Lost) { Menu("The Noodle Snatcher got Kenzie this time. All nine lives are gone", new[] { I("Try again", () => Play(n)), I("Main menu", Main) }, Main, 0, "villain.jpg"); return; } if (n == 0) { Menu("Training complete! Kenzie is ready for Italy", new[] { I($"Play level {Math.Min(4, _pro.Beaten + 1)}", () => Play(Math.Min(4, _pro.Beaten + 1))), I("Do the training again", () => Play(0)), I("Main menu", Main) }, Main, 0, "face.jpg"); return; }
        bool all = g.Got >= g.L.Total, again = _pro.Of[n - 1] > 0, more = _pro.Keep(n, Math.Min(g.Got, g.L.Total), g.L.Total); _pro.Beaten = Math.Max(_pro.Beaten, n); try { Store.Save("progress", _pro); } catch { Announce("Your progress could not be saved."); } _snd.Play("purr");
        var l = new List<Item>(); if (n == 4 && !_pro.SeenEnding || _pro.Everything && !_pro.SeenBest) l.Add(I("See what happens next", () => Ending(Main))); else if (n < 4) l.Add(I($"On to level {n + 1}, {Level.Names[n]}", () => Play(n + 1)));
        l.Add(I($"{(all ? "Every noodle! " : "")}{g.Got} of {g.L.Total} noodles{(more && again ? ", a new best" : "")}. {g.Pounces} pounces, {g.Lives} {(g.Lives == 1 ? "life" : "lives")} left, {(int)(g.Time / 60)} minutes {(int)(g.Time % 60)} seconds")); l.Add(I($"In all, {_pro.Noodles} of {_pro.All(_set.Skill)} noodles saved")); if (n == 4 && l[0].Text().StartsWith("See") == false) l.Add(I("Choose a level", Levels)); l.Add(I(all ? "Play this level again" : "Play this level again for the noodles you missed", () => Play(n))); l.Add(I("Main menu", Main)); Menu($"You beat the Noodle Snatcher {g.L.Where}!", l, Main, 0, "face.jpg");
    }
    private void Ending(Action then)
    {
        bool best = _pro.Everything; _pro.SeenEnding = true; if (best) _pro.SeenBest = true; try { Store.Save("progress", _pro); } catch { } _snd.Scene("tuscany", "tuscany"); _snd.Play(best ? "win" : "purr"); int left = _pro.All(_set.Skill) - _pro.Noodles; Pages(best ? "The best ending" : "The end, for now", best ? Guide.Best : Guide.Ending.Append($"But {left} {(left == 1 ? "noodle is" : "noodles are")} still in his pot. Bring home every noodle from every level to save all the pasta."), "Main menu", then, best ? "cover.jpg" : "face.jpg");
    }

    // ------------------------------------------------------------------ learning
    private void Learn()
    {
        void Leave() { _snd.StopSounds(); Main(); } _snd.Scene("", ""); Menu("Learn the sounds. Press Enter to hear each one", Guide.Sounds.Select(s => new Item { Text = () => s.Name, Do = () => { _snd.StopSounds(); _snd.Hush(); _snd.Play(s.Sound, s.Pan, 1, s.Pitch); } }).Append(I("Back", Leave)), Leave, 0, "villain.jpg");
    }

    // ------------------------------------------------------------------ settings
    private void SaveSettings() { try { Store.Save("settings", _set); } catch { Announce("Your settings could not be saved."); } }
    private Item Cycle<T>(string name, IList<T> v, Func<T> get, Action<T> set, Func<T, string> say, Action? after = null) => new() { Text = () => $"{name}: {say(get())}", Adjust = d => { int i = v.IndexOf(get()); set(v[((i < 0 ? 0 : i) + d + v.Count) % v.Count]); after?.Invoke(); SaveSettings(); } };
    private Item Flag(string name, Func<bool> get, Action<bool> set) => Cycle(name, new[] { false, true }, get, set, b => b ? "on" : "off");
    private Item Num(string name, int lo, int hi, Func<int> get, Action<int> set, Action after) => new() { Text = () => $"{name}: {get()}", Adjust = d => { set(Math.Clamp(get() + d, lo, hi)); after(); SaveSettings(); } };
    private Item Pace(Action? after = null) => Cycle("Game speed", new[] { 0, 1, 2, 3, 4 }, () => _set.Speed, x => _set.Speed = x, x => new[] { "very slow", "slow", "normal", "quick", "very quick" }[x], after);
    private Item HintItem(Action? after = null) => Cycle("Spoken warnings", new[] { 0, 1, 2 }, () => _set.Hints, x => _set.Hints = x, x => new[] { "off, sounds only", "the first few times", "always" }[x], after);
    private IEnumerable<Item> Volumes() { void V(string p) { _snd.ApplyVolumes(); if (_world == null && p != "") _snd.Play(p); } return new[] { Num("Music volume", 0, 10, () => _set.MusicVolume, x => _set.MusicVolume = x, () => V("")), Num("Background sounds volume", 0, 10, () => _set.PlaceVolume, x => _set.PlaceVolume = x, () => V("")), Num("Warnings and noodles volume", 1, 10, () => _set.CueVolume, x => _set.CueVolume = x, () => V("now_jump")), Num("Effects volume", 0, 10, () => _set.EffectsVolume, x => _set.EffectsVolume = x, () => V("crunch")), Num("Voice volume", 1, 10, () => _set.VoiceVolume, x => _set.VoiceVolume = x, () => V("")) }; }
    private void Options()
    {
        var voices = _snd.Voices.Prepend("").ToArray(); string Auto(string x) => x == "" ? "automatic" : x; void Sample(Say k, string t) { _snd.ClearVoiceCache(); _snd.Hush(); _snd.Speak(t, k); }
        var l = new List<Item> { Difficulty(), Pace(), HintItem(), Flag("Stop at edges, so running never drops you in a gap", () => _set.EdgeHelp, x => _set.EdgeHelp = x), Flag("Run by himself. Tap an arrow to start, turn or stop", () => _set.AutoRun, x => _set.AutoRun = x), Flag("Kenzie's funny lines", () => _set.Quips, x => _set.Quips = x), Flag("Captions", () => _set.Captions, x => _set.Captions = x), Flag("Picture signs over hazards", () => _set.Signs, x => _set.Signs = x), Flag("High contrast picture", () => _set.Contrast, x => _set.Contrast = x), Flag("Screen shake", () => _set.Shake, x => _set.Shake = x), Cycle("Full screen", new[] { false, true }, () => _set.FullScreen, Full, b => b ? "on" : "off") };
        l.AddRange(Volumes()); l.Add(Num("Voice speed", -2, 8, () => _set.VoiceRate, x => _set.VoiceRate = x, () => Sample(Say.Story, "Kenzie loves uncooked noodles."))); l.Add(Cycle("Storyteller's voice", voices, () => _set.MainVoice, x => _set.MainVoice = x, Auto, () => Sample(Say.Story, "Kenzie loves uncooked noodles."))); l.Add(Cycle("Kenzie's voice", voices, () => _set.KenzieVoice, x => _set.KenzieVoice = x, Auto, () => Sample(Say.Kenzie, "Onions? Not in my pasta!"))); l.Add(Cycle("Noodle Snatcher's voice", voices, () => _set.SnatcherVoice, x => _set.SnatcherVoice = x, Auto, () => Sample(Say.Snatcher, "Those noodles are mine!")));
        l.Add(Flag("Read menus with the game's own voice too", () => _set.SelfVoice, x => _set.SelfVoice = x)); l.Add(I("Erase saved progress", () => Confirm("Erase your levels and noodles and start over?", () => { _pro.Beaten = 0; _pro.Best = new int[4]; _pro.Of = new int[4]; _pro.SeenEnding = _pro.SeenBest = false; try { Store.Save("progress", _pro); } catch { } Main(); }, Options))); l.Add(I("Back", Main)); Menu("Settings. Left and Right arrow change a setting", l, Main);
    }
}
