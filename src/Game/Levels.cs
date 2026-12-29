namespace KenziesPasta.Game;

/// <summary>One place in Italy, laid out left to right. One unit is one step, about the length of a cat.</summary>
public sealed class Level
{
    public int Number; public string Key = "", Name = "", Where = "", MobName = "", MobMany = "", CrateName = "", BeamName = ""; public string Intro = ""; public bool Training;
    public double End; public int BossHits = 3, Volley = 3; public string[] Attacks = { "roll", "fling" }; public string[] Lines = Array.Empty<string>();
    public readonly List<Gap> Gaps = new(); public readonly List<Crate> Crates = new(); public readonly List<Beam> Beams = new(); public readonly List<Shelf> Shelves = new(); public readonly List<Noodle> Noodles = new(); public readonly List<Mob> Mobs = new(); public readonly List<Yuck> Yucks = new(); public readonly List<Bell> Bells = new(); public readonly List<Ambush> Ambushes = new(); public readonly List<Sign> Signs = new();
    /// <summary>Noodles that belong to the level, not ones an onion shook loose.</summary>
    public int Total => Noodles.Count(n => !n.Dropped);
    /// <summary>Noodles needed for each of the four power ups.</summary>
    public int Need(int power) => (int)Math.Ceiling(Total * new[] { .4, .6, .8, 1.0 }[power]);

    // ---- building blocks: each one moves x along
    private double x = 6; private int _shape;
    private Level Go(double n) { x += n; return this; }
    private void Put(double at, double y) => Noodles.Add(new Noodle { X = at, Y = y, Shape = _shape++ % 4 });
    /// <summary>A row of noodles along the ground.</summary>
    private Level Row(int n = 3) { for (int i = 0; i < n; i++) Put(x + i * 1.6, .5); x += n * 1.6 + 1; return this; }
    /// <summary>A noodle that needs a jump.</summary>
    private Level High() { Put(x + 2, 2.25); x += 5; return this; }
    private Level Hole(double w = 2.8, bool noodle = false) { x += 5; Gaps.Add(new Gap { X0 = x, X1 = x + w }); if (noodle) Put(x + w / 2, 2.1); x += w + 2.5; return this; }
    /// <summary>A gap too wide to jump: hold the jump and glide, collecting noodles on the way down.</summary>
    private Level Wide(double w = 6.5, int noodles = 2) { x += 5; Gaps.Add(new Gap { X0 = x, X1 = x + w }); for (int i = 0; i < noodles; i++) { double k = (i + 1.0) / (noodles + 1); Put(x + w * k, 2.35 - w * k * .2); } x += w + 4; return this; }
    private Level Box(bool noodle = false) { x += 5; Crates.Add(new Crate { X = x }); if (noodle) Put(x, 2); x += 3.5; return this; }
    private Level Low(bool noodle = false) { x += 5; Beams.Add(new Beam { X0 = x, X1 = x + 2 }); if (noodle) Put(x + 1, .3); x += 5; return this; }
    private Level Foe(double range = 1) { x += 5; Mobs.Add(new Mob { X = x, Home = x, Range = range }); x += 4; return this; }
    private Level Shroom() { x += 4; Yucks.Add(new Yuck { X = x }); x += 4; return this; }
    private Level Onion() { x += 4; Yucks.Add(new Yuck { X = x, Onion = true }); x += 4; return this; }
    /// <summary>A shelf to jump up to, with noodles on it.</summary>
    private Level Up(int n = 2, bool yuck = false) { x += 3; double w = n * 1.6 + (yuck ? 4.6 : 1.2); Shelves.Add(new Shelf { X0 = x, X1 = x + w, Y = 1.6 }); for (int i = 0; i < n; i++) Put(x + 1 + i * 1.6, 2.1); if (yuck) Yucks.Add(new Yuck { X = x + w - 1, Y = 1.6, Onion = true }); x += w + 3; return this; }
    private Level Ring() { x += 2; Bells.Add(new Bell { X = x }); x += 3; return this; }
    private Level Trap() { x += 3; Ambushes.Add(new Ambush { X = x }); x += 14; return this; }
    private Level Tell(string t) { Signs.Add(new Sign { X = x, Text = t }); x += 3; return this; }
    private Level Finish() { x += 7; End = x; return this; }

    public static readonly string[] Keys = { "shop", "rome", "venice", "tuscany" };
    public static readonly string[] Names = { "The Pasta Shop", "The Colosseum", "A Venetian Canal", "A Tuscan Vineyard" };
    /// <summary>How many noodles each level holds. Harder games have more to find.</summary>
    private static readonly int[,] Wanted = { { 14, 14, 14 }, { 40, 60, 80 }, { 50, 75, 100 }, { 60, 90, 120 }, { 70, 105, 140 } };
    public static int Count(int n, Skill s) => Wanted[n, (int)s];

    /// <summary>One place in Italy with the right number of noodles for the difficulty.</summary>
    public static Level Make(int n, Skill skill = Skill.Cat) { var l = Plan(n); l.Fill(Count(n, skill)); return l; }

