namespace KenziesPasta.Game;

/// <summary>The Noodle Snatcher. He rolls pots (jump), flings pans (slide), drops pots from above (move) and charges (jump),
/// then has to catch his breath. That is the time to pounce on his hat.</summary>
public sealed partial class World
{
    public enum Mood { Away, Talk, Rest, Aim, Throw, Raise, Charge, Dizzy, Hurt, Swap, Laugh, Beaten }
    public bool InBoss => Phase is Phase.Boss or Phase.Won || Phase == Phase.Lost && _bossDone; private bool _bossDone;
    public bool AmbushOn { get; private set; } private Ambush? _trap;
    public double BossX, ArenaL, ArenaR; public Mood Boss = Mood.Away; public int BossHearts, BossMax; public string Attack = ""; public double MoodFor; public int BossFace = -1;
    public int Shield, Blasts; public bool Fury; public readonly List<int> Powers = new();
    private int _thrown; private double _chargeTo; private int _chargeTicks; private readonly Queue<string> _plan = new();
    public static readonly string[] PowerNames = { "Spaghetti Strength", "Penne Shield", "Fusilli Fury", "Macaroni Blast" };
    public static readonly string[] PowerText = { "two extra hearts", "it blocks two hits", "your pounces hit twice as hard", "press F to throw a noodle and make him dizzy, three times" };
    private double Pace => Opt.Skill switch { Skill.Kitten => .78, Skill.Cat => 1, _ => 1.18 };

    private void EnterBoss()
    {
        Phase = Phase.Boss; _bossDone = true; BossStarted?.Invoke(); ArenaL = L.End + 10; ArenaR = ArenaL + 14; X = ArenaL + 2.5; Y = 0; VY = 0; OnGround = true; Sliding = 0; Face = 1; Woozy = Teary = 0; _a.Woozy = 0; Shots.Clear(); _a.Play("door");
        foreach (int p in Powers) { if (p == 0) MaxHearts += 2; if (p == 1) Shield = 2; if (p == 2) Fury = true; if (p == 3) Blasts = 3; } Hearts = MaxHearts; BossMax = BossHearts = L.BossHits; BossX = ArenaR - 1.5; BossFace = -1; Set(Mood.Talk, .5); Snatch(L.Lines[0]);
        if (Powers.Count > 0) Story($"Boss fight! Power ups: {string.Join(", ", Powers.Select(p => $"{PowerNames[p]}, {PowerText[p]}"))}."); else Story("Boss fight! No power ups this time, just claws."); if (L.Number <= 1) Story("Jump the pots, slide under the pans, and pounce when he wobbles."); Holding = true;
    }
    private void ResetBoss() { Shots.Clear(); if (Opt.Skill == Skill.Tiger) BossHearts = BossMax; BossX = ArenaR - 1.5; BossFace = -1; _plan.Clear(); _thrown = 0; Set(Mood.Rest, 2); foreach (int p in Powers) if (p == 1) Shield = 2; HurtFor = 1.5; }
    private void Set(Mood m, double t) { Boss = m; MoodFor = t; }
    private int Toward => X > BossX ? 1 : -1;

