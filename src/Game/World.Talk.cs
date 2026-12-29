namespace KenziesPasta.Game;

/// <summary>What everybody says, and the answers to the question keys.</summary>
public sealed partial class World
{
    // Kenzie
    private static readonly string[] HitOnion = { "Waah! My eyes! My beautiful eyes!", "Boo hoo hoo! It's so oniony!", "Sniff. I'm not crying. You're crying!" };
    private static readonly string[] OverOnion = { "Onions? Not in my pasta!", "No more tears! Back to the noodles!", "Dry eyes, sharp claws, let's go!", "That onion picked the wrong kitty!" };
    private static readonly string[] HitMushroom = { "Whoa. Why is Italy spinning?", "Bleh! Mushroom! Everything is wobbly!", "Ooh. Two of everything. Even noodles!" };
    private static readonly string[] OverMushroom = { "Mushrooms? There's not mush room in my tummy for those!", "And, I'm back! Paws on the ground!", "Phew. Plain noodles only, please!" };
    private static readonly string[] Pounced = { "Pounce first, noodles later!", "Boop!", "Too slow!", "Nine lives, zero mercy!" };
    private static readonly string[] Bumped = { "Hey! Watch the fur!", "Ow! Rude!", "Not the whiskers!" };
    private static readonly string[] FellIn = { "I meant to do that!", "Cats always land on their feet. Usually.", "Ow. Who put that there?" };
    private static readonly string[] FellWet = { "Wet! Wet! Wet! I hate wet!", "I am a cat, not a fish!", "Do not tell anyone about that." };
    private static readonly string[] Potted = { "I'm a cat, not a casserole!", "Hey! No cats in the pot!", "That's going to leave a dent!" };
    private static readonly string[] HitHim = { "Nice hat! Thanks for the landing pad!", "Bong! Right on the noodle!", "Al dente that!" };
    private static readonly string[] WonIt = { "Nobody snatches Kenzie's noodles!", "Purrfect! Now, who's hungry?", "You can't stop this kitty from getting his ziti!" };
    private static readonly string[] Milestone = { "Mmm, crunchy!", "Uncooked and unbeatable!", "Pasta la vista, baby!" };
    // The Noodle Snatcher
    private static readonly string[] Ouch = { "Ow! My beautiful colander!", "Oof! Get off my hat!", "Aye! My head is ringing!" };
    private static readonly string[] Recovered = { "Ha! Too slow, whiskers!", "I feel better now. You will not!", "Missed your chance, kitty!" };
    private static readonly string[] Fled = { "Bah! I have a pot on the stove!", "This is not over, fuzzball!", "You were lucky, cat!" };
    private static readonly string[] Lost = { "No! My noodles! My lovely noodles!", "Curse you, crunchy cat!", "I should have opened a pizza place!" };

    private string Pick(string[] a) => a[_r.Next(a.Length)];
    private void Show(string t, Say who) { Caption = t; CaptionWho = who; CaptionFor = 2 + t.Length * .055; }
    private void Story(string t) { Show(t, Say.Story); _a.Speak(t, Say.Story); }
    private void Call(string t) { if (CaptionFor <= .5 || CaptionWho is Say.Call or Say.Coach or Say.Info) Show(t, Say.Coach); _a.Speak(t, Say.Coach); }
    private void Shout(string t) { Show(t, Say.Call); _a.Speak(t, Say.Call); }
    private void Info(string t) { Show(t, Say.Info); _a.Speak(t, Say.Info); }
    private void Kenzie(string t) { if (!Opt.Quips) return; Show(t, Say.Kenzie); _a.Speak(t, Say.Kenzie); }
    private void Snatch(string t) { Show(t, Say.Snatcher); _a.Speak(t, Say.Snatcher); }
    private void Disgust(bool onion) { if (Opt.Quips) Kenzie(Pick(onion ? HitOnion : HitMushroom)); if (onion && L.Noodles.Any(n => n.Dropped)) Call("You dropped some noodles, just behind you."); }