    /// <summary>Lays trails where Kenzie's jumps, glides and slides naturally take him, and along open ground, spread evenly through the level.</summary>
    private void Fill(int want)
    {
        var trails = new List<List<(double X, double Y)>>(); bool Free(double at, double y, double gap) => Noodles.All(n => Math.Abs(n.X - at) > gap || Math.Abs(n.Y - y) > 1.2);
        List<(double, double)> Arc(double from, params double[] ts) => ts.Select(t => (from + World.RunSpeed * t, World.JumpV * t - World.G / 2 * t * t + .45)).ToList();
        foreach (var g in Gaps) { double a = g.X0 - .55; if (!g.Wide) { trails.Add(Arc(a, .2, .42, .64)); continue; } var t = Arc(a, .24, .42); for (double s = .22; a + 2.1 + World.GlideSpeed * s < g.X1 - .3; s += .2) t.Add((a + 2.1 + World.GlideSpeed * s, 2.65 - World.GlideFall * s)); trails.Add(t); }
        foreach (var c in Crates) trails.Add(Arc(c.X - 2.1, .2, .42, .64)); foreach (var q in Yucks.Where(q => q.Y < 1)) trails.Add(Arc(q.X - 2.2, .25, .44, .63)); foreach (var b in Beams) trails.Add(new() { (b.X0 + .4, .3), (b.X1 - .4, .3), (b.X1 + .5, .3) }); foreach (var s in Shelves) trails.Add(Enumerable.Range(0, (int)((s.X1 - s.X0) / .8)).Select(i => (s.X0 + .5 + i * .8, s.Y + .5)).Where(p => !Yucks.Any(q => q.Y > 1 && Math.Abs(q.X - p.Item1) < 1.3)).ToList());
        bool Open(double at) => at < End - 2 && !Gaps.Any(g => at > g.X0 - 1 && at < g.X1 + 1) && !Crates.Any(c => Math.Abs(c.X - at) < 1.7) && !Beams.Any(b => at > b.X0 - 1 && at < b.X1 + 1) && !Mobs.Any(m => Math.Abs(m.Home - at) < m.Range + 1.2) && !Yucks.Any(q => q.Y < 1 && Math.Abs(q.X - at) < 1.7) && !Bells.Any(b => Math.Abs(b.X - at) < 1);
        var run = new List<(double, double)>(); for (double at = 5; at < End; at += 1.1) { if (Open(at)) run.Add((at, .5)); if (!Open(at) || run.Count == 5) { if (run.Count > 1) trails.Add(run); run = new(); if (Open(at)) at += 2.2; } }
        // take trails in an order that jumps around the level, so a smaller number is still spread from start to end
        var order = trails.OrderBy(t => t.Count == 0 ? 0 : t[0].X).ToList(); int n = order.Count, step = Enumerable.Range(Math.Max(1, (int)(n * .382)), n).First(k => Gcd(k, n) == 1);
        for (int i = 0, at = n / 2; i < n; i++, at = (at + step) % n) foreach (var (px, py) in order[at]) { if (Total >= want) goto done; if (Free(px, py, .7)) Put(px, py); }
        done: Noodles.Sort((a, b) => a.X.CompareTo(b.X));
    }
    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

