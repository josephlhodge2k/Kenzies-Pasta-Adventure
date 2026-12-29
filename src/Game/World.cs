namespace KenziesPasta.Game;

/// <summary>Kenzie running through one level: movement, bumps, noodles and creatures. World.Cues.cs is what you hear
/// before each hazard, World.Boss.cs is the Noodle Snatcher and World.Talk.cs is what everybody says.</summary>
public sealed partial class World
{
    // One unit is one step. A plain jump rises 2.2 and covers 4.2; holding the jump glides for up to 12.
    public const double RunSpeed = 5, SlideSpeed = 6.5, GlideSpeed = 6, JumpV = 10.5, G = 25, GlideFall = 1.3, SlideTime = .8, HalfWidth = .4, Tall = .9, Low = .5;
    public readonly Level L; public readonly Options Opt; private readonly IGameAudio _a; private readonly Random _r;
    public double X = 2, Y, VX, VY, Time; public int Face = 1; public bool OnGround = true, Gliding; public double Sliding, HurtFor, Woozy, Teary, Safe = 2; public Move Move;
    public int Got, Hearts, MaxHearts, Lives = 9, Pounces; public Phase Phase = Phase.Running; public double BellX = 2; public bool Holding;
    public readonly List<Shot> Shots = new(); public readonly List<Puff> Puffs = new(); public double Shake; public string Caption = ""; public Say CaptionWho; public double CaptionFor;
    private double _coyote, _step, _loose, _auto = 1; private bool _wasWant; private int _crunch; private double _crunchAt; private double _skid, _bonk;
    public event Action? Ended, BossStarted;

    public World(Level l, Options opt, IGameAudio audio)
    {
        L = l; Opt = opt; _a = audio; _r = new Random(opt.Seed); MaxHearts = Hearts = opt.Skill switch { Skill.Kitten => 6, Skill.Cat => 4, _ => 3 }; if (L.Intro != "") { Story($"{L.Intro} There are {L.Total} noodles to find."); Holding = true; }
    }

    // ------------------------------------------------------------------ the ground
    public Gap? GapAt(double x, double slack = .25) => InBoss ? null : L.Gaps.FirstOrDefault(g => x > g.X0 + slack && x < g.X1 - slack);
    /// <summary>The highest thing under x that Kenzie, coming from height 'from', would land on.</summary>
    private double Floor(double x, double from)
    {
        double f = GapAt(x) == null ? 0 : -99; if (InBoss) return 0;
        foreach (var c in L.Crates) if (Math.Abs(x - c.X) < c.W / 2 + .25 && from >= c.H - .12) f = Math.Max(f, c.H);
        foreach (var s in L.Shelves) if (x > s.X0 - .25 && x < s.X1 + .25 && from >= s.Y - .02) f = Math.Max(f, s.Y); return f;
    }
    private double Height => Sliding > 0 ? Low : Tall;
    private bool UnderBeam(double x) => !InBoss && L.Beams.Any(b => x + HalfWidth > b.X0 && x - HalfWidth < b.X1);

    // ------------------------------------------------------------------ one tick
    public void Tick(double dt, Input k)
    {
        if (Phase is Phase.Won or Phase.Lost) return; dt *= Opt.Speed;
        Time += dt; Answer(k); foreach (var p in Puffs) { p.T += dt; p.X += p.VX * dt; p.Y += p.VY * dt; p.VY -= 4 * dt; } Puffs.RemoveAll(p => p.T > p.Life); Shake = Math.Max(0, Shake - dt * 2); CaptionFor -= dt;
        // lessons and the story hold the world still until they are finished, or you press Enter
        if (Holding) { if (_a.Talking && !k.Pressed.Contains(Key.Enter)) { Ambient(); return; } Holding = false; CaptionFor = Math.Min(CaptionFor, .4); }
        if (!InBoss) foreach (var s in L.Signs) if (!s.Read && X >= s.X && OnGround) { s.Read = true; Story(s.Text); Holding = true; Move = Move.Idle; VX = 0; return; }
        Steer(dt, k); Fall(dt, k); Collect(dt); Creatures(dt); Snatcher(dt, k); Cues(dt); Ambient();
        HurtFor = Math.Max(0, HurtFor - dt); if (Woozy > 0 && (Woozy -= dt) <= 0) { _a.Woozy = 0; Kenzie(Pick(OverMushroom)); } if (Teary > 0 && (Teary -= dt) <= 0) Kenzie(Pick(OverOnion)); _skid -= dt; _bonk -= dt;
        Move = _stun > 0 ? Move.Hurt : !OnGround ? Gliding ? Move.Glide : VY > 0 ? Move.Jump : Move.Fall : Sliding > 0 ? Move.Slide : Math.Abs(VX) > .1 ? Move.Run : Move.Idle;
    }