    private void Snatcher(double dt, Input k)
    {
        if (!InBoss && !AmbushOn)
        {
            foreach (var a in L.Ambushes) if (!a.Done && X > a.X && X < a.X + 6 && OnGround) { _trap = a; AmbushOn = true; ArenaL = a.X - 3; ArenaR = a.X + 11; BossX = ArenaR - 1.5; BossFace = -1; _thrown = 0; _plan.Clear(); Shots.Clear(); Set(Mood.Talk, .3); Snatch(L.Lines[1 + L.Ambushes.IndexOf(a) % Math.Max(1, L.Lines.Length - 1)]); _a.Play("crash", .8); Holding = true; return; }
            if (Boss == Mood.Away || _trap == null) return; BossX += 9 * dt; if ((MoodFor -= dt) <= 0) { Boss = Mood.Away; _trap = null; } return;
        }
        if (Boss == Mood.Away) return; MoodFor -= dt; bool dizzy = Boss == Mood.Dizzy;
        if (Boss is not (Mood.Beaten or Mood.Charge)) _a.Loop("boss", dizzy ? "dizzy" : "clatter", Pan(BossX - X), dizzy ? .9 : Boss == Mood.Rest ? .5 : .3, 1);
        switch (Boss)
        {
            case Mood.Talk or Mood.Laugh: if (MoodFor <= 0) Set(Mood.Rest, .7 / Pace); break;
            case Mood.Rest: BossFace = Toward; if (MoodFor <= 0) Begin(); break;
            case Mood.Aim:
                if (MoodFor > 0) break; if (Attack == "charge") { Set(Mood.Charge, 9); _chargeTo = BossX > (ArenaL + ArenaR) / 2 ? ArenaL + 1.5 : ArenaR - 1.5; BossFace = Math.Sign(_chargeTo - BossX); _chargeTicks = 0; break; }
                _a.Play("throw", Pan(BossX - X)); Shots.Add(new Shot { Kind = Attack == "roll" ? "pot" : "pan", X = BossX + Toward * .9, Y = Attack == "roll" ? 0 : .78, V = Toward * (Attack == "roll" ? 6 : 7) * Pace }); Set(Mood.Throw, .5); break;
            case Mood.Raise: if (MoodFor <= 0) After(); break;
            case Mood.Throw: if (MoodFor <= 0 && !Shots.Any(s => !s.Gone && !s.Mine)) After(); break;
            case Mood.Charge:
                double v = 7 * Pace; BossX += BossFace * v * dt; _a.Loop("boss", "charge", Pan(BossX - X), 1, 1.05); double ahead = (X - BossX) * BossFace - 1.1, close = v + (VX * BossFace < 0 ? Math.Abs(VX) : 0);
                Count(ref _chargeTicks, ahead / close, "now_jump", BossX); if (Math.Abs(BossX - X) < 1.05 && Y < 1.1) Hurt(Bumped, false, -Math.Sign(BossX - X));
                if ((_chargeTo - BossX) * BossFace <= 0) { BossX = _chargeTo; _a.Play("crash", Pan(BossX - X), .6); BossFace = -BossFace; After(); } break;
            case Mood.Dizzy:
                double near = Math.Abs(BossX - X); if (near < 2.2 && OnGround && _dizzyTicks < 3) { _dizzyTicks = 3; _a.Play("now_jump"); } else if (near < 9 && OnGround && VX * (BossX - X) > 0) Count(ref _dizzyTicks, (near - 2.9) / RunSpeed, "now_jump", BossX);
                if (VY < 0 && !OnGround && Y > .3 && Y < 2 && near < Magnet + .7) { Whack(); break; } if (MoodFor <= 0) { Snatch(Pick(Recovered)); Set(Mood.Laugh, .8); } break;
            case Mood.Hurt: if (MoodFor > 0) break; if (BossHearts <= 0) { Beat(); break; } _chargeTo = BossX > (ArenaL + ArenaR) / 2 ? ArenaL + 1.5 : ArenaR - 1.5; BossFace = Math.Sign(_chargeTo - BossX); Set(Mood.Swap, 5); break;
            case Mood.Swap: HurtFor = Math.Max(HurtFor, .1); BossX += BossFace * 9 * dt; if ((_chargeTo - BossX) * BossFace <= 0) { BossX = _chargeTo; Set(Mood.Rest, 1 / Pace); } break;
            case Mood.Beaten: if (MoodFor <= 0 && !_a.Talking) { Phase = Phase.Won; Ended?.Invoke(); } break;
        }
        Fly(dt); if (k.Pressed.Contains(Key.Noodle)) Blast();
    }
    private int _dizzyTicks;

    /// <summary>Picks the next move and gives it away: a low clang for a roll, a high ting for a pan, a slide whistle for a drop, stamping for a charge.</summary>
    private void Begin()
    {
        if (_plan.Count == 0) { int n = AmbushOn ? 3 : L.Volley; string last = ""; for (int i = 0; i < n; i++) { string a; do a = L.Attacks[_r.Next(AmbushOn ? 2 : L.Attacks.Length)]; while (a == last && _r.NextDouble() < .6 || a == "charge" && _plan.Contains("charge")); _plan.Enqueue(last = a); } if (!AmbushOn && BossHearts == BossMax && _thrown == 0) { _plan.Clear(); foreach (var a in L.Attacks) _plan.Enqueue(a); while (_plan.Count < n) _plan.Enqueue("roll"); } }
        // never throw something at a cat who is too close to hear it coming: shove him back first, which does not hurt
        if (Math.Abs(BossX - X) < 5 && _plan.Peek() != "drop") { int to = BossX > (ArenaL + ArenaR) / 2 ? -1 : 1; _push = to * (6.5 - (X - BossX) * to) / .5; _stun = .5; Sliding = 0; HurtFor = Math.Max(HurtFor, .5); _a.Play("shove", Pan(BossX - X)); Set(Mood.Rest, .8 / Pace); return; }
        Attack = _plan.Dequeue(); _thrown++; _a.Play("aim_" + Attack, Pan(BossX - X)); Word(Attack switch { "roll" => "Pot, jump", "fling" => "Pan, slide", "drop" => "Look out above, move", _ => "He's charging, jump" }, Attack switch { "roll" => Hazard.Crate, "fling" => Hazard.Beam, "drop" => Hazard.Gap, _ => Hazard.Mob });
        if (Attack == "drop") { Shots.Add(new Shot { Kind = "drop", X = X, Y = 9, T = 0, Land = 1.35 / Pace }); Set(Mood.Raise, 1.8 / Pace); } else Set(Mood.Aim, (Attack == "charge" ? 1 : .75) / Pace);
    }
    private void After()
    {
        if (_plan.Count > 0) { Set(Mood.Rest, .55 / Pace); return; } if (AmbushOn) { EndAmbush(true); return; }
        Dizzy();
    }
    private void Dizzy() { _dizzyTicks = 0; Set(Mood.Dizzy, Opt.Skill switch { Skill.Kitten => 7, Skill.Cat => 5, _ => 3.8 }); _a.Play("wobble", Pan(BossX - X)); Shout("Now! Pounce!"); }
    private void EndAmbush(bool won)
    {
        AmbushOn = false; Shots.Clear(); if (_trap == null) return; if (!won) { Boss = Mood.Away; _trap = null; return; } _trap.Done = true; BossFace = 1; Set(Mood.Swap, 2.5); Snatch(Pick(Fled)); _a.Play("flee", .6); if (Hearts < MaxHearts) { Hearts++; _a.Play("heart"); Call("He ran off and dropped a heart."); } else Call("He ran off.");
    }