    private static Level Plan(int n) => n switch
    {
        0 => new Level
        {
            Training = true, Key = "shop", Name = "Training Kitchen", Where = "in the practice kitchen", MobName = "meatball", MobMany = "meatballs", CrateName = "crate", BeamName = "hanging salami", BossHits = 2, Volley = 2, Attacks = new[] { "roll", "fling" }, Intro = "",
            Lines = new[] { "So, the little cat is practicing! Then I practice too!" }
        }
        .Tell("Welcome to the training kitchen. You are Kenzie, an orange tabby cat who loves crunchy, uncooked noodles. Hold Right arrow to run. That ringing sound ahead is a noodle. Run through it to grab it.").Row(3)
        .Tell("Lovely. A ringing sound that is higher in pitch is a noodle up in the air. Press Up arrow, or the Space bar, to jump and grab it.").High().High()
        .Tell("Next is a gap in the floor. You will hear two notes going down, then tick, tick, bing. Jump on the bing. If you miss it, Kenzie stops safely at the edge, and you can jump from there.").Hole().Hole(2.8, true)
        .Tell("This gap is wide. You will hear three notes going down. Jump on the bing and keep holding the jump key. Kenzie spreads his paws and glides. Let go to drop.").Wide()
        .Tell("Now a crate. It sounds like knocking on wood. Jump over it, on the bing.").Box()
        .Tell("Now something low. You will hear a swoosh from high to low. Press Down arrow on the zip to slide under it.").Low()
        .Tell("Here comes a meatball. It makes a squelchy, grumbling sound. Jump on the bing to pounce on it. You can also glide down onto it.").Foe(0)
        .Tell("Not everything is tasty. A deep, wobbling sound is a mushroom. A squeaky, sniffling sound is an onion. Kenzie hates both. Jump over them.").Shroom().Onion()
        .Tell("That bell is a checkpoint. If you run out of hearts, you come back to the last bell. Try the W key now and then, to hear what is ahead. Press C to count your noodles.").Ring()
        .Tell("Last lesson: the Noodle Snatcher. He is a grumpy chef in a giant colander hat. You can hear his pots and pans. When a pot rumbles along the ground, jump. When a pan whistles through the air, slide. When he is worn out you will hear him wobble. Then run at him and pounce on his hat.").Finish(),
        1 => new Level
        {
            Number = 1, Key = "shop", Name = Names[0], Where = "in a cozy pasta shop", MobName = "meatball", MobMany = "meatballs", CrateName = "pasta crate", BeamName = "hanging salami", BossHits = 3, Volley = 3, Attacks = new[] { "roll", "fling" },
            Intro = "Level one. The Pasta Shop. Kenzie has come all the way to Italy for crunchy, uncooked noodles. Dishes clatter, dough is rolling, and the shelves are full. But somebody else wants every last one.",
            Lines = new[] { "Mamma mia! A cat! In my pasta shop? Those noodles are mine!", "Into the pot with you, fuzzy thief!", "My noodles! Come back here!" }
        }
        .Row(3).Go(3).High().Hole().Row(2).Box().Foe(.6).Up(2).Low(true).Shroom().Ring()
        .Hole(2.8, true).Row(2).Foe(1).Box(true).Trap().Row(2).Onion().Wide(6, 2).Ring()
        .Low().Up(2).Foe(1).Hole(3).High().Box(true).Row(1).Finish(),
        2 => new Level
        {
            Number = 2, Key = "rome", Name = Names[1], Where = "at the Colosseum, in Rome", MobName = "pigeon", MobMany = "pigeons", CrateName = "stone block", BeamName = "broken column", BossHits = 3, Volley = 4, Attacks = new[] { "roll", "fling", "drop" },
            Intro = "Level two. The Colosseum, in Rome. Paws echo on ancient stone, and the crowd is long gone. Or is it? Mind the pigeons.",
            Lines = new[] { "Welcome to my arena, kitty! Two thousand years they waited for this!", "The crowd wants soup! Cat soup!", "This is Rome! Here, I am the emperor of noodles!" }
        }
        .Row(2).Hole(3, true).Foe(1).Low().Up(3).Box().Hole(3).Row(2).Onion().Foe(1.4).Ring()
        .Wide(6.5, 3).Box(true).Low(true).Shroom().Foe(1).Hole(3, true).Trap().Row(3).Ring()
        .Box().Foe(1.2).Up(3, true).Wide(7, 3).Low().High().Hole(3).Foe(1).Shroom().Row(2).Box(true).High().Finish(),
        3 => new Level
        {
            Number = 3, Key = "venice", Name = Names[2], Where = "on a canal, in Venice", MobName = "crab", MobMany = "crabs", CrateName = "barrel", BeamName = "low awning", BossHits = 4, Volley = 4, Attacks = new[] { "roll", "fling", "drop", "charge" },
            Intro = "Level three. A Venetian canal. Water laps at the docks and gondolas creak. Cats and water do not mix, so watch your step.",
            Lines = new[] { "Can you swim, little cat? No? What a pity!", "I will boil the whole canal if I have to!", "Everybody knows the best noodles belong to me!" }
        }
        .Row(2).Hole(3).Hole(3, true).Foe(1).Wide(7, 3).Low().Box().Up(3).Onion().Foe(1.4).Ring()
        .Hole(3, true).Low(true).Hole(3).Row(3).Shroom().Box(true).Trap().Wide(7.5, 3).Foe(1.2).Up(3, true).Ring()
        .Low().Hole(3, true).Box().Foe(1).Onion().Wide(7.5, 3).High().High().Low(true).Foe(1.4).Shroom().Hole(3, true).Row(3).Box(true).Row(3).Finish(),
        _ => new Level
        {
            Number = 4, Key = "tuscany", Name = Names[3], Where = "in a vineyard, in Tuscany", MobName = "goose", MobMany = "geese", CrateName = "hay bale", BeamName = "grape trellis", BossHits = 5, Volley = 5, Attacks = new[] { "roll", "fling", "drop", "charge" },
            Intro = "Level four. A Tuscan vineyard. Wind moves through the vines, quiet and open. The Noodle Snatcher is hiding his biggest pot here. This is the last stand.",
            Lines = new[] { "No more games! This is my biggest pot, and it has your name on it!", "You have been a very bad kitty!", "I have waited my whole life for this much pasta!" }
        }
        .Row(3).Foe(1.4).Hole(3, true).Box().Low().Up(3).Wide(7, 3).Onion().Foe(1).Hole(3).Shroom().Row(2).Ring()
        .Low(true).Box(true).Foe(1.4).Wide(8, 3).Hole(3, true).Trap().Up(3, true).Low().Foe(1.2).Row(3).Ring()
        .Shroom().Hole(3, true).Box().Trap().Wide(8, 3).High().Foe(1.4).Low(true).Onion().Up(3).Hole(3).Box(true).Ring()
        .Foe(1.2).Wide(7.5, 3).High().Low(true).Shroom().Hole(3, true).Row(2).High().Finish()
    };
}