    private double _stun, _push;
    private void Steer(double dt, Input k)
    {
        int want = (k.Right ? 1 : 0) - (k.Left ? 1 : 0); if (Opt.AutoRun) { if (want != 0 && !_wasWant) _auto = _auto == want ? 0 : want; _wasWant = want != 0; want = InBoss || AmbushOn ? want : (int)_auto; }
        if (_stun > 0) { _stun -= dt; Walk(_push * dt); return; }
        if (Sliding <= 0) { if (want != 0) Face = want; else if ((InBoss || AmbushOn) && Boss != Mood.Away) Face = X > BossX ? -1 : 1; } // standing still in a fight, he watches the Snatcher
        if (k.DownHit && Sliding <= 0) { if (OnGround) { Sliding = SlideTime; _a.Play("slide"); } else if (Gliding || VY < 4) { VY = Math.Min(VY, -6); Gliding = false; } }
        if (Sliding > 0) { Sliding -= dt; if (Sliding <= 0 && (UnderBeam(X) || k.Down)) Sliding = .02; if (!OnGround && Sliding < .3) Sliding = 0; }
        bool flat = Sliding > 0, crouch = flat && want == 0 && Sliding <= .03 && !UnderBeam(X); double v = flat ? crouch ? 0 : (want != 0 || UnderBeam(X) || Sliding > .03 ? SlideSpeed * Face : 0) : want * (Gliding ? GlideSpeed : RunSpeed); if (Woozy > 0) v *= .6;
        VX = v; if (v != 0) Walk(v * dt);
        if (OnGround && !flat && VX != 0 && (_step += Math.Abs(VX) * dt) > 1.15) { _step = 0; _paw = !_paw; _a.Play("paw_" + L.Key, _paw ? -.08 : .08, .5, .94 + _r.NextDouble() * .12); }
    }
    private bool _paw;

    /// <summary>Moves sideways, stopping at anything solid.</summary>
    private void Walk(double dx)
    {
        double to = X + dx; int d = Math.Sign(dx); if (d == 0) return;
        if (InBoss || AmbushOn) { to = Math.Clamp(to, ArenaL + .6, ArenaR - .6); X = to; return; }
        to = Math.Clamp(to, .6, L.End);
        foreach (var c in L.Crates) if (Y < c.H - .12 && Math.Abs(to - c.X) < c.W / 2 + HalfWidth - .05 && Math.Abs(to - c.X) < Math.Abs(X - c.X)) { to = X; Bonk(d); }
        foreach (var b in L.Beams) if (Y + Height > Beam.Bottom && to + HalfWidth > b.X0 && to - HalfWidth < b.X1 && Math.Abs(to - (b.X0 + b.X1) / 2) < Math.Abs(X - (b.X0 + b.X1) / 2)) { to = X; Bonk(d); }
        if (Y < 0) foreach (var g in L.Gaps) if (X > g.X0 && X < g.X1) to = Math.Clamp(to, g.X0 + .3, g.X1 - .3);
        if (Opt.EdgeHelp && OnGround && Y < .05 && _stun <= 0 && GapAt(to) != null && GapAt(X) == null) { to = X; VX = 0; if (_skid <= 0) { _a.Play("skid", d * .3); Word("Edge", Hazard.Gap); } _skid = .5; if (Sliding > 0) Sliding = .01; }
        X = to;
    }
    private void Bonk(int d) { VX = 0; if (_bonk <= 0) _a.Play("bonk", d * .4); _bonk = .6; }