    private void Counted()
    {
        int total = L.Total, p = Powers.Count; if (!L.Training && p < 4 && Got >= L.Need(p)) { Powers.Add(p); _a.Play("power"); Burst("star", X, Y + 1, 10); Call($"Power up! {PowerNames[p]}. {Got} noodles."); if (p == 1) Kenzie(Pick(Milestone)); return; }
        if (Got == total) { _a.Play("power"); Call($"All {total} noodles!"); } else if (Got % 10 == 0) Call($"{Got} noodles.");
    }
    private void AtDoor()
    {
        int left = L.Total - Got; if (L.Training) Story("You made it to the door. The Noodle Snatcher is on the other side. Press Enter to go in.");
        else Story(left <= 0 ? $"The Noodle Snatcher's door. You have all {L.Total} noodles! Press Enter to go in." : $"The Noodle Snatcher's door. You have {Got} of {L.Total} noodles, so {left} {(left == 1 ? "is" : "are")} still behind you. Press Enter to go in, or go back and look. Press N to find the nearest one.");
    }

    private static string Steps(double d) { int n = (int)Math.Round(Math.Abs(d)); return n <= 1 ? "1 step" : $"{n} steps"; }
    private void Answer(Input k)
    {
        foreach (var q in k.Pressed)
            switch (q)
            {
                case Key.Enter: if (Phase == Phase.AtDoor && !Holding) { EnterBoss(); return; } break;
                case Key.Count: int next = Powers.Count; Info($"{Got} of {L.Total} noodles.{(!L.Training && next < 4 && !InBoss ? $" {L.Need(next) - Got} more for {PowerNames[next]}." : "")}"); break;
                case Key.Hearts: Info($"{Hearts} of {MaxHearts} hearts, {Lives} {(Lives == 1 ? "life" : "lives")}.{(InBoss ? $" The Snatcher needs {BossHearts} more {(BossHearts == 1 ? "hit" : "hits")}." : "")}"); break;
                case Key.Powers: Info(Powers.Count == 0 ? "No power ups yet." : string.Join(". ", Powers.Select(p => $"{PowerNames[p]}, {PowerText[p]}")) + "." + (InBoss ? $" Shield {Shield}. Blasts {Blasts}." : " They start working in the boss fight.")); break;
                case Key.Where: Info(InBoss ? $"Boss fight, {L.Name}." : $"{L.Name}. {Math.Clamp((int)(X / L.End * 100), 0, 100)} percent of the way."); break;
                case Key.Nearest:
                    var n = InBoss ? null : Left.OrderBy(n => Math.Abs(n.X - X)).FirstOrDefault(); if (n == null) { Info(InBoss ? "No noodles in here." : "You have every noodle."); break; }
                    _a.Play("ting", Pan(n.X - X), 1, n.Y > 1.3 ? 1.6 : 1); Info($"Nearest noodle, {Steps(n.X - X)} to the {(n.X > X ? "right" : "left")}{(n.Y > 1.3 ? ", up high" : "")}."); break;
                case Key.Ahead: Info(Ahead()); break;
            }
    }
    public string Ahead()
    {
        if (InBoss || AmbushOn) return $"The Noodle Snatcher is {Steps(BossX - X)} to the {(BossX > X ? "right" : "left")}{(Boss == Mood.Dizzy ? ", dizzy. Pounce!" : ".")}";
        string Named(Hazard h) => h switch { Hazard.Gap => "gap, jump", Hazard.WideGap => "wide gap, glide", Hazard.Crate => L.CrateName + ", jump", Hazard.Beam => L.BeamName + ", slide", Hazard.Mob => L.MobName + ", pounce", Hazard.Mushroom => "mushroom", _ => "onion" };
        var l = Hazards(Face).Select(h => (D: (h.X - X) * Face, T: Named(h.Kind) + ((h.Who as Yuck)?.Y > 1 ? " on a shelf" : ""))).Concat(Left.Select(n => (D: (n.X - X) * Face, T: n.Y > 1.3 ? "high noodle" : "noodle"))).Concat(L.Shelves.Select(s => (D: ((Face > 0 ? s.X0 : s.X1) - X) * Face, T: "shelf to jump on"))).Concat(L.Bells.Where(b => !b.Rung).Select(b => (D: (b.X - X) * Face, T: "checkpoint bell"))).Append((D: (L.End - X) * Face, T: "the Snatcher's door")).Where(t => t.D is > .3 and < 25).OrderBy(t => t.D).Take(3).ToList();
        return l.Count == 0 ? "Clear ahead." : string.Join(". ", l.Select(t => $"{Cap(t.T)}, {Steps(t.D)}")) + ".";
    }
}