    /// <summary>Tick, tick, bing for things that come to Kenzie, by the time left until they arrive.</summary>
    private void Count(ref int done, double secs, string now, double from) { int due = secs <= .44 ? 3 : secs <= .74 ? 2 : secs <= 1.04 ? 1 : 0; if (due <= done || secs < 0) return; done = due; _a.Play(due < 3 ? "tick" : now, Pan(from - X) * .5, due < 3 ? .7 : 1); }
    private void Fly(double dt)
    {
        foreach (var s in Shots.ToArray())
        {
            if (s.Gone) continue; s.T += dt;
            if (s.Kind == "drop")
            {
                double k = s.T / s.Land; s.Y = 9 * (1 - k * k); _a.Loop("drop", "whistle", Pan((s.X - X) * 2), .7, 1.7 - k); if (k < 1) continue; s.Gone = true; s.Y = 0; _a.Play("crash", Pan(s.X - X)); Shake = .3; Burst("dust", s.X, .2, 8); if (Math.Abs(s.X - X) < 1.05 && Y < 1.4) Hurt(Potted, false, X >= s.X ? 1 : -1); continue;
            }
            s.X += s.V * dt; if (s.X < ArenaL - 1 || s.X > ArenaR + 1) { s.Gone = true; if (!s.Mine) _a.Play("crash", Pan(s.X - X), .4); continue; }
            if (s.Mine) { _a.Loop("mine", "whistle", Pan(s.X - X), .4, 1.8); if (Math.Abs(s.X - BossX) < .9) { s.Gone = true; _a.Play("bong", Pan(BossX - X)); _plan.Clear(); Shots.RemoveAll(q => q != s && !q.Mine); Dizzy(); return; } continue; }
            bool pot = s.Kind == "pot"; _a.Loop("shot" + s.GetHashCode(), pot ? "rumble" : "whirl", Pan(s.X - X), 1 - Math.Min(.7, Math.Abs(s.X - X) / 16), 1); double ahead = (X - s.X) * Math.Sign(s.V) - .6, close = Math.Abs(s.V) + (VX * s.V < 0 ? Math.Abs(VX) : 0) - (VX * s.V > 0 ? Math.Abs(VX) : 0);
            if (close > .5) Count(ref s.Ticks, ahead / close, pot ? "now_jump" : "now_slide", s.X); if (Math.Abs(s.X - X) < .72 && (pot ? Y < .75 : Y + Height > s.Y && Y < s.Y + .8)) { if (HurtFor <= 0) s.Gone = true; Hurt(Potted, false, Math.Sign(s.V)); if (Shots.Count == 0) return; }
        }
        Shots.RemoveAll(s => s.Gone);
    }
    private void Whack()
    {
        BossHearts -= Fury ? 2 : 1; VY = 8; HurtFor = 1.4; _a.Play("bong", Pan(BossX - X)); _a.Play("pounce"); Shake = .4; Burst("star", BossX, 1.8, 14); _plan.Clear(); Shots.Clear(); Set(Mood.Hurt, 1.3);
        if (BossHearts > 0) { Kenzie(Pick(HitHim)); Snatch(Pick(Ouch)); Call($"{BossHearts} more {(BossHearts == 1 ? "hit" : "hits")}."); }
    }
    private void Blast()
    {
        if (!InBoss || Boss is Mood.Talk or Mood.Dizzy or Mood.Hurt or Mood.Swap or Mood.Beaten || Shots.Any(s => s.Mine)) { if (InBoss && Blasts == 0) _a.Play("nope"); return; } if (Blasts <= 0) { _a.Play("nope"); Call("No Macaroni Blasts."); return; }
        Blasts--; Face = -Toward; Shots.Add(new Shot { Kind = "noodle", Mine = true, X = X, Y = .8, V = -Toward * 12 }); _a.Play("blast"); Call($"{Blasts} left.");
    }
    private void Beat() { Set(Mood.Beaten, 2.5); _a.Play("crash", Pan(BossX - X)); _a.Play("win"); Burst("star", BossX, 2, 24); Snatch(Pick(Lost)); Kenzie(Pick(WonIt)); }
}