    private void Fall(double dt, Input k)
    {
        _coyote = OnGround ? .13 : _coyote - dt; _loose = k.JumpHit ? .14 : _loose - dt;
        if (_loose > 0 && _coyote > 0 && _stun <= 0 && !(Sliding > 0 && UnderBeam(X))) { _loose = _coyote = 0; VY = JumpV; OnGround = false; Sliding = 0; _a.Play("jump"); }
        if (OnGround) { double f = Floor(X, Y + .05); if (f < Y - .05) { OnGround = false; VY = 0; } else { if (Y < .05 && GapAt(X, -.6) == null) Safe = X; return; } }
        bool was = Gliding; VY -= G * dt; Gliding = k.Jump && VY < 0 && Y > 0 && _stun <= 0 && Sliding <= 0; if (Gliding) { VY = Math.Max(VY, -GlideFall); if (!was) _a.Play("glide_open"); }
        double from = Y; Y += VY * dt; if (VY <= 0) { double f = Floor(X, from); if (f > -50 && Y <= f) { Land(f, -VY); return; } }
        if (Y < 0)
        {
            var g = L.Gaps.FirstOrDefault(q => X > q.X0 && X < q.X1); if (g != null && Y > -.55 && (X > g.X1 - .75 && VX > 0 || X < g.X0 + .75 && VX < 0)) { X = VX > 0 ? g.X1 + .1 : g.X0 - .1; _a.Play("scramble"); Land(0, 0); return; }
            if (Y < -2.4) Fell();
        }
    }
    private void Land(double y, double speed) { Y = y; VY = 0; OnGround = true; Gliding = false; _a.Play(y > .5 ? "land_high" : "land_" + L.Key, 0, Math.Clamp(.35 + speed / 14, .35, 1)); if (speed > 5) Burst("dust", X, Y, 4); }

    private void Fell()
    {
        _a.Play(L.Key == "venice" ? "splash" : "fall"); var g = L.Gaps.OrderBy(q => Math.Abs((q.X0 + q.X1) / 2 - X)).First(); X = Safe < g.X0 ? g.X0 - 1.6 : g.X1 + 1.6; Y = 0; VY = 0; OnGround = true; Gliding = false; Sliding = 0; HurtFor = 1.5; ResetCues(); Hurt(L.Key == "venice" ? FellWet : FellIn, true);
    }

    // ------------------------------------------------------------------ hearts and lives
    private void Hurt(string[] lines, bool safe = false, double push = 0)
    {
        if (!safe && HurtFor > 0) return; if (Shield > 0 && InBoss) { Shield--; _a.Play("shield"); HurtFor = 1.2; Burst("spark", X, Y + .5, 8); Call(Shield > 0 ? "Shield! One block left." : "Shield! That was the last one."); return; }
        Hearts--; HurtFor = 1.6; Shake = Opt.Skill == Skill.Kitten ? .3 : .6; if (!safe) { _a.Play("hurt"); _stun = .3; _push = push * 5; Gliding = false; } _a.Play("yowl"); Burst("star", X, Y + .6, 5); _crunch = 0;
        if (Hearts > 0) { Kenzie(Pick(lines)); if (Hearts == 1) Call("One heart left."); else if (Opt.Hints > 0) Call($"{Hearts} hearts."); return; }
        Lives--; _a.Play("life"); Shots.Clear(); if (Lives <= 0) { Phase = Phase.Lost; _a.Woozy = 0; Ended?.Invoke(); return; }
        Hearts = MaxHearts; Woozy = Teary = 0; _a.Woozy = 0; _stun = 0; if (AmbushOn) EndAmbush(false);
        if (InBoss) { X = ArenaL + 2; Y = 0; ResetBoss(); Call($"{Lives} {(Lives == 1 ? "life" : "lives")} left. Back into the fight."); }
        else { X = BellX; Y = 0; VY = 0; OnGround = true; Safe = X; ResetCues(); Call($"{Lives} {(Lives == 1 ? "life" : "lives")} left. Back to the {(BellX > 3 ? "last bell" : "start")}."); }
    }

    // ------------------------------------------------------------------ noodles and yucky things
    public IEnumerable<Noodle> Left => L.Noodles.Where(n => !n.Got);
    private void Collect(double dt)
    {
        if (InBoss) return;
        foreach (var n in L.Noodles)
        {
            n.Age += dt; if (n.Got || n.Dropped && n.Age < .5 || Math.Abs(n.X - X) > .75 || Y > n.Y + .4 || Y + Height < n.Y - .4) continue;
            n.Got = true; if (n.Dropped) L.Noodles.RemoveAll(q => q == n); Got++; _crunch = Time - _crunchAt < 2.5 ? Math.Min(_crunch + 1, 12) : 0; _crunchAt = Time;
            _a.Play("crunch", 0, .8, .95 + _r.NextDouble() * .1); _a.Play("chime", 0, .7, Math.Pow(2, new[] { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16, 17, 19, 21 }[_crunch] / 12.0)); Burst("spark", n.X, n.Y, 6); Puffs.Add(new Puff { X = n.X, Y = n.Y + .4, VY = 2.4, Life = .8, Kind = "text", Text = $"{Got}" }); Counted(); break;
        }
        foreach (var y in L.Yucks)
        {
            if (y.Sleep > 0) y.Sleep -= dt; if (y.Sleep > 0 || HurtFor > 0 || Math.Abs(y.X - X) > .7 || Y > y.Y + .65 || Y + Height < y.Y) continue; y.Sleep = 4; HurtFor = .8; _crunch = 0;
            if (y.Onion) { Teary = 2.6; _a.Play("onion_hit"); _a.Play("cry"); Drop(Math.Min(2, Got)); Disgust(true); }
            else { Woozy = 3.2; _a.Woozy = 1; _a.Play("mushroom_hit"); Disgust(false); }
            Burst("yuck", X, Y + .8, 6);
        }
    }
    /// <summary>Shakes loose noodles that roll back onto safe ground close behind.</summary>
    private void Drop(int n)
    {
        for (int i = 0; i < n; i++)
        {
            Got--; double at = X - Face * (1.8 + i * 1.3); for (int t = 0; t < 40 && (GapAt(at, -.9) != null || L.Crates.Any(c => Math.Abs(c.X - at) < 1.4) || L.Beams.Any(b => at > b.X0 - .8 && at < b.X1 + .8) || L.Yucks.Any(q => Math.Abs(q.X - at) < 1.1)); t++) at -= Face * .5;
            L.Noodles.Add(new Noodle { X = Math.Clamp(at, 1, L.End - 1), Y = .5, Shape = i, Dropped = true });
        }
    }
    private void Burst(string kind, double x, double y, int n) { for (int i = 0; i < n; i++) Puffs.Add(new Puff { X = x, Y = y, Kind = kind, VX = (_r.NextDouble() - .5) * 5, VY = 1 + _r.NextDouble() * 3, Life = .4 + _r.NextDouble() * .4 }); }

    // ------------------------------------------------------------------ creatures
    /// <summary>How close counts as landing on something.</summary>
    private double Magnet => Opt.Skill switch { Skill.Kitten => 1.5, Skill.Cat => 1.15, _ => .85 };
    private void Creatures(double dt)
    {
        foreach (var m in L.Mobs)
        {
            if (m.Out) { m.OutFor += dt; continue; } m.X += m.V * dt; if (m.Range > 0 && Math.Abs(m.X - m.Home) > m.Range) { m.V = -Math.Sign(m.X - m.Home) * Math.Abs(m.V); m.X = m.Home + Math.Sign(m.X - m.Home) * m.Range; } if (m.Range == 0) m.X = m.Home; if (InBoss) continue;
            double d = Math.Abs(m.X - X); if (VY < 0 && !OnGround && Y < 1.15 && Y > .05 && d < Magnet) { m.Out = true; Pounces++; VY = 7.5; Y = Math.Max(Y, .8); _a.Play("pounce"); _a.Play("squash_" + L.Key); Burst("star", m.X, .8, 7); Shake = .15; if (Pounces % 3 == 1) Kenzie(Pick(Pounced)); break; }
            if (d < .75 && Y < .65 && HurtFor <= 0 && VY <= 0) { Hurt(Bumped, false, Math.Sign(X - m.X)); break; }
        }
        foreach (var b in L.Bells) if (!b.Rung && X >= b.X && !InBoss) { b.Rung = true; BellX = b.X; _a.Play("bell"); if (Hearts < MaxHearts) Hearts++; Burst("spark", b.X, 1.5, 10); Call("Checkpoint."); }
        if (!InBoss && Phase == Phase.Running && X >= L.End - .1 && OnGround) { Phase = Phase.AtDoor; AtDoor(); } else if (Phase == Phase.AtDoor && X < L.End - 3) Phase = Phase.Running;
    }
}
